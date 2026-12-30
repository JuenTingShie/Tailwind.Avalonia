using System.Collections.Immutable;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace TwClass.Analyzers.Tests;

/// <summary>
/// What the build says about a variable in <c>tw:Tw.Class</c>.
/// </summary>
public class ClassAnalyzerTests
{
    private static readonly ProblemCase[] Cases = ReadCases();

    public static TheoryData<string> CaseNames => [.. Cases.Select(static item => item.Name)];

    private static Task<ImmutableArray<Diagnostic>> Analyze(params (string Path, string Source)[] files) =>
        AnalyzerRunner.Analyze(new ClassAnalyzer(), files);

    private static string App(string theme) => $"<Application xmlns:tw=\"using:TwClass\"><tw:Tw.Theme>{theme}</tw:Tw.Theme></Application>";

    private static string View(string classes) => $"<Border xmlns:tw=\"using:TwClass\" tw:Tw.Class=\"{classes}\" />";

    /// <summary>
    /// The library wrote the answers while it ran. Both editor extensions are tested with the same cases.
    /// </summary>
    [Theory]
    [MemberData(nameof(CaseNames))]
    public async Task Build_Says_The_Same_As_The_Running_App(string name)
    {
        var item = Cases.Single(item => item.Name == name);

        var diagnostics = await Analyze(("App.axaml", App(item.Theme)), ("View.axaml", View(item.Classes.Replace("&", "&amp;"))));

        Assert.Equal(item.Problems, diagnostics.Select(static diagnostic => diagnostic.GetMessage()));
        Assert.All(diagnostics, static diagnostic => Assert.Equal("View.axaml", diagnostic.Location.GetLineSpan().Path));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task Position_Is_That_Of_The_Class(string lineBreak)
    {
        var source = "<Border xmlns:tw=\"using:TwClass\"\n    tw:Tw.Class=\"p-4\n        hover:bg-(--gone) m-2\" />".Replace("\n", lineBreak);

        var span = Assert.Single(await Analyze(("App.axaml", App("--color-a: red;")), ("Views/Main.axaml", source))).Location.GetLineSpan();

        Assert.Equal("Views/Main.axaml", span.Path);
        Assert.Equal(new LinePositionSpan(new LinePosition(2, 8), new LinePosition(2, 25)), span.Span);
    }

    [Theory]
    [InlineData("<Border xmlns:tw='using:TwClass' tw:Tw.Class='p-4&#10;[&amp;:hover]:bg-(--gone)' />", "[&amp;:hover]:bg-(--gone)")]
    [InlineData("<Border xmlns:x=\"clr-namespace:TwClass;assembly=TwClass\"><x:Tw.Class>p-4 <!-- one --> bg-(--gone)</x:Tw.Class></Border>", "bg-(--gone)")]
    public async Task Every_Way_To_Write_It_Is_Read(string source, string marked) =>
        Assert.Equal(marked, AnalyzerRunner.MarkedText(Assert.Single(await Analyze(("App.axaml", App("--color-a: red;")), ("View.axaml", source))), source));

    [Theory]
    [InlineData("<Border xmlns:tw=\"using:TwClass\" tw:Tw.Class=\"{Binding Gone, StringFormat=bg-(--gone)}\" />")]
    [InlineData("<Border xmlns:tw=\"using:Other\" tw:Tw.Class=\"bg-(--gone)\" />")]
    [InlineData("<Border xmlns:tw=\"using:TwClass\" Tag=\"bg-(--gone)\" tw:Tw.Class=\"p-4\" />")]
    [InlineData("<Border xmlns:tw=\"using:TwClass\"><!-- tw:Tw.Class=\"bg-(--gone)\" --></Border>")]
    [InlineData("<Border xmlns:tw=\"using:TwClass\" tw:Tw.Class=\"bg-(--gone)")]
    public async Task Other_Text_Is_Left_Alone(string source) => Assert.Empty(await Analyze(("App.axaml", App("--color-a: red;")), ("View.axaml", source)));

    /// <summary>
    /// The theme can be set in C#, where the build does not see it.
    /// </summary>
    [Theory]
    [InlineData("<Application xmlns:tw=\"using:TwClass\" />")]
    [InlineData("<Application xmlns:tw=\"using:TwClass\" tw:Tw.Theme=\"{x:Static brand:BrandTheme.Variables}\" />")]
    public async Task Without_A_Theme_To_Read_Only_Types_Are_Checked(string application)
    {
        var diagnostics = await Analyze(
            ("App.axaml", application),
            ("View.axaml", View("bg-(--gone) bg-red-500/(--gone) shadow-[0_0_4px_var(--gone)] text-(--color-red-501) bg-(--color-red-500) text-(--text-lg)")));

        Assert.Equal(
            "Tw.Class cannot use the variable in 'text-(--text-lg)': '--text-lg' is a length, which the text color cannot be. Write text-(length:--text-lg) for the font size.",
            Assert.Single(diagnostics).GetMessage());
    }

    [Fact]
    public async Task One_Of_Several_Themes_Is_Enough()
    {
        var diagnostics = await Analyze(
            ("One.axaml", App("--color-one: red; --my-both: red;")),
            ("Two.axaml", App("--color-two: red; --my-both: 1px;")),
            ("View.axaml", View("bg-(--color-one) bg-(--color-two) bg-(--my-both) w-(--my-both) bg-(--color-three)")));

        Assert.Equal("Tw.Class cannot use the variable in 'bg-(--color-three)': the theme has no '--color-three'.", Assert.Single(diagnostics).GetMessage());
    }

    [Fact]
    public async Task Both_Checks_Can_Be_Set_Apart()
    {
        var file = ("App.axaml", "<Application xmlns:tw=\"using:TwClass\" tw:Tw.Theme=\"--color-a: redd;\" tw:Tw.Class=\"bg-(--gone)\" />");

        Assert.Equal("TWCLASS002", Assert.Single(await Analyze(file)).Id);
        Assert.Equal("TWCLASS001", Assert.Single(await AnalyzerRunner.Analyze(new ThemeAnalyzer(), file)).Id);
    }

    private static ProblemCase[] ReadCases()
    {
        using var stream = typeof(ClassAnalyzerTests).Assembly.GetManifestResourceStream("problem-results.json")!;
        return JsonDocument.Parse(stream).RootElement.GetProperty("cases").Deserialize<ProblemCase[]>(JsonSerializerOptions.Web)!;
    }

    private sealed record ProblemCase(string Name, string Theme, string Classes, string[] Problems);
}
