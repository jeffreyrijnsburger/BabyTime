using System.ComponentModel.DataAnnotations;

namespace BabyTime.ViewModels;

public sealed class WeightDraft
{
    public Guid? Id { get; init; }
    public int Revision { get; init; }
    public DateTime MeasuredLocal { get; set; }
    [Required, Range(1, 99999)] public int? Grams { get; set; }
}
