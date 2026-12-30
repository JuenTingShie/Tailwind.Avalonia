using System.IO;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio.Tests;

public class VariableSuggestionTests
{
    /// <summary>
    /// The cases the VS Code extension is tested with too: the start and the end of the list, and names that are not in it.
    /// </summary>
    private static readonly JArray Cases = LoadCases();

    public static TheoryData<string> CaseNames => [.. Cases.Select(static item => (string)item["name"]!)];

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void SuggestVariables_Matches_Shared_Case(string name)
    {
        var item = Cases.Single(item => (string?)item["name"] == name);
        var theme = ThemeVariables.Parse((string?)item["theme"], static (_, _, _) => { });
        var context = ClassContext.Find($"<Border tw:Tw.Class=\"{item["before"]}", $"{item["after"]}\" />");

        var items = ClassList.Embedded.Apply(theme).SuggestVariables(context!.Variants, context.Variable!, theme)
            .Select(static item => string.Join("|", new[] { item.Text, item.Detail, item.Color }.OfType<string>()))
            .ToArray();

        var first = Read("first");
        var last = Read("last");
        Assert.Equal(first, items.Take(first.Length));
        Assert.Equal(last, items.Skip(items.Length - last.Length));
        Assert.DoesNotContain(items, text => item["without"]!.Any(other => text.StartsWith((string)other! + "|", StringComparison.Ordinal)));
        Assert.True(first.Length > 0 || items.Length == 0);

        string[] Read(string key) => item[key]!.Select(static entry => string.Join("|", entry.Select(static part => (string)part!))).ToArray();
    }

    private static JArray LoadCases()
    {
        using var stream = typeof(VariableSuggestionTests).Assembly.GetManifestResourceStream("variable-suggestions.json");
        using var reader = new StreamReader(stream!);
        return JArray.Parse(reader.ReadToEnd());
    }
}
