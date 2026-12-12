using BabyTime.Models;

namespace BabyTime.Services;

public enum DueDateStatus { NotRecorded, Upcoming, Today, Passed }

public static class PregnancyCalculator
{
    private const decimal FullTermDays = 280m;

    public static PregnancyProgress Calculate(BabyProfile? profile, DateOnly today)
    {
        if (profile is null) return new PregnancyProgress(0, 0, 0m, DueDateStatus.NotRecorded);

        int? pregnancyDays = profile.PregnancyStartDate is { } start
            ? Math.Max(0, today.DayNumber - start.DayNumber)
            : null;
        var daysToDue = profile.DueDate?.DayNumber - today.DayNumber;
        var status = daysToDue switch
        {
            null => DueDateStatus.NotRecorded,
            > 0 => DueDateStatus.Upcoming,
            0 => DueDateStatus.Today,
            _ => DueDateStatus.Passed
        };

        var plannedDays = profile.DueDate?.DayNumber - profile.PregnancyStartDate?.DayNumber;
        var termDays = plannedDays is > 0 ? plannedDays.Value : FullTermDays;

        return new PregnancyProgress(
            pregnancyDays is { } days ? Math.Min(42, days / 7) : null,
            Math.Max(0, daysToDue ?? 0),
            pregnancyDays is { } elapsed ? Math.Clamp(elapsed / termDays * 100m, 0m, 100m) : null,
            status);
    }
}

public sealed record PregnancyProgress(
    int? PregnancyWeek,
    int DaysToDueDate,
    decimal? ProgressPercentage,
    DueDateStatus DueStatus);
