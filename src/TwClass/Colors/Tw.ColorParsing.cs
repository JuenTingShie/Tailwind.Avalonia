using System.Globalization;
using Avalonia.Media;
using TwClass.Colors;

namespace TwClass;

public partial class Tw
{
    private static bool TryResolveUtilityColor(string token, out Color color)
    {
        color = default;

        // Handle opacity modifiers correctly by detecting bracket-enclosed arbitrary values first.
        // For arbitrary colors like bg-[#ff0000]/50, we must extract the full [...] section
        // before checking for the slash, otherwise we split incorrectly at the / inside, as in bg-[rgb(255_0_0/50%)].
        var bracketCloseIndex = token.StartsWith('[') ? token.IndexOf(']') : -1;
        var slashIndex = token.IndexOf('/', Math.Max(bracketCloseIndex, 0));

        string colorToken;
        string? opacityToken = null;

        if (bracketCloseIndex >= 0)
        {
            // Arbitrary value in brackets, possibly with opacity after it
            colorToken = token[..(bracketCloseIndex + 1)];
            if (slashIndex >= 0)
            {
                opacityToken = token[(slashIndex + 1)..];
            }
        }
        else if (slashIndex >= 0)
        {
            // Palette color with opacity modifier (no brackets)
            colorToken = token[..slashIndex];
            opacityToken = token[(slashIndex + 1)..];
        }
        else
        {
            // No opacity modifier
            colorToken = token;
        }

        if (colorToken.Length == 0)
        {
            return false;
        }

        // Try to resolve from Tailwind palette first
        if (!TailwindColorPalette.TryGetColor(colorToken, out color))
        {
            // Try to parse as an arbitrary color (e.g., bg-[#ff0000], text-[#123456])
            if (!TryParseArbitraryColor(colorToken, out color))
            {
                return false;
            }
        }

        if (opacityToken is null)
        {
            return true;
        }

        if (!TryParseOpacity(opacityToken, out var opacity))
        {
            return false;
        }

        color = MultiplyOpacity(color, opacity);
        return true;
    }

    /// <summary>
    /// Parses the opacity after the slash of a color or a shadow. One outside of 0 to 1 is not valid in CSS there.
    /// </summary>
    private static bool TryParseOpacity(string token, out double opacity) =>
        TryParseAnyOpacity(token, out opacity) && opacity is >= 0 and <= 1;

    private static bool TryParseAnyOpacity(string token, out double opacity)
    {
        opacity = default;

        // Arbitrary opacity: a fraction (opacity-[.67], bg-sky-500/[0.5]) or a percentage (opacity-[35%]).
        if (TryUnwrapArbitrary(token, out var content))
        {
            var inner = content.Trim();
            var isPercent = inner.EndsWith('%');

            if (isPercent)
            {
                inner = inner[..^1];
            }

            if (inner.Length == 0 || inner[^1] == '.' ||
                !double.TryParse(inner, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var raw) ||
                !double.IsFinite(raw))
            {
                return false;
            }

            opacity = isPercent ? raw / 100d : raw;
            return true;
        }

        // Without brackets, Tailwind takes percentages in quarter steps, such as bg-sky-500/2.5.
        if (token.Length == 0 || token[0] == '.' || (token.Contains('.') && token[^1] is '.' or '0') ||
            !double.TryParse(token, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent) ||
            !double.IsFinite(percent) ||
            !IsIntegerValue(percent * 4))
        {
            return false;
        }

        opacity = percent / 100d;
        return true;
    }

    private static bool IsIntegerValue(double value) => value == Math.Floor(value);

    private static Color ApplyOpacity(Color color, double opacity)
    {
        var alpha = (byte)Math.Clamp((int)Math.Round(255 * opacity, MidpointRounding.AwayFromZero), 0, byte.MaxValue);
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }

    private static bool TryParseArbitraryColor(string token, out Color color)
    {
        color = default;

        // Must be enclosed in square brackets
        if (!token.StartsWith('[') || !token.EndsWith(']'))
        {
            return false;
        }

        // As in Tailwind, an underscore stands for a space, which would end the class.
        return TailwindCssColorParser.TryParse(token[1..^1].Replace('_', ' ').Trim(), out color);
    }
}
