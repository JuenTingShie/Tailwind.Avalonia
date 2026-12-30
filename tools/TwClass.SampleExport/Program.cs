using System.Text.Encodings.Web;
using System.Text.Json;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using TwClass.Sample;
using TwClass.Sample.Docs;

namespace TwClass.SampleExport;

/// <summary>
/// Writes the text and the code of every sample page as JSON, which the web site in samples/TwClass.Sample.Web
/// is built from. pages.ts over there describes the same shape.
/// </summary>
internal static class Program
{
    // The windows that the heights of the examples are measured for, and how much of them an example gets on the site.
    private static readonly Size WideWindow = new(1280, 900);
    private static readonly Size CompactWindow = new(390, 844);
    private const double WideStageWidth = 696;
    private const double CompactStageWidth = 350;

    private static int Main(string[] args)
    {
        if (args is not [var path])
        {
            Console.Error.WriteLine("Usage: TwClass.SampleExport <path of the JSON file>");
            return 1;
        }

        using var session = HeadlessUnitTestSession.StartNew(typeof(AppEntry));
        var pages = session.Dispatch(static () => SampleCatalog.Pages.Select(Export).ToList(), CancellationToken.None)
            .GetAwaiter().GetResult();

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(pages, new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true,
        }));
        Console.WriteLine($"{pages.Count} pages written to {path}");
        return 0;
    }

    private static PageData Export(SamplePage page)
    {
        // The page is shown once, because its helpers create their children and the code only then.
        var view = page.Create();
        var window = new Window { Width = WideWindow.Width, Height = WideWindow.Height, Content = view };
        window.Show();
        var docs = DocsBlocks.PageOf(view);
        var live = DocsBlocks.Live(docs);
        var sections = docs.Examples.OfType<DocsSection>()
            .Select(section => new SectionData(
                section.Heading, section.Summary, [.. DocsBlocks.Of(section).Select(block => ExportBlock(page, block, live.IndexOf(block)))]))
            .ToList();
        window.Close();

        return new PageData(
            page.Address,
            page.Section,
            page.Title,
            page.Name,
            page.Parent is not null,
            docs.Intro,
            docs.SupportedTitle,
            docs.Supported,
            docs.CollapsedRowCount,
            [.. docs.Utilities.Select(static row => new UtilityData(row.ClassName, row.AxamlStyle))],
            [.. docs.Utilities.SelectMany(static row => SampleClassIndex.SplitRow(row.ClassName)).Distinct()],
            SampleClassIndex.WordsOf(page.TypeName),
            docs.GapsTitle,
            docs.GapsBody,
            [.. docs.Gaps.Select(static gap => new GapData(gap.Title, gap.Text))],
            sections);
    }

    private static BlockData ExportBlock(SamplePage page, Control block, int number) => block switch
    {
        DocsNote note => new BlockData(note.Title, NoteText(note), null, null),
        DocsTable table => new BlockData(null, [], null, new TableData(
            table.NameHeading, table.TextHeading, [.. table.Rows.Select(static row => new TableRowData(row.Title, row.Text))])),
        TextBlock text => new BlockData(null, [text.Text ?? string.Empty], null, null),
        _ => new BlockData(null, [], new ExampleData(
            number,
            DocsBlocks.UsesWindow(block),
            MeasureHeight(page, number, WideWindow, WideStageWidth, compact: false),
            MeasureHeight(page, number, CompactWindow, CompactStageWidth, compact: true),
            (block as DocsExample)?.CodeLabel,
            [.. ((block as DocsExample)?.Snippets ?? []).Select(AxamlSnippetFormatter.Format).Select(Tokenize)]), null),
    };

    private static List<string> NoteText(DocsNote note) =>
        [.. new[] { note.Body }
            .Concat((note.Content as Control)?.GetSelfAndLogicalDescendants().OfType<TextBlock>().Select(static text => text.Text) ?? [])
            .OfType<string>()
            .Where(static text => text.Length > 0)];

    // The site only has to pick a color for each kind.
    private static List<TokenData> Tokenize(string code) =>
        [.. AxamlHighlighting.Tokenize(code).Select(static token => new TokenData(token.Kind.ToString(), token.Text))];

    // The site keeps this much space free until Avalonia is there, so that nothing below the example moves.
    private static int MeasureHeight(SamplePage page, int number, Size windowSize, double stageWidth, bool compact)
    {
        // Only code.
        if (number < 0)
        {
            return 0;
        }

        var height = 0;
        var view = page.Create();
        var stage = new DocsStage(view, DocsBlocks.Live(DocsBlocks.PageOf(view))[number])
        {
            StageWidth = stageWidth,
            HeightChanged = reported => height = reported,
        };
        stage.Classes.Set(SampleLayout.CompactDocsClass, compact);
        var window = new Window { Width = windowSize.Width, Height = windowSize.Height, Content = stage };
        window.Show();
        window.UpdateLayout();
        window.Close();
        return height;
    }
}

internal static class AppEntry
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseSkia()
            .WithInterFont()
            .WithSampleSerifFont()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

internal sealed record PageData(
    string Address,
    string Section,
    string Title,
    string Name,
    bool IsNested,
    string? Intro,
    string SupportedTitle,
    string? Supported,
    int CollapsedRowCount,
    List<UtilityData> Utilities,
    List<string> Classes,
    SampleClassIndex.PageWords Words,
    string GapsTitle,
    string? GapsBody,
    List<GapData> Gaps,
    List<SectionData> Sections);

internal sealed record UtilityData(string ClassName, string AxamlStyle);

internal sealed record GapData(string? Title, string Text);

internal sealed record SectionData(string? Heading, string? Summary, List<BlockData> Blocks);

/// <summary>
/// A note, or an example or a table when <paramref name="Example"/> or <paramref name="Table"/> is there.
/// </summary>
internal sealed record BlockData(string? Title, List<string> Text, ExampleData? Example, TableData? Table);

internal sealed record TableData(string? NameHeading, string? TextHeading, List<TableRowData> Rows);

internal sealed record TableRowData(string Title, string Text);

/// <param name="Number">
/// The number of the example on its page, or -1 when it is only code.
/// </param>
/// <param name="UsesWindow">
/// Whether the example looks at the size of the window.
/// </param>
/// <param name="WideHeight">
/// The height on a desktop window.
/// </param>
/// <param name="CompactHeight">
/// The height on a phone.
/// </param>
/// <param name="CodeLabel">
/// The label above the code.
/// </param>
/// <param name="Snippets">
/// The code, one list of colored parts per snippet.
/// </param>
internal sealed record ExampleData(
    int Number, bool UsesWindow, int WideHeight, int CompactHeight, string? CodeLabel, List<List<TokenData>> Snippets);

internal sealed record TokenData(string Kind, string Text);
