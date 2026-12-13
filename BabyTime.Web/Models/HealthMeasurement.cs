namespace BabyTime.Models;

public enum MeasurementKind { Weight, Temperature, Length }

public sealed class HealthMeasurement
{
    public Guid Id { get; set; }
    public int BabyProfileId { get; set; }
    public BabyProfile BabyProfile { get; set; } = null!;
    public MeasurementKind Kind { get; set; }
    public DateTimeOffset MeasuredAt { get; set; }
    public decimal Value { get; set; }
    public int Revision { get; set; }
}
