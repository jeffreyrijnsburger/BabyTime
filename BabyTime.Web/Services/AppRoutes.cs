namespace BabyTime.Services;

public static class AppRoutes
{
    public const string Dashboard = "/";
    public const string Feeding = "/voeding";
    public const string Pumping = "/kolven";
    public const string Reminders = "/herinneringen";
    public const string Weight = "/gewicht";
    public const string Temperature = "/temperatuur";
    public const string Length = "/lengte";
    public const string Babies = "/babyprofielen";
    public const string Checklist = "/taken";
    public const string Purchases = "/aankopen";
    public const string Photos = "/fotos";
    public const string Files = "/bestanden";
    public const string Chat = "/chat";
    public const string Settings = "/instellingen";
    public const string Login = "/inloggen";
    public const string Logout = "/uitloggen";
    public const string Language = "/taal";

    public static IReadOnlyList<(string Path, string Label)> StartPages { get; } =
    [
        (Feeding, "Feeding"), (Pumping, "Pumping"), (Reminders, "Reminders"), (Dashboard, "Dashboard"), (Weight, "Weight"), (Temperature, "Temperature"), (Length, "Length"), (Babies, "BabyProfiles"),
        (Checklist, "Checklist"), (Purchases, "Purchases"), (Photos, "Photos"), (Files, "Files"), (Chat, "Chat")
    ];

    public static bool IsStartPage(string? path) => StartPages.Any(item => item.Path == path);

    public static string PreferredStartPage(string? path) => path is not null && IsStartPage(path) ? path : Feeding;

    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/feeding"] = Feeding, ["/pumping"] = Pumping, ["/reminders"] = Reminders, ["/feeding/week"] = "/voeding/week", ["/feeding/month"] = "/voeding/maand",
        ["/weight"] = Weight, ["/temperature"] = Temperature, ["/length"] = Length, ["/settings"] = Settings,
        ["/babies"] = Babies, ["/checklist"] = Checklist,
        ["/purchases"] = Purchases, ["/photos"] = Photos, ["/files"] = Files,
        ["/login"] = Login, ["/logout"] = Logout, ["/language"] = Language
    };

    public static string Download(int id) => $"{Files}/downloaden/{id}";

    // Only paths are translated. The middleware preserves the original query;
    // POSTs stay on their compatible endpoints and keep antiforgery validation.
    public static string? CanonicalPath(string path)
    {
        if (Aliases.TryGetValue(path.TrimEnd('/'), out var canonical)) return canonical;
        const string downloadPrefix = "/files/download/";
        if (path.StartsWith(downloadPrefix, StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(path[downloadPrefix.Length..], out var id) && id > 0) return Download(id);
        return null;
    }

    public static bool IsAndroidApp(string userAgent) => userAgent.Contains("BabyTimeAndroid/", StringComparison.Ordinal);

    public static bool IsLoginPath(PathString path) =>
        path.Equals(Login, StringComparison.OrdinalIgnoreCase) || path.Equals("/login", StringComparison.OrdinalIgnoreCase);
}
