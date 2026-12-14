using BabyTime.Services;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BabyTime.Models;

public enum BreastSide { Left, Right }
public enum SpitUp { NotRecorded, None, Small, Large, Yes }
public enum FeedingSides { None, Left, Right, Both }
public enum DiaperObservation { NotRecorded, No, Yes }

public sealed class FeedingSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int BabyProfileId { get; set; }
    public BabyProfile? BabyProfile { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public BreastSide? ActiveSide { get; set; }
    public BreastSide LastSide { get; set; }
    public DateTimeOffset? SegmentStartedAt { get; set; }
    public long LeftMilliseconds { get; set; }
    public long RightMilliseconds { get; set; }
    public FeedingSides? RecordedSides { get; set; }
    public SpitUp SpitUp { get; set; }
    public DiaperObservation Urine { get; set; }
    public DiaperObservation Stool { get; set; }
    // Historical data copied by the health measurements migration.
    public decimal? TemperatureCelsius { get; set; }
    [NotMapped]
    public FeedingSides Sides => RecordedSides ?? ((LeftMilliseconds > 0, RightMilliseconds > 0) switch
    {
        (true, true) => FeedingSides.Both,
        (true, false) => FeedingSides.Left,
        (false, true) => FeedingSides.Right,
        _ => LastSide == BreastSide.Left ? FeedingSides.Left : FeedingSides.Right
    });

    [NotMapped] public bool HasFeeding => Sides != FeedingSides.None;
    [NotMapped] public bool LeftDurationUnknown => Sides is FeedingSides.Left or FeedingSides.Both && LeftMilliseconds == 0;
    [NotMapped] public bool RightDurationUnknown => Sides is FeedingSides.Right or FeedingSides.Both && RightMilliseconds == 0;
    [NotMapped] public bool HasUnknownDuration => LeftDurationUnknown || RightDurationUnknown;
    [NotMapped] public bool HasSpitUp => SpitUp is SpitUp.Yes or SpitUp.Small or SpitUp.Large;
    [MaxLength(1000, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))] public string? Notes { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser? CreatedByUser { get; set; }
    public int Revision { get; set; }

    public TimeSpan Duration(BreastSide side, DateTimeOffset now)
    {
        var milliseconds = side == BreastSide.Left ? LeftMilliseconds : RightMilliseconds;
        if (CompletedAt is null && ActiveSide == side && SegmentStartedAt is { } started)
            milliseconds += Math.Max(0, (long)(now - started).TotalMilliseconds);
        return TimeSpan.FromMilliseconds(milliseconds);
    }

    public void Resume(BreastSide side, DateTimeOffset now)
    {
        if (CompletedAt is not null) throw new InvalidOperationException("FeedingCompleted");
        if (ActiveSide == side) return;
        Pause(now);
        LastSide = side;
        ActiveSide = side;
        SegmentStartedAt = now;
    }

    public void Pause(DateTimeOffset now)
    {
        if (CompletedAt is not null) throw new InvalidOperationException("FeedingCompleted");
        LeftMilliseconds = (long)Duration(BreastSide.Left, now).TotalMilliseconds;
        RightMilliseconds = (long)Duration(BreastSide.Right, now).TotalMilliseconds;
        ActiveSide = null;
        SegmentStartedAt = null;
    }

    public void Finish(DateTimeOffset now)
    {
        Pause(now);
        CompletedAt = now;
    }
}
