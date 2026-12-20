using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public enum ReminderRepeat { Once, Daily, Weekly, Every2h, Every3h, Every4h }

public sealed class SharedReminder
{
    public Guid Id { get; set; }
    [MaxLength(100)] public required string Title { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public ReminderRepeat Repeat { get; set; }
    [ConcurrencyCheck] public int Revision { get; set; }
}
