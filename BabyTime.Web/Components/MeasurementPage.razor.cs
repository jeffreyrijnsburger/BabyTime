using System.ComponentModel.DataAnnotations;
using System.Globalization;
using BabyTime.Data;
using BabyTime.Models;
using BabyTime.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Components;

public partial class MeasurementPage
{
    [Parameter, EditorRequired] public MeasurementKind Kind { get; set; }
    [Inject] private IDbContextFactory<ApplicationDbContext> DbFactory { get; set; } = default!;
    [Inject] private TimeProvider Clock { get; set; } = default!;
    [Inject] private ILogger<MeasurementPage> Logger { get; set; } = default!;

    private static readonly int[] Presets = [7, 30, 90];
    private MeasurementType Type => MeasurementType.For(Kind);
    private List<BabyProfile>? babies;
    private List<Measurement>? measurements;
    private Draft draft = new();
    private int babyId;
    private bool busy;
    private string? error;
    private Guid? deleteId;
    private DateOnly? from;
    private DateOnly? to;
    private MeasurementRange range;
    private int? activePreset = 0;
    private DateOnly Today => FeedingTime.Today(Clock.GetUtcNow());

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

    private Task PickPresetAsync(int days) => ApplyRangeAsync(
        days == 0 ? default : new(Today.AddDays(1 - days), Today), days);

    private Task ApplyRangeAsync(MeasurementRange next, int? preset = null) => RunAsync(async () =>
    {
        if (!next.IsValid)
        {
            error = T["MeasurementInvalidRange"];
            return;
        }
        await LoadAsync(next);
        range = next;
        (from, to) = (next.From, next.To);
        activePreset = preset;
        deleteId = null;
    });

    private async Task LoadAsync(MeasurementRange? selection = null)
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        measurements = await MeasurementHistory.Query(db, Kind, babyId, selection ?? range).ToListAsync();
    }

    private void ResetEditor()
    {
        var local = FeedingTime.Local(Clock.GetUtcNow());
        draft = new() { MeasuredLocal = DateOnly.FromDateTime(local).ToDateTime(new TimeOnly(local.Hour, local.Minute)) };
        deleteId = null;
        error = null;
    }

    private void Edit(Measurement row)
    {
        error = null;
        deleteId = null;
        draft = new()
        {
            Id = row.Id, Revision = row.Revision,
            Value = row.Value.ToString(Kind == MeasurementKind.Weight ? "0" : "0.0"),
            MeasuredLocal = FeedingTime.Local(row.MeasuredAt)
        };
    }

    private Task SaveAsync() => RunAsync(async () =>
    {
        var when = FeedingTime.ToUtc(draft.MeasuredLocal);
        var digits = Kind == MeasurementKind.Weight ? 0 : 1;
        if (!decimal.TryParse(draft.Value.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var value) || value < Type.Min || value > Type.Max ||
            value != decimal.Round(value, digits) || when > Clock.GetUtcNow() || babyId == 0)
        {
            error = T[Kind == MeasurementKind.Weight ? "WeightInvalid" : "MeasurementInvalidValue"];
            return;
        }

        await using var db = await DbFactory.CreateDbContextAsync();
        if (Kind == MeasurementKind.Weight)
        {
            var row = draft.Id is { } id
                ? await db.WeightMeasurements.SingleOrDefaultAsync(x => x.Id == id && x.BabyProfileId == babyId)
                : db.WeightMeasurements.Add(new() { BabyProfileId = babyId }).Entity;
            if (row is null || row.Revision != draft.Revision) throw new DbUpdateConcurrencyException();
            row.MeasuredAt = when;
            row.Grams = (int)value;
            row.Revision++;
        }
        else
        {
            var row = draft.Id is { } id
                ? await db.HealthMeasurements.SingleOrDefaultAsync(x => x.Id == id && x.BabyProfileId == babyId && x.Kind == Kind)
                : db.HealthMeasurements.Add(new() { BabyProfileId = babyId, Kind = Kind }).Entity;
            if (row is null || row.Revision != draft.Revision) throw new DbUpdateConcurrencyException();
            row.MeasuredAt = when;
            row.Value = value;
            row.Revision++;
        }

        await db.SaveChangesAsync();
        ResetEditor();
        await LoadAsync();
        var localDate = FeedingTime.Today(when);
        if ((range.From is { } start && localDate < start) || (range.To is { } end && localDate > end))
            notice = T["MeasurementSavedOutsideRange"];
    });

    private Task DeleteAsync(Measurement row) => RunAsync(async () =>
    {
        await using var db = await DbFactory.CreateDbContextAsync();
        var affected = Kind == MeasurementKind.Weight
            ? await db.WeightMeasurements.Where(x => x.Id == row.Id && x.BabyProfileId == babyId && x.Revision == row.Revision).ExecuteDeleteAsync()
            : await db.HealthMeasurements.Where(x => x.Id == row.Id && x.BabyProfileId == babyId && x.Kind == Kind && x.Revision == row.Revision).ExecuteDeleteAsync();
        if (affected == 0) throw new DbUpdateConcurrencyException();
        if (draft.Id == row.Id) ResetEditor();
        deleteId = null;
        await LoadAsync();
    });

    private string? notice;

    private async Task RunAsync(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        error = null;
        notice = null;
        try
        {
            await action();
        }
        catch (DbUpdateConcurrencyException)
        {
            ResetEditor();
            error = T["WeightConflict"];
            try { await LoadAsync(); }
            catch (Exception ex) { Logger.LogWarning(ex, "Could not reload measurements after a concurrent edit"); }
        }
        catch (ArgumentException ex) when (ex.Message == "FeedingInvalidTime")
        {
            error = T[ex.Message];
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Could not update the {Kind} page", Kind);
            error = T["ErrorSaving"];
        }
        finally
        {
            busy = false;
        }
    }

    private sealed class Draft
    {
        public Guid? Id { get; init; }
        public int Revision { get; init; }
        public DateTime MeasuredLocal { get; set; }
        [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(8, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))] public string Value { get; set; } = "";
    }
}
