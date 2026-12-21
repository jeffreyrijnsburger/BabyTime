using BabyTime.Models;
using BabyTime.Services;

namespace BabyTime.Tests;

public class ReminderTests
{
    static DateTimeOffset At(string local) => FeedingTime.ToUtc(DateTime.Parse(local, System.Globalization.CultureInfo.InvariantCulture));
    static SharedReminder Item(string start, ReminderRepeat repeat) =>
        new() { Title = "Test", StartsAt = At(start), Repeat = repeat };

    [Fact]
    public void OnceExpiresAtItsDueTime()
    {
        var item = Item("2027-01-10 15:00", ReminderRepeat.Once);
        Assert.Equal(item.StartsAt, ReminderSchedule.Next(item, item.StartsAt.AddSeconds(-1)));
        Assert.Null(ReminderSchedule.Next(item, item.StartsAt));
    }

    [Theory]
    [InlineData(ReminderRepeat.Daily, "2027-03-27 02:30", "2027-03-28 01:00", "2027-03-28 03:30")]
    [InlineData(ReminderRepeat.Daily, "2027-03-27 02:30", "2027-03-28 03:30", "2027-03-29 02:30")]
    [InlineData(ReminderRepeat.Weekly, "2027-03-21 09:00", "2027-04-04 10:00", "2027-04-11 09:00")]
    [InlineData(ReminderRepeat.Every2h, "2027-03-28 01:00", "2027-03-28 01:00", "2027-03-28 04:00")]
    [InlineData(ReminderRepeat.Every3h, "2027-01-01 01:00", "2027-01-03 14:15", "2027-01-03 16:00")]
    [InlineData(ReminderRepeat.Every4h, "2027-01-01 01:00", "2027-01-03 14:15", "2027-01-03 17:00")]
    public void Upcoming(ReminderRepeat repeat, string first, string now, string expected) =>
        Assert.Equal(At(expected), ReminderSchedule.Next(Item(first, repeat), At(now)));

    [Fact]
    public void RejectsBlankPastAndInvalidTimes()
    {
        var now = At("2027-03-27 10:00");
        void Invalid(string title, DateTime local) => Assert.Throws<ArgumentException>(() =>
            ReminderSchedule.Start(title, local, ReminderRepeat.Once, now));
        Invalid("   ", new(2027,3,28,12,0,0));
        Invalid("Test", new(2027,3,28,2,30,0));
        Invalid("Past", new(2027,3,27,9,59,0));
    }
}
