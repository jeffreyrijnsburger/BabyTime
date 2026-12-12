namespace BabyTime.Models;

public sealed class TrustedAndroidDevice
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTimeOffset TrustedAt { get; set; }
}
