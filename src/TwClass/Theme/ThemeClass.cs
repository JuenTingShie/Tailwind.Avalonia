using System.Globalization;
using TwClass.Core;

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

    // The names that are other classes, by the start that they share. Tailwind would write both into one rule when the theme has
    // such a name too: border-solid with a --border-width-solid.
    public static readonly IReadOnlyDictionary<string, HashSet<string>> OtherNames = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
    {
        ["text"] = NamesOf("left center right justify start end wrap nowrap balance pretty ellipsis clip"),
        ["bg"] = NamesOf(
            "auto cover contain fixed local scroll repeat no-repeat repeat-x repeat-y repeat-round repeat-space center top right bottom left " +
            "top-left top-right bottom-left bottom-right left-top left-bottom right-top right-bottom"),
        ["border"] = NamesOf("solid dashed dotted double hidden none collapse separate"),
        ["divide"] = NamesOf("solid dashed dotted double none"),
        ["outline"] = NamesOf("solid dashed dotted double none hidden"),
        ["decoration"] = NamesOf("solid dashed dotted double wavy"),
        ["object"] = NamesOf("contain cover fill none scale-down"),
        ["ring"] = NamesOf("inset"),
        ["transition"] = NamesOf("normal discrete"),
    };

    private static readonly Dictionary<string, (string Prefix, string Hint)[]> Namespaces = VariableUses.Known.Keys
        .Where(static name => !name.Contains(':'))
        .ToDictionary(static root => root, static root => ThemeNamespace.All.Where(item => item.IsFor(root)).Select(item => (item.Prefix, item.HintFor(root))).ToArray(), StringComparer.Ordinal);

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

        if (!isColor && FindDefaultWidth(name) is { } width && theme.Contains(width))
        {
            return new ThemeClass(name, false, width, name.StartsWith("divide", StringComparison.Ordinal) ? string.Empty : "length:", null);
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

                if ((isColor && !isShadow && hint != "color:") || (!isShadow && IsOtherName(root, value)) || (isShadow && (isNegative || value is "none" or "inherit")) ||
                    theme.FindName(prefix, value) is not { } variable)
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
        Hint == "color:" && theme.ChangesShadows && Variable.StartsWith(ThemeNamespace.Color, StringComparison.Ordinal) && theme.IsRemoved($"--{Root}-{Variable[ThemeNamespace.Color.Length..]}");

    /// <summary>
    /// Finds how Tailwind sorts a class with a name of the theme and which CSS properties it sets, where the name does not say
    /// so. For a font and a font size, both follow from the variables that belong to it. A shadow or a width can have the name
    /// of a color. Null for every other class.
    /// </summary>
    /// <param name="utility">The class without variants.</param>
    /// <param name="slash">The position of the slash of its modifier, or -1.</param>
    /// <param name="theme">The theme of the app.</param>
    /// <returns>
    /// A class with the same first property, the place among those, and the properties, or null for those of the other class.
    /// <see cref="UsualPlace"/> is the one without other variables than in the default theme.
    /// </returns>
    public static (string Like, int Place, string[]? Properties)? FindOrder(string utility, int slash, ThemeVariables theme)
    {
        if (theme.HasOtherNamespaces && Find(slash < 0 ? utility : utility[..slash], theme, isColor: slash >= 0) is { } other &&
            ThemeNamespace.Find(other.Variable) is { IsOther: true })
        {
            // A variable in parentheses with the same hint has the same place, but some without a hint have one of their own.
            return other.Hint == "color:" ? ($"{other.Root}-red-500{(slash < 0 ? string.Empty : "/50")}", UsualPlace, null)
                : other.Hint.Length > 0 || other.Root == "cursor" ? ($"{other.Root}-({other.Hint}{other.Variable})", UsualPlace, null)
                : ($"{other.Root}-{other.Variable}", UsualPlace, null);
        }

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
        if (Steps == 0 || !IsChanged(theme) || !theme.TryGetValue(Variable, out var value, out _) || (IsInPixels(value) && !IsOnlyText(Variable)) || IsKnownColor(value))
        {
            return null;
        }

        var text = Steps is { } steps ? Multiply(Use, value, steps)?.Text
            : !IsNegative ? Use.Settle(value).Text
            : Use.Settle(value.Negate()).Text;
        var variable = Variable;
        var parts = ThemeNamespace.PartsOf(variable)
            .Where(part => theme.Contains(variable + part.Suffix) && !theme.IsWrong(variable + part.Suffix))
            .Select(part => DescribeValue(part.Use!, theme.TryGetValue(variable + part.Suffix, out var other, out _) ? other.Text : null));
        return string.Join("; ", parts.Prepend(DescribeValue(Use, text)));

        static string DescribeValue(VariableUse use, string? text) => $"{use.Purpose["the ".Length..]}={text}";

        static bool IsInPixels(CssValue value) => value.Type == CssTypes.Length && value.Text.EndsWith("px", StringComparison.Ordinal);

        // The property shows it, except for the color of the text.
        static bool IsKnownColor(CssValue value) => value.Type == CssTypes.Color && !value.Text.Equals("currentcolor", StringComparison.OrdinalIgnoreCase);

        // Avalonia writes the radius of a blur in another way, and has no property for a perspective. A class for text can set
        // several properties, and the other namespaces have classes of every kind.
        static bool IsOnlyText(string name) => ThemeNamespace.Find(name) is { IsOther: true } or
        { Prefix: ThemeNamespace.DefaultBorderWidth or ThemeNamespace.DefaultOutlineWidth or ThemeNamespace.Blur or ThemeNamespace.Perspective or ThemeNamespace.Text or ThemeNamespace.Tracking or ThemeNamespace.Leading };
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
        if (CssMath.IsWhole(unit.Text))
        {
            return CssValue.Read($"calc({unit.Text} * {CssMath.Write(steps)})");
        }

        var end = unit.Text.Length;

        while (end > 0 && unit.Text[end - 1] is '%' or (>= 'a' and <= 'z'))
        {
            end--;
        }

        if ((unit.Type & (CssTypes.AnyLength | CssTypes.AnyPercentage)) == 0 ||
            !double.TryParse(unit.Text[..end], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number))
        {
            return null;
        }

        number *= steps;
        return CssValue.Read(number.ToString("0.##########", CultureInfo.InvariantCulture) + unit.Text[end..]);
    }

    public static bool IsStep(string value, out double steps) => ClassNumber.TryParseQuarters(value, out steps);

    /// <summary>
    /// Finds the variable with the width of a class that has none in its name: border, divide-x, outline and ring.
    /// </summary>
    public static string? FindDefaultWidth(string name) =>
        name == "ring" ? ThemeNamespace.DefaultRingWidth
        : name == "outline" ? ThemeNamespace.DefaultOutlineWidth
        : name is "divide-x" or "divide-y" || VariableUses.IsBorder(name) ? ThemeNamespace.DefaultBorderWidth
        : null;

    /// <summary>
    /// The namespaces whose variables a class can have by name, with the hint for a variable in parentheses. The first one counts.
    /// </summary>
    /// <param name="root">The start of the class, without its last dash and without a minus sign.</param>
    public static IReadOnlyList<(string Prefix, string Hint)> NamespacesOf(string root) => Namespaces.TryGetValue(root, out var found) ? found : [];

    /// <summary>
    /// Whether a name is another class, which counts before one of the theme: border-solid is no width.
    /// </summary>
    public static bool IsOtherName(string root, string value) =>
        (value is "current" or "inherit" or "transparent" && VariableUses.Find(root, "color") is { Accepts: CssTypes.Color }) ||
        (OtherNames.TryGetValue(root, out var names) && names.Contains(value));

    private static HashSet<string> NamesOf(string names) => new(names.Split(' '), StringComparer.Ordinal);

    private static bool TakesSteps(string root) => NamespacesOf(root).Any(static item => item.Prefix == ThemeNamespace.Spacing) ||
        (root.StartsWith("mask-", StringComparison.Ordinal) && !root.StartsWith("mask-conic", StringComparison.Ordinal) &&
            (root.EndsWith("-from", StringComparison.Ordinal) || root.EndsWith("-to", StringComparison.Ordinal)));
}
