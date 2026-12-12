using BabyTime.Data;
using BabyTime.Models;
using BabyTime.Services;
using BabyTime.ViewModels;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Components.Pages;

public partial class Weight
{
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = default!;
    [Inject] private TimeProvider Clock { get; set; } = default!;
    [Inject] private ILogger<Weight> Logger { get; set; } = default!;

    private List<BabyProfile>? babies;
    private List<WeightMeasurement>? measurements;
    private WeightDraft draft = new();
    private int babyId;
    private bool busy;
    private string? error;
    private Guid? deleteId;

    protected override Task OnInitializedAsync() => RunAsync(async () =>
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        babies = await db.BabyProfiles.AsNoTracking().OrderBy(x => x.DueDate).ThenBy(x => x.Id).ToListAsync();
        babyId = babies.FirstOrDefault()?.Id ?? 0;
        ResetEditor();
        if (babyId != 0) await LoadAsync();
    });

    private Task SelectBabyAsync() => RunAsync(async () =>
    {
        measurements = null;
        ResetEditor();
        await LoadAsync();
    });

    private async Task LoadAsync()
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        measurements = await db.WeightMeasurements.AsNoTracking().Where(x => x.BabyProfileId == babyId)
            .OrderBy(x => x.MeasuredAt).ThenBy(x => x.Id).ToListAsync();
    }

    private void ResetEditor()
    {
        var local = FeedingTime.Local(Clock.GetUtcNow());
        draft = new() { MeasuredLocal = DateOnly.FromDateTime(local).ToDateTime(new TimeOnly(local.Hour, local.Minute)) };
        deleteId = null;
        error = null;
    }

    private void Edit(WeightMeasurement entry)
    {
        error = null;
        deleteId = null;
        draft = new()
        {
            Id = entry.Id, Revision = entry.Revision, Grams = entry.Grams,
            MeasuredLocal = FeedingTime.Local(entry.MeasuredAt)
        };
    }

    private Task SaveAsync() => RunAsync(async () =>
    {
        var when = FeedingTime.ToUtc(draft.MeasuredLocal);
        if (when > Clock.GetUtcNow() || draft.Grams is not (>= 1 and <= 99999) || babyId == 0)
        {
            error = T["WeightInvalid"];
            return;
        }

        await using var db = await DbFactory.CreateDbContextAsync();
        WeightMeasurement entry;
        if (draft.Id is { } id)
        {
            var existing = await db.WeightMeasurements.SingleOrDefaultAsync(x => x.Id == id && x.BabyProfileId == babyId);
            if (existing is null || existing.Revision != draft.Revision) throw new DbUpdateConcurrencyException();
            entry = existing;
        }
        else
        {
            entry = new WeightMeasurement { BabyProfileId = babyId };
            db.WeightMeasurements.Add(entry);
        }

        entry.MeasuredAt = when;
        entry.Grams = draft.Grams.Value;
        entry.Revision++;
        await db.SaveChangesAsync();
        ResetEditor();
        await LoadAsync();
    });

    private Task DeleteAsync(WeightMeasurement entry) => RunAsync(async () =>
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        var affected = await db.WeightMeasurements.Where(x => x.Id == entry.Id && x.BabyProfileId == babyId && x.Revision == entry.Revision)
            .ExecuteDeleteAsync();
        if (affected == 0) throw new DbUpdateConcurrencyException();
        if (draft.Id == entry.Id) ResetEditor();
        deleteId = null;
        await LoadAsync();
    });

    private async Task RunAsync(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        error = null;
        try
        {
            await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            try
            {
                ResetEditor();
                await LoadAsync();
                error = T["WeightConflict"];
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Could not reload weight measurements after a concurrent edit");
                error = T["ErrorSaving"];
            }
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not update the weight page");
            error = T["ErrorSaving"];
        }
        finally
        {
            busy = false;
        }
    }
}
