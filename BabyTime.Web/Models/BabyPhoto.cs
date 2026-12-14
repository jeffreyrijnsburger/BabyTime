using BabyTime.Services;
using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class BabyPhoto
{
    public int Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(260, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string Path { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(160, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string OriginalFileName { get; set; } = string.Empty;

    [MaxLength(160, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string? Caption { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
