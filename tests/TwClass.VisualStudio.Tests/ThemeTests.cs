using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using TwClass.Theme;

namespace TwClass.VisualStudio.Tests;

/// <summary>
/// The VS Code extension is tested with the same cases in theme.test.ts.
/// </summary>
public class ThemeTests
{
    private static readonly ThemeVariables Defaults = Parse(string.Empty);

    /// <summary>
    /// What the library makes of each theme, written by tools/TwClass.ClassList.
    /// </summary>
    private static readonly JArray Results = Load("theme-results.json");

    private static readonly JArray Contexts = Load("theme-context-cases.json");

    public static TheoryData<string> ResultNames => [.. Results.Select(static item => (string)item["name"]!)];

    public static TheoryData<string> ContextNames => [.. Contexts.Select(static item => (string)item["name"]!)];

    [Theory]
    [MemberData(nameof(ResultNames))]
    public void Theme_Does_What_The_Library_Does(string name)
    {
        var result = Results.Single(item => (string?)item["name"] == name);
        var problems = new List<string>();

        var theme = ThemeVariables.Parse((string?)result["text"], (message, start, length) => problems.Add($"{start} {length} {message}"));

        Assert.Equal(result["problems"]!.Select(static item => $"{item[0]} {item[1]} {item[2]}"), problems);

        if ((string?)result["filter"] is not { } filter)
        {
            return;
        }

        var themed = ClassList.Embedded.Apply(theme).Suggest([]);
        Compare(isVariant: true, "Variants");
        Compare(isVariant: false, "Classes");

        void Compare(bool isVariant, string title)
        {
            var (before, after) = (Select(ClassList.Embedded.Suggest([])), Select(themed));

            Assert.Equal(
                result["changed" + title]!.Select(static item => ((string)item[0]!, (string?)item.ElementAtOrDefault(1) ?? "Variant", (string?)item.ElementAtOrDefault(2))).Order(),
                after.Except(before).Order());
            Assert.Equal(
                result["removed" + title]!.Select(static item => (string)item!).Order(StringComparer.Ordinal),
                before.Select(static item => item.Text).Except(after.Select(static item => item.Text)).Order(StringComparer.Ordinal));

            (string Text, string Detail, string? Color)[] Select(IEnumerable<Suggestion> items) =>
                [.. items.Where(item => item.IsVariant == isVariant)
                    .Select(static item => (Text: item.Text.TrimEnd(':'), item.Detail, item.Color))
                    .Where(item => Regex.IsMatch(item.Text, filter))];
        }
    }

    /// <summary>
    /// The colors that Avalonia has are in the class list. The build and this extension have a table of their own.
    /// </summary>
    [Fact]
    public void Color_Names_Have_The_Colors_Of_Avalonia()
    {
        var names = ClassList.Embedded.SuggestForTheme(new ThemeContext("--color-x", string.Empty, 0), Parse("--*: initial;")).Skip(1).ToArray();

        Assert.Equal(142, names.Length);
        Assert.All(names, static item =>
        {
            var list = ClassList.Embedded.Apply(Parse($"--color-x: {item.Text};"));
            Assert.Equal(item.Color, list.Suggest([]).Single(static color => color.Text == "bg-x").Color);
        });
    }

    [Fact]
    public void Default_Theme_Changes_Nothing() =>
        Assert.Equal(
            ClassList.Embedded.Suggest([]).Select(static item => (item.Text, item.Detail, item.Color)),
            ClassList.Embedded.Apply(Defaults).Suggest([]).Select(static item => (item.Text, item.Detail, item.Color)));

    [Theory]
    [MemberData(nameof(ContextNames))]
    public void Context_Matches_Shared_Case(string name)
    {
        var item = Contexts.Single(item => (string?)item["name"] == name);

        var context = ThemeContext.Find((string)item["before"]!, (string)item["after"]!);

        if (item["expected"] is not JObject expected)
        {
            Assert.Null(context);
            return;
        }

        Assert.NotNull(context);
        Assert.Equal((string?)expected["name"], context.Name);
        Assert.Equal((string?)expected["partial"], context.Partial);
        Assert.Equal((int)expected["after"]!, context.After);
    }

    [Fact]
    public void Variables_Follow_The_Size_And_Have_Swatches()
    {
        var list = ClassList.Embedded.Apply(Parse("--color-brand: #0af; --breakpoint-3xl: 120rem; --breakpoint-xs: 20rem;"));

        Assert.Equal("#00aaff", list.Suggest([]).Single(static item => item.Text == "bg-brand").Color);
        Assert.Equal(
            ["xs:", "sm:", "2xl:", "3xl:"],
            list.Suggest([]).Select(static item => item.Text).Where(static text => text is "xs:" or "sm:" or "2xl:" or "3xl:"));
        Assert.Contains(list.Suggest(["3xl"]), static item => item.Text == "p-4");
    }

    [Fact]
    public void Theme_Offers_Names_And_Values()
    {
        var theme = Parse("--color-brand: #0af; --spacing-gutter: 24px;");

        var names = At(null);
        Assert.Equal(["--spacing: ", "--breakpoint-", "--color-", "--container-", "--spacing-"], names.Take(5).Select(static item => item.Text));
        Assert.Equal([true, false, false, false, false], names.Take(5).Select(static item => item.IsOpen));
        Assert.Equal("48rem", names.Single(static item => item.Text == "--breakpoint-md: ").Detail);
        Assert.Equal("#fb2c36", names.Single(static item => item.Text == "--color-red-500: ").Color);
        Assert.Contains(names, static item => item.Text == "--color-*: ");
        Assert.Contains(names, static item => item.Text == "--*: ");

        Assert.Equal(["initial"], At("--color-*").Select(static item => item.Text));
        Assert.Equal(["48rem", "initial"], At("--breakpoint-md").Take(2).Select(static item => item.Text));
        Assert.Equal("#00aaff", At("--color-accent").Single(static item => item.Text == "var(--color-brand)").Color);
        Assert.Contains(At("--color-accent"), static item => item.Text == "rebeccapurple");
        Assert.Equal("24px", At("--container-tile").Single(static item => item.Text == "var(--spacing-gutter)").Detail);
        Assert.All(At("--container-tile"), static item => Assert.Null(item.Color));

        IReadOnlyList<Suggestion> At(string? name) => ClassList.Embedded.SuggestForTheme(new ThemeContext(name, string.Empty, 0), theme);
    }

    [Fact]
    public void Theme_Comes_From_The_Closest_App_On_Disk()
    {
        var root = Directory.CreateTempSubdirectory("twclass").FullName;

        try
        {
            Write("All.slnx", "");
            Write("One/App.axaml", "<Application><tw:Tw.Theme>--color-one: red;</tw:Tw.Theme></Application>");
            Write("Two/App.axaml", "<Application tw:Tw.Theme=\"--color-two: red;\" />");
            Write("Two/bin/Deep/App.axaml", "<Application tw:Tw.Theme=\"--color-copy: red;\" />");
            var files = new ThemeFiles();

            Assert.True(Find(files, "One/Views/Main.axaml").ContainsKey("one"));
            Assert.True(Find(files, "Two/bin.axaml").ContainsKey("two"));
            Assert.True(Find(files, "Shared/Main.axaml").ContainsKey("one"));

            // The text in the editor is newer.
            Assert.True(Find(files, "Two/App.axaml", "<A tw:Tw.Theme=\"--color-new: red;\" />").ContainsKey("new"));

            // The time decides, so set one that differs for sure.
            Write("Two/App.axaml", "<Application tw:Tw.Theme=\"--color-saved: red;\" />");
            File.SetLastWriteTimeUtc(Path.Combine(root, "Two/App.axaml"), DateTime.UtcNow.AddMinutes(1));
            Assert.True(Find(files, "Two/Main.axaml").ContainsKey("saved"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }

        void Write(string path, string text)
        {
            var file = Path.Combine(root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }

        IReadOnlyDictionary<string, Avalonia.Media.Color> Find(ThemeFiles files, string path, string axaml = "<Border />")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, path))!);
            return files.Find(Path.GetFullPath(Path.Combine(root, path)), axaml, TestContext.Current.CancellationToken).Variables.Colors;
        }
    }

    private static ThemeVariables Parse(string text) => ThemeVariables.Parse(text, static (message, _, _) => Assert.Fail(message));

    private static JArray Load(string name)
    {
        using var stream = typeof(ThemeTests).Assembly.GetManifestResourceStream(name);
        using var reader = new StreamReader(stream!);
        return JArray.Parse(reader.ReadToEnd());
    }
}
