using System.Globalization;

namespace TwClass.Theme;

/// <summary>
/// A class that gets its value from the theme by name.
/// </summary>
/// <param name="Root">The start of the class, without its last dash and without a minus sign.</param>
/// <param name="IsNegative">Whether it has a minus sign in front.</param>
/// <param name="Variable">The variable, or --spacing for a step.</param>
/// <param name="Hint">What the class needs before a variable in parentheses, such as color:.</param>
/// <param name="Steps">How many times --spacing the value is. Null for the other variables.</param>
internal readonly record struct ThemeClass(string Root, bool IsNegative, string Variable, string Hint, double? Steps)
{
    /// <summary>
    /// How many places <see cref="FindOrder"/> has for one line of class-order.txt: Tailwind puts classes with more properties
    /// first.
    /// </summary>
    public const int PlacesPerLine = 8;

    /// <summary>
    /// The place of every class that the file is about.
    /// </summary>
    public const int UsualPlace = 3;

    // The classes that take a --spacing-* variable or a step of --spacing. As in Tailwind, widths take a --container-* one too.
    private static readonly HashSet<string> SpacingRoots = new(
        ("p px py ps pe pbs pbe pt pr pb pl m mx my ms me mbs mbe mt mr mb ml space-x space-y gap gap-x gap-y " +
            "scroll-p scroll-px scroll-py scroll-ps scroll-pe scroll-pbs scroll-pbe scroll-pt scroll-pr scroll-pb scroll-pl " +
            "scroll-m scroll-mx scroll-my scroll-ms scroll-me scroll-mbs scroll-mbe scroll-mt scroll-mr scroll-mb scroll-ml " +
            "w h size inline block min-w min-h min-inline min-block max-w max-h max-inline max-block basis " +
            "inset inset-x inset-y inset-s inset-e inset-bs inset-be top right bottom left " +
            "indent leading translate translate-x translate-y translate-z").Split(' '),
        StringComparer.Ordinal);

    // The classes that share their start with the font sizes. They come before a size with the same name.
    private static readonly HashSet<string> OtherTextNames = new(
        "left center right justify start end wrap nowrap balance pretty ellipsis clip current inherit transparent".Split(' '), StringComparer.Ordinal);

    private static readonly HashSet<string> WidthRoots = new(
        "w min-w max-w inline min-inline max-inline basis".Split(' '), StringComparer.Ordinal);

    /// <summary>
    /// What the class can have as its value.
    /// </summary>
    public VariableUse Use => VariableUses.Find(Root, Hint.TrimEnd(':'))!;

    /// <summary>
    /// Finds the variable of a class without modifier, or null when it has none: --radius-card for rounded-card.
    /// </summary>
    public static ThemeClass? Find(string name, ThemeVariables theme, bool isColor = false)
    {
        if (name.AsSpan().IndexOfAny('[', '(') >= 0)
        {
            return null;
        }

        if (name == "ring" && !isColor && theme.Contains(ThemeNamespace.DefaultRingWidth))
        {
            return new ThemeClass(name, false, ThemeNamespace.DefaultRingWidth, "length:", null);
        }

        var isNegative = name.StartsWith('-');
        name = isNegative ? name[1..] : name;

        // As in Tailwind, the longest start counts: rounded-t-card is rounded-t with card.
        for (var dash = name.LastIndexOf('-'); dash > 0; dash = name.LastIndexOf('-', dash - 1))
        {
            var (root, value) = (name[..dash], name[(dash + 1)..]);

            if (value.Length == 0)
            {
                continue;
            }

            ThemeClass? removedShadow = null;

            foreach (var (prefix, hint) in NamespacesOf(root))
            {
                var isShadow = hint.Length == 0 && VariableUses.Find(root, hint) is { Accepts: CssTypes.Shadow };

                if ((isColor && !isShadow && prefix != ThemeNamespace.Color) || (prefix == ThemeNamespace.Text && OtherTextNames.Contains(value)) ||
                    (isShadow && (isNegative || value is "none" or "inherit")) || theme.FindName(prefix, value) is not { } variable)
                {
                    continue;
                }

                var found = new ThemeClass(root, isNegative, variable, hint, null);

                // Without its shadow, the name can still be a color.
                if (!isShadow || !theme.IsRemoved(variable))
                {
                    return found;
                }

                removedShadow = found;
            }

            if (removedShadow is not null)
            {
                return removedShadow;
            }

            if (!isColor && TakesSteps(root) && IsStep(value, out var steps) && (!isNegative || VariableUses.HasNegative(root)))
            {
                return new ThemeClass(root, isNegative, ThemeNamespace.SpacingUnit, string.Empty, isNegative ? -steps : steps);
            }
        }

        return null;
    }

    /// <summary>
    /// Whether the theme changes the variable of the class, or one that belongs to it.
    /// </summary>
    public bool IsChanged(ThemeVariables theme)
    {
        var variable = Variable;
        return theme.IsChanged(variable) ||
            (theme.ChangesText && ThemeNamespace.PartsOf(variable).Any(part => theme.IsChanged(variable + part.Suffix) || theme.IsRemoved(variable + part.Suffix)));
    }

    /// <summary>
    /// Whether this is a color with the name of a shadow that the theme has taken away. The library would take the class for
    /// the shadow.
    /// </summary>
    public bool IsColorInsteadOfRemoved(ThemeVariables theme) =>
        Hint == "color:" && theme.ChangesShadows && theme.IsRemoved($"--{Root}-{Variable[ThemeNamespace.Color.Length..]}");

    /// <summary>
    /// Finds how Tailwind sorts a font, a font size or a shadow and which CSS properties it sets. For the first two, both
    /// follow from the variables that belong to it. A shadow can have the name of a color. Null for every other class.
    /// </summary>
    /// <param name="utility">The class without variants.</param>
    /// <param name="slash">The position of the slash of its modifier, or -1.</param>
    /// <param name="theme">The theme of the app.</param>
    /// <returns>
    /// A class with the same first property, the place among those, and the properties. <see cref="UsualPlace"/> is the one
    /// without other variables than in the default theme.
    /// </returns>
    public static (string Like, int Place, string[] Properties)? FindOrder(string utility, int slash, ThemeVariables theme)
    {
        if (theme.ChangesShadows && utility.Contains("shadow-", StringComparison.Ordinal))
        {
            return Find(slash < 0 ? utility : utility[..slash], theme, isColor: slash >= 0) is { Use.Accepts: CssTypes.Shadow, Root: var root }
                ? FindShadowOrder(root, slash >= 0)
                : null;
        }

        if (!(utility.StartsWith("text-", StringComparison.Ordinal) || utility.StartsWith("font-", StringComparison.Ordinal)) ||
            Find(slash < 0 ? utility : utility[..slash], theme) is not { Hint: "length:" or "family-name:" } found)
        {
            return null;
        }

        // As in Tailwind, the variables that belong to a size do not count with a line height after a slash.
        var parts = slash < 0 ? ThemeNamespace.PartsOf(found.Variable).Select(static part => part.Suffix).Where(part => theme.Contains(found.Variable + part)).ToArray() : [];
        var properties = parts.Select(static part => part["--".Length..]);

        if (found.Hint == "family-name:")
        {
            return ("font-sans", UsualPlace - (parts.Contains(ThemeNamespace.FeaturesPart) ? 2 : 0) - (parts.Contains(ThemeNamespace.VariationsPart) ? 1 : 0), ["font-family", .. properties]);
        }

        if (slash >= 0)
        {
            return ("text-sm", UsualPlace, ["font-size", "line-height"]);
        }

        // The properties come in this order: the size, the line height, the weight and the letter spacing.
        var place = (parts.Contains(ThemeNamespace.LineHeightPart) ? 0 : 4) + (parts.Contains(ThemeNamespace.FontWeightPart) ? 0 : 2) + (parts.Contains(ThemeNamespace.LetterSpacingPart) ? 0 : 1);
        return place == 7 ? ("text-[0]", UsualPlace, ["font-size"]) : ("text-sm", place, ["font-size", .. properties]);
    }

    private static (string Like, int Place, string[] Properties) FindShadowOrder(string root, bool hasOpacity)
    {
        string[] opacity = hasOpacity ? [$"--tw-{root}-alpha"] : [];
        string[] properties = root switch
        {
            "text-shadow" => [.. opacity, "text-shadow"],
            "drop-shadow" => ["--tw-drop-shadow", .. opacity, "--tw-drop-shadow-size", "filter"],
            _ => [$"--tw-{root}", .. opacity, "box-shadow"],
        };

        // Without an opacity, Tailwind puts the shadows of a text at the place of their colors.
        return (hasOpacity ? root + "-sm/" : root == "text-shadow" ? "text-shadow-*" : root + "-sm", UsualPlace, properties);
    }

    /// <summary>
    /// Describes a class with a value that an app set: "ratio=4 / 3" for aspect-photo. Null for a color, and for a size or a
    /// radius in pixels, which change a property. For the editors and the class list tool.
    /// </summary>
    public string? Describe(ThemeVariables theme)
    {
        if (Steps == 0 || !IsChanged(theme) || !theme.TryGetValue(Variable, out var value, out _) || (IsInPixels(value) && !IsOnlyText(Variable)))
        {
            return null;
        }

        var text = Steps is { } steps ? Multiply(Use, value, steps)?.Text
            : !IsNegative ? value.Text
            : value.Text.StartsWith('-') ? value.Text[1..]
            : "-" + value.Text;
        var variable = Variable;
        var parts = ThemeNamespace.PartsOf(variable)
            .Where(part => theme.Contains(variable + part.Suffix) && !theme.IsWrong(variable + part.Suffix))
            .Select(part => DescribeValue(part.Use!, theme.TryGetValue(variable + part.Suffix, out var other, out _) ? other.Text : null));
        return string.Join("; ", parts.Prepend(DescribeValue(Use, text)));

        static string DescribeValue(VariableUse use, string? text) => $"{use.Purpose["the ".Length..]}={text}";

        static bool IsInPixels(CssValue value) => value.Type == CssTypes.Length && value.Text.EndsWith("px", StringComparison.Ordinal);

        // Avalonia writes the radius of a blur in another way, and has no property for a perspective. A class for text can set
        // several properties.
        static bool IsOnlyText(string name) => ThemeNamespace.Find(name)?.Prefix is
            ThemeNamespace.Blur or ThemeNamespace.Perspective or ThemeNamespace.Text or ThemeNamespace.Tracking or ThemeNamespace.Leading;
    }

    /// <summary>
    /// The value of a class that is a number of times --spacing, or null when CSS does not allow it.
    /// </summary>
    public static CssValue? Multiply(VariableUse use, CssValue unit, double steps) =>
        Multiply(unit, steps) is not { } length ? null
            : (length.Type & (use.Accepts | use.Unsupported)) != 0 ? length
            // CSS takes 0 for the result of a calculation that is too small.
            : (length.Type & (CssTypes.NegativeLength | CssTypes.NegativePercentage)) != 0 ? CssValue.Read("0px")
            : null;

    private static CssValue? Multiply(CssValue unit, double steps)
    {
        // Lengths have other units too, which the library does not know.
        var end = unit.Text.TrimEnd('%', 'e', 'm', 'p', 'x', 'r').Length;

        if ((unit.Type & (CssTypes.AnyLength | CssTypes.AnyPercentage)) == 0 ||
            !double.TryParse(unit.Text[..end], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }

        number *= steps;
        return CssValue.Read(number.ToString("0.##########", CultureInfo.InvariantCulture) + unit.Text[end..]);
    }

    public static bool IsStep(string value, out double steps)
    {
        steps = default;
        return value[0] is >= '0' and <= '9' && value[^1] is >= '0' and <= '9' &&
            double.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out steps) &&
            double.IsFinite(steps) && steps * 4 == Math.Floor(steps * 4);
    }

    private static IEnumerable<(string Prefix, string Hint)> NamespacesOf(string root)
    {
        if (VariableUses.Find(root, "color") is { Accepts: CssTypes.Color })
        {
            // As in Tailwind, a shadow comes before a color with the same name.
            if (VariableUses.Find(root, string.Empty) is { Accepts: CssTypes.Shadow })
            {
                yield return ($"--{root}-", string.Empty);
            }

            yield return (ThemeNamespace.Color, "color:");

            if (root == "text")
            {
                yield return (ThemeNamespace.Text, "length:");
            }
        }
        else if (root == "font")
        {
            yield return (ThemeNamespace.Font, "family-name:");
            yield return (ThemeNamespace.FontWeight, string.Empty);
        }
        else if (root == "tracking")
        {
            yield return (ThemeNamespace.Tracking, string.Empty);
        }
        else if (root == "leading")
        {
            yield return (ThemeNamespace.Leading, string.Empty);
            yield return (ThemeNamespace.Spacing, string.Empty);
        }
        else if (SpacingRoots.Contains(root))
        {
            yield return (ThemeNamespace.Spacing, string.Empty);

            if (WidthRoots.Contains(root))
            {
                yield return (ThemeNamespace.Container, string.Empty);
            }
        }
        else if ((root == "rounded" || root.StartsWith("rounded-", StringComparison.Ordinal)) && VariableUses.Find(root, string.Empty) is not null)
        {
            yield return (ThemeNamespace.Radius, string.Empty);
        }
        else if (root is "blur" or "backdrop-blur")
        {
            yield return (ThemeNamespace.Blur, string.Empty);
        }
        else if (root is "perspective" or "aspect" or "ease")
        {
            yield return ($"--{root}-", string.Empty);
        }
    }

    private static bool TakesSteps(string root) => SpacingRoots.Contains(root) ||
        (root.StartsWith("mask-", StringComparison.Ordinal) && !root.StartsWith("mask-conic", StringComparison.Ordinal) &&
            (root.EndsWith("-from", StringComparison.Ordinal) || root.EndsWith("-to", StringComparison.Ordinal)));
}
