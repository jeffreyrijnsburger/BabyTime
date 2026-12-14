using BabyTime.Data;
using BabyTime.Models;
using BabyTime.ViewModels;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BabyTime.Services;

public enum FeedingAction { Left, Right, Pause, Finish }
public sealed class FeedingConflictException() : Exception("FeedingConflict");

public sealed record FeedingOverview(
    List<BabyProfile> Babies, FeedingSession? Active, FeedingSession? Last,
    List<FeedingSession> History);

public sealed class FeedingService(IDbContextFactory<ApplicationDbContext> factory, TimeProvider clock)
{
    public async Task<FeedingOverview> LoadAsync(int babyId, DateOnly date)
        => await LoadPeriodAsync(babyId, FeedingWindow.For(date, FeedingPeriod.Day));

    public async Task<FeedingOverview> LoadPeriodAsync(int babyId, FeedingWindow window)
    {
        await using var db = await factory.CreateDbContextAsync();
        var babies = await db.BabyProfiles.AsNoTracking().OrderBy(x => x.DueDate).ThenBy(x => x.Id).ToListAsync();
        if (!babies.Any(x => x.Id == babyId)) babyId = babies.FirstOrDefault()?.Id ?? 0;
        var query = db.FeedingSessions.AsNoTracking().Where(x => x.BabyProfileId == babyId);
        var (start, end) = window.UtcBounds();
        var active = await query.SingleOrDefaultAsync(x => x.CompletedAt == null);
        var last = await LatestCompleted(query).FirstOrDefaultAsync();
        var history = await query.VisibleInFeeding().Where(x => x.CompletedAt != null && x.StartedAt >= start && x.StartedAt < end)
            .Include(x => x.CreatedByUser).OrderByDescending(x => x.StartedAt).ToListAsync();
        return new(babies, active, last, history);
    }

    public async Task<DateTimeOffset?> LastStartedAtAsync(int babyId, CancellationToken cancellation)
    {
        await using var db = await factory.CreateDbContextAsync(cancellation);
        return await LatestCompleted(db.FeedingSessions.AsNoTracking().Where(x => x.BabyProfileId == babyId))
            .Select(x => (DateTimeOffset?)x.StartedAt).FirstOrDefaultAsync(cancellation);
    }

    private static IOrderedQueryable<FeedingSession> LatestCompleted(IQueryable<FeedingSession> query) =>
        query.Where(x => x.CompletedAt != null && x.RecordedSides != FeedingSides.None)
            .OrderByDescending(x => x.StartedAt).ThenBy(x => x.Id);

    public async Task StartAsync(int babyId, BreastSide side, string userId)
    {
        if (!Enum.IsDefined(side)) throw new ArgumentException("FeedingInvalidDuration");
        await using var db = await factory.CreateDbContextAsync();
        if (!await db.BabyProfiles.AnyAsync(x => x.Id == babyId)) throw new ArgumentException("NoBabies");
        var now = clock.GetUtcNow();
        db.FeedingSessions.Add(new FeedingSession
        {
            BabyProfileId = babyId, StartedAt = now, SegmentStartedAt = now,
            ActiveSide = side, LastSide = side, CreatedByUserId = userId
        });
        await SaveAsync(db);
    }

    public async Task TimerAsync(Guid id, int revision, FeedingAction action)
    {
        await using var db = await factory.CreateDbContextAsync();
        var feeding = await FindAsync(db, id, revision);
        if (feeding.CompletedAt is not null) throw new FeedingConflictException();
        var now = clock.GetUtcNow();
        switch (action)
        {
            case FeedingAction.Left: feeding.Resume(BreastSide.Left, now); break;
            case FeedingAction.Right: feeding.Resume(BreastSide.Right, now); break;
            case FeedingAction.Pause: feeding.Pause(now); break;
            case FeedingAction.Finish: feeding.Finish(now); break;
            default: throw new ArgumentOutOfRangeException(nameof(action));
        }
        feeding.Revision++;
        await SaveAsync(db);
    }

    public async Task SaveCompletedAsync(int babyId, FeedingDraft draft, string userId)
    {
        var now = clock.GetUtcNow();
        var start = FeedingTime.ToUtc(draft.StartedLocal);
        if (!Enum.IsDefined(draft.Sides) || !Enum.IsDefined(draft.SpitUp) || !Enum.IsDefined(draft.LastSide) ||
            !Enum.IsDefined(draft.Urine) || !Enum.IsDefined(draft.Stool) || draft.Notes?.Length > 1000)
            throw new ArgumentException("ErrorSaving");

        var sides = draft.Sides != FeedingSides.None ? draft.Sides :
            (draft.LeftMinutes.GetValueOrDefault() != 0, draft.RightMinutes.GetValueOrDefault() != 0) switch
            {
                (true, true) => FeedingSides.Both,
                (true, false) => FeedingSides.Left,
                (false, true) => FeedingSides.Right,
                _ => FeedingSides.None
            };
        var left = sides is FeedingSides.Left or FeedingSides.Both ? draft.LeftMinutes ?? 0m : 0m;
        var right = sides is FeedingSides.Right or FeedingSides.Both ? draft.RightMinutes ?? 0m : 0m;
        if (left < 0 || right < 0 || left + right > 1440)
            throw new ArgumentException("FeedingInvalidDuration");
        if (start > now || start.AddMinutes((double)(left + right)) > now.AddSeconds(1))
            throw new ArgumentException("FeedingFuture");

        if (sides == FeedingSides.None && draft.SpitUp == SpitUp.NotRecorded &&
            draft.Urine == DiaperObservation.NotRecorded && draft.Stool == DiaperObservation.NotRecorded &&
            string.IsNullOrWhiteSpace(draft.Notes))
            throw new ArgumentException("FeedingEmptyEntry");

        await using var db = await factory.CreateDbContextAsync();
        FeedingSession feeding;
        if (draft.Id is { } id)
        {
            feeding = await FindAsync(db, id, draft.Revision);
            if (feeding.CompletedAt is null || feeding.BabyProfileId != babyId) throw new FeedingConflictException();
        }
        else
        {
            if (!await db.BabyProfiles.AnyAsync(x => x.Id == babyId)) throw new ArgumentException("NoBabies");
            feeding = new FeedingSession { BabyProfileId = babyId, CreatedByUserId = userId };
            db.FeedingSessions.Add(feeding);
        }

        feeding.StartedAt = start;
        // Merely editing a note must not round away a timer's seconds.
        if (draft.Id is null || left != decimal.Round(feeding.LeftMilliseconds / 60000m, 2) ||
            (sides is not (FeedingSides.Left or FeedingSides.Both) && feeding.LeftMilliseconds != 0))
            feeding.LeftMilliseconds = (long)(left * 60000);
        if (draft.Id is null || right != decimal.Round(feeding.RightMilliseconds / 60000m, 2) ||
            (sides is not (FeedingSides.Right or FeedingSides.Both) && feeding.RightMilliseconds != 0))
            feeding.RightMilliseconds = (long)(right * 60000);
        // Preserve the original wall-clock end (including pauses) unless the corrected
        // start/durations extend beyond it. Drinking time itself excludes pauses.
        var minimumEnd = start.AddMilliseconds(feeding.LeftMilliseconds + feeding.RightMilliseconds);
        feeding.CompletedAt = feeding.CompletedAt is { } previous && previous >= minimumEnd ? previous : minimumEnd;
        feeding.RecordedSides = sides;
        feeding.LastSide = sides switch
        {
            FeedingSides.Left => BreastSide.Left,
            FeedingSides.Right => BreastSide.Right,
            _ => draft.LastSide
        };
        feeding.SpitUp = draft.SpitUp;
        feeding.Urine = draft.Urine;
        feeding.Stool = draft.Stool;
        feeding.Notes = string.IsNullOrWhiteSpace(draft.Notes) ? null : draft.Notes.Trim();
        feeding.Revision++;
        await SaveAsync(db);
    }

    public async Task ObserveAsync(Guid id, int revision, SpitUp? spitUp = null,
        DiaperObservation? urine = null, DiaperObservation? stool = null)
    {
        if ((spitUp, urine, stool) == (null, null, null) ||
            spitUp is { } spit && !Enum.IsDefined(spit) ||
            urine is { } wet && !Enum.IsDefined(wet) ||
            stool is { } dirty && !Enum.IsDefined(dirty))
            throw new ArgumentException("ErrorSaving");

        await using var db = await factory.CreateDbContextAsync();
        var feeding = await FindAsync(db, id, revision);
        feeding.SpitUp = spitUp ?? feeding.SpitUp;
        feeding.Urine = urine ?? feeding.Urine;
        feeding.Stool = stool ?? feeding.Stool;
        feeding.Revision++;
        await SaveAsync(db);
    }

    public async Task DeleteAsync(Guid id, int revision)
    {
        await using var db = await factory.CreateDbContextAsync();
        db.FeedingSessions.Remove(await FindAsync(db, id, revision));
        await SaveAsync(db);
    }

    private static async Task<FeedingSession> FindAsync(ApplicationDbContext db, Guid id, int revision)
    {
        var feeding = await db.FeedingSessions.SingleOrDefaultAsync(x => x.Id == id);
        if (feeding is null || feeding.Revision != revision) throw new FeedingConflictException();
        return feeding;
    }

    private static async Task SaveAsync(ApplicationDbContext db)
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { throw new FeedingConflictException(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        { throw new FeedingConflictException(); }
    }
}

internal static class FeedingHistory
{
    // Temperatures move to their own page, while the original rows are retained for rollback.
    public static IQueryable<FeedingSession> VisibleInFeeding(this IQueryable<FeedingSession> query) =>
        query.Where(entry => entry.TemperatureCelsius == null || entry.CompletedAt == null ||
            entry.RecordedSides != FeedingSides.None || entry.Urine != DiaperObservation.NotRecorded ||
            entry.Stool != DiaperObservation.NotRecorded || entry.SpitUp != SpitUp.NotRecorded ||
            entry.Notes != null && entry.Notes.Trim() != "");
}
