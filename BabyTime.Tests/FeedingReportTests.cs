using BabyTime.Models;
using BabyTime.Services;

namespace BabyTime.Tests;

public sealed class FeedingReportTests
{
    [Theory]
    [InlineData(2026, 11, 27, 2026, 11, 23, 2026, 11, 30)]
    [InlineData(2026, 12, 31, 2026, 12, 28, 2027, 1, 4)]
    public void WeeksStartOnMonday_AndCanCrossTheYear(int year, int month, int day, int sy, int sm, int sd, int ey, int em, int ed)
    {
        var window = FeedingWindow.For(new(year, month, day), FeedingPeriod.Week);
        Assert.Equal(new DateOnly(sy, sm, sd), window.Start);
        Assert.Equal(new DateOnly(ey, em, ed), window.End);
        Assert.Equal(7, window.Days);
    }

    [Theory]
    [InlineData(2026, 3, 29, 167)]
    [InlineData(2026, 10, 25, 169)]
    public void WeekQueriesRespectDutchDaylightSaving(int year, int month, int day, int hours)
    {
        var bounds = FeedingWindow.For(new(year, month, day), FeedingPeriod.Week).UtcBounds();
        Assert.Equal(TimeSpan.FromHours(hours), bounds.End - bounds.Start);
    }

    [Theory]
    [InlineData(2024, 2, 29)]
    [InlineData(2026, 2, 28)]
    [InlineData(2026, 11, 30)]
    [InlineData(2026, 12, 31)]
    public void MonthsUseAllCalendarDays_IncludingLeapYears(int year, int month, int days)
    {
        var window = FeedingWindow.For(new(year, month, 15), FeedingPeriod.Month);
        Assert.Equal(new DateOnly(year, month, 1), window.Start);
        Assert.Equal(new DateOnly(year, month, 1).AddMonths(1), window.End);
        Assert.Equal(days, window.Days);
    }

    [Fact]
    public void ChartsRowsAndTotals_UseExactlyTheSameFilteredSubset()
    {
        var day = new DateOnly(2026, 11, 27);
        var source = new[]
        {
            Entry(day, 8, 8, 0, SpitUp.None, "Rustig"),
            Entry(day, 12, 5, 4, SpitUp.Small, "Onrustig"),
            Entry(day, 15, 0, 9, SpitUp.NotRecorded, null),
            Entry(day.AddDays(-1), 15, 50, 0, SpitUp.Large, "Andere dag")
        };
        var report = FeedingReport.Build(FeedingWindow.For(day, FeedingPeriod.Day), source,
            new(FeedingSideFilter.Both, FeedingSpitFilter.Any, " ONRUSTIG "));
        Assert.Equal(3, report.TotalEntries);
        Assert.Single(report.Entries);
        Assert.Equal(300000, report.LeftMilliseconds);
        Assert.Equal(240000, report.RightMilliseconds);
        Assert.Equal(1, report.SpitUpCount);
        Assert.Equal(0, report.NotRecordedCount);
        Assert.Equal(12, report.Points.Count);
        Assert.Equal(1, report.Points.Sum(x => x.Count));
        Assert.Equal(report.LeftMilliseconds, report.Points.Sum(x => x.LeftMilliseconds));
        Assert.Equal(report.RightMilliseconds, report.Points.Sum(x => x.RightMilliseconds));
    }

    [Fact]
    public void UnknownSpitUp_RemainsSeparateFromExplicitNoInChartData()
    {
        var day = new DateOnly(2026, 11, 27);
        var source = new[] { Entry(day, 8, 5, 0, SpitUp.None, null), Entry(day, 10, 5, 0, SpitUp.Small, null), Entry(day, 12, 5, 0, SpitUp.NotRecorded, null) };
        var report = FeedingReport.Build(FeedingWindow.For(day, FeedingPeriod.Week), source, new());
        Assert.Equal(1, report.SpitUpCount);
        Assert.Equal(1, report.NotRecordedCount);
        var point = Assert.Single(report.Points, x => x.Count > 0);
        Assert.Equal(3, point.Count);
        Assert.Equal(1, point.SpitUpCount);
        Assert.Equal(1, point.NotRecordedCount);
        Assert.Single(FeedingReport.Build(report.Window, source, new(Spit: FeedingSpitFilter.None)).Entries);
        Assert.Single(FeedingReport.Build(report.Window, source, new(Spit: FeedingSpitFilter.NotRecorded)).Entries);
    }

    [Fact]
    public void ActiveAndOutsidePeriodEntries_NeverInflateTotals_AndEmptyDaysStayPresent()
    {
        var day = new DateOnly(2026, 11, 27);
        var active = Entry(day, 13, 60, 0, SpitUp.None, null);
        active.CompletedAt = null;
        var report = FeedingReport.Build(FeedingWindow.For(day, FeedingPeriod.Month),
            [Entry(day, 8, 10, 0, SpitUp.None, null), Entry(new(2026, 12, 1), 8, 90, 0, SpitUp.None, null), active], new());
        Assert.Single(report.Entries);
        Assert.Equal(600000, report.LeftMilliseconds);
        Assert.Equal(30, report.Points.Count);
        Assert.Equal(29, report.Points.Count(x => x.Count == 0));
    }

    [Fact]
    public void LeftFilterIncludesBothSidedFeedings_WhileBothRequiresBothSides()
    {
        var day = new DateOnly(2026, 11, 27);
        var source = new[] { Entry(day, 8, 8, 0, SpitUp.None, null), Entry(day, 10, 5, 4, SpitUp.None, null), Entry(day, 12, 0, 7, SpitUp.None, null) };
        var window = FeedingWindow.For(day, FeedingPeriod.Day);
        Assert.Equal(2, FeedingReport.Build(window, source, new(Side: FeedingSideFilter.Left)).Entries.Count);
        Assert.Single(FeedingReport.Build(window, source, new(Side: FeedingSideFilter.Both)).Entries);
    }

    [Fact]
    public void RepeatedClockHourInAutumn_CountsBothFeedsInTheSameLocalBucket()
    {
        var day = new DateOnly(2026, 10, 25);
        var first = Entry(day, 2, 5, 0, SpitUp.None, null);
        first.StartedAt = new(2026, 10, 25, 0, 30, 0, TimeSpan.Zero);
        var second = Entry(day, 2, 5, 0, SpitUp.None, null);
        second.StartedAt = first.StartedAt.AddHours(1);
        var report = FeedingReport.Build(FeedingWindow.For(day, FeedingPeriod.Day), [first, second], new());
        Assert.Equal(2, Assert.Single(report.Points, x => x.Count > 0).Count);
    }

    [Fact]
    public void MissingDurationsAreMarkedPerSideAndKeepKnownMinutes()
    {
        var day = new DateOnly(2026, 12, 12);
        var left = Entry(day, 8, 0, 0, SpitUp.None, null);
        left.RecordedSides = FeedingSides.Left;
        var both = Entry(day, 8, 6, 0, SpitUp.None, null);
        both.RecordedSides = FeedingSides.Both;
        var observation = Entry(day, 10, 0, 0, SpitUp.None, null);
        observation.RecordedSides = FeedingSides.None;

        var report = FeedingReport.Build(FeedingWindow.For(day, FeedingPeriod.Day), [left, both, observation], new());
        var point = Assert.Single(report.Points, x => x.Count > 0);
        Assert.Equal(2, point.Count);
        Assert.True(point.LeftDurationUnknown);
        Assert.True(point.RightDurationUnknown);
        Assert.Equal(360000, point.LeftMilliseconds);
        Assert.Equal(0, point.RightMilliseconds);
        Assert.False(observation.HasUnknownDuration);
    }

    private static FeedingSession Entry(DateOnly date, int hour, int left, int right, SpitUp spitUp, string? notes)
    {
        var start = FeedingTime.ToUtc(date.ToDateTime(new TimeOnly(hour, 0)));
        return new() { StartedAt = start, CompletedAt = start.AddMinutes(left + right), LeftMilliseconds = left * 60000L, RightMilliseconds = right * 60000L, SpitUp = spitUp, Notes = notes };
    }
}
