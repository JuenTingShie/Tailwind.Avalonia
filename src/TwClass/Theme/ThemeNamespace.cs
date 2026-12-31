namespace TwClass.Theme;

/// <summary>
/// The variables with one start, which make classes or variants. The build check and the Visual Studio extension compile this
/// file too. The VS Code extension has the same table in themeVariables.ts.
/// </summary>
/// <param name="Prefix">The start of the names, or the whole name.</param>
/// <param name="Kind">What a value has to be, for messages.</param>
/// <param name="Root">A class that takes the same values as a variable. Null when only a length is right.</param>
/// <param name="Hint">What the class needs before a variable in parentheses to take them.</param>
internal sealed record ThemeNamespace(string Prefix, string Kind, string? Root, string Hint = "")
{
    public const string Breakpoint = "--breakpoint-";
    public const string Container = "--container-";
    public const string Color = "--color-";
    public const string Spacing = "--spacing-";
    public const string SpacingUnit = "--spacing";
    public const string Radius = "--radius-";
    public const string Blur = "--blur-";
    public const string Perspective = "--perspective-";
    public const string Aspect = "--aspect-";
    public const string Ease = "--ease-";
    public const string Text = "--text-";
    public const string Font = "--font-";
    public const string FontWeight = "--font-weight-";
    public const string Tracking = "--tracking-";
    public const string Leading = "--leading-";
    public const string Shadow = "--shadow-";
    public const string InsetShadow = "--inset-shadow-";
    public const string DropShadow = "--drop-shadow-";
    public const string TextShadow = "--text-shadow-";
    public const string Animate = "--animate-";
    public const string DefaultRingWidth = "--default-ring-width";
    public const string DefaultRingColor = "--default-ring-color";
    public const string TransitionDuration = "--default-transition-duration";
    public const string TransitionEasing = "--default-transition-timing-function";

    /// <summary>
    /// The ends of the variables that belong to a font size: --text-huge--line-height.
    /// </summary>
    public const string LineHeightPart = "--line-height";
    public const string LetterSpacingPart = "--letter-spacing";
    public const string FontWeightPart = "--font-weight";

    /// <summary>
    /// The ends of the variables that belong to a font: --font-display--font-feature-settings.
    /// </summary>
    public const string FeaturesPart = "--font-feature-settings";
    public const string VariationsPart = "--font-variation-settings";

    private const string Length = "a length";

    /// <summary>
    /// Every namespace that the theme of an app can change.
    /// </summary>
    public static readonly ThemeNamespace[] All =
    [
        new(SpacingUnit, Length, "translate"), new(Breakpoint, Length, null), new(Color, "a color", "bg"), new(Container, Length, "w"),
        new(Spacing, Length, "m"), new(Radius, Length, "rounded"), new(Blur, Length, "blur"), new(Perspective, Length, "perspective"),
        new(Aspect, "a ratio", "aspect"), new(Ease, "an easing", "ease"), new(TransitionDuration, "a time", "duration"),
        new(TransitionEasing, "an easing", "ease"), new(Text, Length, "text", "length"), new(FontWeight, "a font weight", "font"),
        new(Font, "a list of fonts", "font", "family-name"), new(Tracking, Length, "tracking"), new(Leading, "a line height", "leading"),
        new(Shadow, "a shadow", "shadow"), new(InsetShadow, "a shadow", "inset-shadow"), new(DropShadow, "a single shadow without inset and spread", "drop-shadow"),
        new(TextShadow, "a shadow without inset and spread", "text-shadow"), new(DefaultRingWidth, Length, "ring", "length"),
        new(DefaultRingColor, "a color", "ring", "color"), new(Animate, "an animation", "animate"),
    ];

    /// <summary>
    /// The variables that belong to another one, by their end.
    /// </summary>
    private static readonly ThemeNamespace[] Parts =
    [
        new(Text, "a line height", "leading") { Suffix = LineHeightPart }, new(Text, Length, "tracking") { Suffix = LetterSpacingPart },
        new(Text, "a font weight", "font") { Suffix = FontWeightPart }, new(Font, "a list of font features", "font-features") { Suffix = FeaturesPart },
        new(Font, "a list of font variations", null) { Suffix = VariationsPart },
    ];

    /// <summary>
    /// The variables that start like those of a namespace, but are for other classes in Tailwind.
    /// </summary>
    private static readonly string[] Others =
    [
        "--font-weight", "--font-size", "--text-color", "--text-decoration-color", "--text-decoration-thickness", "--text-indent", "--text-shadow",
        "--text-underline-offset", "--inset-shadow", "--inset-ring",
    ];

    /// <summary>
    /// Tailwind's other namespaces. Classes can read their variables, but the theme of the application cannot change them yet.
    /// </summary>
    private static readonly string[] Unsupported =
    [
        "--text-color-", "--text-decoration-color-", "--text-decoration-thickness-", "--text-indent-", "--text-underline-offset-", "--default-",
    ];

    /// <summary>
    /// The end of the names, for a variable that belongs to another one.
    /// </summary>
    public string Suffix { get; private init; } = string.Empty;

    /// <summary>
    /// What a value has to be. Null when only a length is right.
    /// </summary>
    public VariableUse? Use => Suffix == VariationsPart ? VariableUses.FontVariations : Root is null ? null : VariableUses.Find(Root, Hint);

    /// <summary>
    /// Whether this is one variable and not the start of several.
    /// </summary>
    public bool IsSingle => !Prefix.EndsWith("-", StringComparison.Ordinal);

    public bool IsLength => Kind == Length;

    /// <summary>
    /// Whether the variables are for a box-shadow, a text-shadow or a drop-shadow().
    /// </summary>
    public bool IsShadow => Prefix is Shadow or InsetShadow or DropShadow or TextShadow;

    /// <summary>
    /// Finds the namespace of a variable, or null for a name without classes.
    /// </summary>
    public static ThemeNamespace? Find(string name)
    {
        var found = Array.Find(All, item => item.IsSingle ? name == item.Prefix : name.StartsWith(item.Prefix, StringComparison.Ordinal) && !IsForOthers(name, item.Prefix));
        var end = found is { IsSingle: false } ? name.IndexOf("--", found.Prefix.Length, StringComparison.Ordinal) : -1;
        return end < 0 ? found : Array.Find(Parts, part => part.Prefix == found!.Prefix && part.Suffix == name[end..]) ?? found;
    }

    /// <summary>
    /// What the variables can be that belong to a font size or a font: the line height of --text-huge--line-height.
    /// </summary>
    public static IEnumerable<ThemeNamespace> PartsOf(string variable) =>
        Find(variable) is { Suffix.Length: 0 } found ? Parts.Where(part => part.Prefix == found.Prefix) : [];

    /// <summary>
    /// Whether name-*: initial leaves a variable alone that starts with the name. As in Tailwind, --text-* is not for the
    /// --text-shadow-* variables.
    /// </summary>
    public static bool IsForOthers(string name, string prefix) =>
        prefix is Text or Font or "--inset-" &&
        Array.Exists(Others, other => other.StartsWith(prefix, StringComparison.Ordinal) && name.StartsWith(other, StringComparison.Ordinal) && (name.Length == other.Length || name[other.Length] == '-'));

    /// <summary>
    /// Whether Tailwind has classes for the variable that the theme cannot change yet.
    /// </summary>
    public static bool IsUnsupported(string name) =>
        // These take away the default values of transition and ring.
        name is not ("--default-*" or "--default-transition-*" or "--default-ring-*") && Find(name) is null &&
        Array.Exists(Unsupported, start => name.StartsWith(start, StringComparison.Ordinal));
}
