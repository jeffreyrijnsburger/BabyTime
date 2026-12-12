using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class BabyProfile
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Nickname { get; set; } = string.Empty;

    public DateOnly? PregnancyStartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public DateOnly? BirthDate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}
