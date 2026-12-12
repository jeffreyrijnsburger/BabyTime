namespace BabyTime.Models;

public sealed class WeightMeasurement
{
    public Guid Id { get; set; }
    public int BabyProfileId { get; set; }
    public BabyProfile BabyProfile { get; set; } = null!;
    public DateTimeOffset MeasuredAt { get; set; }
    public int Grams { get; set; }
    public int Revision { get; set; }
}
