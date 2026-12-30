using System.IO;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio.Tests;

/// <summary>
/// The VS Code extension is tested with the same cases in colors.test.ts.
/// </summary>
public class ColorFinderTests
{
    private static readonly JArray Cases = Load("color-cases.json");

    private static readonly JArray ThemeCases = Load("theme-color-cases.json");

    public static TheoryData<string, string> CaseNames =>
        [.. Cases.Select(static item => ((string)item["classes"]!, (string?)item["theme"] ?? string.Empty))];

    public static TheoryData<string> ThemeNames => [.. ThemeCases.Select(static item => (string)item["theme"]!)];

    [Theory]
    [MemberData(nameof(ThemeNames))]
    public void Theme_Colors_Match_Shared_Case(string theme)
    {
        var item = ThemeCases.Single(item => (string?)item["theme"] == theme);

        var colors = Find($"<Application>\r\n  <tw:Tw.Theme>{theme}</tw:Tw.Theme></Application>", theme);

        Assert.Equal(item["expected"]!.Select(static color => (string)color!), colors);
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Colors_Match_Shared_Case(string classes, string theme)
    {
        var item = Cases.Single(item => (string?)item["classes"] == classes && ((string?)item["theme"] ?? string.Empty) == theme);

        var colors = Find($"<Border tw:Tw.Class=\"{classes}\" />", theme);

        Assert.Equal(item["expected"]!.Select(static color => (string)color!), colors);
    }

    [Fact]
    public void Finds_The_Classes_Of_Every_Attribute()
    {
        const string axaml = "<A tw:Tw.Class='bg-white\r\n  p-4' /><!-- <A tw:Tw.Class=\"bg-black\" /> --><B Tag=\"bg-black\" tw:Tw.Class=\"p-2 bg-black\" />";

        Assert.Equal(["bg-white #ffffff", "bg-black #000000"], Find(axaml, string.Empty));
    }

    private static IEnumerable<string> Find(string axaml, string theme)
    {
        var variables = ThemeVariables.Parse(theme, static (_, _, _) => { });
        return ColorFinder.Find(axaml, variables, theme.Length == 0 ? ClassList.Embedded : ClassList.Embedded.Apply(variables))
            .Select(mark => $"{axaml.Substring(mark.Start, mark.Length)} {mark.Color}");
    }

    private static JArray Load(string name)
    {
        using var stream = typeof(ColorFinderTests).Assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return JArray.Parse(reader.ReadToEnd());
    }
}
