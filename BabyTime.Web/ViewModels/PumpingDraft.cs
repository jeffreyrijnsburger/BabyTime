namespace BabyTime.ViewModels;

public sealed class PumpingDraft
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public int Revision { get; init; }
    public DateTime? PumpedLocal { get; set; }
    public string? DurationMinutes { get; set; }
    public string? LeftMl { get; set; }
    public string? RightMl { get; set; }
    public string? Notes { get; set; }
}
