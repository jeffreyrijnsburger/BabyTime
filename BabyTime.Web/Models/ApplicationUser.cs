using Microsoft.AspNetCore.Identity;

namespace BabyTime.Models;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public string? LoginStartPage { get; set; }
    public string? ThemeColor { get; set; }
}
