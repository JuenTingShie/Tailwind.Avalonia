using System.Text.RegularExpressions;
using TwClass.Colors;
using TwClass.Theme;

namespace TwClass.VisualStudio;

internal sealed partial class ClassList
{
    /// <summary>
    /// A name that no theme has.
    /// </summary>
    private const string MissingName = "--no-such-variable";

    /// <summary>
    /// The start of a class whose whole value or modifier is a variable, and what follows the name.
    /// </summary>
    private static readonly Regex WholeStart = new(@"[-/](?:\((?:[a-z-]+:)?|\[(?:[a-z-]+:)?var\()\z", RegexOptions.CultureInvariant);
    private static readonly Regex WholeEnd = new(@"\A\)\]?(?:/|\z)", RegexOptions.CultureInvariant);

    /// <summary>
    /// The place of each of Tailwind's variables in its default theme.
    /// </summary>
    private Dictionary<string, int> Places => _places ??= _theme.Select(static variable => variable.Name)
        .Concat(ThemeVariables.DefaultsWithoutClasses.Select(static variable => variable.Name))
        .Select(static (name, index) => (name, index))
        .ToDictionary(static item => item.name, static item => item.index, StringComparer.Ordinal);

    /// <summary>
    /// The start of a calculation in brackets, or --spacing().
    /// </summary>
    private static readonly Regex StartOfCalculation = new(@"\[.*(?:(?<![a-z-])(?:calc|min|max|clamp)|--spacing)\(", RegexOptions.CultureInvariant);

    private Dictionary<string, int>? _places;

    /// <summary>
    /// Puts the names of the app first, then Tailwind's in their order.
    /// </summary>
    private IEnumerable<string> SortNames(IEnumerable<string> names) => names
        .OrderBy(name => Places.TryGetValue(name, out var index) ? index : -1)
        .ThenBy(static name => name, StringComparer.Ordinal);

    /// <summary>
    /// The theme variables that can stand at the caret in a class: those with a name of the app first, then Tailwind's in
    /// their order. The ones that do not fit are left out, except names that say nothing about their type, such as --my-size:
    /// they come last, with the reason. The VS Code extension has the same logic in classList.ts, and
    /// class-list/variable-suggestions.json tests both.
    /// </summary>
    public IReadOnlyList<Suggestion> SuggestVariables(IReadOnlyList<string> usedVariants, VariablePlace place, ThemeVariables theme)
    {
        if (FindPrefixes(usedVariants) is { } prefixes && !prefixes.Any(prefix => place.Before.StartsWith(prefix, StringComparison.Ordinal)))
        {
            return [];
        }

        // A calculation that is not written to its end yet: p-[calc(var(--my-size).
        var isCalculation = StartOfCalculation.IsMatch(place.Before);
        var open = isCalculation ? CountOpen(place.Before + place.Rest) : 0;
        var rest = open > 0 ? place.Rest.Insert(place.Rest.LastIndexOf(']') is >= 0 and var end ? end : place.Rest.Length, new string(')', open)) : place.Rest;

        // The class takes no variable here when it does not matter that there is none: p-4/(--name).
        if (Check(MissingName).Problem?.Contains(MissingName) != true)
        {
            return [];
        }

        var found = SortNames(theme.Names)
            .Select(name => (Name: name, Verdict: Check(name)))
            .ToArray();
        var fitting = found.Where(static item => item.Verdict.State == VariableState.Valid).Select(item => CreateItem(item.Name)).ToArray();

        // In a longer value, more can have to follow before it is right: shadow-[0_var(--my-size)_4px].
        if (fitting.Length == 0 && !(WholeStart.IsMatch(place.Before) && WholeEnd.IsMatch(place.Rest)))
        {
            return isCalculation ? [] : found.Where(static item => item.Verdict.State == VariableState.Wrong).Select(item => CreateItem(item.Name)).ToArray();
        }

        return fitting
            .Concat(found
                .Where(item => item.Verdict.State != VariableState.Valid && !Places.ContainsKey(item.Name) && ThemeVariables.IsOwnName(item.Name))
                .Select(item => CreateItem(item.Name, item.Verdict.Problem ?? DescribeGap(item.Name))))
            .ToArray();

        VariableVerdict Check(string name) => VariableClass.Check(place.Before + name + rest, theme);

        static int CountOpen(string text) => text.Count(static character => character == '(') - text.Count(static character => character == ')');

        // The class is right in Tailwind, but the library does not have it.
        string DescribeGap(string name) =>
            theme.TryGetValue(name, out var value, out var missing) ? $"'{name}' is {value.Description}, which TwClass does not support here" : missing;

        Suggestion CreateItem(string name, string? reason = null)
        {
            var hasValue = theme.TryGetValue(name, out var value, out var missing);
            var isColor = TailwindCssColorParser.TryParse(value.Text ?? string.Empty, out var color) && value.Type == CssTypes.Color;
            return new Suggestion(name, reason ?? (hasValue ? value.Text! : missing), isColor ? Format(color) : null);
        }
    }
}
