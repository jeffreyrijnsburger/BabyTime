using System.Globalization;

namespace BabyTime.Services;

public static class AccountTheme
{
    public const string DefaultColor = "#176F65";

    public static bool IsValidColor(string? color) =>
        color is { Length: 7 } && color[0] == '#' && color.Skip(1).All(Uri.IsHexDigit);

    public static string? Style(string? color)
    {
        if (color is null || !IsValidColor(color) || color.Equals(DefaultColor, StringComparison.OrdinalIgnoreCase)) return null;

        var red = int.Parse(color.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var green = int.Parse(color.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var blue = int.Parse(color.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        while ((0.2126 * Channel(red)) + (0.7152 * Channel(green)) + (0.0722 * Channel(blue)) > .18)
        {
            red = red * 9 / 10;
            green = green * 9 / 10;
            blue = blue * 9 / 10;
        }

        return $"--chosen-color:{color.ToUpperInvariant()};--chosen-solid:#{red:X2}{green:X2}{blue:X2}";
    }

    private static double Channel(int value)
    {
        var normalized = value / 255d;
        return normalized <= .04045 ? normalized / 12.92 : Math.Pow((normalized + .055) / 1.055, 2.4);
    }
}
