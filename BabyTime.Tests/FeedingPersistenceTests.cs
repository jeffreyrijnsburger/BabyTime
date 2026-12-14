using BabyTime.Data;
using BabyTime.Models;
using BabyTime.Services;
using BabyTime.ViewModels;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BabyTime.Tests;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BABYTIME_TEST_POSTGRES")))
            Skip = "Set BABYTIME_TEST_POSTGRES to run PostgreSQL integration tests.";
    }
}

public sealed class FeedingDatabase : IAsyncLifetime, IDbContextFactory<ApplicationDbContext>
{
    private string? connectionString;
    private string? adminConnection;
    private readonly string databaseName = "babytime_test_" + Guid.NewGuid().ToString("N");
    public string UserId { get; } = Guid.NewGuid().ToString();
    public int BabyId { get; private set; }
    public int OtherBabyId { get; private set; }

    public async Task InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable("BABYTIME_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(configured)) return;
        var builder = new NpgsqlConnectionStringBuilder(configured) { Database = "postgres" };
        adminConnection = builder.ConnectionString;
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE {databaseName}", admin);
        await create.ExecuteNonQueryAsync();
        builder.Database = databaseName;
        connectionString = builder.ConnectionString;
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
        db.Users.Add(new ApplicationUser { Id = UserId, UserName = "test-parent", DisplayName = "Test parent" });
        var first = new BabyProfile { Nickname = "Baby 1" };
        var second = new BabyProfile { Nickname = "Baby 2" };
        db.BabyProfiles.AddRange(first, second);
        await db.SaveChangesAsync();
        BabyId = first.Id;
        OtherBabyId = second.Id;
    }

    public ApplicationDbContext CreateDbContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connectionString!).Options);

    public async Task ResetAsync()
    {
        await using var db = CreateDbContext();
        await db.FeedingSessions.ExecuteDeleteAsync();
    }

    public async Task DisposeAsync()
    {
        if (adminConnection is null) return;
        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(adminConnection);
        await admin.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP DATABASE {databaseName} WITH (FORCE)", admin);
        await drop.ExecuteNonQueryAsync();
    }
}

[Trait("Category", "Postgres")]
public sealed class FeedingPersistenceTests(FeedingDatabase database) : IClassFixture<FeedingDatabase>
{
    private static readonly DateTimeOffset Start = new(2026, 11, 27, 8, 0, 0, TimeSpan.Zero);

    [PostgresFact]
    public async Task WeekAndMonthQueriesKeepWholePeriods_AndActiveTimerIndependent()
    {
        await database.ResetAsync();
        var service = new FeedingService(database, new FeedingTestClock(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero)));
        foreach (var date in new[] { new DateTime(2026, 11, 2, 8, 0, 0), new DateTime(2026, 11, 25, 8, 0, 0), new DateTime(2026, 12, 1, 8, 0, 0) })
            await service.SaveCompletedAsync(database.BabyId, new FeedingDraft { StartedLocal = date, LeftMinutes = 10 }, database.UserId);
        await service.StartAsync(database.BabyId, BreastSide.Right, database.UserId);
        var month = await service.LoadPeriodAsync(database.BabyId, FeedingWindow.For(new(2026, 11, 27), FeedingPeriod.Month));
        var week = await service.LoadPeriodAsync(database.BabyId, FeedingWindow.For(new(2026, 11, 27), FeedingPeriod.Week));
        Assert.Equal(2, month.History.Count);
        Assert.Single(week.History);
        Assert.NotNull(month.Active);
        Assert.Equal(month.Active!.Id, week.Active!.Id);
        Assert.Empty((await service.LoadPeriodAsync(database.OtherBabyId, FeedingWindow.For(new(2026, 11, 27), FeedingPeriod.Month))).History);
    }

    [PostgresFact]
    public async Task SimultaneousStarts_CreateExactlyOneActiveTimer()
    {
        await database.ResetAsync();
        var service = new FeedingService(database, new FeedingTestClock(Start));
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(async _ =>
            await Record.ExceptionAsync(() => service.StartAsync(database.BabyId, BreastSide.Left, database.UserId))));
        Assert.Single(results, x => x is null);
        Assert.Single(results, x => x is FeedingConflictException);
        await using var db = database.CreateDbContext();
        Assert.Equal(1, await db.FeedingSessions.CountAsync(x => x.CompletedAt == null));
    }

    [PostgresFact]
    public async Task ReloadedTimer_ExcludesPausesAndKeepsTheLastSide()
    {
        await database.ResetAsync();
        var clock = new FeedingTestClock(Start);
        var service = new FeedingService(database, clock);
        await service.StartAsync(database.BabyId, BreastSide.Left, database.UserId);
        var active = (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Active!;
        clock.Now = Start.AddMinutes(4);
        await service.TimerAsync(active.Id, active.Revision, FeedingAction.Pause);
        active = (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Active!;
        clock.Now = Start.AddMinutes(12);
        await service.TimerAsync(active.Id, active.Revision, FeedingAction.Right);
        active = (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Active!;
        clock.Now = Start.AddMinutes(19);
        await service.TimerAsync(active.Id, active.Revision, FeedingAction.Finish);
        var result = await new FeedingService(database, clock).LoadAsync(database.BabyId, new(2026, 11, 27));
        Assert.Null(result.Active);
        var feeding = Assert.Single(result.History);
        Assert.Equal(240000, feeding.LeftMilliseconds);
        Assert.Equal(420000, feeding.RightMilliseconds);
        Assert.Equal(BreastSide.Right, feeding.LastSide);
        Assert.Equal(SpitUp.NotRecorded, feeding.SpitUp);
    }

    [PostgresFact]
    public async Task StaleParentAction_DoesNotOverwriteTheOtherParent()
    {
        await database.ResetAsync();
        var service = new FeedingService(database, new FeedingTestClock(Start));
        await service.StartAsync(database.BabyId, BreastSide.Left, database.UserId);
        var active = (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Active!;
        await service.TimerAsync(active.Id, active.Revision, FeedingAction.Right);
        await Assert.ThrowsAsync<FeedingConflictException>(() => service.TimerAsync(active.Id, active.Revision, FeedingAction.Pause));
        Assert.Equal(BreastSide.Right, (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Active!.ActiveSide);
    }

    [PostgresFact]
    public async Task ObservationsCanBeAddedIndependently_AndAStaleEditCannotEraseThem()
    {
        await database.ResetAsync();
        var service = new FeedingService(database, new FeedingTestClock(Start.AddHours(2)));
        var draft = new FeedingDraft { StartedLocal = FeedingTime.Local(Start), LeftMinutes = 10, Notes = "A note" };
        await service.SaveCompletedAsync(database.BabyId, draft, database.UserId);
        var feeding = (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Last!;
        await service.ObserveAsync(feeding.Id, feeding.Revision, SpitUp.Small);
        draft.Id = feeding.Id;
        draft.Revision = feeding.Revision;
        await Assert.ThrowsAsync<FeedingConflictException>(() => service.SaveCompletedAsync(database.BabyId, draft, database.UserId));
        var saved = (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Last!;
        await service.ObserveAsync(saved.Id, saved.Revision, urine: DiaperObservation.Yes);
        await Assert.ThrowsAsync<FeedingConflictException>(() =>
            service.ObserveAsync(saved.Id, saved.Revision, stool: DiaperObservation.No));
        var withUrine = (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Last!;
        await service.ObserveAsync(withUrine.Id, withUrine.Revision, stool: DiaperObservation.No);
        var withObservations = (await service.LoadAsync(database.BabyId, new(2026, 11, 27))).Last!;
        Assert.Equal(SpitUp.Small, withObservations.SpitUp);
        Assert.Equal(DiaperObservation.Yes, withObservations.Urine);
        Assert.Equal(DiaperObservation.No, withObservations.Stool);
        Assert.Equal("A note", withObservations.Notes);
    }

    [PostgresFact]
    public async Task MidnightAndBabyFilters_KeepIndependentLogs()
    {
        await database.ResetAsync();
        var start = FeedingTime.ToUtc(new DateTime(2026, 11, 26, 23, 55, 0));
        var service = new FeedingService(database, new FeedingTestClock(start.AddHours(2)));
        await service.SaveCompletedAsync(database.BabyId, new FeedingDraft { StartedLocal = FeedingTime.Local(start), RightMinutes = 20 }, database.UserId);
        Assert.Single((await service.LoadAsync(database.BabyId, new(2026, 11, 26))).History);
        Assert.Empty((await service.LoadAsync(database.BabyId, new(2026, 11, 27))).History);
        Assert.Empty((await service.LoadAsync(database.OtherBabyId, new(2026, 11, 26))).History);
        await service.StartAsync(database.BabyId, BreastSide.Left, database.UserId);
        await service.StartAsync(database.OtherBabyId, BreastSide.Right, database.UserId);
        Assert.NotNull((await service.LoadAsync(database.OtherBabyId, new(2026, 11, 27))).Active);
    }
}

public sealed class FeedingTestClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}
