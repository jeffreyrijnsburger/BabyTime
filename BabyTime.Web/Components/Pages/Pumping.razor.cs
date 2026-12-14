using BabyTime.Data;
using BabyTime.Models;
using BabyTime.Services;
using BabyTime.ViewModels;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Components.Pages;

public partial class Pumping
{
    [SupplyParameterFromQuery(Name = "baby")] public int? RequestedBaby { get; set; }
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = default!;
    [Inject] private PumpingLog Log { get; set; } = default!;
    [Inject] private TimeProvider Clock { get; set; } = default!;
    [Inject] private ILogger<Pumping> Logger { get; set; } = default!;

    private List<BabyProfile>? babies;
    private List<PumpingSession> sessions = [];
    private PumpingDraft draft = new();
    private ElementReference editor;
    private bool focusEditor;
    private int babyId;
    private bool busy;
    private Guid? pendingDelete;
    private DateOnly? from;
    private DateOnly? to;
    private MeasurementRange range;
    private string? notice;
    private string? error;

    protected override Task OnInitializedAsync() => RunAsync(async () =>
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        babies = await db.BabyProfiles.AsNoTracking().OrderBy(x => x.DueDate).ThenBy(x => x.Id).ToListAsync();
        babyId = (babies.FirstOrDefault(baby => baby.Id == RequestedBaby) ?? babies.FirstOrDefault())?.Id ?? 0;
        NewDraft();
        if (babyId != 0) await LoadAsync();
    });

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!focusEditor) return;
        focusEditor = false;
        await editor.FocusAsync();
    }

    private Task SelectBabyAsync() => RunAsync(async () =>
    {
        sessions = [];
        NewDraft();
        await LoadAsync();
    });

    private Task SetRangeAsync(MeasurementRange next) => RunAsync(async () =>
    {
        if (!next.IsValid)
        {
            error = T["MeasurementInvalidRange"];
            return;
        }

        await LoadAsync(next);
        range = next;
        (from, to) = (next.From, next.To);
        pendingDelete = null;
    });

    private async Task LoadAsync(MeasurementRange? selection = null)
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        sessions = await PumpingLog.History(db, babyId, selection ?? range).ToListAsync();
    }

    private void NewDraft()
    {
        var local = FeedingTime.Local(Clock.GetUtcNow());
        draft = new() { PumpedLocal = DateOnly.FromDateTime(local).ToDateTime(new TimeOnly(local.Hour, local.Minute)) };
        pendingDelete = null;
        error = null;
    }

    private void Edit(PumpingSession row)
    {
        error = null;
        notice = null;
        pendingDelete = null;
        draft = new()
        {
            Id = row.Id,
            Revision = row.Revision,
            PumpedLocal = FeedingTime.Local(row.PumpedAt),
            DurationMinutes = row.DurationMinutes?.ToString("0.#"),
            LeftMl = row.LeftMl?.ToString("0.#"),
            RightMl = row.RightMl?.ToString("0.#"),
            Notes = row.Notes
        };
        focusEditor = true;
    }

    private Task SaveAsync() => RunAsync(async () =>
    {
        var saved = await Log.SaveAsync(babyId, draft);
        NewDraft();
        var date = FeedingTime.Today(saved);
        var outsideRange = (range.From is { } start && date < start) || (range.To is { } end && date > end);
        notice = T[outsideRange ? "PumpingSavedOutsideRange" : "Saved"];
        await LoadAsync();
    });

    private Task DeleteAsync(PumpingSession row) => RunAsync(async () =>
    {
        await Log.DeleteAsync(babyId, row);
        if (draft.Id == row.Id) NewDraft();
        pendingDelete = null;
        notice = T["Deleted"];
        await LoadAsync();
    });

    private async Task RunAsync(Func<Task> action)
    {
        if (busy) return;

        busy = true;
        error = null;
        notice = null;
        try { await action(); }
        catch (DbUpdateConcurrencyException)
        {
            NewDraft();
            error = T["PumpingConflict"];
            try { await LoadAsync(); }
            catch (Exception ex) { Logger.LogWarning(ex, "Could not reload pumping sessions after a concurrent edit"); }
        }
        catch (ArgumentException ex) when (ex.Message is "PumpingInvalidDate" or "PumpingVolumeRequired" or "PumpingInvalidVolume" or "PumpingInvalidNotes" or "PumpingInvalidDuration" or "FeedingInvalidTime")
        {
            error = T[ex.Message];
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not update the pumping log");
            error = T[notice is null ? "ErrorSaving" : "ErrorUpdating"];
        }
        finally { busy = false; }
    }
}
