using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Avalonia.Media;

namespace Tailwind.Avalonia;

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
    /// The widths that CSS gives the named values of font-stretch, as a part of the normal width.
    /// </summary>
    private static readonly Dictionary<double, FontStretch> NamedFontWidths = new()
    {
        [0.5] = FontStretch.UltraCondensed,
        [0.625] = FontStretch.ExtraCondensed,
        [0.75] = FontStretch.Condensed,
        [0.875] = FontStretch.SemiCondensed,
        [1] = FontStretch.Normal,
        [1.125] = FontStretch.SemiExpanded,
        [1.25] = FontStretch.Expanded,
        [1.5] = FontStretch.ExtraExpanded,
        [2] = FontStretch.UltraExpanded,
    };

    /// <summary>
    /// Parses what follows font-: a weight ([600]), a list of families ([Open_Sans,Arial]) or a width (stretch-75%).
    /// </summary>
    private static bool TryParseFontUtility(string value, out KeywordAssignment assignment)
    {
        if (TryStripPrefix(value, "stretch-", out var width))
        {
            assignment = TryParseFontWidth(width, out var stretch) ? new KeywordAssignment("FontStretch", stretch) : default;
            return assignment != default;
        }

        assignment = default;

        if (!TryUnwrapArbitrary(value, out var content))
        {
            return false;
        }

        if (int.TryParse(content, NumberStyles.None, CultureInfo.InvariantCulture, out var weight))
        {
            assignment = new KeywordAssignment("FontWeight", (FontWeight)weight);
            return weight is >= 1 and <= 1000;
        }

        if (!TryParseFontFamily(content, out var family))
        {
            return false;
        }

        assignment = new KeywordAssignment("FontFamily", family);
        return true;
    }

    // Avalonia knows the nine named widths only.
    private static bool TryParseFontWidth(string value, out FontStretch stretch)
    {
        // Without brackets, Tailwind takes whole percentages.
        var isBare = value.EndsWith('%') && value[0] != '0' && TryParseNonNegativeInteger(value[..^1], out _);
        stretch = default;

        return TryParsePercentage(isBare ? $"[{value}]" : value, out var width) && NamedFontWidths.TryGetValue(width, out stretch);
    }

    private static bool TryParseFontFamily(string value, [NotNullWhen(true)] out FontFamily? family)
    {
        family = null;
        var names = value.Split(',').Select(static name => DecodeSpaces(name).Trim().Trim('\'', '"')).ToArray();

        if (!Array.TrueForAll(names, IsFontFamilyName))
        {
            return false;
        }

        try
        {
            family = new FontFamily(string.Join(", ", names.Select(ExpandGenericFamily)));
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            // The address of a font file is not a valid one.
            return false;
        }
    }

    // As in Tailwind, a name does not start with a digit. A parenthesis belongs to a function such as var().
    private static bool IsFontFamilyName(string name)
    {
        if (name.Length == 0 || char.IsAsciiDigit(name[0]) || name.Contains('('))
        {
            return false;
        }

        // The address of a font file: avares://App/Assets/Fonts#Family.
        const string schemeEnd = "://";
        var scheme = name.IndexOf(schemeEnd, StringComparison.Ordinal);
        if (scheme < 0)
        {
            return true;
        }

        var hash = name.IndexOf('#');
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
