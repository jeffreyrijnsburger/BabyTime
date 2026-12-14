using BabyTime.Services;
using BabyTime.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Tests;

public sealed class PumpingLogTests(FeedingDatabase database) : IClassFixture<FeedingDatabase>
{
    [PostgresFact]
    public async Task SessionsKeepBothSidesDurationNotesAndProfileSpecificHistory()
    {
        var local = new DateTime(2026, 12, 14, 8, 15, 0);
        var log = new PumpingLog(database, new FeedingTestClock(FeedingTime.ToUtc(local.AddHours(2))));
        var draft = new PumpingDraft { PumpedLocal = local, DurationMinutes = "17,5", LeftMl = "54,5", RightMl = "21", Notes = "  Morning session  " };
        await log.SaveAsync(database.BabyId, draft);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => log.SaveAsync(database.BabyId, draft));

        await using var db = database.CreateDbContext();
        var range = new MeasurementRange(new(2026, 12, 14), new(2026, 12, 14));
        var entry = Assert.Single(await PumpingLog.History(db, database.BabyId, range).ToListAsync());
        Assert.Equal(17.5m, entry.DurationMinutes);
        Assert.Equal(54.5m, entry.LeftMl);
        Assert.Equal(21m, entry.RightMl);
        Assert.Equal(75.5m, entry.TotalMl);
        Assert.Equal("Morning session", entry.Notes);
        Assert.Empty(await PumpingLog.History(db, database.OtherBabyId, range).ToListAsync());
        Assert.Empty(await PumpingLog.History(db, database.BabyId, new(null, new(2026, 12, 13))).ToListAsync());

        var edit = new PumpingDraft { Id = entry.Id, Revision = entry.Revision, PumpedLocal = local, RightMl = "0", Notes = "Updated note" };
        await log.SaveAsync(database.BabyId, edit);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => log.DeleteAsync(database.BabyId, entry));

        var updated = Assert.Single(await PumpingLog.History(db, database.BabyId, range).ToListAsync());
        Assert.Null(updated.DurationMinutes);
        Assert.Null(updated.LeftMl);
        Assert.Equal(0m, updated.RightMl);
        Assert.Equal("Updated note", updated.Notes);
        await log.DeleteAsync(database.BabyId, updated);
        Assert.Empty(await PumpingLog.History(db, database.BabyId, range).ToListAsync());

        await Assert.ThrowsAsync<ArgumentException>(() => log.SaveAsync(database.BabyId, new() { PumpedLocal = local }));
        await Assert.ThrowsAsync<ArgumentException>(() => log.SaveAsync(database.BabyId, new() { PumpedLocal = local, LeftMl = "-1" }));
        var invalidDuration = await Assert.ThrowsAsync<ArgumentException>(() =>
            log.SaveAsync(database.BabyId, new() { PumpedLocal = local, LeftMl = "10", DurationMinutes = "1441" }));
        Assert.Equal("PumpingInvalidDuration", invalidDuration.Message);
    }
}
