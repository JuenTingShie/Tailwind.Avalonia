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

    private static bool TryParseOpacity(string token, out double opacity)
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
                !double.TryParse(inner, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var raw) ||
                !double.IsFinite(raw))
            {
                return false;
            }

            var fraction = isPercent ? raw / 100d : raw;

            if (fraction is < 0 or > 1)
            {
                return false;
            }

            opacity = fraction;
            return true;
        }

        if (token.Length == 0 ||
            !double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var percent) ||
            !double.IsFinite(percent) ||
            percent < 0 ||
            percent > 100 ||
            !IsIntegerValue(percent))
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
        return TryParseCssColor(token[1..^1].Replace('_', ' ').Trim(), out color);
    }

    internal static bool TryParseCssColor(string colorValue, out Color color)
    {
        color = default;

        if (colorValue.Length == 0)
        {
            return false;
        }

        // Try to parse hex color (#rrggbb or #rrggbbaa)
        if (colorValue.StartsWith('#'))
        {
            return TryParseHexColor(colorValue, out color);
        }

        // Try to parse CSS color functions (rgb, hsl, oklch)
        if (colorValue.StartsWith("rgb(", StringComparison.OrdinalIgnoreCase) ||
            colorValue.StartsWith("rgba(", StringComparison.OrdinalIgnoreCase) ||
            colorValue.StartsWith("hsl(", StringComparison.OrdinalIgnoreCase) ||
            colorValue.StartsWith("hsla(", StringComparison.OrdinalIgnoreCase) ||
            colorValue.StartsWith("oklch(", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                color = TailwindCssColorParser.Parse(colorValue);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Try CSS named colors (red, rebeccapurple, transparent, ...). Restrict to plain ASCII letters so
        // Color.TryParse is never asked to interpret other syntaxes here.
        if (IsAsciiLetters(colorValue))
        {
            // Avalonia's table differs from CSS for these two: it lacks rebeccapurple and defines
            // transparent as #00FFFFFF, while CSS defines it as rgba(0, 0, 0, 0).
            if (colorValue.Equals("transparent", StringComparison.OrdinalIgnoreCase))
            {
                color = Color.FromArgb(0, 0, 0, 0);
                return true;
            }

            if (colorValue.Equals("rebeccapurple", StringComparison.OrdinalIgnoreCase))
            {
                color = Color.FromRgb(0x66, 0x33, 0x99);
                return true;
            }

            if (Color.TryParse(colorValue, out color))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAsciiLetters(string value)
    {
        foreach (var ch in value)
        {
            if (!char.IsAsciiLetter(ch))
            {
                return false;
            }
        }

        return value.Length > 0;
    }

    private static bool TryParseHexColor(string hexColor, out Color color)
    {
        color = default;

        // Remove the # prefix
        if (!hexColor.StartsWith('#'))
        {
            return false;
        }

        var hex = hexColor[1..];

        // Expand shorthand hex notation (#rgb → #rrggbb, #rgba → #rrggbbaa)
        if (hex.Length == 3 || hex.Length == 4)
        {
            var expanded = new char[hex.Length * 2];
            for (var i = 0; i < hex.Length; i++)
            {
                expanded[i * 2] = hex[i];
                expanded[(i * 2) + 1] = hex[i];
            }
            hex = new string(expanded);
        }

        // Support #rrggbb (6 chars) and #rrggbbaa (8 chars)
        if (hex.Length != 6 && hex.Length != 8)
        {
            return false;
        }

        foreach (var ch in hex)
        {
            if (!char.IsAsciiHexDigit(ch))
            {
                return false;
            }
        }

        var bytes = Convert.FromHexString(hex);
        var alpha = bytes.Length == 4 ? bytes[3] : (byte)255;

        color = Color.FromArgb(alpha, bytes[0], bytes[1], bytes[2]);
        return true;
    }
}
