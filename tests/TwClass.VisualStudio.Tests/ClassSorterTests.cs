using System.IO;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio.Tests;

/// <summary>
/// The VS Code extension is tested with the same cases in sort.test.ts.
/// </summary>
public class ClassSorterTests
{
    private static readonly ThemeVariables Defaults = Parse(string.Empty);

    private static readonly JArray Layouts = Load("sort-layout-cases.json");

    public static TheoryData<string> LayoutNames => [.. Layouts.Select(static item => (string)item["name"]!)];

    [Theory]
    [InlineData("order-cases.json")]
    [InlineData("variable-cases.json")]
    public void Order_Of_All_Classes_Is_The_One_Of_Tailwind(string cases) => AssertOrder([.. Load(cases).Select(static item => (string)item!)]);

    [Fact]
    public void Order_With_Variants_Is_The_One_Of_Tailwind() =>
        Assert.All(Load("sort-cases.json"), static item => AssertOrder(((string)item!).Split(' ')));

    [Theory]
    [MemberData(nameof(LayoutNames))]
    public void Layout_Matches_Shared_Case(string name)
    {
        var item = Layouts.Single(item => (string?)item["name"] == name);
        var theme = Parse((string?)item["theme"] ?? string.Empty);
        var after = (string)item["after"]!;

        Assert.Equal(after, Sort((string)item["before"]!));

        // Sorting again changes nothing.
        Assert.Equal(after, Sort(after));

        string Sort(string axaml) =>
            ClassSorter.Sort(axaml, theme, (int?)item["maxLength"] ?? 100, (string?)item["indent"] ?? "    ", (string?)item["lineBreak"] ?? "\n")
                .Reverse()
                .Aggregate(axaml, static (text, change) => text.Remove(change.Start, change.Length).Insert(change.Start, change.Text));
    }

    [Fact]
    public void Range_Only_Sorts_The_Classes_That_It_Touches()
    {
        const string axaml = "<A tw:Tw.Class=\"p-4 flex\" /><B tw:Tw.Class=\"p-4 flex\" />";

        var changes = ClassSorter.Sort(axaml, Defaults, 100, "    ", "\n", (axaml.IndexOf("<B", StringComparison.Ordinal), axaml.Length));

        Assert.Equal([(axaml.LastIndexOf("p-4", StringComparison.Ordinal), 8, "flex p-4")], changes);
    }

    /// <summary>
    /// The same classes in other orders: turned around, and by name.
    /// </summary>
    private static void AssertOrder(string[] expected)
    {
        foreach (var written in new[] { expected, [.. expected.AsEnumerable().Reverse()], [.. expected.Order(StringComparer.Ordinal)] })
        {
            Assert.Equal(string.Join(" ", expected), string.Join(" ", ClassSorter.SortClasses(written, Defaults)));
        }
    }

    private static ThemeVariables Parse(string text) => ThemeVariables.Parse(text, static (_, _, _) => { });

    private static JArray Load(string name)
    {
        using var stream = typeof(ClassSorterTests).Assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return JArray.Parse(reader.ReadToEnd());
    }
}
