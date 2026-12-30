using System.IO;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio.Tests;

/// <summary>
/// The library wrote the answers while it ran. The VS Code extension is tested with the same cases in variables.test.ts, and
/// the build check in ClassAnalyzerTests.cs.
/// </summary>
public class VariableProblemsTests
{
    private static readonly JToken[] Cases = Load();

    public static TheoryData<string> CaseNames => [.. Cases.Select(static item => (string)item["name"]!)];

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Problems_Match_Shared_Case(string name)
    {
        var item = Cases.Single(item => (string?)item["name"] == name);
        var classes = ((string)item["classes"]!).Replace("&", "&amp;");

        var messages = Find($"<Border tw:Tw.Class=\"{classes}\" />", (string)item["theme"]!).Select(static mark => mark.Message);

        Assert.Equal(item["problems"]!.Select(static message => (string)message!), messages);
    }

    [Fact]
    public void Marks_The_Class_Where_It_Is_Written()
    {
        const string axaml = "<A tw:Tw.Class='p-4\r\n  [&amp;:hover]:bg-(--gone)' /><!-- <A tw:Tw.Class=\"bg-(--gone)\" /> -->";

        var mark = Assert.Single(Find(axaml, "--color-a: red;"));

        Assert.Equal("[&amp;:hover]:bg-(--gone)", axaml.Substring(mark.Start, mark.Length));
    }

    [Fact]
    public void Without_A_Theme_To_Read_Only_Types_Are_Checked()
    {
        const string axaml = "<A tw:Tw.Class=\"bg-(--gone) bg-red-500/(--gone) shadow-[0_0_4px_var(--gone)] bg-(--color-red-500) text-(--text-lg)\" />";

        Assert.Equal(
            "Tw.Class cannot use the variable in 'text-(--text-lg)': '--text-lg' is a length, which the text color cannot be. Write text-(length:--text-lg) for the font size.",
            Assert.Single(Find(axaml, null)).Message);
    }

    private static IEnumerable<(string Message, int Start, int Length)> Find(string axaml, string? theme) =>
        VariableProblems.Find(axaml, ThemeVariables.Parse(theme, static (_, _, _) => { }), isWritten: theme is not null);

    private static JToken[] Load()
    {
        using var stream = typeof(VariableProblemsTests).Assembly.GetManifestResourceStream("problem-results.json")!;
        using var reader = new StreamReader(stream);
        return [.. JObject.Parse(reader.ReadToEnd())["cases"]!];
    }
}
