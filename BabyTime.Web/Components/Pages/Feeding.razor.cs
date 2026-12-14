using System.Globalization;
using System.Security.Claims;
using BabyTime.Models;
using BabyTime.Services;
using BabyTime.ViewModels;
using Microsoft.AspNetCore.Components;

namespace BabyTime.Components.Pages;

public partial class Feeding
{
    [SupplyParameterFromQuery(Name = "baby")] public int? RequestedBaby { get; set; }
    [SupplyParameterFromQuery(Name = "datum")] public string? RequestedDate { get; set; }
    [SupplyParameterFromQuery(Name = "borst")] public string? RequestedSide { get; set; }
    [SupplyParameterFromQuery(Name = "spugen")] public string? RequestedSpit { get; set; }
    private FeedingOverview? overview;
    private FeedingReport? report;
    private int babyId;
    private DateOnly anchorDate;
    private FeedingPeriod selectedPeriod;
    private FeedingSideFilter sideFilter;
    private FeedingSpitFilter spitFilter;
    private string search = "";
    private DateTimeOffset now;
    private FeedingDraft? draft;
    private Guid editorKey;
    private (Guid Id, int Revision)? pendingDelete;
    private Guid? observationId;
    private Guid? dismissedObservationId;
    private bool lastObservation;
    private int visibleEntries = 20;
    private bool busy;
    private bool disposed;
    private string? error;
    private string? loadError;
    private string? DisplayError => error ?? loadError;
    private string? status;
    private string? userId;
    private ElementReference errorElement;
    private bool focusError;
    private bool initialized;
    private bool ControlsLocked => busy || draft is not null;
    private bool DetachedEditor => draft?.Id is { } id && report?.Entries.Take(visibleEntries).Any(x => x.Id == id) != true;
    private FeedingWindow Window => FeedingWindow.For(anchorDate, selectedPeriod);
    private FeedingFilters Filters => new(sideFilter, spitFilter, search);
    private readonly CancellationTokenSource cancellation = new();
    private Task? refreshLoop;

    protected override async Task OnInitializedAsync()
    {
        now = Clock.GetUtcNow();
        anchorDate = QueryDate();
        selectedPeriod = QueryPeriod();
        sideFilter = QuerySide();
        spitFilter = QuerySpit();
        babyId = RequestedBaby ?? 0;
        userId = (await AuthState.GetAuthenticationStateAsync()).User.FindFirstValue(ClaimTypes.NameIdentifier);
        await RefreshAsync();
        initialized = true;
    }

    protected override async Task OnParametersSetAsync()
    {
        if (!initialized || ControlsLocked) return;
        var date = QueryDate();
        var period = QueryPeriod();
        var side = QuerySide();
        var spit = QuerySpit();
        var baby = RequestedBaby ?? babyId;
        if (date == anchorDate && period == selectedPeriod && side == sideFilter && spit == spitFilter && baby == babyId) return;
        anchorDate = date; selectedPeriod = period; sideFilter = side; spitFilter = spit; babyId = baby;
        visibleEntries = 20;
        pendingDelete = null;
        await RefreshAsync();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) refreshLoop = RefreshLoopAsync(cancellation.Token);
        if (focusError && DisplayError is not null && draft is null)
        {
            focusError = false;
            await errorElement.FocusAsync();
        }
    }

    private async Task RefreshLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        var ticks = 0;
        try
        {
            while (await timer.WaitForNextTickAsync(token))
                await InvokeAsync(async () =>
                {
                    now = Clock.GetUtcNow();
                    if (++ticks % 10 == 0 && !busy) await RefreshAsync();
                    if (!disposed) StateHasChanged();
                });
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private async Task LoadAsync()
    {
        var window = Window;
        var loaded = await Feedings.LoadPeriodAsync(babyId, window);
        if (disposed) return;
        overview = loaded;
        if (!loaded.Babies.Any(x => x.Id == babyId)) babyId = loaded.Babies.FirstOrDefault()?.Id ?? 0;
        now = Clock.GetUtcNow();
        report = FeedingReport.Build(window, loaded.History, Filters);
    }

    private async Task RefreshAsync()
    {
        if (busy || disposed) return;
        busy = true;
        try { await LoadAsync(); loadError = null; }
        catch (Exception ex) { Logger.LogError(ex, "Could not load feedings"); loadError = T["FeedingLoadFailed"]; }
        finally { busy = false; }
    }

    private async Task RunAsync(Func<Task> action, string message, Action? onSaved = null)
    {
        if (busy || userId is null) return;
        busy = true;
        error = null;
        try
        {
            try { await action(); }
            catch (FeedingConflictException)
            {
                error = T["FeedingConflict"];
                try { await LoadAsync(); } catch (Exception ex) { Logger.LogWarning(ex, "Could not reload feeding after conflict"); }
                return;
            }
            catch (ArgumentException ex) { error = T[ex.Message]; return; }
            catch (Exception ex) { Logger.LogError(ex, "Could not save feeding"); error = T["FeedingSaveFailed"]; return; }

            // A successful commit stays successful if refreshing the view fails.
            onSaved?.Invoke();
            status = T[message];
            try { await LoadAsync(); loadError = null; }
            catch (Exception ex) { Logger.LogWarning(ex, "Feeding saved but refresh failed"); loadError = T["FeedingSavedRefreshFailed"]; }
        }
        finally { busy = false; focusError = error is not null; }
    }

    private Task SelectSideAsync(BreastSide side) => overview?.Active is { } active
        ? RunAsync(() => Feedings.TimerAsync(active.Id, active.Revision, side == BreastSide.Left ? FeedingAction.Left : FeedingAction.Right), "Updated")
        : RunAsync(() => Feedings.StartAsync(babyId, side, userId!), "FeedingTimerStarted");

    private Task TimerAsync(FeedingAction action)
    {
        if (overview?.Active is not { } active) return Task.CompletedTask;
        return RunAsync(() => Feedings.TimerAsync(active.Id, active.Revision, action),
            action == FeedingAction.Finish ? "FeedingSaved" : "Updated", () =>
            {
                if (action != FeedingAction.Finish) return;
                dismissedObservationId = null;
                if (draft is null)
                {
                    anchorDate = FeedingTime.Today(active.StartedAt);
                    selectedPeriod = FeedingPeriod.Day;
                    ResetFiltersCore();
                    UpdateUrl();
                }
            });
    }

    private static bool HasMissingObservations(FeedingSession feeding) =>
        feeding.SpitUp == SpitUp.NotRecorded ||
        feeding.Urine == DiaperObservation.NotRecorded ||
        feeding.Stool == DiaperObservation.NotRecorded;

    private string DiaperSummary(DiaperObservation value) => T["FeedingDiaper" + value];

    private Task ObserveAsync(FeedingSession feeding, SpitUp observation) =>
        RunAsync(() => Feedings.ObserveAsync(feeding.Id, feeding.Revision, observation), "Saved", CloseObservation);

    private Task ObserveLastAsync(FeedingSession feeding, SpitUp? spitUp = null,
        DiaperObservation? urine = null, DiaperObservation? stool = null) =>
        RunAsync(() => Feedings.ObserveAsync(feeding.Id, feeding.Revision, spitUp, urine, stool), "Saved");

    private void OpenObservation(Guid id, bool isLast)
    {
        if (ControlsLocked) return;
        pendingDelete = null;
        observationId = observationId == id && lastObservation == isLast ? null : id;
        lastObservation = isLast;
    }
    private void CloseObservation() => observationId = null;
    private void DismissObservation(Guid id) { dismissedObservationId = id; CloseObservation(); }

    private void NewEntry()
    {
        if (ControlsLocked) return;
        var currentTime = Local(Clock.GetUtcNow());
        draft = new()
        {
            StartedLocal = anchorDate.ToDateTime(new TimeOnly(currentTime.Hour, currentTime.Minute))
        };
        editorKey = Guid.NewGuid();
        error = null;
        pendingDelete = null;
        CloseObservation();
    }

    private void EditEntry(FeedingSession feeding)
    {
        if (ControlsLocked) return;
        draft = new()
        {
            Id = feeding.Id, Revision = feeding.Revision, StartedLocal = Local(feeding.StartedAt),
            LeftMinutes = feeding.LeftMilliseconds == 0 ? null : decimal.Round(feeding.LeftMilliseconds / 60000m, 2),
            RightMinutes = feeding.RightMilliseconds == 0 ? null : decimal.Round(feeding.RightMilliseconds / 60000m, 2),
            Sides = feeding.Sides, LastSide = feeding.LastSide, SpitUp = feeding.SpitUp, Notes = feeding.Notes,
            Urine = feeding.Urine, Stool = feeding.Stool,
        };
        editorKey = Guid.NewGuid();
        error = null;
        pendingDelete = null;
        CloseObservation();
    }

    private Task SaveDraftAsync() => SaveDraftAsync(another: false);

    private Task SaveAndNextAsync() => SaveDraftAsync(another: true);

    private Task SaveDraftAsync(bool another)
    {
        if (draft is null) return Task.CompletedTask;
        var saving = draft;
        return RunAsync(() => Feedings.SaveCompletedAsync(babyId, saving, userId!), "Saved", () =>
        {
            anchorDate = DateOnly.FromDateTime(saving.StartedLocal);
            draft = another ? new FeedingDraft { StartedLocal = saving.StartedLocal } : null;
            if (another) editorKey = Guid.NewGuid();
            pendingDelete = null;
            ResetFiltersCore();
            UpdateUrl();
        });
    }

    private void CloseEditor() { draft = null; pendingDelete = null; error = null; }
    private void AskDelete(Guid id, int revision)
    {
        if (busy) return;
        pendingDelete = (id, revision);
        CloseObservation();
    }

    private void AskDeleteDraft()
    {
        if (draft?.Id is { } id) AskDelete(id, draft.Revision);
    }

    private void CancelDelete() => pendingDelete = null;

    private Task DeleteConfirmedAsync(Guid? id)
    {
        if (busy || userId is null || pendingDelete is not { } target || target.Id != id) return Task.CompletedTask;
        pendingDelete = null;
        return RunAsync(() => Feedings.DeleteAsync(target.Id, target.Revision), "Deleted", () =>
        {
            if (draft?.Id == target.Id) CloseEditor();
        });
    }

    private async Task SelectBabyAsync(ChangeEventArgs args)
    {
        if (ControlsLocked || !int.TryParse(args.Value?.ToString(), out var id)) return;
        var previous = babyId;
        babyId = id;
        pendingDelete = null;
        observationId = null;
        dismissedObservationId = null;
        await RefreshAsync();
        if (loadError is not null) babyId = previous;
        else UpdateUrl();
    }

    private Task SelectPeriodAsync(FeedingPeriod period) => SetWindowAsync(anchorDate, period);
    private Task SelectDayAsync(DateOnly day) => SetWindowAsync(day, FeedingPeriod.Day);
    private Task TodayAsync() => SetWindowAsync(FeedingTime.Today(Clock.GetUtcNow()), selectedPeriod);
    private Task ChangeDateAsync(ChangeEventArgs args) =>
        DateOnly.TryParseExact(args.Value?.ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? SetWindowAsync(day, selectedPeriod) : Task.CompletedTask;
    private Task ChangePeriodAsync(int direction)
    {
        var date = selectedPeriod switch
        {
            FeedingPeriod.Month => Window.Start.AddMonths(direction),
            FeedingPeriod.Week => Window.Start.AddDays(direction * 7),
            _ => anchorDate.AddDays(direction)
        };
        return SetWindowAsync(date, selectedPeriod);
    }
    private async Task SetWindowAsync(DateOnly date, FeedingPeriod period)
    {
        if (ControlsLocked || date > FeedingTime.Today(Clock.GetUtcNow())) return;
        var previousDate = anchorDate;
        var previousPeriod = selectedPeriod;
        anchorDate = date;
        selectedPeriod = period;
        visibleEntries = 20;
        observationId = null;
        pendingDelete = null;
        await RefreshAsync();
        if (loadError is not null) { anchorDate = previousDate; selectedPeriod = previousPeriod; }
        else UpdateUrl();
    }

    private void ChangeSideFilter(ChangeEventArgs args)
    {
        if (ControlsLocked || !Enum.TryParse<FeedingSideFilter>(args.Value?.ToString(), out var filter)) return;
        sideFilter = filter; RebuildReport(); UpdateUrl();
    }
    private void ChangeSpitFilter(ChangeEventArgs args)
    {
        if (ControlsLocked || !Enum.TryParse<FeedingSpitFilter>(args.Value?.ToString(), out var filter)) return;
        spitFilter = filter; RebuildReport(); UpdateUrl();
    }
    private void SearchChanged(ChangeEventArgs args)
    {
        if (ControlsLocked) return;
        search = args.Value?.ToString() ?? ""; RebuildReport();
    }
    private void ResetFilters() { if (!ControlsLocked) { ResetFiltersCore(); RebuildReport(); UpdateUrl(); } }
    private void ResetFiltersCore() { sideFilter = FeedingSideFilter.All; spitFilter = FeedingSpitFilter.All; search = ""; visibleEntries = 20; }
    private void RebuildReport()
    {
        if (overview is null) return;
        visibleEntries = 20;
        observationId = null;
        pendingDelete = null;
        report = FeedingReport.Build(Window, overview.History, Filters);
    }
    private void ShowMore() => visibleEntries += 20;

    private DateOnly QueryDate()
    {
        var today = FeedingTime.Today(Clock.GetUtcNow());
        return DateOnly.TryParseExact(RequestedDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) && date <= today ? date : today;
    }
    private FeedingPeriod QueryPeriod() => new Uri(Navigation.Uri).AbsolutePath.TrimEnd('/').ToLowerInvariant() switch
    {
        "/voeding/week" => FeedingPeriod.Week,
        "/voeding/maand" => FeedingPeriod.Month,
        _ => FeedingPeriod.Day
    };
    private FeedingSideFilter QuerySide() => RequestedSide?.ToLowerInvariant() switch
    {
        "links" => FeedingSideFilter.Left, "rechts" => FeedingSideFilter.Right, "beide" => FeedingSideFilter.Both, _ => FeedingSideFilter.All
    };
    private FeedingSpitFilter QuerySpit() => RequestedSpit?.ToLowerInvariant() switch
    {
        "ja" => FeedingSpitFilter.Any, "nee" => FeedingSpitFilter.None, "beetje" => FeedingSpitFilter.Small,
        "veel" => FeedingSpitFilter.Large, "onbekend" => FeedingSpitFilter.NotRecorded, _ => FeedingSpitFilter.All
    };
    private void UpdateUrl()
    {
        var path = selectedPeriod switch { FeedingPeriod.Week => "/voeding/week", FeedingPeriod.Month => "/voeding/maand", _ => "/voeding" };
        var query = $"?datum={anchorDate:yyyy-MM-dd}&baby={babyId}";
        if (sideFilter != FeedingSideFilter.All) query += "&borst=" + (sideFilter == FeedingSideFilter.Left ? "links" : sideFilter == FeedingSideFilter.Right ? "rechts" : "beide");
        if (spitFilter != FeedingSpitFilter.All) query += "&spugen=" + (spitFilter switch { FeedingSpitFilter.Any => "ja", FeedingSpitFilter.None => "nee", FeedingSpitFilter.Small => "beetje", FeedingSpitFilter.Large => "veel", _ => "onbekend" });
        var destination = Navigation.ToAbsoluteUri(path + query).ToString();
        if (Navigation.Uri != destination) Navigation.NavigateTo(destination, replace: true);
    }

    private string PeriodLabel => selectedPeriod switch
    {
        FeedingPeriod.Month => anchorDate.ToString("MMMM yyyy"),
        FeedingPeriod.Week => $"{Window.Start:d MMM} – {Window.End.AddDays(-1):d MMM yyyy}",
        _ => anchorDate.ToString("dddd d MMMM")
    };
    private static DateTime Local(DateTimeOffset time) => FeedingTime.Local(time);
    private static string Duration(TimeSpan duration) => $"{(int)duration.TotalMinutes:00}:{duration.Seconds:00}";
    private string HumanDuration(long milliseconds)
    {
        var duration = TimeSpan.FromMilliseconds(milliseconds);
        if (duration.TotalMinutes < 1) return $"{(int)duration.TotalSeconds} {T["FeedingSecondsShort"]}";
        return duration.TotalHours >= 1 ? $"{(int)duration.TotalHours} {T["FeedingHoursShort"]} {duration.Minutes} {T["FeedingMinutesShort"]}" : $"{(int)duration.TotalMinutes} {T["FeedingMinutesShort"]}";
    }
    private string Side(BreastSide side) => T[side == BreastSide.Left ? "FeedingLeft" : "FeedingRight"];
    private string SideSummary(FeedingSession feeding) => feeding.Sides switch
    {
        FeedingSides.Left => T["FeedingLeft"],
        FeedingSides.Right => T["FeedingRight"],
        FeedingSides.Both => T["FeedingBoth"],
        _ => T["FeedingObservationsOnly"]
    };

    private string EntryDuration(FeedingSession feeding)
    {
        var milliseconds = feeding.LeftMilliseconds + feeding.RightMilliseconds;
        if (milliseconds == 0) return T["FeedingDurationUnknown"];
        var duration = HumanDuration(milliseconds);
        return feeding.HasUnknownDuration ? string.Format(T["FeedingRecordedDuration"], duration) : duration;
    }

    private string Observation(SpitUp spitUp) => T["FeedingSpit" + spitUp];
    private string ObservationSummary(SpitUp spitUp) => T["FeedingSpitSummary" + spitUp];
    private string Ago(DateTimeOffset time)
    {
        var elapsed = now - time;
        if (elapsed.TotalMinutes < 1) return T["FeedingJustNow"];
        var format = elapsed.TotalHours < 1 ? "FeedingMinutesAgo" : elapsed.TotalDays < 1 ? "FeedingHoursAgo" : "FeedingDaysAgo";
        var value = elapsed.TotalHours < 1 ? (int)elapsed.TotalMinutes : elapsed.TotalDays < 1 ? (int)elapsed.TotalHours : (int)elapsed.TotalDays;
        return string.Format(CultureInfo.CurrentCulture, T[format], value);
    }

    public async ValueTask DisposeAsync()
    {
        disposed = true;
        await cancellation.CancelAsync();
        if (refreshLoop is not null) await refreshLoop;
        cancellation.Dispose();
    }
}
