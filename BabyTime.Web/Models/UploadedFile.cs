using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class UploadedFile
{
    public int Id { get; set; }

    [Required, MaxLength(260)]
    public string Path { get; set; } = string.Empty;

    [Required, MaxLength(180)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required, MaxLength(160)]
    public string ContentType { get; set; } = "application/octet-stream";

    public long SizeBytes { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
