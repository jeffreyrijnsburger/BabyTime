using System.ComponentModel.DataAnnotations;
using BabyTime.Models;

namespace BabyTime.ViewModels;

public sealed class FeedingDraft
{
    public Guid? Id { get; set; }
    public int Revision { get; set; }
    public DateTime StartedLocal { get; set; }
    [Range(0, 1440)] public decimal? LeftMinutes { get; set; }
    [Range(0, 1440)] public decimal? RightMinutes { get; set; }
    public FeedingSides Sides { get; set; }
    public BreastSide LastSide { get; set; }
    public SpitUp SpitUp { get; set; }
    public DiaperObservation Urine { get; set; }
    public DiaperObservation Stool { get; set; }
    [MaxLength(5)] public string? Temperature { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
}
