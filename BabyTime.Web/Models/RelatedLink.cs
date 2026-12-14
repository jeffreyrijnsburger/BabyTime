using BabyTime.Services;
using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class RelatedLink
{
    public int Id { get; set; }

    public RelatedLinkOwnerType OwnerType { get; set; }

    public int OwnerId { get; set; }

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(160, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(1000, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string Url { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
