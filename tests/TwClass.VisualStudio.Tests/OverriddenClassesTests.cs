using System.IO;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio.Tests;

/// <summary>
/// The VS Code extension is tested with the same cases in overridden.test.ts.
/// </summary>
public class OverriddenClassesTests
{
    private static readonly JArray Cases = Load();

    public static TheoryData<string, string> CaseNames =>
        [.. Cases.Select(static item => ((string)item["classes"]!, (string?)item["theme"] ?? string.Empty))];

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Marks_Match_Shared_Case(string classes, string theme)
    {
        var item = Cases.Single(item => (string?)item["classes"] == classes && ((string?)item["theme"] ?? string.Empty) == theme);

        var messages = Find($"<Border tw:Tw.Class=\"{classes}\" />", theme).Select(static mark => mark.Message);

        Assert.Equal(item["expected"]!.Select(static message => (string)message!), messages);
    }

    [Fact]
    public void Marks_The_Class_Where_It_Is_Written()
    {
        const string axaml = "<A tw:Tw.Class='pt-2 p-2\r\n  p-4' /><!-- <A tw:Tw.Class=\"p-4 p-2\" /> --><B tw:Tw.Class=\"[&amp;:hover]:p-2 [&amp;:hover]:p-4\" />";

        var marks = Find(axaml, string.Empty).ToArray();

        Assert.Equal(["p-2", "[&amp;:hover]:p-2"], marks.Select(static mark => axaml.Substring(mark.Start, mark.Length)));
        Assert.Equal(axaml.IndexOf(" p-2", StringComparison.Ordinal) + 1, marks[0].Start);
    }

    private static IEnumerable<(string Message, int Start, int Length)> Find(string axaml, string theme)
    {
        var variables = ThemeVariables.Parse(theme, static (_, _, _) => { });
        return OverriddenClasses.Find(axaml, variables, theme.Length == 0 ? ClassList.Embedded : ClassList.Embedded.Apply(variables));
    }

    private static JArray Load()
    {
        using var stream = typeof(OverriddenClassesTests).Assembly.GetManifestResourceStream("overridden-cases.json")!;
        using var reader = new StreamReader(stream);
        return JArray.Parse(reader.ReadToEnd());
    }
}
