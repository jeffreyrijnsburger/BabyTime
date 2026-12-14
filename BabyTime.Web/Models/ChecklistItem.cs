using BabyTime.Services;
using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class ChecklistItem
{
    public int Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(160, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1200, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string? Description { get; set; }

    public ChecklistCategory Category { get; set; }

    public ChecklistStatus Status { get; set; } = ChecklistStatus.Open;

    public ChecklistPriority Priority { get; set; } = ChecklistPriority.Normal;

    public DateOnly? DueDate { get; set; }

    [Range(0, 42, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Range))]
    public int? PregnancyWeek { get; set; }

    public string? AssignedUserId { get; set; }

    public ApplicationUser? AssignedUser { get; set; }

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required))]
    public string CreatedByUserId { get; set; } = string.Empty;

    public ApplicationUser? CreatedByUser { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedDate { get; set; }

    public int SortOrder { get; set; }

    [MaxLength(260, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string? PhotoPath { get; set; }

    [MaxLength(160, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string? PhotoFileName { get; set; }
}
