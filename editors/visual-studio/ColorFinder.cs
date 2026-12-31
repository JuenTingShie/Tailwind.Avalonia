using System.Globalization;
using System.Text.RegularExpressions;
using TwClass.Colors;
using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// Finds the colors in an AXAML file. The VS Code extension has the same logic in colorFinder.ts; color-cases.json and
/// theme-color-cases.json in class-list test both.
/// </summary>
internal static class ColorFinder
{
    /// <summary>
    /// The opacity after the slash without a variable, as the library reads it: 50, 2.5, [0.5] or [50%].
    /// </summary>
    private static readonly Regex Opacity = new(
        @"\A(?:(?<percent>(?:0|[1-9][0-9]*)(?:\.(?:5|[27]5))?)|\[(?<percent>[0-9]+|[0-9]*\.[0-9]+)%\]|\[(?<fraction>[0-9]+|[0-9]*\.[0-9]+)\])\z", RegexOptions.CultureInvariant);

    private static readonly Regex ColorHint = new(@"\Acolor:", RegexOptions.CultureInvariant);

    private static readonly Regex Comment = new(@"/\*.*?(?:\*/|\z)", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    /// <summary>
    /// A color variable in the text of a theme without comments.
    /// </summary>
    private static readonly Regex ColorDeclaration = new(
        @"(?<=\A|;)\s*(?<name>--[a-z]+(?:-[A-Za-z0-9_]+)+)\s*:\s*(?<value>[^;]*[^;\s])", RegexOptions.CultureInvariant);

    private static readonly Regex Reference = new(@"\Avar\(\s*(?<name>--[^\s]*)\s*\)\z", RegexOptions.CultureInvariant);

    /// <summary>
    /// Finds the classes with a color in every tw:Tw.Class of an AXAML file, and the values with one in every tw:Tw.Theme. The
    /// color is #rrggbb or #rrggbbaa.
    /// </summary>
    public static IEnumerable<(int Start, int Length, string Color)> Find(string axaml, ThemeVariables theme, ClassList list) =>
        FindInClasses(axaml, theme, list).Concat(FindInThemes(axaml));

    /// <summary>
    /// Finds color classes: bg-red-500, bg-red-500/50, bg-[#0af] and bg-(--color-brand).
    /// </summary>
    private static IEnumerable<(int Start, int Length, string Color)> FindInClasses(string axaml, ThemeVariables theme, ClassList list)
    {
        foreach (var (_, value) in ClassSorter.FindClassLists(axaml))
        {
            foreach (var (raw, start) in ClassSorter.SplitClasses(value.Value))
            {
                var item = new ParsedClass(raw, theme);

                if (item.Pattern is not null && FindColor(item.Utility, theme, list.Colors) is { } color)
                {
                    yield return (value.Index + start, raw.Length, color);
                }
            }
        }
    }

    /// <summary>
    /// Finds the values of --color-* and of the other variables for colors. The color of var(--color-red-500) is the one that the variable has in the theme.
    /// </summary>
    private static IEnumerable<(int Start, int Length, string Color)> FindInThemes(string axaml)
    {
        foreach (var part in ThemeText.FindAll(axaml))
        {
            var theme = ThemeVariables.Parse(part.Text, static (_, _, _) => { });
            var text = Comment.Replace(part.Text, static comment => new string(' ', comment.Length));

            foreach (Match declaration in ColorDeclaration.Matches(text))
            {
                if (ThemeNamespace.Find(declaration.Groups["name"].Value) is not { IsColor: true, IsSingle: false })
                {
                    continue;
                }

                var value = declaration.Groups["value"];
                var reference = Reference.Match(value.Value);

                CssValue target = default;
                var isKnown = !reference.Success || theme.TryGetValue(reference.Groups["name"].Value, out target, out _);

                if (isKnown && TailwindCssColorParser.TryParse(reference.Success ? target.Text : value.Value, out var color))
                {
                    yield return (part.Start + value.Index, value.Length, ClassList.Format(color));
                }
            }
        }
    }

    private static string? FindColor(string utility, ThemeVariables theme, IReadOnlyDictionary<string, string> known)
    {
        var slash = ClassOrder.IndexOfModifier(utility);
        var plain = slash < 0 ? utility : utility.Substring(0, slash);
        var color = known.TryGetValue(plain, out var listed) ? listed : FindVariableColor(plain, theme) ?? FindArbitraryColor(plain, known);
        var opacity = slash < 0 ? 1 : ParseOpacity(utility.Substring(slash + 1), theme);

        return color is null || opacity is null ? null : MultiplyOpacity(color, opacity.Value);
    }

    private static string? FindVariableColor(string name, ThemeVariables theme) =>
        VariableClass.Read(name, out _) is { Variable: { } variable, Use.Accepts: CssTypes.Color } item &&
        item.Check(theme).State == VariableState.Valid &&
        theme.TryGetValue(variable, out var value, out _) &&
        TailwindCssColorParser.TryParse(value.Text, out var color)
            ? ClassList.Format(color)
            : null;

    private static string? FindArbitraryColor(string name, IReadOnlyDictionary<string, string> known)
    {
        var bracket = name.IndexOf("-[", StringComparison.Ordinal);

        // Every class that takes a color also takes transparent, whatever the theme has.
        return bracket > 0 && name.EndsWith("]", StringComparison.Ordinal) &&
            known.ContainsKey(name.Substring(0, bracket) + "-transparent") &&
            TailwindCssColorParser.TryParse(ColorHint.Replace(name.Substring(bracket + 2, name.Length - bracket - 3), string.Empty).Replace('_', ' ').Trim(), out var color)
                ? ClassList.Format(color)
                : null;
    }

    private static double? ParseOpacity(string text, ThemeVariables theme)
    {
        var isVariable = VariableClass.TryReadVariable(text, out var hint, out var variable);
        variable = isVariable ? variable : theme.FindOpacity(text);

        if (variable is not null)
        {
            return hint.Length == 0 && VariableClass.CheckModifier(ModifierTarget.ColorOpacity, variable, theme, out var value).State == VariableState.Valid
                ? double.Parse(value.Text.Substring(0, value.Text.Length - 1), CultureInfo.InvariantCulture) / 100
                : null;
        }

        var match = Opacity.Match(text);

        if (!match.Success)
        {
            return null;
        }

        var percent = match.Groups["percent"];
        var number = double.Parse(percent.Success ? percent.Value : match.Groups["fraction"].Value, CultureInfo.InvariantCulture);
        var opacity = percent.Success ? number / 100 : number;
        return opacity <= 1 ? opacity : null;
    }

    private static string MultiplyOpacity(string color, double opacity)
    {
        var alpha = color.Length > "#rrggbb".Length ? int.Parse(color.Substring(7), NumberStyles.HexNumber, CultureInfo.InvariantCulture) : byte.MaxValue;
        var result = (int)Math.Round(alpha * opacity, MidpointRounding.AwayFromZero);
        return color.Substring(0, 7) + (result == byte.MaxValue ? string.Empty : result.ToString("x2", CultureInfo.InvariantCulture));
    }
}
