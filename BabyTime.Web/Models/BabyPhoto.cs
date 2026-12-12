using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class BabyPhoto
{
    public int Id { get; set; }

    [Required, MaxLength(260)]
    public string Path { get; set; } = string.Empty;

    [Required, MaxLength(160)]
    public string OriginalFileName { get; set; } = string.Empty;

    [MaxLength(160)]
    public string? Caption { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
