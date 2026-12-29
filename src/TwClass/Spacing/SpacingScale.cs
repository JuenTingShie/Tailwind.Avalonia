using System.Globalization;
using TwClass.Theme;

namespace TwClass.Spacing;

internal static class SpacingScale
{
    /// <summary>
    /// The --spacing of Tailwind's default theme.
    /// </summary>
    public const double BaseUnit = 4.0;

    public static readonly (string Token, double Pixels)[] OrderedValues =
    [
        ("0", 0.0),
        ("px", 1.0),
        ("0.5", 2.0),
        ("1", 4.0),
        ("1.5", 6.0),
        ("2", 8.0),
        ("2.5", 10.0),
        ("3", 12.0),
        ("3.5", 14.0),
        ("4", 16.0),
        ("5", 20.0),
        ("6", 24.0),
        ("7", 28.0),
        ("8", 32.0),
        ("9", 36.0),
        ("10", 40.0),
        ("11", 44.0),
        ("12", 48.0),
        ("14", 56.0),
        ("16", 64.0),
        ("20", 80.0),
        ("24", 96.0),
        ("28", 112.0),
        ("32", 128.0),
        ("36", 144.0),
        ("40", 160.0),
        ("44", 176.0),
        ("48", 192.0),
        ("52", 208.0),
        ("56", 224.0),
        ("60", 240.0),
        ("64", 256.0),
        ("72", 288.0),
        ("80", 320.0),
        ("96", 384.0),
    ];

    /// <summary>
    /// Finds a --spacing-* variable of the theme (gutter) or a step (4).
    /// </summary>
    public static bool TryGetPixels(string token, out double pixels) =>
        ThemeVariables.Current.TryGetSpacing(token, out pixels) || TryGetStep(token, out pixels);

    // Tailwind v4 has no fixed spacing table: any non-negative multiple of 0.25 is a step of --spacing (4px), so
    // p-13 and w-17 are valid. OrderedValues lists the common steps for docs and tests.
    public static bool TryGetStep(string token, out double pixels)
    {
        pixels = 1;

        if (token == "px")
        {
            return true;
        }

        pixels = default;

        if (ThemeVariables.Current.SpacingUnit is not { } unit ||
            token.Length == 0 || token[^1] == '.' || token[0] == '.' ||
            !double.TryParse(token, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var steps) ||
            !double.IsFinite(steps) || steps * 4 != Math.Floor(steps * 4))
        {
            return false;
        }

        pixels = steps * unit;
        return true;
    }

    public static string ToResourceSuffix(string token)
    {
        if (token.Equals("px", StringComparison.Ordinal))
        {
            return "Px";
        }

        return token.Replace('.', '_');
    }
}
