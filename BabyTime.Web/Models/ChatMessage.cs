using BabyTime.Services;
using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class ChatMessage
{
    public int Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(1200, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string Text { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required))]
    public string CreatedByUserId { get; set; } = string.Empty;

    public ApplicationUser? CreatedByUser { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
