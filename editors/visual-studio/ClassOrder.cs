using System.IO;
using System.Text.RegularExpressions;
using TwClass.Colors;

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

    /// <summary>
    /// Finds the place of a class without variants, or null when there is no such class.
    /// </summary>
    public static int? FindPlace(string utility)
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
    public static int IndexOfModifier(string name)
    {
        var depth = 0;

        for (var index = 0; index < name.Length; index++)
        {
            switch (name[index])
            {
                case '[':
                    depth++;
                    break;

                case ']':
                    depth--;
                    break;

                case '/' when depth == 0:
                    return index;
            }
        }

        return -1;
    }

    public static string ReadResource(string name)
    {
        using var stream = typeof(ClassOrder).Assembly.GetManifestResourceStream(name);
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd();
    }

    private static int CompareNumbers(string left, string right) =>
        left.Length != right.Length ? left.Length - right.Length : string.CompareOrdinal(left, right);

    private static int? Find(string name, string suffix)
    {
        if (FindPattern(name, suffix) is { } exact)
        {
            return exact;
        }

        var bracket = name.IndexOf("-[", StringComparison.Ordinal);

        if (bracket > 0 && name.EndsWith("]", StringComparison.Ordinal))
        {
            var prefix = name.Substring(0, bracket + 1);

            if ((FindPattern(prefix, KindOf(name.Substring(bracket + 2, name.Length - bracket - 3)) + suffix) ?? FindPattern(prefix, "*" + suffix)) is { } place)
            {
                return place;
            }

            name = name.Substring(0, bracket);
        }

        for (var dash = name.LastIndexOf('-'); dash > 0; dash = name.LastIndexOf('-', dash - 1))
        {
            var prefix = name.Substring(0, dash + 1);
            var isNumber = dash + 1 < name.Length && name[dash + 1] is >= '0' and <= '9';

            if (((isNumber ? FindPattern(prefix, "0" + suffix) : null) ?? FindPattern(prefix, "*" + suffix)) is { } place)
            {
                return place;
            }
        }

        return null;
    }

    private static int? FindPattern(string prefix, string end) => Places.Value.TryGetValue(prefix + end, out var place) ? place : null;

    private static string KindOf(string value) =>
        TailwindCssColorParser.TryParse(value.Replace('_', ' ').Trim(), out _) ? "[#]" : NumberValue.IsMatch(value) ? "[0]" : "[*]";
}
