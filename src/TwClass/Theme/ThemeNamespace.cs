namespace TwClass.Theme;

/// <summary>
/// The variables with one start, which make classes or variants. The build check and the Visual Studio extension compile this
/// file too. The VS Code extension has the same table in themeVariables.ts.
/// </summary>
/// <param name="Prefix">The start of the names, or the whole name.</param>
/// <param name="Kind">What a value has to be, for messages.</param>
/// <param name="Root">A class that takes the same values as a variable. Null when only a length is right.</param>
internal sealed record ThemeNamespace(string Prefix, string Kind, string? Root)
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
    public const string TransitionDuration = "--default-transition-duration";
    public const string TransitionEasing = "--default-transition-timing-function";

    private const string Length = "a length";

    /// <summary>
    /// Every namespace that the theme of an app can change.
    /// </summary>
    public static readonly ThemeNamespace[] All =
    [
        new(SpacingUnit, Length, "translate"), new(Breakpoint, Length, null), new(Color, "a color", "bg"), new(Container, Length, "w"),
        new(Spacing, Length, "m"), new(Radius, Length, "rounded"), new(Blur, Length, "blur"), new(Perspective, Length, "perspective"),
        new(Aspect, "a ratio", "aspect"), new(Ease, "an easing", "ease"), new(TransitionDuration, "a time", "duration"),
        new(TransitionEasing, "an easing", "ease"),
    ];

    /// <summary>
    /// Tailwind's other namespaces. Classes can read their variables, but the theme of the application cannot change them yet.
    /// </summary>
    private static readonly string[] Unsupported =
    [
        "--font-", "--text-", "--tracking-", "--leading-", "--shadow-", "--inset-shadow-", "--drop-shadow-", "--text-shadow-", "--animate-",
        "--default-",
    ];

    /// <summary>
    /// Whether this is one variable and not the start of several.
    /// </summary>
    public bool IsSingle => !Prefix.EndsWith("-", StringComparison.Ordinal);

    public bool IsLength => Kind == Length;

    /// <summary>
    /// Finds the namespace of a variable, or null for a name without classes.
    /// </summary>
    public static ThemeNamespace? Find(string name) =>
        Array.Find(All, item => item.IsSingle ? name == item.Prefix : name.StartsWith(item.Prefix, StringComparison.Ordinal));

    /// <summary>
    /// Whether Tailwind has classes for the variable that the theme cannot change yet.
    /// </summary>
    public static bool IsUnsupported(string name) =>
        // These take away the default values of transition.
        name is not ("--default-*" or "--default-transition-*") && Find(name) is null &&
        Array.Exists(Unsupported, start => name.StartsWith(start, StringComparison.Ordinal));
}
