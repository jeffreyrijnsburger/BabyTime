using BabyTime.Services;
using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class PurchaseItem
{
    public int Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(160, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string? Notes { get; set; }

    public PurchaseCategory Category { get; set; } = PurchaseCategory.Algemeen;

    [Range(0, 999999, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Range))]
    public decimal EstimatedPrice { get; set; }

    [Range(1, 999, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Range))]
    public int Quantity { get; set; } = 1;

    public bool IsPurchased { get; set; }

    public int SortOrder { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
