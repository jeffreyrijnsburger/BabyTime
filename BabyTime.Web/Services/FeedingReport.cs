using BabyTime.Models;

namespace BabyTime.Services;

public enum FeedingPeriod { Day, Week, Month }
public enum FeedingSideFilter { All, Left, Right, Both }
public enum FeedingSpitFilter { All, Any, None, Small, Large, NotRecorded, Yes }
public enum FeedingChartMetric { Duration, Count, SpitUp }

public sealed record FeedingWindow(DateOnly Start, DateOnly End, FeedingPeriod Period)
{
    public int Days => End.DayNumber - Start.DayNumber;

    public static FeedingWindow For(DateOnly date, FeedingPeriod period) => period switch
    {
        FeedingPeriod.Week => Week(date),
        FeedingPeriod.Month => new(new(date.Year, date.Month, 1), new DateOnly(date.Year, date.Month, 1).AddMonths(1), period),
        _ => new(date, date.AddDays(1), FeedingPeriod.Day)
    };

    private static FeedingWindow Week(DateOnly date)
    {
        var monday = date.AddDays(-((int)date.DayOfWeek + 6) % 7);
        return new(monday, monday.AddDays(7), FeedingPeriod.Week);
    }

    public (DateTimeOffset Start, DateTimeOffset End) UtcBounds() =>
        (FeedingTime.ToUtc(Start.ToDateTime(TimeOnly.MinValue)), FeedingTime.ToUtc(End.ToDateTime(TimeOnly.MinValue)));
}

public sealed record FeedingFilters(
    FeedingSideFilter Side = FeedingSideFilter.All,
    FeedingSpitFilter Spit = FeedingSpitFilter.All,
    string Search = "")
{
    public bool IsActive => Side != FeedingSideFilter.All || Spit != FeedingSpitFilter.All || !string.IsNullOrWhiteSpace(Search);

    public bool Matches(FeedingSession feeding)
    {
        var sideMatches = Side switch
        {
            FeedingSideFilter.Left => feeding.Sides is FeedingSides.Left or FeedingSides.Both,
            FeedingSideFilter.Right => feeding.Sides is FeedingSides.Right or FeedingSides.Both,
            FeedingSideFilter.Both => feeding.Sides == FeedingSides.Both,
            _ => true
        };
        var spitMatches = Spit switch
        {
            FeedingSpitFilter.Any => feeding.HasSpitUp,
            FeedingSpitFilter.None => feeding.SpitUp == SpitUp.None,
            FeedingSpitFilter.Small => feeding.SpitUp == SpitUp.Small,
            FeedingSpitFilter.Large => feeding.SpitUp == SpitUp.Large,
            FeedingSpitFilter.Yes => feeding.SpitUp == SpitUp.Yes,
            FeedingSpitFilter.NotRecorded => feeding.SpitUp == SpitUp.NotRecorded,
            _ => true
        };
        return sideMatches && spitMatches && (string.IsNullOrWhiteSpace(Search) ||
            feeding.Notes?.Contains(Search.Trim(), StringComparison.OrdinalIgnoreCase) == true);
    }
}

public sealed record FeedingChartPoint(DateOnly Date, int? Hour, int Count, long LeftMilliseconds,
    long RightMilliseconds, int SpitUpCount, int NotRecordedCount, bool LeftDurationUnknown, bool RightDurationUnknown);

public sealed record FeedingReport(
    FeedingWindow Window, IReadOnlyList<FeedingSession> Entries,
    IReadOnlyList<FeedingChartPoint> Points, int TotalEntries,
    long LeftMilliseconds, long RightMilliseconds, int SpitUpCount, int NotRecordedCount)
{
    public static FeedingReport Build(FeedingWindow window, IEnumerable<FeedingSession> source, FeedingFilters filters)
    {
        // Filter to the same Dutch start-date window even when a caller supplies
        // a larger collection. Charts, rows and totals all use this one subset.
        var available = source.Where(x => x.CompletedAt is not null)
            .Where(x => FeedingTime.Today(x.StartedAt) >= window.Start && FeedingTime.Today(x.StartedAt) < window.End)
            .OrderByDescending(x => x.StartedAt).ThenBy(x => x.Id).ToList();
        var entries = available.Where(filters.Matches).ToList();
        var feedings = entries.Where(x => x.HasFeeding).ToList();
        var points = new List<FeedingChartPoint>();
        if (window.Period == FeedingPeriod.Day)
        {
            for (var hour = 0; hour < 24; hour += 2)
            {
                var bucket = feedings.Where(x => FeedingTime.Local(x.StartedAt).Hour / 2 == hour / 2).ToList();
                points.Add(Point(window.Start, hour, bucket));
            }
        }
        else
        {
            for (var date = window.Start; date < window.End; date = date.AddDays(1))
                points.Add(Point(date, null, feedings.Where(x => FeedingTime.Today(x.StartedAt) == date).ToList()));
        }
        return new(window, entries, points, available.Count,
            entries.Sum(x => x.LeftMilliseconds), entries.Sum(x => x.RightMilliseconds),
            entries.Count(x => x.HasSpitUp), entries.Count(x => x.SpitUp == SpitUp.NotRecorded));
    }

    private static FeedingChartPoint Point(DateOnly date, int? hour, List<FeedingSession> entries) =>
        new(date, hour, entries.Count, entries.Sum(x => x.LeftMilliseconds), entries.Sum(x => x.RightMilliseconds),
            entries.Count(x => x.HasSpitUp), entries.Count(x => x.SpitUp == SpitUp.NotRecorded),
            entries.Any(x => x.LeftDurationUnknown), entries.Any(x => x.RightDurationUnknown));
}
