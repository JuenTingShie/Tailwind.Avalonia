using System.Diagnostics.CodeAnalysis;
using System.Globalization;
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
    /// Tailwind's other variables, which have no effect here yet.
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

    private ThemeVariables(Dictionary<string, object> values)
    {
        foreach (var (name, value) in values)
        {
            if (value is Color color)
            {
                _colors[name[ColorPrefix.Length..]] = color;
                continue;
            }

            var pixels = (double)value;

            if (name == SpacingUnitName)
            {
                SpacingUnit = pixels;
            }
            else
            {
                var (sizes, prefix) = name.StartsWith(BreakpointPrefix, StringComparison.Ordinal) ? (_breakpoints, BreakpointPrefix)
                    : name.StartsWith(ContainerPrefix, StringComparison.Ordinal) ? (_containers, ContainerPrefix)
                    : (_spacings, SpacingPrefix);
                sizes[name[prefix.Length..]] = pixels;
            }
        }
    }

    /// <summary>
    /// The theme of the application, or else Tailwind's default theme.
    /// </summary>
    public static ThemeVariables Current { get; set; } = new(Defaults);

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
            return new ThemeVariables(Defaults);
        }

        var values = new Dictionary<string, object>(Defaults, StringComparer.Ordinal);

        // References are looked up at the end, so that they see the last value of a variable.
        var references = new Dictionary<string, (string Target, TextPart Part)>(StringComparer.Ordinal);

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

        foreach (var name in references.Keys)
        {
            if (TryFollow(name, out var value))
            {
                values[name] = value;
            }
        }

        return new ThemeVariables(values);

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
                RemoveAll(values, start);
                RemoveAll(references, start);
            }
            else if (value == Initial)
            {
                values.Remove(name);
                references.Remove(name);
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
                Report(
                    IsColor(name)
                        ? $"'{value}' is not a color that '{name}' can have."
                        : $"'{value}' is not a length that '{name}' can have. Use px or rem.",
                    part);
            }
        }

        bool TryFollow(string name, [NotNullWhen(true)] out object? value)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal) { name };
            var (target, part) = references[name];

            while (references.TryGetValue(target, out var next))
            {
                if (!visited.Add(target))
                {
                    Report($"'{name}' refers to itself.", part);
                    value = null;
                    return false;
                }

                target = next.Target;
            }

            if (!values.TryGetValue(target, out value))
            {
                Report($"'{name}' refers to '{target}', which the theme does not have.", part);
                return false;
            }

            if ((value is Color) != IsColor(name))
            {
                Report($"'{name}' refers to '{target}', which is {(value is Color ? "a color" : "a length")}.", part);
                return false;
            }

            return true;
        }
    }

    private static bool IsColor(string name) => name.StartsWith(ColorPrefix, StringComparison.Ordinal);

    private static void RemoveAll<T>(Dictionary<string, T> variables, string start)
    {
        foreach (var name in variables.Keys.Where(name => name.StartsWith(start, StringComparison.Ordinal)).ToArray())
        {
            variables.Remove(name);
        }
    }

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

        return Array.Exists(UnsupportedNamespaces, start => name.StartsWith(start, StringComparison.Ordinal))
            ? $"'{name}' is not supported yet."
            : $"'{name}' is not a theme variable of Tailwind.";
    }

    // Two dashes stand for a part of another variable, such as --text-sm--line-height.
    private static bool IsVariableName(string name) =>
        name.Length > 0 && !name.Contains("--", StringComparison.Ordinal) &&
        name.All(static character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

    private static bool TryGetReference(string value, out string target)
    {
        var isReference = value.StartsWith("var(", StringComparison.Ordinal) && value.EndsWith(')');
        target = isReference ? value[4..^1].Trim() : string.Empty;
        return isReference && target.StartsWith("--", StringComparison.Ordinal) && IsVariableName(target[2..]);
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

        foreach (var text in css.Split(';'))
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

        return values;
    }
}
