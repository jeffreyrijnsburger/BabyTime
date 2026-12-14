using BabyTime.Services;
using System.ComponentModel.DataAnnotations;
using BabyTime.Models;

namespace BabyTime.ViewModels;

public sealed class FeedingDraft
{
    public Guid? Id { get; set; }
    public int Revision { get; set; }
    public DateTime StartedLocal { get; set; }
    [Range(0, 1440, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Range))] public decimal? LeftMinutes { get; set; }
    [Range(0, 1440, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Range))] public decimal? RightMinutes { get; set; }
    public FeedingSides Sides { get; set; }
    public BreastSide LastSide { get; set; }
    public SpitUp SpitUp { get; set; }
    public DiaperObservation Urine { get; set; }
    public DiaperObservation Stool { get; set; }
    [MaxLength(1000, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))] public string? Notes { get; set; }
}
