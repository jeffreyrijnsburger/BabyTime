using BabyTime.Services;
using System.ComponentModel.DataAnnotations;

namespace BabyTime.Models;

public sealed class BabyProfile
{
    public int Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Required)), MaxLength(80, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string Nickname { get; set; } = string.Empty;

    public DateOnly? PregnancyStartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public DateOnly? BirthDate { get; set; }

    [MaxLength(1000, ErrorMessageResourceType = typeof(UiValidation), ErrorMessageResourceName = nameof(UiValidation.Length))]
    public string? Notes { get; set; }
}
