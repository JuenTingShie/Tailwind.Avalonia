using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia.Media;
using TwClass.Colors;
using TwClass.Spacing;

namespace TwClass.Theme;

/// <summary>
/// Takes a mistake in the text of a theme, and which part of the text it is about.
/// </summary>
internal delegate void ThemeProblemHandler(string message, int start, int length);

/// <summary>
/// The theme variables that decide which classes and variants there are, and what they mean. Lengths are in pixels.
/// </summary>
internal sealed class ThemeVariables
{
    private const string BreakpointPrefix = "--breakpoint-";
    private const string ContainerPrefix = "--container-";
    private const string ColorPrefix = "--color-";
    private const string SpacingPrefix = "--spacing-";
    private const string SpacingUnitName = "--spacing";
    private const string Initial = "initial";

    /// <summary>
    /// Tailwind's other variables. Classes can read them, but the theme of the application cannot change them yet.
    /// </summary>
    private static readonly string[] UnsupportedNamespaces =
    [
        "--font-", "--text-", "--tracking-", "--leading-", "--tab-size-", "--radius-", "--shadow-", "--inset-shadow-",
        "--drop-shadow-", "--text-shadow-", "--blur-", "--perspective-", "--zoom-", "--aspect-", "--ease-", "--animate-",
        "--default-",
    ];

    private static readonly Dictionary<string, object> Defaults = CreateDefaults();

    private readonly Dictionary<string, double> _spacings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _breakpoints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _containers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Color> _colors = new(StringComparer.Ordinal);

    /// <summary>
    /// Every variable: a <see cref="Color"/>, a length in pixels, or a <see cref="CssValue"/> for the other types.
    /// </summary>
    private readonly Dictionary<string, object> _values;

    /// <summary>
    /// The variables with names that Tailwind has no classes for, such as --my-color, with their text.
    /// </summary>
    private readonly Dictionary<string, string> _own;

    private ThemeVariables(Dictionary<string, object> values, Dictionary<string, string> own)
    {
        _values = values;
        _own = own;

        foreach (var (name, value) in values)
        {
            if (value is Color color)
            {
                _colors[name[ColorPrefix.Length..]] = color;
            }
            else if (value is double pixels)
            {
                if (name == SpacingUnitName)
                {
                    SpacingUnit = pixels;
                }

                AddSize(_breakpoints, BreakpointPrefix, name, pixels);
                AddSize(_containers, ContainerPrefix, name, pixels);
                AddSize(_spacings, SpacingPrefix, name, pixels);
            }
        }

        static void AddSize(Dictionary<string, double> sizes, string prefix, string name, double pixels)
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal))
            {
                sizes[name[prefix.Length..]] = pixels;
            }
        }
    }

    /// <summary>
    /// The theme of the application, or else Tailwind's default theme.
    /// </summary>
    public static ThemeVariables Current { get; set; } = new(Defaults, []);

    /// <summary>
    /// Tailwind's other variables, which an app cannot change yet. For the class list tool.
    /// </summary>
    public static IEnumerable<(string Name, CssValue Value)> DefaultsWithoutClasses =>
        Defaults.Where(static item => IsOwnName(item.Key)).Select(static item => (item.Key, Describe(item.Value)));

    /// <summary>
    /// Every variable, in no particular order.
    /// </summary>
    public IEnumerable<string> Names => _values.Keys.Concat(_own.Keys);

    /// <summary>
    /// The widths of sm to 2xl.
    /// </summary>
    public IReadOnlyDictionary<string, double> Breakpoints => _breakpoints;

    /// <summary>
    /// The sizes 3xs to 7xl that @md, w-md, max-w-md and basis-md refer to.
    /// </summary>
    public IReadOnlyDictionary<string, double> Containers => _containers;

    public IReadOnlyDictionary<string, Color> Colors => _colors;

    /// <summary>
    /// The --spacing-* variables, which Tailwind's default theme has none of.
    /// </summary>
    public IReadOnlyDictionary<string, double> Spacings => _spacings;

    /// <summary>
    /// What p-1 stands for, or null when the theme has no --spacing.
    /// </summary>
    public double? SpacingUnit { get; }

    /// <summary>
    /// Finds the value that a class gets for var(--name), or says why there is none.
    /// </summary>
    /// <param name="colorText">Writes a color of the theme in another way than #rrggbb, or returns null.</param>
    public bool TryGetValue(string name, out CssValue value, out string problem, Func<string, string?>? colorText = null)
    {
        problem = string.Empty;

        if (_values.TryGetValue(name, out var known))
        {
            value = Describe(known);
            return true;
        }

        var text = TextOf(
            name,
            [],
            _own,
            other => _values.TryGetValue(other, out var found) ? colorText?.Invoke(other) ?? Describe(found).Text : null,
            out var missing);
        value = text is null ? default : CssValue.Read(text);

        if (text is null)
        {
            problem = missing is null ? $"'{name}' refers to itself"
                : missing == name ? $"the theme has no '{name}'"
                : $"'{name}' refers to '{missing}', which the theme does not have";
        }

        return text is not null;
    }

    /// <summary>
    /// Finds a --spacing-* variable. As in Tailwind, one with an underscore is for a class with a dot.
    /// </summary>
    public bool TryGetSpacing(string name, out double pixels) =>
        _spacings.TryGetValue(name, out pixels) || (name.Contains('.') && _spacings.TryGetValue(name.Replace('.', '_'), out pixels));

    /// <summary>
    /// Reads the content of an @theme block on top of Tailwind's default theme. A mistake is reported, and the variable
    /// keeps the value that it had before. TwClass.Analyzers compiles this file too, to report mistakes during the build.
    /// </summary>
    public static ThemeVariables Parse(string? css, ThemeProblemHandler report)
    {
        if (css is null || css.Trim().Length == 0)
        {
            return new ThemeVariables(Defaults, []);
        }

        var values = new Dictionary<string, object>(Defaults, StringComparer.Ordinal);

        // References are looked up at the end, so that they see the last value of a variable.
        var references = new Dictionary<string, (string Target, TextPart Part)>(StringComparer.Ordinal);

        // What an own variable is for is not known here, so its value is only checked where a class uses it.
        var own = new Dictionary<string, string>(StringComparer.Ordinal);
        var ownParts = new Dictionary<string, TextPart>(StringComparer.Ordinal);

        foreach (var declaration in SplitDeclarations(css, report))
        {
            var colon = declaration.Text.IndexOf(':');

            if (colon < 0)
            {
                Report($"'{declaration.Text}' has no colon between the name and the value.", declaration);
                continue;
            }

            var name = declaration.Slice(0, colon);

            if (FindMistakeInName(name.Text) is { } mistake)
            {
                Report(mistake, name);
            }
            else
            {
                Declare(name.Text, declaration.Slice(colon + 1, declaration.Text.Length));
            }
        }

        foreach (var name in own.Keys)
        {
            if (TextOf(name, [], own, KnownText, out var missing) is null && missing is null)
            {
                Report($"'{name}' refers to itself.", ownParts[name]);
            }
        }

        foreach (var name in references.Keys)
        {
            if (TryFollow(name, out var value))
            {
                values[name] = value;
            }
        }

        return new ThemeVariables(values, own);

        void Report(string message, TextPart part) => report(message, part.Start, part.Text.Length);

        void Declare(string name, TextPart part)
        {
            var value = part.Text;

            if (name.EndsWith('*'))
            {
                if (value != Initial)
                {
                    Report($"'{name}' only takes the value initial, not '{value}'.", part);
                    return;
                }

                // As in Tailwind, --spacing-* also takes --spacing away.
                var start = name == "--*" ? "--" : name[..^2];
                Remove(other => other.StartsWith(start, StringComparison.Ordinal));
            }
            else if (value == Initial)
            {
                Remove(other => other == name);
            }
            else if (IsOwnName(name))
            {
                own[name] = Patterns.LineBreak.Replace(value, " ");
                ownParts[name] = part;

                // CSS takes the next declaration for a part of the value.
                if (Patterns.NextDeclaration.IsMatch(value))
                {
                    Report($"'{name}' has no semicolon after its value.", part);
                }
            }
            else if (TryGetReference(value, out var target))
            {
                references[name] = (target, part);
            }
            else if (TryParseValue(name, value, out var parsed))
            {
                values[name] = parsed;
                references.Remove(name);
            }
            else if (value.Contains("--", StringComparison.Ordinal) && value.Contains(':'))
            {
                Report($"'{name}' has no semicolon after its value.", part);
            }
            else
            {
                Report(DescribeMistake(name, value), part);
            }
        }

        void Remove(Func<string, bool> isRemoved)
        {
            values = Without(values, isRemoved);
            references = Without(references, isRemoved);
            own = Without(own, isRemoved);
        }

        bool TryFollow(string name, [NotNullWhen(true)] out object? value)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal) { name };
            var (target, part) = references[name];
            value = null;

            while (FindReference(target) is { } following)
            {
                if (!visited.Add(target))
                {
                    Report($"'{name}' refers to itself.", part);
                    return false;
                }

                target = following;
            }

            if (own.ContainsKey(target))
            {
                if (TextOf(target, [name], own, KnownText, out var missing) is not { } text)
                {
                    Report(missing is null ? $"'{name}' refers to itself." : $"'{name}' refers to '{missing}', which the theme does not have.", part);
                    return false;
                }

                if (!TryParseValue(name, text, out value))
                {
                    Report($"'{name}' refers to '{target}', and {DescribeMistake(name, text)}", part);
                    return false;
                }

                return true;
            }

            if (!values.TryGetValue(target, out value))
            {
                Report($"'{name}' refers to '{target}', which the theme does not have.", part);
                return false;
            }

            if (IsColor(name) ? value is not Color : value is not double)
            {
                Report($"'{name}' refers to '{target}', which is {Describe(value).Description}.", part);
                return false;
            }

            return true;
        }

        string? FindReference(string name) =>
            references.TryGetValue(name, out var reference) ? reference.Target
                : own.TryGetValue(name, out var text) && TryGetReference(text, out var target) ? target
                : null;

        // The references are not in the values yet.
        string? KnownText(string name) =>
            references.TryGetValue(name, out var reference) ? $"var({reference.Target})"
                : values.TryGetValue(name, out var value) ? Describe(value).Text
                : null;
    }

    /// <summary>
    /// The text of a variable, with the values in the place of the variables in it. Null when one of them does not exist,
    /// or, without a missing one, when the variable is a part of itself.
    /// </summary>
    private static string? TextOf(
        string name, HashSet<string> visited, Dictionary<string, string> own, Func<string, string?> knownText, out string? missing)
    {
        missing = null;

        if (!visited.Add(name))
        {
            return null;
        }

        if ((own.TryGetValue(name, out var text) ? text : knownText(name)) is not { } found)
        {
            missing = name;
            return null;
        }

        string? problem = null;
        var isValid = true;
        var result = Patterns.Reference.Replace(found, match =>
        {
            // Each one has its own way back: the same variable can be there twice.
            var part = isValid ? TextOf(match.Groups["name"].Value, [.. visited], own, knownText, out problem) : null;
            isValid = part is not null;
            return part ?? string.Empty;
        });

        missing = problem;
        return isValid ? result : null;
    }

    private static CssValue Describe(object value) => value switch
    {
        Color { A: byte.MaxValue } color => new CssValue(CssTypes.Color, FormattableString.Invariant($"#{color.R:x2}{color.G:x2}{color.B:x2}")),
        Color color => new CssValue(CssTypes.Color, FormattableString.Invariant($"#{color.R:x2}{color.G:x2}{color.B:x2}{color.A:x2}")),
        double pixels => new CssValue(CssTypes.Length, pixels.ToString("0.##########", CultureInfo.InvariantCulture) + "px"),
        _ => (CssValue)value,
    };

    private static string DescribeMistake(string name, string value) => IsColor(name)
        ? $"'{value}' is not a color that '{name}' can have."
        : $"'{value}' is not a length that '{name}' can have. Use px or rem.";

    private static bool IsColor(string name) => name.StartsWith(ColorPrefix, StringComparison.Ordinal);

    /// <summary>
    /// Leaves variables out. A dictionary puts the next ones in the places of those it removes, so this makes a new one: the
    /// editors list new classes in the order in which the theme has their variables.
    /// </summary>
    private static Dictionary<string, T> Without<T>(Dictionary<string, T> variables, Func<string, bool> isRemoved) =>
        variables.Where(item => !isRemoved(item.Key)).ToDictionary(static item => item.Key, static item => item.Value, StringComparer.Ordinal);

    private static string? FindMistakeInName(string name)
    {
        if (!name.StartsWith("--", StringComparison.Ordinal))
        {
            return $"'{name}' does not start with '--'.";
        }

        if (name is SpacingUnitName or "--*")
        {
            return null;
        }

        if (Array.Find([BreakpointPrefix, ContainerPrefix, ColorPrefix, SpacingPrefix], start => name.StartsWith(start, StringComparison.Ordinal)) is { } known)
        {
            var rest = name[known.Length..];
            var isValid = rest == "*" || IsVariableName(rest.EndsWith("-*", StringComparison.Ordinal) ? rest[..^2] : rest);
            return isValid ? null : $"'{name}' is not a valid name.";
        }

        return Array.Exists(UnsupportedNamespaces, start => name.StartsWith(start, StringComparison.Ordinal)) ? $"'{name}' is not supported yet."
            : Patterns.OwnName.IsMatch(name) ? null
            : $"'{name}' is not a valid name.";
    }

    /// <summary>
    /// Whether a name without a mistake is one that Tailwind has no classes for.
    /// </summary>
    public static bool IsOwnName(string name) =>
        name != SpacingUnitName && !Array.Exists([BreakpointPrefix, ContainerPrefix, ColorPrefix, SpacingPrefix], start => name.StartsWith(start, StringComparison.Ordinal));

    // Two dashes stand for a part of another variable, such as --text-sm--line-height.
    private static bool IsVariableName(string name) =>
        name.Length > 0 && !name.Contains("--", StringComparison.Ordinal) &&
        name.All(static character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    private static bool TryGetReference(string value, out string target)
    {
        var isReference = value.StartsWith("var(", StringComparison.Ordinal) && value.EndsWith(')');
        target = isReference ? value[4..^1].Trim() : string.Empty;
        return isReference && target.Length > 2 && !target.EndsWith('*') && Patterns.OwnName.IsMatch(target);
    }

    private static bool TryParseValue(string name, string value, [NotNullWhen(true)] out object? parsed)
    {
        parsed = IsColor(name)
            ? TailwindCssColorParser.TryParse(value, out var color) ? color : null
            : TryParseLength(value, out var pixels) ? pixels : null;
        return parsed is not null;
    }

    private static bool TryParseLength(string value, out double pixels)
    {
        var (number, factor) = value.EndsWith("rem", StringComparison.OrdinalIgnoreCase) ? (value[..^3], 16.0)
            : value.EndsWith("px", StringComparison.OrdinalIgnoreCase) ? (value[..^2], 1.0)
            : (value == "0" ? value : string.Empty, 1.0);
        var isNumber = double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out pixels) &&
            number[^1] != '.';
        pixels *= factor;
        return isNumber && double.IsFinite(pixels);
    }

    /// <summary>
    /// Splits the text at each semicolon, without the comments.
    /// </summary>
    private static IEnumerable<TextPart> SplitDeclarations(string css, ThemeProblemHandler report)
    {
        const string commentStart = "/*";
        const string commentEnd = "*/";

        while (css.IndexOf(commentStart, StringComparison.Ordinal) is >= 0 and var start)
        {
            var end = css.IndexOf(commentEnd, start + commentStart.Length, StringComparison.Ordinal);

            if (end < 0)
            {
                report("A comment has no end.", start, commentStart.Length);
            }

            // Spaces keep everything after the comment in its place.
            var after = end < 0 ? css.Length : end + commentEnd.Length;
            css = css[..start] + new string(' ', after - start) + css[after..];
        }

        var position = 0;

        // A semicolon in a string or an address does not end the value.
        foreach (var text in Patterns.Literal.Replace(css, static match => new string(' ', match.Length)).Split(';'))
        {
            var part = new TextPart(css, 0).Slice(position, position + text.Length);
            position += text.Length + 1;

            if (part.Text.Length > 0)
            {
                yield return part;
            }
        }
    }

    /// <summary>
    /// A part of the text of the theme, and where it starts.
    /// </summary>
    private readonly record struct TextPart(string Text, int Start)
    {
        /// <summary>
        /// The part between two positions, without the white space around it.
        /// </summary>
        public TextPart Slice(int start, int end)
        {
            var text = Text[start..end];
            return new TextPart(text.Trim(), Start + start + text.Length - text.TrimStart().Length);
        }
    }

    private static Dictionary<string, object> CreateDefaults()
    {
        var values = new Dictionary<string, object>(StringComparer.Ordinal) { [SpacingUnitName] = SpacingScale.BaseUnit };

        foreach (var (name, rem) in new[] { ("sm", 40), ("md", 48), ("lg", 64), ("xl", 80), ("2xl", 96) })
        {
            values[BreakpointPrefix + name] = rem * 16.0;
        }

        foreach (var (name, rem) in new[]
        {
            ("3xs", 16), ("2xs", 18), ("xs", 20), ("sm", 24), ("md", 28), ("lg", 32), ("xl", 36), ("2xl", 42), ("3xl", 48),
            ("4xl", 56), ("5xl", 64), ("6xl", 72), ("7xl", 80),
        })
        {
            values[ContainerPrefix + name] = rem * 16.0;
        }

        foreach (var (name, color) in TailwindColorPalette.Defaults)
        {
            values[ColorPrefix + name] = color;
        }

        AddLengths("--text-", 16, ("xs", 0.75), ("sm", 0.875), ("base", 1), ("lg", 1.125), ("xl", 1.25), ("2xl", 1.5), ("3xl", 1.875),
            ("4xl", 2.25), ("5xl", 3), ("6xl", 3.75), ("7xl", 4.5), ("8xl", 6), ("9xl", 8));
        AddLengths("--radius-", 16, ("xs", 0.125), ("sm", 0.25), ("md", 0.375), ("lg", 0.5), ("xl", 0.75), ("2xl", 1), ("3xl", 1.5), ("4xl", 2));
        AddLengths("--blur-", 1, ("xs", 4), ("sm", 8), ("md", 12), ("lg", 16), ("xl", 24), ("2xl", 40), ("3xl", 64));
        AddLengths("--perspective-", 1, ("dramatic", 100), ("near", 300), ("normal", 500), ("midrange", 800), ("distant", 1200));

        // Tailwind has a calculation for most of the line heights: calc(1 / 0.75).
        Add(CssTypes.Fraction, "--text-", ("xs--line-height", "1.3333333333"), ("sm--line-height", "1.4285714286"), ("base--line-height", "1.5"),
            ("lg--line-height", "1.5555555556"), ("xl--line-height", "1.4"), ("2xl--line-height", "1.3333333333"), ("3xl--line-height", "1.2"),
            ("4xl--line-height", "1.1111111111"));
        Add(CssTypes.Integer, "--text-", ("5xl--line-height", "1"), ("6xl--line-height", "1"), ("7xl--line-height", "1"),
            ("8xl--line-height", "1"), ("9xl--line-height", "1"));
        Add(CssTypes.Integer, "--font-weight-", ("thin", "100"), ("extralight", "200"), ("light", "300"), ("normal", "400"), ("medium", "500"),
            ("semibold", "600"), ("bold", "700"), ("extrabold", "800"), ("black", "900"));
        Add(CssTypes.NegativeLength, "--tracking-", ("tighter", "-0.05em"), ("tight", "-0.025em"));
        Add(CssTypes.Length, "--tracking-", ("normal", "0em"), ("wide", "0.025em"), ("wider", "0.05em"), ("widest", "0.1em"));
        Add(CssTypes.Fraction, "--leading-", ("tight", "1.25"), ("snug", "1.375"), ("normal", "1.5"), ("relaxed", "1.625"));
        Add(CssTypes.Integer, "--leading-", ("loose", "2"));

        const string sans = "ui-sans-serif, system-ui, sans-serif, 'Apple Color Emoji', 'Segoe UI Emoji', 'Segoe UI Symbol', 'Noto Color Emoji'";
        const string mono = "ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, 'Liberation Mono', 'Courier New', monospace";
        Add(CssTypes.Fonts, "--font-", ("sans", sans), ("serif", "ui-serif, Georgia, Cambria, 'Times New Roman', Times, serif"), ("mono", mono));
        Add(CssTypes.Fonts, "--default-", ("font-family", sans), ("mono-font-family", mono));

        Add(CssTypes.Shadow, "--shadow-", ("2xs", "0 1px rgb(0 0 0 / 0.05)"), ("xs", "0 1px 2px 0 rgb(0 0 0 / 0.05)"),
            ("sm", "0 1px 3px 0 rgb(0 0 0 / 0.1), 0 1px 2px -1px rgb(0 0 0 / 0.1)"),
            ("md", "0 4px 6px -1px rgb(0 0 0 / 0.1), 0 2px 4px -2px rgb(0 0 0 / 0.1)"),
            ("lg", "0 10px 15px -3px rgb(0 0 0 / 0.1), 0 4px 6px -4px rgb(0 0 0 / 0.1)"),
            ("xl", "0 20px 25px -5px rgb(0 0 0 / 0.1), 0 8px 10px -6px rgb(0 0 0 / 0.1)"),
            ("2xl", "0 25px 50px -12px rgb(0 0 0 / 0.25)"));
        Add(CssTypes.Shadow, "--inset-shadow-", ("2xs", "inset 0 1px rgb(0 0 0 / 0.05)"), ("xs", "inset 0 1px 1px rgb(0 0 0 / 0.05)"),
            ("sm", "inset 0 2px 4px rgb(0 0 0 / 0.05)"));
        Add(CssTypes.Shadow, "--drop-shadow-", ("xs", "0 1px 1px rgb(0 0 0 / 0.05)"), ("sm", "0 1px 2px rgb(0 0 0 / 0.15)"),
            ("md", "0 3px 3px rgb(0 0 0 / 0.12)"), ("lg", "0 4px 4px rgb(0 0 0 / 0.15)"), ("xl", "0 9px 7px rgb(0 0 0 / 0.1)"),
            ("2xl", "0 25px 25px rgb(0 0 0 / 0.15)"));
        Add(CssTypes.Shadow, "--text-shadow-", ("2xs", "0px 1px 0px rgb(0 0 0 / 0.15)"), ("xs", "0px 1px 1px rgb(0 0 0 / 0.2)"),
            ("sm", "0px 1px 0px rgb(0 0 0 / 0.075), 0px 1px 1px rgb(0 0 0 / 0.075), 0px 2px 2px rgb(0 0 0 / 0.075)"),
            ("md", "0px 1px 1px rgb(0 0 0 / 0.1), 0px 1px 2px rgb(0 0 0 / 0.1), 0px 2px 4px rgb(0 0 0 / 0.1)"),
            ("lg", "0px 1px 2px rgb(0 0 0 / 0.1), 0px 3px 2px rgb(0 0 0 / 0.1), 0px 4px 8px rgb(0 0 0 / 0.1)"));

        Add(CssTypes.Easing, "--", ("ease-in", "cubic-bezier(0.4, 0, 1, 1)"), ("ease-out", "cubic-bezier(0, 0, 0.2, 1)"),
            ("ease-in-out", "cubic-bezier(0.4, 0, 0.2, 1)"), ("default-transition-timing-function", "cubic-bezier(0.4, 0, 0.2, 1)"));
        Add(CssTypes.Time, "--", ("default-transition-duration", "150ms"));
        Add(CssTypes.Ratio, "--", ("aspect-video", "16 / 9"));
        Add(CssTypes.Animation, "--animate-", ("spin", "spin 1s linear infinite"), ("ping", "ping 1s cubic-bezier(0, 0, 0.2, 1) infinite"),
            ("pulse", "pulse 2s cubic-bezier(0.4, 0, 0.6, 1) infinite"), ("bounce", "bounce 1s infinite"));

        return values;

        void AddLengths(string prefix, double unit, params (string Name, double Size)[] sizes)
        {
            foreach (var (name, size) in sizes)
            {
                values[prefix + name] = size * unit;
            }
        }

        void Add(CssTypes type, string prefix, params (string Name, string Text)[] texts)
        {
            foreach (var (name, text) in texts)
            {
                values[prefix + name] = new CssValue(type, text);
            }
        }
    }

    /// <summary>
    /// Only made when a theme has variables of its own.
    /// </summary>
    private static class Patterns
    {
        private const string Name = @"--[A-Za-z0-9_\u0080-\uffff-]+";

        public static readonly Regex Reference = new($@"var\(\s*(?<name>{Name})\s*\)", RegexOptions.CultureInvariant);

        /// <summary>
        /// A name, or the start of several ones for --my-*.
        /// </summary>
        public static readonly Regex OwnName = new($@"\A{Name}(?:(?<=-)\*)?\z", RegexOptions.CultureInvariant);

        public static readonly Regex LineBreak = new(@"\s*[\r\n]\s*", RegexOptions.CultureInvariant);

        public static readonly Regex NextDeclaration = new(Name + @"\s*:", RegexOptions.CultureInvariant);

        /// <summary>
        /// A string or an address, in which a semicolon is only text.
        /// </summary>
        public static readonly Regex Literal = new(@"""[^""]*""|'[^']*'|url\([^)]*\)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    }
}
