using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class PurchaseItem
{
    public int Id { get; set; }

    [Required, MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public PurchaseCategory Category { get; set; } = PurchaseCategory.Algemeen;

    [Range(0, 999999)]
    public decimal EstimatedPrice { get; set; }

    [Range(1, 999)]
    public int Quantity { get; set; } = 1;

    public bool IsPurchased { get; set; }

    public int SortOrder { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
