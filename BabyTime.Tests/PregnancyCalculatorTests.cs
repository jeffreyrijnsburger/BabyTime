using BabyTime.Models;
using BabyTime.Services;

namespace BabyTime.Tests;

public sealed class PregnancyCalculatorTests
{
    [Fact]
    public void Calculate_WhenProfileIsMissing_ReturnsZeroProgress()
    {
        var progress = PregnancyCalculator.Calculate(null, new DateOnly(2026, 5, 21));

        Assert.Equal(0, progress.PregnancyWeek);
        Assert.Equal(0, progress.DaysToDueDate);
        Assert.Equal(0m, progress.ProgressPercentage);
    }

    [Fact]
    public void Calculate_ComputesCurrentPregnancyWeekCountdownAndProgress()
    {
        var profile = new BabyProfile
        {
            Nickname = "Kleintje",
            PregnancyStartDate = new DateOnly(2026, 1, 1),
            DueDate = new DateOnly(2026, 10, 8)
        };

        var progress = PregnancyCalculator.Calculate(profile, new DateOnly(2026, 3, 26));

        Assert.Equal(12, progress.PregnancyWeek);
        Assert.Equal(196, progress.DaysToDueDate);
        Assert.Equal(30m, progress.ProgressPercentage);
    }

    [Fact]
    public void Calculate_ClampsProgressAfterFortyWeeks()
    {
        var profile = new BabyProfile
        {
            Nickname = "Kleintje",
            PregnancyStartDate = new DateOnly(2026, 1, 1),
            DueDate = new DateOnly(2026, 10, 8)
        };

        var progress = PregnancyCalculator.Calculate(profile, new DateOnly(2026, 11, 5));

        Assert.Equal(42, progress.PregnancyWeek);
        Assert.Equal(0, progress.DaysToDueDate);
        Assert.Equal(DueDateStatus.Passed, progress.DueStatus);
        Assert.Equal(100m, progress.ProgressPercentage);
    }
}
