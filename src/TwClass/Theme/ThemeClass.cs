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
    // The classes that take a --spacing-* variable or a step of --spacing. As in Tailwind, widths take a --container-* one too.
    private static readonly HashSet<string> SpacingRoots = new(
        ("p px py ps pe pbs pbe pt pr pb pl m mx my ms me mbs mbe mt mr mb ml space-x space-y gap gap-x gap-y " +
            "scroll-p scroll-px scroll-py scroll-ps scroll-pe scroll-pbs scroll-pbe scroll-pt scroll-pr scroll-pb scroll-pl " +
            "scroll-m scroll-mx scroll-my scroll-ms scroll-me scroll-mbs scroll-mbe scroll-mt scroll-mr scroll-mb scroll-ml " +
            "w h size inline block min-w min-h min-inline min-block max-w max-h max-inline max-block basis " +
            "inset inset-x inset-y inset-s inset-e inset-bs inset-be top right bottom left " +
            "indent leading translate translate-x translate-y translate-z").Split(' '),
        StringComparer.Ordinal);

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

            foreach (var (prefix, hint) in NamespacesOf(root))
            {
                if ((!isColor || prefix == ThemeNamespace.Color) && theme.FindName(prefix, value) is { } variable)
                {
                    return new ThemeClass(root, isNegative, variable, hint, null);
                }
            }

            if (!isColor && TakesSteps(root) && IsStep(value, out var steps) && (!isNegative || VariableUses.HasNegative(root)))
            {
                return new ThemeClass(root, isNegative, ThemeNamespace.SpacingUnit, string.Empty, isNegative ? -steps : steps);
            }
        }

        return null;
    }

    /// <summary>
    /// Describes a class with a value that an app set: "ratio=4 / 3" for aspect-photo. Null for a color, and for a size or a
    /// radius in pixels, which change a property. For the editors and the class list tool.
    /// </summary>
    public string? Describe(ThemeVariables theme)
    {
        if (Steps == 0 || !theme.IsChanged(Variable) || !theme.TryGetValue(Variable, out var value, out _) || (IsInPixels(value) && !IsOnlyText(Variable)))
        {
            return null;
        }

        var text = Steps is { } steps ? Multiply(Use, value, steps)?.Text
            : !IsNegative ? value.Text
            : value.Text.StartsWith('-') ? value.Text[1..]
            : "-" + value.Text;
        return $"{Use.Purpose["the ".Length..]}={text}";

        static bool IsInPixels(CssValue value) => value.Type == CssTypes.Length && value.Text.EndsWith("px", StringComparison.Ordinal);

        // Avalonia writes the radius of a blur in another way, and has no property for a perspective.
        static bool IsOnlyText(string name) =>
            name.StartsWith(ThemeNamespace.Blur, StringComparison.Ordinal) || name.StartsWith(ThemeNamespace.Perspective, StringComparison.Ordinal);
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
            yield return (ThemeNamespace.Color, "color:");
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
