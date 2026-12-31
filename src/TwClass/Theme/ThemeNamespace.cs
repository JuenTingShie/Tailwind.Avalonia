namespace TwClass.Theme;

/// <summary>
/// The variables with one start, which make classes or variants. The build check and the Visual Studio extension compile this
/// file too. The VS Code extension has the same table in themeVariables.ts.
/// </summary>
/// <param name="Prefix">The start of the names, or the whole name.</param>
/// <param name="Kind">What a value has to be, for messages.</param>
/// <param name="Root">A class that takes the same values as a variable. Null when only a length is right.</param>
/// <param name="Hint">What the class needs before a variable in parentheses to take them.</param>
/// <param name="Roots">
/// Every class that takes the variables, without its last dash. Null when that is only the first one, or for a namespace that
/// <see cref="IsFor"/> knows more about.
/// </param>
internal sealed record ThemeNamespace(string Prefix, string Kind, string? Root, string Hint = "", string? Roots = null)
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
    public const string DefaultBorderWidth = "--default-border-width";
    public const string DefaultOutlineWidth = "--default-outline-width";
    public const string Opacity = "--opacity-";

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
    private const string Size = "a size";
    private const string AColor = "a color";
    private const string WholeNumber = "a whole number";
    private const string Amount = "a number or a percentage";
    private const string Angle = "an angle";
    private const string Time = "a time";
    private const string Tracks = "a list of tracks";
    private const string Line = "a place in a grid";
    private const string Position = "a position";
    private const string Corners = "p px py ps pe pbs pbe pt pr pb pl";
    private const string Margins = "m mx my ms me mbs mbe mt mr mb ml";
    private const string ScrollMargins = "scroll-m scroll-mx scroll-my scroll-ms scroll-me scroll-mbs scroll-mbe scroll-mt scroll-mr scroll-mb scroll-ml";
    private const string ScrollCorners = "scroll-p scroll-px scroll-py scroll-ps scroll-pe scroll-pbs scroll-pbe scroll-pt scroll-pr scroll-pb scroll-pl";
    private const string Insets = "inset inset-x inset-y inset-s inset-e inset-bs inset-be top right bottom left";
    private const string Translations = "translate translate-x translate-y translate-z";
    private const string WidthRoots = "w min-w max-w inline min-inline max-inline basis";
    private const string SpacingRoots = $"{Corners} {Margins} space-x space-y gap gap-x gap-y {ScrollCorners} {ScrollMargins} " +
        $"{WidthRoots} h size block min-h min-block max-h max-block {Insets} indent leading {Translations}";
    private const string Borders = "border border-x border-y border-s border-e border-bs border-be border-t border-r border-b border-l";

    /// <summary>
    /// Every namespace that the theme of an app can change. When a class takes several, the first one here counts, as in
    /// Tailwind.
    /// </summary>
    public static readonly ThemeNamespace[] All =
    [
        new(SpacingUnit, Length, "translate"), new(Breakpoint, Length, null), new(TransitionDuration, Time, "duration"),
        new(TransitionEasing, "an easing", "ease"), new(DefaultRingWidth, Length, "ring", "length"), new(DefaultRingColor, AColor, "ring", "color"),
        new(DefaultBorderWidth, Length, "border", "length"), new(DefaultOutlineWidth, Length, "outline", "length"),
        new(Shadow, "a shadow", "shadow"), new(InsetShadow, "a shadow", "inset-shadow"), new(DropShadow, "a single shadow without inset and spread", "drop-shadow"),
        new(TextShadow, "a shadow without inset and spread", "text-shadow"),

        // Tailwind's documentation does not list these, but it makes classes for them.
        Other("--padding-", Size, "p", Corners), Other("--margin-", Size, "m", Margins),
        Other("--width-", Size, "w"), Other("--min-width-", Size, "min-w"), Other("--max-width-", Size, "max-w"),
        Other("--min-height-", Size, "min-h"), Other("--max-height-", Size, "max-h"), Other("--height-", Size, "h", "h min-h max-h"),
        Other("--size-", Size, "size"), Other("--flex-basis-", Size, "basis"), Other("--gap-", Size, "gap", "gap gap-x gap-y"),
        Other("--space-", Size, "space-x", "space-x space-y"),
        Other("--inset-", Size, "inset", Insets),
        Other("--translate-", Size, "translate", Translations),
        Other("--scroll-margin-", Size, "scroll-m", ScrollMargins),
        Other("--scroll-padding-", Size, "scroll-p", ScrollCorners),
        Other("--text-indent-", Size, "indent"),
        Other("--text-decoration-thickness-", Length, "decoration", hint: "length"),
        Other("--background-color-", AColor, "bg", "bg from via to " + Masks()), Other("--text-color-", AColor, "text"),
        Other("--divide-color-", AColor, "divide"), Other("--border-color-", AColor, "border", Borders + " divide"),
        Other("--ring-color-", AColor, "ring", "ring inset-ring"), Other("--outline-color-", AColor, "outline"),
        Other("--text-decoration-color-", AColor, "decoration"), Other("--accent-color-", AColor, "accent"),
        Other("--caret-color-", AColor, "caret"), Other("--fill-", AColor, "fill"), Other("--stroke-", AColor, "stroke"),
        Other("--box-shadow-color-", AColor, "shadow", "shadow inset-shadow"), Other("--drop-shadow-color-", AColor, "drop-shadow"),
        Other("--text-shadow-color-", AColor, "text-shadow"),

        new(Color, AColor, "bg"), new(Leading, "a line height", "leading"), new(Spacing, Length, "m", Roots: SpacingRoots), new(Container, Length, "w", Roots: WidthRoots),
        new(Text, Length, "text", "length"), new(Font, "a list of fonts", "font", "family-name"), new(FontWeight, "a font weight", "font"),
        new(Tracking, Length, "tracking"), new(Radius, Length, "rounded"), new(Perspective, Length, "perspective"),
        new(Aspect, "a ratio", "aspect"), new(Ease, "an easing", "ease"), new(Animate, "an animation", "animate"),

        Other("--background-image-", "an image", "bg", hint: "image"),
        Other("--gradient-color-stop-positions-", "a percentage", "from", "from via to", "percentage"),
        Other("--divide-width-", Length, "divide-x", "divide-x divide-y"),
        Other("--border-width-", Length, "border", Borders + " divide-x divide-y", "length"), Other("--outline-width-", Length, "outline", hint: "length"),
        Other("--ring-width-", Length, "ring", "ring inset-ring", "length"), Other("--stroke-width-", "a stroke width", "stroke", hint: "length"),
        Other("--outline-offset-", Length, "outline-offset"), Other("--text-underline-offset-", Length, "underline-offset"),
        Other("--backdrop-blur-", Length, "backdrop-blur"), new(Blur, Length, "blur", Roots: "blur backdrop-blur"),
        Other(Opacity, Amount, "opacity"), Other("--z-index-", WholeNumber, "z"), Other("--order-", WholeNumber, "order"),
        Other("--line-clamp-", WholeNumber, "line-clamp"), Other("--scale-", Amount, "scale-z", "scale scale-x scale-y scale-z"),
        Other("--rotate-", Angle, "rotate", "rotate rotate-x rotate-y rotate-z"), Other("--skew-", Angle, "skew", "skew skew-x skew-y"),
        Other("--brightness-", Amount, "brightness"), Other("--contrast-", Amount, "contrast"), Other("--grayscale-", Amount, "grayscale"),
        Other("--hue-rotate-", Angle, "hue-rotate"), Other("--invert-", Amount, "invert"), Other("--saturate-", Amount, "saturate"),
        Other("--sepia-", Amount, "sepia"), Other("--grid-template-columns-", Tracks, "grid-cols"), Other("--grid-template-rows-", Tracks, "grid-rows"),
        Other("--grid-auto-columns-", Tracks, "auto-cols"), Other("--grid-auto-rows-", Tracks, "auto-rows"), Other("--grid-column-", Line, "col"),
        Other("--grid-column-start-", Line, "col-start"), Other("--grid-column-end-", Line, "col-end"), Other("--grid-row-", Line, "row"),
        Other("--grid-row-start-", Line, "row-start"), Other("--grid-row-end-", Line, "row-end"), Other("--object-position-", Position, "object"),
        Other("--transform-origin-", Position, "origin"), Other("--perspective-origin-", Position, "perspective-origin"),
        Other("--cursor-", "a cursor", "cursor"), Other("--transition-property-", "a list of properties", "transition"),
        Other("--transition-duration-", Time, "duration"), Other("--transition-delay-", Time, "delay"),
    ];

    /// <summary>
    /// The variables that belong to another one, by their end.
    /// </summary>
    public static readonly ThemeNamespace[] Parts =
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
        "--text-underline-offset", "--inset-shadow", "--inset-ring", "--grid-column-start", "--grid-column-end", "--grid-row-start", "--grid-row-end",
    ];

    /// <summary>
    /// The end of the names, for a variable that belongs to another one.
    /// </summary>
    public string Suffix { get; private init; } = string.Empty;

    /// <summary>
    /// What to write in a theme and what it is for, in the order in which the editors suggest it.
    /// </summary>
    public static IEnumerable<(string Name, string Description)> Suggestions =>
    [
        (SpacingUnit, "What 1 stands for in p-1, w-1, gap-1, ..."),
        (Breakpoint, "A window width for variants such as md:"),
        (Color, "A color for bg-*, text-*, border-*, ..."),
        (Container, "A size for @md:, w-md, max-w-md, ..."),
        (Spacing, "A name for p-*, m-*, w-*, gap-*, ..."),
        (Radius, "A radius for rounded-*, rounded-t-*, ..."),
        (Blur, "A radius for blur-* and backdrop-blur-*"),
        (Perspective, "A distance for perspective-*"),
        (Aspect, "A ratio for aspect-*"),
        (Ease, "An easing for ease-*"),
        (Text, "A font size for text-*"),
        (FontWeight, "A font weight for font-*"),
        (Font, "A list of fonts for font-*"),
        (Tracking, "A letter spacing for tracking-*"),
        (Leading, "A line height for leading-* and text-sm/*"),
        (Shadow, "A shadow for shadow-*"),
        (InsetShadow, "A shadow for inset-shadow-*, with the word inset"),
        (DropShadow, "A shadow for drop-shadow-*"),
        (TextShadow, "A shadow for text-shadow-*"),
        (Animate, "An animation for animate-*, with its @keyframes in the theme too"),
        (DefaultRingWidth, "The width of ring"),
        (DefaultRingColor, "The color of ring-* without a color class"),
        (DefaultBorderWidth, "The width of border, border-t, divide-x, ..."),
        (DefaultOutlineWidth, "The width of outline"),
        .. All.Where(static item => item.IsOther).Select(static item => (item.Prefix, item.Description)),
    ];

    /// <summary>
    /// Whether Tailwind's documentation does not list the namespace. None of them has a variable in the default theme.
    /// </summary>
    public bool IsOther { get; private init; }

    private string Description
    {
        get
        {
            var classes = Roots!.Split(' ').Select(static root => root + "-*").ToArray();
            var names = classes.Length switch
            {
                1 => classes[0],
                2 => $"{classes[0]} and {classes[1]}",
                _ => string.Join(", ", classes.Take(3)) + (classes.Length > 3 ? ", ..." : string.Empty),
            };
            return $"{char.ToUpperInvariant(Kind[0])}{Kind.Substring(1)} for {names}";
        }
    }

    /// <summary>
    /// What a value has to be. Null when only a length is right.
    /// </summary>
    public VariableUse? Use => Suffix == VariationsPart ? VariableUses.FontVariations : Root is null ? null : VariableUses.Find(Root, Hint);

    /// <summary>
    /// Whether this is one variable and not the start of several.
    /// </summary>
    public bool IsSingle => !Prefix.EndsWith("-", StringComparison.Ordinal);

    public bool IsLength => Kind == Length;

    public bool IsColor => Kind == AColor;

    /// <summary>
    /// Whether a list is wrong, which the classes do not take in brackets either: --padding-card: 4px 8px.
    /// </summary>
    public bool IsOneValue => Kind is Length or Size;

    /// <summary>
    /// Whether the variables are for a box-shadow, a text-shadow or a drop-shadow().
    /// </summary>
    public bool IsShadow => Prefix is Shadow or InsetShadow or DropShadow or TextShadow;

    /// <summary>
    /// Finds the namespace of a variable, or null for a name without classes.
    /// </summary>
    public static ThemeNamespace? Find(string name)
    {
        ThemeNamespace? found = null;

        // --text-shadow-color-* starts like --text-shadow-*, so the longest one counts.
        foreach (var item in All)
        {
            if ((found is null || item.Prefix.Length > found.Prefix.Length) &&
                (item.IsSingle ? name == item.Prefix : name.StartsWith(item.Prefix, StringComparison.Ordinal) && !IsForOthers(name, item.Prefix)))
            {
                found = item;
            }
        }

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
        prefix is Text or Font or "--inset-" or "--grid-column-" or "--grid-row-" &&
        Array.Exists(Others, other => other.StartsWith(prefix, StringComparison.Ordinal) && name.StartsWith(other, StringComparison.Ordinal) && (name.Length == other.Length || name[other.Length] == '-'));

    /// <summary>
    /// Whether Tailwind's default theme has such variables, but no class of TwClass uses them.
    /// </summary>
    public static bool IsUnsupported(string name) =>
        // These take the default values of transition, ring, border and outline away.
        name is not ("--default-*" or "--default-transition-*" or "--default-ring-*" or "--default-border-*" or "--default-outline-*") &&
        name.StartsWith("--default-", StringComparison.Ordinal) && Find(name) is null;

    /// <summary>
    /// Whether a class takes the variables.
    /// </summary>
    /// <param name="root">The start of the class, without its last dash: border-t.</param>
    public bool IsFor(string root) => !IsSingle && Prefix switch
    {
        Color => VariableUses.Find(root, "color") is { Accepts: CssTypes.Color },
        Radius => root == "rounded" || root.StartsWith("rounded-", StringComparison.Ordinal),
        _ => (Roots ?? Root ?? string.Empty).Split(' ').Contains(root),
    };

    /// <summary>
    /// What a class needs before a variable in parentheses to take one of these: length: for border-(length:--name).
    /// </summary>
    public string HintFor(string root) => Hint == "color" || Prefix == Color ? "color:" : VariableUses.Known.ContainsKey($"{root}:{Hint}") ? Hint + ":" : string.Empty;

    private static ThemeNamespace Other(string prefix, string kind, string root, string? roots = null, string hint = "") =>
        new(prefix, kind, root, kind == AColor ? "color" : hint, roots ?? root) { IsOther = true };

    private static string Masks() => string.Join(
        " ",
        "t r b l x y linear radial conic".Split(' ').SelectMany(static side => new[] { $"mask-{side}-from", $"mask-{side}-to" }));
}
