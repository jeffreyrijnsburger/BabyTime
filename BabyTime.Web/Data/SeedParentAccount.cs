using System.ComponentModel.DataAnnotations;

namespace BabyTime.Data;

public sealed class SeedParentAccount
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(12)]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string DisplayName { get; set; } = string.Empty;
}
