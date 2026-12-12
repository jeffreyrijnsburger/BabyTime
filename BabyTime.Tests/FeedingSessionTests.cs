using BabyTime.Models;
using BabyTime.Services;

namespace BabyTime.Tests;

public sealed class FeedingSessionTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 27, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SwitchingAndPausing_CountEachSideWithoutCountingTheBreak()
    {
        var feeding = new FeedingSession { StartedAt = Start };
        feeding.Resume(BreastSide.Left, Start);
        feeding.Resume(BreastSide.Right, Start.AddMinutes(8));
        feeding.Pause(Start.AddMinutes(13));
        feeding.Resume(BreastSide.Left, Start.AddMinutes(20));
        feeding.Finish(Start.AddMinutes(23));

        Assert.Equal(TimeSpan.FromMinutes(11), feeding.Duration(BreastSide.Left, Start.AddDays(1)));
        Assert.Equal(TimeSpan.FromMinutes(5), feeding.Duration(BreastSide.Right, Start.AddDays(1)));
        Assert.Equal(BreastSide.Left, feeding.LastSide);
        Assert.Null(feeding.ActiveSide);
        Assert.Null(feeding.SegmentStartedAt);
        Assert.Equal(Start.AddMinutes(23), feeding.CompletedAt);
    }

    [Fact]
    public void RestoredSession_DerivesElapsedTimeFromPersistedTimestamps()
    {
        var restored = new FeedingSession
        {
            StartedAt = Start, SegmentStartedAt = Start.AddMinutes(4),
            LeftMilliseconds = 240000, ActiveSide = BreastSide.Right, LastSide = BreastSide.Right
        };
        Assert.Equal(TimeSpan.FromMinutes(4), restored.Duration(BreastSide.Left, Start.AddMinutes(11)));
        Assert.Equal(TimeSpan.FromMinutes(7), restored.Duration(BreastSide.Right, Start.AddMinutes(11)));
    }

    [Fact]
    public void SelectingTheRunningSide_DoesNotResetOrDoubleCountTime()
    {
        var feeding = new FeedingSession { StartedAt = Start };
        feeding.Resume(BreastSide.Left, Start);
        feeding.Resume(BreastSide.Left, Start.AddMinutes(3));
        feeding.Finish(Start.AddMinutes(10));
        Assert.Equal(600000, feeding.LeftMilliseconds);
        Assert.Equal(0, feeding.RightMilliseconds);
    }

    [Fact]
    public void CompletedSession_CannotResumeOrBeCompletedTwice()
    {
        var feeding = new FeedingSession { StartedAt = Start };
        feeding.Resume(BreastSide.Left, Start);
        feeding.Finish(Start.AddMinutes(5));
        Assert.Throws<InvalidOperationException>(() => feeding.Resume(BreastSide.Right, Start.AddMinutes(6)));
        Assert.Throws<InvalidOperationException>(() => feeding.Finish(Start.AddMinutes(7)));
    }

    [Fact]
    public void UnknownSpitUp_IsDifferentFromAnExplicitNo()
    {
        var feeding = new FeedingSession();
        Assert.Equal(SpitUp.NotRecorded, feeding.SpitUp);
        Assert.NotEqual(SpitUp.None, feeding.SpitUp);
    }

    [Theory]
    [InlineData(2026, 3, 29, 23)]
    [InlineData(2026, 10, 25, 25)]
    [InlineData(2026, 11, 27, 24)]
    public void DutchCalendarDays_RespectDaylightSaving(int year, int month, int day, int hours)
    {
        var (start, end) = FeedingTime.DayBounds(new DateOnly(year, month, day));
        Assert.Equal(TimeSpan.FromHours(hours), end - start);
    }

    [Fact]
    public void MissingSpringClockTime_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => FeedingTime.ToUtc(new DateTime(2026, 3, 29, 2, 30, 0)));
    }

    [Fact]
    public void CalendarDate_IsDutchEvenWhenServerRunsInUtc()
    {
        Assert.Equal(new DateOnly(2026, 11, 28), FeedingTime.Today(new DateTimeOffset(2026, 11, 27, 23, 15, 0, TimeSpan.Zero)));
    }
}
