using System.Text.RegularExpressions;
using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// Sorts classes as the Prettier plugin of Tailwind does. The VS Code extension has the same logic in classSorter.ts;
/// sort-cases.json and sort-layout-cases.json in class-list test both.
/// </summary>
internal static class ClassSorter
{
    private static readonly Regex TagsAndComments = new(
        @"<!--.*?(?:-->|\z)|<!\[CDATA\[.*?(?:\]\]>|\z)|<\?.*?(?:\?>|\z)|<[^\s<>/!?""'=]+", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    private static readonly Regex Attribute = new(
        @"\G\s+(?<name>[^\s=<>""'/]+)\s*=\s*(?:""(?<value>[^""<]*)""|'(?<value>[^'<]*)')", RegexOptions.CultureInvariant);

    private static readonly Regex AttributeName = new(@"\A[^:]+:Tw\.Class\z", RegexOptions.CultureInvariant);

    private static readonly Regex Spaces = new(@"(?:\s|&#(?:0*(?:9|10|13|32)|x0*(?:9|a|d|20));)+", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex Indentation = new(@"\G[ \t]*", RegexOptions.CultureInvariant);

    /// <summary>
    /// Sorts the classes of every tw:Tw.Class in an AXAML file, or of those that touch a range. Leaves out bindings, and
    /// attributes that are fine already.
    /// </summary>
    /// <param name="axaml">The text of the file.</param>
    /// <param name="theme">The theme of the app.</param>
    /// <param name="maxLength">Longer lists get a line for each variant. Never when it is 0.</param>
    /// <param name="indent">One level of indentation, such as four spaces.</param>
    /// <param name="lineBreak">The line break of the file.</param>
    /// <param name="range">The part of the file to sort, or null for all of it.</param>
    /// <returns>The parts to replace, from the start of the file to its end.</returns>
    public static IReadOnlyList<(int Start, int Length, string Text)> Sort(
        string axaml, ThemeVariables theme, int maxLength, string indent, string lineBreak, (int Start, int End)? range = null)
    {
        var changes = new List<(int Start, int Length, string Text)>();

        foreach (var (name, value) in FindClassLists(axaml))
        {
            if (range is { } part && (value.Index > part.End || value.Index + value.Length < part.Start))
            {
                continue;
            }

            var lines = SortClasses(Spaces.Split(value.Value).Where(static item => item.Length > 0), theme);
            var text = string.Join(" ", lines);

            if (maxLength > 0 && text.Length > maxLength && lines.Count > 1)
            {
                var lineStart = name.Index == 0 ? 0 : axaml.LastIndexOfAny(['\r', '\n'], name.Index - 1) + 1;
                var separator = lineBreak + Indentation.Match(axaml, lineStart).Value + indent;
                text = string.Concat(lines.Select(line => separator + line));
            }

            if (text != value.Value)
            {
                changes.Add((value.Index, value.Length, text));
            }
        }

        return changes;
    }

    /// <summary>
    /// Sorts classes. The first line has the classes without a variant, and each variant has a line of its own after it.
    /// </summary>
    public static IReadOnlyList<string> SortClasses(IEnumerable<string> classes, ThemeVariables theme)
    {
        var parsed = classes.Select(raw => new ParsedClass(raw, theme)).ToArray();
        var lines = new List<List<string>>();

        // Classes that Tailwind does not know, and marks such as group, come first and stay as they were.
        var first = parsed.Where(static item => item.Place is null).Select(static item => item.Raw).ToList();
        lines.Add(first);
        ParsedClass? previous = null;

        foreach (var item in parsed.Where(static item => item.Place is not null).OrderBy(static item => item))
        {
            if (item.Name == previous?.Name)
            {
                continue;
            }

            if (previous is null ? item.HasVariants : item.CompareVariants(previous) != 0)
            {
                lines.Add([]);
            }

            lines[lines.Count - 1].Add(item.Raw);
            previous = item;
        }

        return lines.Where(static line => line.Count > 0).Select(static line => string.Join(" ", line)).ToArray();
    }

    /// <summary>
    /// Finds the name and the value of each tw:Tw.Class in the tags of an AXAML file.
    /// </summary>
    private static IEnumerable<(Group Name, Group Value)> FindClassLists(string axaml)
    {
        foreach (Match tag in TagsAndComments.Matches(axaml))
        {
            if (tag.Value[1] is '!' or '?')
            {
                continue;
            }

            // A tag that is not finished ends the search in it.
            for (var attribute = Attribute.Match(axaml, tag.Index + tag.Length); attribute.Success; attribute = attribute.NextMatch())
            {
                var (name, value) = (attribute.Groups["name"], attribute.Groups["value"]);
                var text = value.Value.Trim();

                if (AttributeName.IsMatch(name.Value) && text.Length > 0 && text[0] != '{')
                {
                    yield return (name, value);
                }
            }
        }
    }

    private sealed class ParsedClass : IComparable<ParsedClass>
    {
        /// <summary>
        /// The last one of Tailwind's order first. Written twice, a variant counts once.
        /// </summary>
        private readonly List<Variant> _variants = [];

        public ParsedClass(string raw, ThemeVariables theme)
        {
            Raw = raw;
            Name = raw.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&apos;", "'").Replace("&amp;", "&");

            var parts = ClassContext.SplitVariants(Name);
            var utility = parts[parts.Count - 1];
            var variants = parts.Take(parts.Count - 1).Select(variant => Variant.Parse(variant, theme)).ToArray();

            // The important modifier (p-4!) does not change the place.
            utility = utility.Length > 1 && utility.EndsWith("!", StringComparison.Ordinal) ? utility.Substring(0, utility.Length - 1) : utility;
            Place = variants.Contains(null) ? null : ClassOrder.FindPlace(utility);

            foreach (var variant in variants.OfType<Variant>().OrderByDescending(static variant => variant))
            {
                if (_variants.Count == 0 || _variants[_variants.Count - 1].CompareTo(variant) != 0)
                {
                    _variants.Add(variant);
                }
            }
        }

        /// <summary>
        /// The class as it is written in the file, with entities such as &amp;amp;.
        /// </summary>
        public string Raw { get; }

        public string Name { get; }

        /// <summary>
        /// The place in Tailwind's style sheet, or null for an unknown class.
        /// </summary>
        public int? Place { get; }

        public bool HasVariants => _variants.Count > 0;

        public int CompareTo(ParsedClass other)
        {
            var order = CompareVariants(other);
            order = order != 0 ? order : Place.GetValueOrDefault().CompareTo(other.Place.GetValueOrDefault());
            return order != 0 ? order : ClassOrder.CompareNames(Name, other.Name);
        }

        /// <summary>
        /// Compares the last variants first, and the next ones when those are the same.
        /// </summary>
        public int CompareVariants(ParsedClass other) =>
            _variants.Zip(other._variants, static (one, two) => one.CompareTo(two)).FirstOrDefault(static order => order != 0) is var order and not 0
                ? order
                : _variants.Count - other._variants.Count;
    }
}
