using System.IO;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio.Tests;

/// <summary>
/// The VS Code extension is tested with the same cases in completion.test.ts, which describes their parts.
/// </summary>
public class SuggestionTests
{
    /// <summary>
    /// The files with cases, and what stands around the text of a case.
    /// </summary>
    private static readonly Dictionary<string, (string Start, string End, JArray Cases)> Files = new()
    {
        ["class-suggestions.json"] = ("<Border tw:Tw.Class=\"", "\" />", Load("class-suggestions.json")),
        ["variable-suggestions.json"] = ("<Border tw:Tw.Class=\"", "\" />", Load("variable-suggestions.json")),
        ["theme-suggestions.json"] = ("<tw:Tw.Theme>", "</tw:Tw.Theme>", Load("theme-suggestions.json")),
    };

    public static TheoryData<string, string> CaseNames
    {
        get
        {
            var names = new TheoryData<string, string>();

            foreach (var (file, (_, _, cases)) in Files)
            {
                foreach (var item in cases)
                {
                    names.Add(file, (string)item["name"]!);
                }
            }

            return names;
        }
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Suggestions_Match_Shared_Case(string file, string name)
    {
        var (start, end, cases) = Files[file];
        var item = cases.Single(item => (string?)item["name"] == name);
        var theme = ThemeVariables.Parse((string?)item["theme"], static (_, _, _) => { });
        var list = ClassList.Embedded.Apply(theme);

        foreach (var before in item["before"] is JArray several ? several.Select(static text => (string)text!) : [(string)item["before"]!])
        {
            Check(item, SuggestAt(list, theme, start + before, (string?)item["after"] + end));
        }
    }

    /// <summary>
    /// The same steps as in TwCompletionSource.
    /// </summary>
    private static IReadOnlyList<Suggestion> SuggestAt(ClassList list, ThemeVariables theme, string before, string after) =>
        ClassContext.Find(before, after) is not { } inClass ? list.SuggestForTheme(ThemeContext.Find(before, after)!, theme)
            : inClass.Variable is { } place ? list.SuggestVariables(inClass.Variants, place, theme)
            : list.Suggest(inClass.Variants);

    private static void Check(JToken item, IReadOnlyList<Suggestion> items)
    {
        var entries = items.Select(static item => string.Join("|", new[] { item.Text, item.Detail, item.Color }.OfType<string>())).ToArray();
        var (first, last, some) = (Read("first"), Read("last"), Read("with"));
        var included = Texts(item["with"]?.Select(static entry => entry[0]!));
        var excluded = Texts(item["without"]);

        if (item["all"] is not null || first.Length + last.Length + some.Length == 0)
        {
            Assert.Equal(Read("all"), entries);
        }

        Assert.Equal(first, entries.Take(first.Length));
        Assert.Equal(last, entries.Skip(entries.Length - last.Length));
        Assert.Equal(some, entries.Where((_, index) => included.Contains(items[index].Text)));
        Assert.DoesNotContain(items, item => excluded.Contains(item.Text));

        // A variant and the name of a theme variable end in a colon, and the next list opens after them.
        Assert.DoesNotContain(items, static item =>
            item.IsOpen != item.Text.TrimEnd(' ').EndsWith(':') || item.IsVariant != item.Text.EndsWith(':'));

        string[] Read(string key) =>
            item[key]?.Select(static entry => string.Join("|", entry.Select(static part => (string)part!))).ToArray() ?? [];

        static HashSet<string> Texts(IEnumerable<JToken>? texts) => [.. texts?.Select(static text => (string)text!) ?? []];
    }

    private static JArray Load(string name)
    {
        using var stream = typeof(SuggestionTests).Assembly.GetManifestResourceStream(name);
        using var reader = new StreamReader(stream!);
        return JArray.Parse(reader.ReadToEnd());
    }
}
