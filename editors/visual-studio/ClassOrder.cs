using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using TwClass.Colors;
using TwClass.Core;
using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// The place of a class in Tailwind's style sheet. The library does the same in Tw.ClassOrder.cs, and the VS Code
/// extension in classOrder.ts. editors/class-list/order.mjs explains the patterns of class-order.txt.
/// </summary>
internal static class ClassOrder
{
    private static readonly Regex NumberValue = new(@"\A[+\-.]*[0-9]", RegexOptions.CultureInvariant);

    private static readonly Regex NameParts = new("[0-9]+|[^0-9]", RegexOptions.CultureInvariant);

    private static readonly Lazy<Dictionary<string, int>> Places = new(static () =>
        ReadResource("class-order.txt")
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .SelectMany(static (line, place) => line.Split(' ').Select(pattern => (Pattern: pattern, Place: place)))
            .ToDictionary(static item => item.Pattern, static item => item.Place, StringComparer.Ordinal));

    private static readonly Lazy<Dictionary<string, string[]>> Properties = new(static () =>
        JArray.Parse(ReadResource("class-properties.json"))
            .SelectMany(static entry => ((string)entry[1]!).Split(' ').Select(name => (Name: name, Properties: ((string)entry[0]!).Split(' '))))
            .ToDictionary(static item => item.Name, static item => item.Properties, StringComparer.Ordinal));

    /// <summary>
    /// The place of a pattern: the number of its line.
    /// </summary>
    public static int PlaceOf(string pattern) => Places.Value[pattern];

    /// <summary>
    /// The CSS properties that a class without variants sets.
    /// </summary>
    /// <param name="utility">The class. Some set others than the rest of their pattern.</param>
    /// <param name="pattern">Its pattern.</param>
    public static IReadOnlyList<string> PropertiesOf(string utility, string pattern) =>
        Properties.Value.TryGetValue(utility, out var properties) || Properties.Value.TryGetValue(pattern, out properties) ? properties : [];

    /// <summary>
    /// Finds the pattern for a class without variants, or null when there is no such class.
    /// </summary>
    public static string? FindPattern(string utility)
    {
        var name = utility.StartsWith("-", StringComparison.Ordinal) ? utility.Substring(1) : utility;
        var slash = IndexOfModifier(name);
        var plain = slash > 0 ? name.Substring(0, slash) : name;

        return (slash > 0 ? Find(plain, "/") ?? Find(plain, string.Empty) : null) ?? Find(name, string.Empty);
    }

    /// <summary>
    /// Compares two classes in the same place as Tailwind does: numbers by their value, so that p-10 comes after p-4.
    /// </summary>
    public static int CompareNames(string left, string right)
    {
        // Whole numbers are one part, everything else is a part for each character.
        var ones = NameParts.Matches(left);
        var others = NameParts.Matches(right);

        for (var index = 0; index < Math.Min(ones.Count, others.Count); index++)
        {
            var (one, other) = (ones[index].Value, others[index].Value);

            if (one == other)
            {
                continue;
            }

            var order = char.IsDigit(one[0]) && char.IsDigit(other[0]) ? CompareNumbers(one.TrimStart('0'), other.TrimStart('0')) : 0;
            return order != 0 ? order : string.CompareOrdinal(one, other);
        }

        return ones.Count - others.Count;
    }

    /// <summary>
    /// The position of the slash of a modifier (bg-red-500/50), or -1. The slash in bg-[url(a/b.png)] is not one.
    /// </summary>
    public static int IndexOfModifier(string name) => Brackets.IndexOutside(name.AsSpan(), '/');

    public static string ReadResource(string name)
    {
        using var stream = typeof(ClassOrder).Assembly.GetManifestResourceStream(name);
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd();
    }

    private static int CompareNumbers(string left, string right) =>
        left.Length != right.Length ? left.Length - right.Length : string.CompareOrdinal(left, right);

    private static string? Find(string name, string suffix)
    {
        if (FindKnown(name, suffix) is { } exact)
        {
            return exact;
        }

        if (FindVariable(name) is var (start, kinds))
        {
            var prefix = name.Substring(0, start + 1);

            if (kinds.Select(kind => FindKnown(prefix, kind + suffix)).FirstOrDefault(static pattern => pattern is not null) is { } pattern)
            {
                return pattern;
            }

            // Without a pattern of their own, the wider ones are for variables too.
            name = name.Substring(0, start);
        }

        var bracket = name.IndexOf("-[", StringComparison.Ordinal);

        if (bracket > 0 && name.EndsWith("]", StringComparison.Ordinal))
        {
            var prefix = name.Substring(0, bracket + 1);

            if ((FindKnown(prefix, KindOf(name.Substring(bracket + 2, name.Length - bracket - 3)) + suffix) ?? FindKnown(prefix, "*" + suffix)) is { } pattern)
            {
                return pattern;
            }

            name = name.Substring(0, bracket);
        }

        for (var dash = name.LastIndexOf('-'); dash > 0; dash = name.LastIndexOf('-', dash - 1))
        {
            var prefix = name.Substring(0, dash + 1);
            var isNumber = dash + 1 < name.Length && name[dash + 1] is >= '0' and <= '9';

            if (((isNumber ? FindKnown(prefix, "0" + suffix) : null) ?? FindKnown(prefix, "*" + suffix)) is { } pattern)
            {
                return pattern;
            }
        }

        return null;
    }

    /// <summary>
    /// Finds bg-(--name), bg-[var(--name)] and both with a type hint, which decides the place.
    /// </summary>
    private static (int Start, string[] Kinds)? FindVariable(string name)
    {
        var start = name.IndexOf("-(", StringComparison.Ordinal);
        start = start > 0 ? start : name.IndexOf("-[", StringComparison.Ordinal);

        if (start <= 0 || name[name.Length - 1] is not (')' or ']'))
        {
            return null;
        }

        var content = name.Substring(start + 2, Math.Max(name.Length - start - 3, 0));
        var hint = VariableClass.FindHint(content);

        return hint is not null ? (start, [$"({hint})", "(*)", "*"])
            : name[start + 1] == '(' || content.StartsWith("var(", StringComparison.Ordinal) ? (start, ["(*)", "*"])
            : null;
    }

    private static string? FindKnown(string prefix, string end) => Places.Value.ContainsKey(prefix + end) ? prefix + end : null;

    private static string KindOf(string value) =>
        TailwindCssColorParser.TryParse(value.Replace('_', ' ').Trim(), out _) ? "[#]" : NumberValue.IsMatch(value) ? "[0]" : "[*]";
}
