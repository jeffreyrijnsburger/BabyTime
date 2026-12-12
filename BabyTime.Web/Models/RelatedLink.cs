using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class RelatedLink
{
    public int Id { get; set; }

    public RelatedLinkOwnerType OwnerType { get; set; }

    public int OwnerId { get; set; }

    [Required, MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(1000)]
    public string Url { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
