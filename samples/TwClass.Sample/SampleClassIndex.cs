using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace TwClass.Sample;

/// <summary>
/// Finds the pages that list a class or talk about something. The text comes from the embedded AXAML of the pages, so a
/// search does not have to build any page.
/// </summary>
internal static partial class SampleClassIndex
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> SourcesByPage = new(LoadSources);
    private static readonly Lazy<ILookup<string, ClassPattern>> PatternsByPage = new(LoadPatterns);
    private static readonly Lazy<IReadOnlyDictionary<string, PageWords>> WordsByPage = new(LoadWords);

    /// <summary>
    /// Returns the <see cref="SamplePage.TypeName"/> of every page that lists a class matching the text.
    /// </summary>
    public static HashSet<string> Find(string query)
    {
        var pages = Search(pattern => pattern.ClassName.StartsWith(query, StringComparison.OrdinalIgnoreCase) ? 1 : 0);
        return pages.Count > 0 ? pages : Search(pattern => pattern.Match(query));
    }

    /// <summary>
    /// Returns the <see cref="SamplePage.TypeName"/> of every page with all the words of the text, or with words that start
    /// like them. The descriptions only count when nothing else fits: "foreground" finds the classes that set it, and "button"
    /// the pages that show one.
    /// </summary>
    public static HashSet<string> FindWords(string query)
    {
        var words = SplitWords(query).ToList();
        var pages = With(static page => page.Reference);
        return pages.Count > 0 ? pages : With(static page => page.Reference.Concat(page.Text));

        HashSet<string> With(Func<PageWords, IEnumerable<string>> wordsOf) =>
            words.Count == 0
                ? []
                : WordsByPage.Value
                    .Where(page => words.All(word => wordsOf(page.Value).Any(known => known.StartsWith(word, StringComparison.Ordinal))))
                    .Select(page => page.Key)
                    .ToHashSet();
    }

    /// <summary>
    /// The words of a page that <see cref="FindWords"/> looks at.
    /// </summary>
    internal static PageWords WordsOf(string typeName) => WordsByPage.Value[typeName];

    // Keeps the best matches only: border-t-2 fits border-t-<number> better than border-<color>.
    private static HashSet<string> Search(Func<ClassPattern, int> score)
    {
        var scores = PatternsByPage.Value
            .Select(page => (Page: page.Key, Score: page.Max(score)))
            .Where(page => page.Score > 0)
            .ToList();
        var best = scores.Select(page => page.Score).DefaultIfEmpty().Max();

        return scores.Where(page => page.Score == best).Select(page => page.Page).ToHashSet();
    }

    /// <summary>
    /// The single classes of a table row such as <c>px-&lt;n&gt; / py-&lt;n&gt;</c> or <c>items-start / end / center</c>.
    /// </summary>
    internal static IEnumerable<string> SplitRow(string row)
    {
        var parts = row.Split(" / ");
        yield return parts[0];

        // A short part replaces the end of the first class: as many words as it has itself.
        var words = parts[0].Split('-');

        foreach (var part in parts.Skip(1))
        {
            yield return part;

            var ending = part.TrimStart('-');
            var kept = words.Length - ending.Split('-').Length;

            if (kept > 0 && !ending.StartsWith(words[0] + "-", StringComparison.Ordinal))
            {
                yield return string.Join('-', words.Take(kept)) + "-" + ending;
            }
        }
    }

    private static IReadOnlyDictionary<string, string> LoadSources()
    {
        var assembly = typeof(SampleClassIndex).Assembly;

        return assembly.GetManifestResourceNames()
            .Where(static name => name.StartsWith("page:", StringComparison.Ordinal))
            .Select(name =>
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
                return reader.ReadToEnd();
            })
            .ToDictionary(static source => PageClass().Match(source).Groups[1].Value);
    }

    private static ILookup<string, ClassPattern> LoadPatterns() =>
        SourcesByPage.Value
            .SelectMany(static page => RowClassName().Matches(page.Value)
                .SelectMany(static match => SplitRow(WebUtility.HtmlDecode(match.Groups[1].Value)))
                .Select(className => (Page: page.Key, Pattern: new ClassPattern(className))))
            .ToLookup(static row => row.Page, static row => row.Pattern);

    private static IReadOnlyDictionary<string, PageWords> LoadWords() =>
        SourcesByPage.Value.ToDictionary(static page => page.Key, static page =>
        {
            var reference = Words(ReferenceText().Matches(page.Value));
            return new PageWords(reference, [.. Words(PageText().Matches(page.Value)).Except(reference)]);
        });

    private static IReadOnlyList<string> Words(MatchCollection matches) =>
        [.. matches.SelectMany(static match => SplitWords(WebUtility.HtmlDecode(string.Concat(match.Groups.Values.Skip(1).Select(static group => group.Value))))).Distinct().Order(StringComparer.Ordinal)];

    private static IEnumerable<string> SplitWords(string text) =>
        Word().Matches(text).Select(static match => match.Value.ToLowerInvariant());

    /// <param name="Reference">
    /// The words of the title and of the table with the classes and what they set, and the controls in the examples.
    /// </param>
    /// <param name="Text">
    /// Further words, from the descriptions and from the classes that do not work.
    /// </param>
    internal sealed record PageWords(IReadOnlyList<string> Reference, IReadOnlyList<string> Text);

    // Attributes, or the name of an element such as <Button.
    [GeneratedRegex(@"\b(?:Section|Title|ClassName|AxamlStyle)=""([^""]*)""|<([A-Z]\w*)[\s>]")]
    private static partial Regex ReferenceText();

    [GeneratedRegex(@"\b(?:Intro|Supported|Heading|Summary)=""([^""]*)""|<docs:DocsGap\s[^>]*?\bText=""([^""]*)""")]
    private static partial Regex PageText();

    [GeneratedRegex("[A-Za-z0-9]+")]
    private static partial Regex Word();

    [GeneratedRegex("x:Class=\"([^\"]*)\"")]
    private static partial Regex PageClass();

    [GeneratedRegex(" ClassName=\"([^\"]*)\"")]
    private static partial Regex RowClassName();

    /// <summary>
    /// A class from a utility table, where <c>&lt;number&gt;</c> and the like stand for a value.
    /// </summary>
    private sealed class ClassPattern
    {
        private readonly string _start;
        private readonly string _middle = string.Empty;
        private readonly string _end;
        private readonly string? _placeholder;

        public ClassPattern(string className)
        {
            ClassName = className;
            var open = className.IndexOf('<');
            _start = open < 0 ? className : className[..open];
            _end = string.Empty;

            if (open < 0)
            {
                return;
            }

            var close = className.IndexOf('>', open);
            var lastOpen = className.LastIndexOf('<');
            _placeholder = className[(open + 1)..close];
            _middle = lastOpen > close ? className[(close + 1)..lastOpen] : string.Empty;
            _end = className[(className.LastIndexOf('>') + 1)..];
        }

        public string ClassName { get; }

        /// <summary>
        /// How many characters around the placeholders match, or 0 when the class does not fit.
        /// </summary>
        public int Match(string query)
        {
            if (_placeholder is null ||
                query.Length <= _start.Length + _end.Length ||
                !query.StartsWith(_start, StringComparison.OrdinalIgnoreCase) ||
                !query.EndsWith(_end, StringComparison.OrdinalIgnoreCase) ||
                !query.AsSpan(_start.Length).Contains(_middle, StringComparison.Ordinal))
            {
                return 0;
            }

            var value = query[_start.Length];
            var fits = _placeholder switch
            {
                "color" or "name" or "side" or "mode" => char.IsAsciiLetter(value),
                "number" or "n" or "0-100" or "deg" or "ms" or "px" or "fraction" => char.IsAsciiDigit(value) || value == '.',
                _ => true,
            };

            return fits ? _start.Length + _end.Length : 0;
        }
    }
}
