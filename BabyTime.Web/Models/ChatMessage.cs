using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class ChatMessage
{
    public int Id { get; set; }

    [Required, MaxLength(1200)]
    public string Text { get; set; } = string.Empty;

    [Required]
    public string CreatedByUserId { get; set; } = string.Empty;

    public ApplicationUser? CreatedByUser { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
