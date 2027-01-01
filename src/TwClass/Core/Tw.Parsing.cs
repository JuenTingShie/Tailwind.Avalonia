using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Media;
using TwClass.Borders;
using TwClass.Core;
using TwClass.Spacing;
using TwClass.Theme;
using TwClass.Typography;

namespace TwClass;

public partial class Tw
{
    private static bool TryParseSpacingUtility(string token, out SpacingUtility utility)
    {
        utility = default;

        if (token.Contains(':') ||
            token.Contains('('))
        {
            return false;
        }

        var negative = token.StartsWith("-", StringComparison.Ordinal);
        var candidate = negative ? token[1..] : token;

        foreach (var descriptor in UtilityDescriptors.All)
        {
            if (!candidate.StartsWith(descriptor.Prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var scaleToken = candidate[descriptor.Prefix.Length..];

            if (scaleToken.Length == 0)
            {
                return false;
            }

            if (negative && descriptor.Target != SpacingTarget.Margin)
            {
                return false;
            }

            if (scaleToken == "auto")
            {
                utility = new SpacingUtility(descriptor.Target, descriptor.Edge, 0, IsAuto: true);
                return descriptor.Target == SpacingTarget.Margin && !negative;
            }

            // Tailwind has no fractions for padding and margin, only percentages in brackets (e.g. p-[10%]).
            if (TryParsePercentage(scaleToken, out var part))
            {
                if (part < 0 && (negative || descriptor.Target == SpacingTarget.Padding))
                {
                    return false;
                }

                utility = new SpacingUtility(descriptor.Target, descriptor.Edge, 0, negative ? -part : part);
                return true;
            }

            // Try a scale-table token first (e.g. p-4), then an arbitrary value (e.g. p-[1.5rem]).
            // CSS padding cannot be negative, so reject arbitrary negatives for padding (margin may be negative).
            Predicate<double>? isValid = descriptor.Target == SpacingTarget.Padding ? static p => p >= 0 : null;

            if (TryParseScaleOrArbitraryPixels(scaleToken, SpacingScale.TryGetPixels, isValid, out var pixels))
            {
                // Reject if negative prefix is combined with already-negative arbitrary value (e.g., -m-[-10px])
                // This prevents confusing double-negative behavior where two negatives cancel out
                if (negative && pixels < 0)
                {
                    return false;
                }

                utility = new SpacingUtility(descriptor.Target, descriptor.Edge, negative ? -pixels : pixels);
                return true;
            }
        }

        return false;
    }

    private static bool TryParseBrushUtility(string token, out BrushUtility utility)
    {
        utility = default;

        if (token.StartsWith("-", StringComparison.Ordinal) ||
            token.Contains(':'))
        {
            return false;
        }

        foreach (var descriptor in BrushUtilityDescriptors.All)
        {
            if (!token.StartsWith(descriptor.Prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var colorToken = token[descriptor.Prefix.Length..];

            // ResolveVariables has replaced bg-(--name) by the color, so a '(' can only be part of a CSS color
            // function in brackets, such as bg-[rgb(255,0,0)].
            if (!TryParseColorUtility(colorToken, out var color))
            {
                return false;
            }

            // Shapes and text boxes are not inside an element that has the same property, so there is nothing to inherit.
            if (color.IsInherit && descriptor.Target is BrushTarget.CaretBrush or BrushTarget.Fill or BrushTarget.Stroke)
            {
                return false;
            }

            utility = new BrushUtility(descriptor.Target, color);
            return true;
        }

        return false;
    }

    private static bool TryParseSizingUtility(string token, out SizingUtility utility)
    {
        utility = default;

        if (token.StartsWith("-", StringComparison.Ordinal) ||
            token.Contains(':') ||
            HasOtherParentheses(token))
        {
            return false;
        }

        foreach (var descriptor in SizingUtilityDescriptors.All)
        {
            if (!token.StartsWith(descriptor.Prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var scaleToken = token[descriptor.Prefix.Length..];

            if (scaleToken.Length == 0)
            {
                return false;
            }

            var isSize = descriptor.Target is SizingTarget.Width or SizingTarget.Height or SizingTarget.Size;
            var isMax = descriptor.Target is SizingTarget.MaxWidth or SizingTarget.MaxHeight;
            var isWidth = descriptor.Target is SizingTarget.Width or SizingTarget.MinWidth or SizingTarget.MaxWidth;

            // auto clears an explicit size, full stretches to the parent, none lifts a maximum.
            if (isSize && scaleToken == "auto")
            {
                utility = new SizingUtility(descriptor.Target, double.NaN);
                return true;
            }

            if (descriptor.Target is SizingTarget.Width or SizingTarget.Height or SizingTarget.Size && scaleToken == "full")
            {
                utility = new SizingUtility(descriptor.Target, double.NaN, Fill: true);
                return true;
            }

            // An automatic minimum is 0: only a flex or grid item in CSS keeps the size of its content instead.
            if (descriptor.Target is SizingTarget.MinWidth or SizingTarget.MinHeight && scaleToken == "auto")
            {
                utility = new SizingUtility(descriptor.Target, 0);
                return true;
            }

            // As wide or high as the content. In CSS that is also what the smallest and largest height of a block are.
            if ((isSize && scaleToken == "fit") || (descriptor.Target == SizingTarget.Height && scaleToken is "min" or "max"))
            {
                utility = new SizingUtility(descriptor.Target, double.NaN, Fit: true);
                return true;
            }

            // max-w-full / max-h-full: an Avalonia child is already held to its parent's slot, so "no larger than the
            // parent" is the same as no explicit maximum.
            if (isMax && scaleToken == "full")
            {
                utility = new SizingUtility(descriptor.Target, double.PositiveInfinity);
                return true;
            }

            if (TryParseRelativeLength(scaleToken, descriptor.Target, out var relative) ||
                (descriptor.Target is SizingTarget.MinWidth or SizingTarget.MinHeight && scaleToken == "full" &&
                    TryParseRelativeLength("1/1", descriptor.Target, out relative)))
            {
                utility = new SizingUtility(descriptor.Target, double.NaN, Relative: relative);
                return true;
            }

            if (isMax && scaleToken == "none")
            {
                utility = new SizingUtility(descriptor.Target, double.PositiveInfinity);
                return true;
            }

            // Try a scale-table token first (e.g. w-4), then an arbitrary value (e.g. w-[100px]). The --container-* sizes
            // (w-md, max-w-7xl) are for widths only: Tailwind has no h-md or size-md.
            if (TryParseScaleOrArbitraryPixels(scaleToken, SpacingScale.TryGetPixels, static p => p >= 0, out var pixels) ||
                (isWidth && ThemeVariables.Current.Containers.TryGetValue(scaleToken, out pixels)))
            {
                utility = new SizingUtility(descriptor.Target, pixels);
                return true;
            }
        }

        return false;
    }

    private static bool TryParseBorderWidthUtility(string token, out SpacingUtility utility)
    {
        utility = default;

        if (token.Contains(':') || token.Contains('('))
        {
            return false;
        }

        foreach (var descriptor in BorderWidthUtilityDescriptors.All)
        {
            if (token.Equals(descriptor.Prefix, StringComparison.Ordinal))
            {
                utility = new SpacingUtility(SpacingTarget.BorderWidth, descriptor.Edge, 1.0);
                return true;
            }

            var valuedPrefix = descriptor.Prefix + "-";

            if (!token.StartsWith(valuedPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var scaleToken = token[valuedPrefix.Length..];

            if (scaleToken.Length == 0)
            {
                continue;
            }

            // Try a bare non-negative integer first (e.g. border-2 = 2px, unlike the spacing scale's
            // 4px-per-step multiplier), then an arbitrary value (e.g. border-[3px]).
            if (TryParseScaleOrArbitraryPixels(scaleToken, ClassNumber.TryParseWhole, static p => p >= 0, out var pixels))
            {
                utility = new SpacingUtility(SpacingTarget.BorderWidth, descriptor.Edge, pixels);
                return true;
            }
        }

        return false;
    }

    private static bool TryParseCornerRadiusUtility(string token, out CornerRadiusUtility utility)
    {
        utility = default;

        if (token.Contains(':') || token.Contains('('))
        {
            return false;
        }

        foreach (var descriptor in CornerRadiusUtilityDescriptors.All)
        {
            if (!token.StartsWith(descriptor.Prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var scaleToken = token[descriptor.Prefix.Length..];

            if (scaleToken.Length == 0)
            {
                return false;
            }

            // Try a scale-table token first (e.g. rounded-lg), then an arbitrary value (e.g. rounded-[6px]).
            if (TryParseScaleOrArbitraryPixels(scaleToken, CornerRadiusScale.TryGetPixels, static p => p >= 0, out var pixels))
            {
                utility = new CornerRadiusUtility(descriptor.Edge, pixels);
                return true;
            }

            if (TryParsePercentage(scaleToken, out var part) && part >= 0)
            {
                utility = new CornerRadiusUtility(descriptor.Edge, 0, part);
                return true;
            }
        }

        return false;
    }

    private static bool TryParseFontSizeUtility(string token, out FontSizeUtility utility)
    {
        utility = default;

        if (!token.StartsWith("text-", StringComparison.Ordinal) ||
            token.Contains(':') ||
            token.Contains('('))
        {
            return false;
        }

        var sizeToken = token["text-".Length..];

        if (sizeToken.Length == 0)
        {
            return false;
        }

        // text-<size>/<line-height> sets both (text-sm/6, text-lg/[28px], text-base/[1.5]). A size that is not a
        // font size (text-sky-500/50) is left for the color parser.
        var slash = sizeToken.LastIndexOf('/');

        // As in Tailwind, a color of the theme wins over a size with the same name (--color-base).
        if (ThemeVariables.Current.Colors.ContainsKey(slash > 0 ? sizeToken[..slash] : sizeToken))
        {
            return false;
        }

        if (sizeToken.EndsWith(InheritedModifier, StringComparison.Ordinal) &&
            TryParseFontSize(sizeToken[..^InheritedModifier.Length], out var size))
        {
            utility = new FontSizeUtility(size, TextMetricUtility.Inherit);
            return true;
        }

        if (slash > 0 &&
            TryParseFontSize(sizeToken[..slash], out size) &&
            TryParseLineHeightValue(sizeToken[(slash + 1)..], SpacingScale.TryGetStep, out var lineHeight))
        {
            utility = new FontSizeUtility(size, lineHeight);
            return true;
        }

        if (TryParseFontSize(sizeToken, out size))
        {
            // A named size brings its theme line height (text-sm is 14px on a 20px line); arbitrary sizes do not. It is a
            // multiple of the font size, which another class can set.
            utility = FontSizeScale.TryGetLineHeight(sizeToken, out var themeLineHeight)
                ? new FontSizeUtility(size, DefaultLineHeight: new TextMetricUtility(themeLineHeight / size.Value, true))
                : new FontSizeUtility(size);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses a size of the scale (lg), an arbitrary length ([14px]) or a part of the font size of the parent ([120%],
    /// [1.2em]).
    /// </summary>
    private static bool TryParseFontSize(string value, out TextMetricUtility size)
    {
        if (TryParsePercentage(value, out var part))
        {
            size = new TextMetricUtility(part, true);
            return part >= 0;
        }

        if (TryUnwrapArbitrary(value, out var content) &&
            content.EndsWith("em", StringComparison.OrdinalIgnoreCase) &&
            !content.EndsWith("rem", StringComparison.OrdinalIgnoreCase))
        {
            var isNumber = TryParseNumber(content[..^2], out var multiple);
            size = new TextMetricUtility(multiple, true);
            return isNumber;
        }

        var isSize = TryParseScaleOrArbitraryPixels(value, FontSizeScale.TryGetPixels, static p => p >= 0, out var pixels);
        size = new TextMetricUtility(pixels, false);
        return isSize;
    }

    // underline, overline and line-through combine; no-underline (reported as a null location) clears them all.
    private static bool TryParseTextDecorationUtility(string token, out TextDecorationLocation? location)
    {
        location = null;

        switch (token)
        {
            case "underline":
                location = TextDecorationLocation.Underline;
                return true;
            case "overline":
                location = TextDecorationLocation.Overline;
                return true;
            case "line-through":
                location = TextDecorationLocation.Strikethrough;
                return true;
            case "no-underline":
                return true;
            default:
                return false;
        }
    }

    // decoration-<n> / decoration-[<px>] set the line thickness, underline-offset-<n> the distance from the text;
    // decoration-auto and underline-offset-auto return to the font's recommended metrics (reported as NaN).
    private static bool TryParseDecorationMetricUtility(string token, out bool isThickness, out double? value)
    {
        isThickness = false;
        value = null;
        string rest;
        var isNegative = token.StartsWith("-underline-offset-", StringComparison.Ordinal);

        if (token.StartsWith("decoration-", StringComparison.Ordinal))
        {
            isThickness = true;
            rest = token["decoration-".Length..];
        }
        else if (isNegative || token.StartsWith("underline-offset-", StringComparison.Ordinal))
        {
            rest = token[(isNegative ? "-underline-offset-" : "underline-offset-").Length..];
        }
        else
        {
            return false;
        }

        if ((rest == "auto" && !isNegative) || (isThickness && rest == "from-font"))
        {
            value = null;
            return true;
        }

        // decoration-<number> and underline-offset-<number> are that many pixels.
        if (ClassNumber.TryParseWhole(rest, out int metric))
        {
            value = isNegative ? -metric : metric;
            return true;
        }

        // An offset can be negative, but with only one minus sign.
        if (rest.StartsWith('[') && TryParseArbitraryDouble(rest, out var arbitrary) &&
            (arbitrary >= 0 || (!isThickness && !isNegative)))
        {
            value = isNegative ? -arbitrary : arbitrary;
            return true;
        }

        return false;
    }

    /// <summary>
    /// A 0 without a unit where it is no length. After a minus sign Tailwind writes calc(0 * -1), which is only a number,
    /// and classes that also take a color read the 0 as one.
    /// </summary>
    [GeneratedRegex(
        @"\A(?:-(?!z-|order-|scale-)[a-z-]+-\[(?:[a-z-]+:)?-?(?:0+(?:\.0+)?|\.0+)\]|(?:text|decoration|ring|inset-ring|divide-x|divide-y)-\[-?(?:0+(?:\.0+)?|\.0+)\](?:/.+)?)\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex InvalidZero();

    /// <summary>
    /// One feature as in font-feature-settings of CSS: four characters in quotes, then on, off or a number.
    /// </summary>
    [GeneratedRegex(
        @"\A *(?:""(?<tag>[A-Za-z0-9]{4})""|'(?<tag>[A-Za-z0-9]{4})') *(?<value>on|off|[0-9]{1,9})? *\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex FontFeature();

    /// <summary>
    /// Parses "smcp","liga" 0 to the text that Avalonia reads: smcp=1, liga=0.
    /// </summary>
    private static bool TryParseFontFeatures(string value, out string features)
    {
        features = value;

        if (value == "normal")
        {
            return true;
        }

        var parts = value.Replace('_', ' ').Split(',').Select(static part => FontFeature().Match(part)).ToArray();
        features = string.Join(", ", parts.Select(static part => part.Groups["tag"].Value + "=" + part.Groups["value"].Value switch
        {
            "" or "on" => "1",
            "off" => "0",
            var number => number,
        }));
        return Array.TrueForAll(parts, static part => part.Success);
    }

    // font-variant-numeric utilities combine into one OpenType feature list; normal-nums resets it.
    private static bool TryParseNumericVariantUtility(string token, out string? feature)
    {
        if (TryStripPrefix(token, "font-features-", out var value) && TryUnwrapArbitrary(value, out var content))
        {
            var isValid = TryParseFontFeatures(content, out var features);
            feature = features;
            return isValid;
        }

        feature = token switch
        {
            "normal-nums" => null,
            "ordinal" => "ordn",
            "slashed-zero" => "zero",
            "lining-nums" => "lnum",
            "oldstyle-nums" => "onum",
            "proportional-nums" => "pnum",
            "tabular-nums" => "tnum",
            "diagonal-fractions" => "frac",
            "stacked-fractions" => "afrc",
            _ => null,
        };

        return feature is not null || token == "normal-nums";
    }

    private static bool TryParseLetterSpacingUtility(string token, out TextMetricUtility utility)
    {
        utility = default;

        var isNegative = token.StartsWith('-');

        if (!TryStripPrefix(isNegative ? token[1..] : token, "tracking-", out var value))
        {
            return false;
        }

        var sign = isNegative ? -1 : 1;
        double? em = value switch
        {
            "tighter" => -0.05,
            "tight" => -0.025,
            "normal" => 0,
            "wide" => 0.025,
            "wider" => 0.05,
            "widest" => 0.1,
            _ => null,
        };

        if (em is { } known)
        {
            utility = new TextMetricUtility(sign * known, true);
            return true;
        }

        if (TryParseArbitraryDouble(value, out var pixels) && (pixels >= 0 || !isNegative))
        {
            utility = new TextMetricUtility(sign * pixels, false);
            return true;
        }

        return false;
    }

    private static bool TryParseLineHeightUtility(string token, out TextMetricUtility utility)
    {
        utility = default;

        if (!token.StartsWith("leading-", StringComparison.Ordinal) || token.Contains(':'))
        {
            return false;
        }

        return TryParseLineHeightValue(token["leading-".Length..], SpacingScale.TryGetPixels, out utility);
    }

    /// <summary>
    /// The --leading-* variables of the default theme, and none, which is not one.
    /// </summary>
    private static double? FindNamedLineHeight(string name) => name switch
    {
        "none" => 1,
        "tight" => 1.25,
        "snug" => 1.375,
        "normal" => 1.5,
        "relaxed" => 1.625,
        "loose" => 2,
        _ => null,
    };

    // A line height value: a spacing-scale step (6 = 24px), an arbitrary length ([18px], [2rem]) or, as in CSS,
    // a unitless, em or percentage value that multiplies the font size ([1.5], [1.2em], [150%]). Only leading-* takes a --spacing-* variable.
    private static bool TryParseLineHeightValue(string value, ScalePixelLookup steps, out TextMetricUtility utility)
    {
        utility = default;

        if (FindNamedLineHeight(value) is { } known)
        {
            utility = new TextMetricUtility(known, true);
            return true;
        }

        if (TryUnwrapArbitrary(value, out var content))
        {
            var inner = content.Trim();

            if (inner == "normal")
            {
                // Avalonia has no number for the line height of the font itself.
                utility = new TextMetricUtility(double.NaN, false);
                return true;
            }

            var isEm = inner.EndsWith("em", StringComparison.Ordinal) && !inner.EndsWith("rem", StringComparison.Ordinal);
            var isPercentage = inner.EndsWith('%');
            var number = isEm ? inner[..^2] : isPercentage ? inner[..^1] : inner;

            if ((isEm || (number.Length > 0 && (char.IsDigit(number[^1]) || number[^1] == '.'))) &&
                number.Length > 0 && number[^1] != '.' &&
                double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var multiplier) &&
                double.IsFinite(multiplier))
            {
                utility = new TextMetricUtility(isPercentage ? multiplier / 100 : multiplier, true);
                return true;
            }
        }

        if (TryParseScaleOrArbitraryPixels(value, steps, static p => p >= 0, out var pixels))
        {
            utility = new TextMetricUtility(pixels, false);
            return true;
        }

        return false;
    }

    private static bool TryParseTextAlignUtility(string token, out TextAlignUtility utility)
    {
        TextAlignment? alignment = token switch
        {
            "text-left" => TextAlignment.Left,
            "text-center" => TextAlignment.Center,
            "text-right" => TextAlignment.Right,
            "text-justify" => TextAlignment.Justify,
            "text-start" => TextAlignment.Start,
            "text-end" => TextAlignment.End,
            _ => null,
        };

        utility = alignment is { } value ? new TextAlignUtility(value) : default;
        return alignment is not null;
    }

    private static bool TryParseOpacityUtility(string token, out double opacity)
    {
        opacity = default;

        if (!token.StartsWith("opacity-", StringComparison.Ordinal) ||
            token.Contains(':') ||
            token.Contains('('))
        {
            return false;
        }

        var valueToken = token["opacity-".Length..];

        // As in CSS, a value outside of 0 to 1 counts as the nearest one: opacity-150 is opaque.
        var isValid = TryParseAnyOpacity(valueToken, out opacity);
        opacity = Math.Clamp(opacity, 0, 1);
        return isValid;
    }

    private delegate bool ScalePixelLookup(string token, out double pixels);

    private static bool TryParseScaleOrArbitraryPixels(
        string token,
        ScalePixelLookup scaleLookup,
        Predicate<double>? isValid,
        out double pixels) =>
        (scaleLookup(token, out pixels) || TryParseArbitraryDouble(token, out pixels)) && (isValid is null || isValid(pixels));

    /// <summary>
    /// Takes the brackets off an arbitrary value: [1.5] becomes 1.5. Fails when a bracket is missing or nothing is
    /// between them.
    /// </summary>
    private static bool TryUnwrapArbitrary(string value, out string content)
    {
        var isArbitrary = value is ['[', _, .., ']'];
        content = isArbitrary ? value[1..^1] : string.Empty;
        return isArbitrary;
    }

    /// <summary>
    /// A length in em or another unit of the font inside brackets, or an address, which can contain something that looks like
    /// one.
    /// </summary>
    [GeneratedRegex(@"url\([^)]*\)|(?<=[\[(,_])(?<number>-?(\d+(\.\d+)?|\.\d+))(?<unit>em|ex|ch|ic|cap|lh)(?=[\]),_])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FontLength();

    /// <summary>
    /// Writes the lengths in em, ch and so on of an arbitrary value in pixels, so that every utility can use them: p-[2em]
    /// becomes p-[40px] with a font size of 20. A size is only looked up when there is such a length.
    /// </summary>
    /// <param name="utility">The class without its variants.</param>
    /// <param name="sizeOf">The size of 1em, 1ch and so on.</param>
    private static string ReplaceFontUnits(string utility, Func<string, double> sizeOf)
    {
        if (!utility.Contains('['))
        {
            return utility;
        }

        var result = FontLength().Replace(utility, match => match.Groups["number"] is { Success: true } number
            ? (double.Parse(number.Value, CultureInfo.InvariantCulture) * sizeOf(match.Groups["unit"].Value.ToLowerInvariant())).ToString("0.##########", CultureInfo.InvariantCulture) + "px"
            : match.Value);

        if (!CssMath.IsNeeded(result))
        {
            return result;
        }

        // The percentage of a line height is a part of the font size too.
        var hasPercentages = IsSizeOfText(result);
        return Calculate(result, unit => unit == "%" && !hasPercentages ? null : SizeOfFontUnit(unit, sizeOf));
    }

    /// <summary>
    /// Whether a class is a line height or can be a font size. The size of a text shadow is neither.
    /// </summary>
    private static bool IsSizeOfText(string utility) =>
        utility.StartsWith("leading-", StringComparison.Ordinal) ||
        (utility.StartsWith("text-", StringComparison.Ordinal) && !utility.StartsWith("text-shadow-", StringComparison.Ordinal));

    /// <summary>
    /// The size of 1em, 1ch and so on, or of 1% of the font size. Null for a unit that has nothing to do with the font.
    /// </summary>
    private static double? SizeOfFontUnit(string unit, Func<string, double> sizeOf) =>
        unit == "%" ? sizeOf("em") / 100 : CssMath.IsPartOfFont(unit) ? sizeOf(unit) : null;

    /// <summary>
    /// Whether a class has a length in a unit of the font other than em.
    /// </summary>
    private static bool HasFontUnit(string utility) =>
        utility.Contains('[') && FontLength().Matches(utility).Any(static match => match.Groups["unit"] is { Success: true } unit && !unit.Value.Equals("em", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Parses the width of a screen or a container in brackets, where em is the font size that the user chose.
    /// </summary>
    private static bool TryParseWidth(string token, out double pixels) =>
        TryParseArbitraryDouble(CssMath.Fold(CssMath.AddSpaces(token), CssMath.UsualFontSize), out pixels);

    /// <summary>
    /// Parses a length in brackets to pixels. As in CSS, only 0 can be without a unit: [120] is not a length.
    /// </summary>
    private static bool TryParseArbitraryDouble(string token, out double value)
    {
        value = default;

        // Must be enclosed in square brackets
        if (!token.StartsWith('[') || !token.EndsWith(']'))
        {
            return false;
        }

        var contentWithUnit = token[1..^1].Trim();

        if (contentWithUnit.Length == 0)
        {
            return false;
        }

        // Extract numeric and unit parts
        var index = 0;
        var hasDecimal = false;

        if (contentWithUnit[index] == '-')
        {
            index++;
        }

        var digitStart = index;

        while (index < contentWithUnit.Length)
        {
            var ch = contentWithUnit[index];

            if (char.IsDigit(ch))
            {
                index++;
            }
            else if (ch == '.' && !hasDecimal)
            {
                hasDecimal = true;
                index++;
            }
            else
            {
                break;
            }
        }

        if (index == digitStart)
        {
            return false;
        }

        var numericPart = contentWithUnit[..index];

        // CSS numbers need a digit after the decimal point: "1." is malformed even though double.TryParse accepts it.
        if (numericPart[^1] == '.')
        {
            return false;
        }

        var unitPart = contentWithUnit[index..].Trim().ToLowerInvariant();

        if (!double.TryParse(numericPart, NumberStyles.Float, CultureInfo.InvariantCulture, out var numericValue))
        {
            return false;
        }

        // Convert based on unit; "rem"/"em" scale to pixels. Only the em of a breakpoint comes here, which CSS
        // takes from the browser. ReplaceEm has turned the others into pixels.
        double? converted = unitPart switch
        {
            "px" => numericValue,
            "" when numericValue == 0 => 0,
            "rem" or "em" => numericValue * 16.0, // 1rem/1em = 16px
            _ => null, // e.g. "%" - utilities that take a percentage look for it before
        };

        if (converted is not { } convertedValue || !double.IsFinite(convertedValue))
        {
            return false;
        }

        value = convertedValue;
        return true;
    }
}
