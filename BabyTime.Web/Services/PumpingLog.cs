using System.Globalization;
using BabyTime.Data;
using BabyTime.Models;
using BabyTime.ViewModels;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BabyTime.Services;

public sealed class PumpingLog(IDbContextFactory<ApplicationDbContext> factory, TimeProvider clock)
{
    internal const int MaxNotesLength = 1000;

    public static IQueryable<PumpingSession> History(ApplicationDbContext db, int? babyId, MeasurementRange range)
    {
        var rows = db.PumpingSessions.AsNoTracking();
        if (babyId is int id) rows = rows.Where(row => row.BabyProfileId == id);
        if (range.Start is { } start) rows = rows.Where(row => row.PumpedAt >= start);
        if (range.End is { } end) rows = rows.Where(row => row.PumpedAt < end);
        return rows.OrderByDescending(row => row.PumpedAt).ThenBy(row => row.Id);
    }

    public async Task<DateTimeOffset> SaveAsync(int babyId, PumpingDraft draft)
    {
        if (draft.PumpedLocal is not { } local || local == DateTime.MinValue)
            throw new ArgumentException("PumpingInvalidDate");
        var when = FeedingTime.ToUtc(local);
        if (when > clock.GetUtcNow()) throw new ArgumentException("PumpingInvalidDate");

        var duration = ParseAmount(draft.DurationMinutes, 1440m, "PumpingInvalidDuration");
        var left = ParseAmount(draft.LeftMl, 9999.9m, "PumpingInvalidVolume");
        var right = ParseAmount(draft.RightMl, 9999.9m, "PumpingInvalidVolume");
        if (left is null && right is null) throw new ArgumentException("PumpingVolumeRequired");
        var notes = draft.Notes?.Trim();
        if (notes is { Length: > MaxNotesLength }) throw new ArgumentException("PumpingInvalidNotes");

        await using var db = await factory.CreateDbContextAsync();
        PumpingSession row;
        if (draft.Revision == 0)
        {
            row = new() { Id = draft.Id, BabyProfileId = babyId };
            db.PumpingSessions.Add(row);
        }
        else
        {
            row = await db.PumpingSessions.SingleOrDefaultAsync(entry => entry.Id == draft.Id && entry.BabyProfileId == babyId)
                ?? throw new DbUpdateConcurrencyException();
            if (row.Revision != draft.Revision) throw new DbUpdateConcurrencyException();
        }

        row.PumpedAt = when;
        row.DurationMinutes = duration;
        row.LeftMl = left;
        row.RightMl = right;
        row.Notes = string.IsNullOrEmpty(notes) ? null : notes;
        row.Revision++;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DbUpdateConcurrencyException("This pumping session already exists.", ex);
        }
        return when;
    }

    public async Task DeleteAsync(int babyId, PumpingSession row)
    {
        await using var db = await factory.CreateDbContextAsync();
        var affected = await db.PumpingSessions
            .Where(entry => entry.Id == row.Id && entry.BabyProfileId == babyId && entry.Revision == row.Revision)
            .ExecuteDeleteAsync();
        if (affected == 0) throw new DbUpdateConcurrencyException();
    }

    private static decimal? ParseAmount(string? input, decimal maximum, string error)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        if (!decimal.TryParse(input.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var value) ||
            value > maximum || value != decimal.Round(value, 1))
            throw new ArgumentException(error);
        return value;
    }
}
