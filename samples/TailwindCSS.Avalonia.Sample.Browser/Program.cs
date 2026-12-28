using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Browser;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using TailwindCSS.Avalonia.Sample.Docs;

namespace TailwindCSS.Avalonia.Sample.Browser;

/// <summary>
/// The Avalonia part of the web site. It has no window of its own: examples.ts creates views in the page and says which
/// example each of them shows.
/// </summary>
internal static partial class Program
{
    private static readonly Dictionary<int, AvaloniaView> Views = [];

    // The examples of the open page that were shown. They are kept while the page is open, so an example that was
    // scrolled away comes back as the reader left it.
    private static readonly Dictionary<int, DocsStage> Stages = [];

    private static SamplePage? _page;
    private static Control? _pageView;
    private static List<Control> _blocks = [];

    private static Task Main() =>
        AppBuilder.Configure<ExamplesApp>()
            .WithInterFont()
            .WithSampleSerifFont()
            .SetupBrowserAppAsync(new BrowserPlatformOptions
            {
                // The default path, with a version so that the browser does not take the file of an earlier one out of its cache.
                FrameworkAssetPathResolver = static file =>
                    $"../_content/Avalonia.Browser/{file}?v={typeof(AvaloniaView).Assembly.GetName().Version}",
            });

    [JSExport]
    internal static void CreateView(int view, JSObject host) => Views[view] = new AvaloniaView(host);

    /// <summary>
    /// Shows an example in a view.
    /// </summary>
    /// <param name="view">
    /// A view from <see cref="CreateView"/>.
    /// </param>
    /// <param name="address">
    /// The <see cref="SamplePage.Address"/> of the page.
    /// </param>
    /// <param name="example">
    /// The number of the example on the page.
    /// </param>
    /// <param name="stageWidth">
    /// See <see cref="DocsStage.StageWidth"/>.
    /// </param>
    /// <param name="compact">
    /// Whether the page uses the styles for a narrow window.
    /// </param>
    /// <param name="heightChanged">
    /// Called with the height that the example needs.
    /// </param>
    [JSExport]
    internal static void Show(
        int view,
        string address,
        int example,
        double stageWidth,
        bool compact,
        [JSMarshalAs<JSType.Function<JSType.Number>>] Action<int> heightChanged)
    {
        if (_page?.Address != address)
        {
            Stages.Clear();
            _page = SampleCatalog.Pages.First(page => page.Address == address);
            _pageView = _page.Create();
            _blocks = DocsBlocks.Live(DocsBlocks.PageOf(_pageView));
        }

        if (!Stages.TryGetValue(example, out var stage))
        {
            Stages[example] = stage = CreateStage(example);
        }

        stage.Classes.Set(SampleLayout.CompactDocsClass, compact);
        stage.StageWidth = stageWidth;
        stage.HeightChanged = heightChanged;
        Views[view].Content = stage;
    }

    // A stage takes the styles of its page, so the examples of a page that has some come from a page each.
    private static DocsStage CreateStage(int example)
    {
        if (_pageView!.Styles.Count == 0)
        {
            return new DocsStage(_pageView, _blocks[example]);
        }

        var page = _page!.Create();
        return new DocsStage(page, DocsBlocks.Live(DocsBlocks.PageOf(page))[example]);
    }

    /// <summary>
    /// Follows a change of the width of the window.
    /// </summary>
    [JSExport]
    internal static void Resize(int view, double stageWidth, bool compact)
    {
        if (Views[view].Content is DocsStage stage)
        {
            stage.Classes.Set(SampleLayout.CompactDocsClass, compact);
            stage.StageWidth = stageWidth;
        }
    }

    /// <summary>
    /// Empties a view, so that it can show another example.
    /// </summary>
    [JSExport]
    internal static void Clear(int view)
    {
        if (Views[view].Content is DocsStage stage)
        {
            stage.HeightChanged = null;
            Views[view].Content = null;
        }
    }

    /// <summary>
    /// Whether something at a point of a view can still scroll in the direction the wheel turns.
    /// </summary>
    [JSExport]
    internal static bool CanScroll(int view, double x, double y, double deltaX, double deltaY)
    {
        return (Views[view].Content?.InputHitTest(new Point(x, y)) as Visual)?.GetSelfAndVisualAncestors()
            .OfType<ScrollViewer>()
            .Any(scroller => HasRoom(scroller.Offset.X, scroller.ScrollBarMaximum.X, deltaX) ||
                HasRoom(scroller.Offset.Y, scroller.ScrollBarMaximum.Y, deltaY)) == true;

        static bool HasRoom(double offset, double maximum, double delta) =>
            delta < 0 ? offset > 0.5 : delta > 0 && offset < maximum - 0.5;
    }

    [JSExport]
    internal static void SetTheme(bool dark) =>
        Application.Current!.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
}

/// <summary>
/// The sample app with its styles, but without the shell that it opens elsewhere.
/// </summary>
internal sealed class ExamplesApp : App
{
    public override void OnFrameworkInitializationCompleted()
    {
    }
}
