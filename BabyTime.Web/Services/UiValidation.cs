using System.Globalization;

namespace BabyTime.Services;

public static class UiValidation
{
    public static string Required => Message("ValidationRequired");
    public static string Email => Message("ValidationEmail");
    public static string Length => Message("ValidationLength");
    public static string Range => Message("ValidationRange");

    private static string Message(string key) =>
        UiText.Get(key, UiText.SupportedCulture(CultureInfo.CurrentUICulture.Name));
}
