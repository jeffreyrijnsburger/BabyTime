namespace BabyTime.Services;

public static class FeedingTime
{
    public static IReadOnlyList<int> NextFeedingIntervals { get; } = Array.AsReadOnly(new[] { 180, 210, 240, 270, 300 });

    // Both parents use the same calendar day, including when IIS runs in UTC.
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");
    public static DateTime Local(DateTimeOffset utc) => TimeZoneInfo.ConvertTime(utc, Zone).DateTime;
    public static DateOnly Today(DateTimeOffset now) => DateOnly.FromDateTime(Local(now));

    public static DateTimeOffset ToUtc(DateTime local)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(local)) throw new ArgumentException("FeedingInvalidTime");
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, Zone));
    }

    public static (DateTimeOffset Start, DateTimeOffset End) DayBounds(DateOnly date) =>
        (ToUtc(date.ToDateTime(TimeOnly.MinValue)), ToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue)));
}
