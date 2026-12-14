using System.ComponentModel.DataAnnotations.Schema;

namespace BabyTime.Models;

public sealed class PumpingSession
{
    public Guid Id { get; set; }
    public int BabyProfileId { get; set; }
    public DateTimeOffset PumpedAt { get; set; }
    public decimal? DurationMinutes { get; set; }
    public decimal? LeftMl { get; set; }
    public decimal? RightMl { get; set; }
    public string? Notes { get; set; }
    public int Revision { get; set; }

    [NotMapped]
    public decimal TotalMl => (LeftMl ?? 0) + (RightMl ?? 0);
}
