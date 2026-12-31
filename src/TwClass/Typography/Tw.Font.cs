using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Media;
using TwClass.Core;

namespace TwClass;

public partial class Tw
{
    // Font stacks mirror Tailwind's defaults. Unknown families fall back to the platform default font, so the classes are
    // safe on desktop, Browser and mobile targets.
    // An installed font and the one that WithInterFont() adds to the application have different addresses, so Inter is
    // there twice. Avalonia skips the first one in an application without that font.
    private const string SansFonts = "fonts:Inter#Inter, Inter, Segoe UI, Roboto, Helvetica Neue, Arial, sans-serif";

    private const string SerifFonts = "Georgia, Cambria, Times New Roman, Times, serif";

    private const string MonoFonts = "Cascadia Mono, Consolas, Menlo, SF Mono, DejaVu Sans Mono, monospace";

    /// <summary>
    /// Parses what follows font-: a weight ([600]), a list of families ([Open_Sans,Arial]) or a width (stretch-75%).
    /// </summary>
    private static bool TryParseFontUtility(string value, out KeywordAssignment[] assignments)
    {
        assignments = [];

        if (TryStripPrefix(value, "stretch-", out var width))
        {
            if (!TryParseFontWidth(width, out var percent))
            {
                return false;
            }

            assignments = FontWidthAssignments(percent);
            return true;
        }

        if (!TryUnwrapArbitrary(value, out var content))
        {
            return false;
        }

        if (int.TryParse(content, NumberStyles.None, CultureInfo.InvariantCulture, out var weight))
        {
            assignments = [new KeywordAssignment("FontWeight", (FontWeight)weight)];
            return weight is >= 1 and <= 1000;
        }

        if (!TryParseFontFamily(content, out var family))
        {
            return false;
        }

        assignments = [new KeywordAssignment("FontFamily", family)];
        return true;
    }

    private static bool TryParseFontWidth(string value, out double percent)
    {
        // Without brackets, Tailwind takes whole percentages from 50% to 200%.
        var isBare = value.EndsWith('%') && ClassNumber.TryParseWhole(value[..^1], out int whole) && whole is >= 50 and <= 200;
        var isValid = TryParsePercentage(isBare ? $"[{value}]" : value, out var part) && part >= 0;

        // 0.1 * 3 and the like: a hundredth of a percent is more than any font can tell apart.
        percent = Math.Round(part * 100, 2);
        return isValid;
    }

    private static bool TryParseFontFamily(string value, [NotNullWhen(true)] out FontFamily? family)
    {
        family = null;
        var names = value.Split(',').Select(static name => DecodeSpaces(name).Trim()).ToArray();

        if (!Array.TrueForAll(names, IsFontFamilyName))
        {
            return false;
        }

        try
        {
            family = new FontFamily(string.Join(", ", names.Select(static name => ExpandGenericFamily(name.Trim('\'', '"')))));
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            // The address of a font file is not a valid one.
            return false;
        }
    }

    /// <summary>
    /// A font name in CSS: any text in quotes, or words of letters, digits, - and _ that do not start with a digit.
    /// </summary>
    [GeneratedRegex(
        @"\A(?:""[^""]+""|'[^']+'|(?:--|-?[A-Za-z_\u0080-\uFFFF])[\w\u0080-\uFFFF-]*(?: +(?:--|-?[A-Za-z_\u0080-\uFFFF])[\w\u0080-\uFFFF-]*)*)\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex CssFontName();

    private static bool IsFontFamilyName(string name)
    {
        // The address of a font file has no equivalent in CSS and needs no quotes.
        if (!CssFontName().IsMatch(name) && !name.Contains("://", StringComparison.Ordinal))
        {
            return false;
        }

        name = name.Trim('\'', '"');

        // The address of a font file: avares://App/Assets/Fonts#Family.
        const string schemeEnd = "://";
        var scheme = name.IndexOf(schemeEnd, StringComparison.Ordinal);
        var hash = name.IndexOf('#');

        // A class list has no base address for a relative one (/Assets/Fonts#Family), which Avalonia would throw at layout for.
        if (scheme < 0)
        {
            return hash < 0 || !name[..hash].Contains('/');
        }

        return hash > scheme + schemeEnd.Length && hash < name.Length - 1;
    }

    /// <summary>
    /// In brackets an underscore stands for a space, and \_ for an underscore.
    /// </summary>
    private static string DecodeSpaces(string value) =>
        string.Join('_', value.Split(@"\_").Select(static part => part.Replace('_', ' ')));

    // Avalonia has no generic families, so these are the lists that the theme uses for them.
    private static string ExpandGenericFamily(string name) => name switch
    {
        "sans-serif" or "ui-sans-serif" or "system-ui" => SansFonts,
        "serif" or "ui-serif" => SerifFonts,
        "monospace" or "ui-monospace" => MonoFonts,
        _ => name,
    };
}
