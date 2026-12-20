using BabyTime.Data;
using BabyTime.Models;
using Microsoft.EntityFrameworkCore;

namespace BabyTime.Services;

public static class ReminderSchedule
{
    public static DateTimeOffset Start(string title, DateTime local, ReminderRepeat repeat, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 100 || !Enum.IsDefined(repeat))
            throw new ArgumentException("ReminderInvalid");
        if (local.Year is < 2000 or > 9998) throw new ArgumentException("ReminderFuture");
        var at = FeedingTime.ToUtc(new DateTime(local.Year, local.Month, local.Day, local.Hour, local.Minute, 0));
        return at > now ? at : throw new ArgumentException("ReminderFuture");
    }

    public static DateTimeOffset? Next(SharedReminder item, DateTimeOffset now)
    {
        if (item.StartsAt > now) return item.StartsAt;
        if (item.Repeat == ReminderRepeat.Once) return null;
        if (item.Repeat is ReminderRepeat.Daily or ReminderRepeat.Weekly)
        {
            var days = item.Repeat == ReminderRepeat.Daily ? 1 : 7;
            var first = FeedingTime.Local(item.StartsAt);
            var elapsed = (FeedingTime.Local(now).Date - first.Date).Days;
            var candidate = first.AddDays(elapsed / days * days);
            // Shift through the spring gap, preserving the original hour on subsequent days.
            DateTimeOffset Resolve(DateTime local) =>
                FeedingTime.ToUtc(FeedingTime.Zone.IsInvalidTime(local) ? local.AddHours(1) : local);
            var next = Resolve(candidate);
            return next > now ? next : Resolve(candidate.AddDays(days));
        }
        var hours = item.Repeat switch { ReminderRepeat.Every2h => 2, ReminderRepeat.Every3h => 3, _ => 4 };
        var interval = TimeSpan.FromHours(hours).Ticks;
        return item.StartsAt.AddTicks(((now - item.StartsAt).Ticks / interval + 1) * interval);
    }

    public static IQueryable<SharedReminder> Active(ApplicationDbContext db, DateTimeOffset after) =>
        db.SharedReminders.AsNoTracking().Where(r => r.Repeat != ReminderRepeat.Once || r.StartsAt > after);
}
