using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;

namespace TailwindCSS.Avalonia.RenderTests.Borders;

public class OutlineRenderTests
{
    private const string White = "#ffffff";
    private const string Red = "#ff0000";

    // A 100x100 box from (50,50) to (150,150) on a white 200x200 window.
    private static Border Box(string classes)
    {
        var box = new Border { Width = 100, Height = 100, Background = Brushes.White };
        Tw.SetClass(box, "outline-[#ff0000] " + classes);
        Canvas.SetLeft(box, 50);
        Canvas.SetTop(box, 50);
        return box;
    }

    // A window's own template has the layer that outlines are drawn in; the test window has no theme.
    private static VisualLayerManager WithLayer(Control content) => new() { Child = content };

    private static RenderedFrame Render(Control content, double scaling = 1) =>
        RenderPlatformFixture.Render(WithLayer(content), 200, 200, scaling);

    private static RenderedFrame RenderBox(string classes, double scaling = 1) =>
        Render(new Canvas { Children = { Box(classes) } }, scaling);

    [Theory]
    [InlineData("outline-4", 46)]
    [InlineData("outline-4 outline-offset-2", 44)]
    [InlineData("outline-4 -outline-offset-4", 50)]
    public void Has_The_Exact_Width_And_Offset(string classes, int left) => RenderPlatformFixture.Run(() =>
    {
        foreach (var scaling in new[] { 1, 3 })
        {
            var frame = RenderBox(classes, scaling);
            var middle = 100 * scaling;

            ColorAssert.Near(White, frame[(left * scaling) - 1, middle]);
            ColorAssert.Near(Red, frame[left * scaling, middle]);
            ColorAssert.Near(Red, frame[((left + 4) * scaling) - 1, middle]);
            ColorAssert.Near(White, frame[(left + 4) * scaling, middle]);
        }
    });

    [Fact]
    public void Follows_The_Corner_Radius() => RenderPlatformFixture.Run(() =>
    {
        ColorAssert.Near(Red, RenderBox("outline-4")[47, 47]);
        ColorAssert.Near(White, RenderBox("outline-4 rounded-2xl")[47, 47]);
    });

    [Fact]
    public void Dashed_Has_Gaps_And_Double_Has_Two_Lines() => RenderPlatformFixture.Run(() =>
    {
        var dashed = RenderBox("outline-4 outline-dashed");
        var top = Enumerable.Range(50, 100).Select(x => dashed[x, 48].G).ToArray();
        Assert.Contains(top, green => green < 50);
        Assert.Contains(top, green => green > 200);

        var twoLines = RenderBox("outline-[6px] outline-double");
        ColorAssert.Near(Red, twoLines[44, 100]);
        ColorAssert.Near(White, twoLines[46, 100]);
        ColorAssert.Near(White, twoLines[47, 100]);
        ColorAssert.Near(Red, twoLines[49, 100]);
    });

    [Fact]
    public void Own_Clipping_Does_Not_Hide_It_But_That_Of_A_Parent_Does() => RenderPlatformFixture.Run(() =>
    {
        ColorAssert.Near(Red, RenderBox("outline-4 overflow-hidden")[47, 100]);

        var parent = new Canvas { Width = 100, Height = 100, ClipToBounds = true };
        var box = Box("outline-4");
        Canvas.SetLeft(box, 0);
        Canvas.SetTop(box, 0);
        parent.Children.Add(box);
        Canvas.SetLeft(parent, 50);
        Canvas.SetTop(parent, 50);

        ColorAssert.Near(White, Render(new Canvas { Children = { parent } })[47, 100]);
    });

    // TemplatedControl clips to its bounds by default.
    [Fact]
    public void Shows_Around_A_Button() => RenderPlatformFixture.Run(() =>
    {
        var button = new Button { Margin = new(50) };
        Tw.SetClass(button, "outline-4 outline-[#ff0000]");

        ColorAssert.Near(Red, Render(new Panel { Children = { button } })[47, 100]);
    });

    [Fact]
    public void Scrolls_And_Is_Clipped_With_The_Content() => RenderPlatformFixture.Run(() =>
    {
        var panel = new Canvas { Width = 200, Height = 1000, Children = { Box("outline-4") } };
        var presenter = new ScrollContentPresenter { Content = panel, CanVerticallyScroll = true, Margin = new(0, 40, 0, 0) };
        var window = new Window { Width = 200, Height = 200, Background = Brushes.White, Content = WithLayer(presenter) };
        window.Show();

        RenderedFrame Capture()
        {
            using var bitmap = window.CaptureRenderedFrame()!;
            return new RenderedFrame(bitmap);
        }

        // The box starts at 90 and the visible part at 40.
        ColorAssert.Near(Red, Capture()[100, 87]);

        presenter.Offset = new(0, 30);
        ColorAssert.Near(Red, Capture()[100, 57]);

        presenter.Offset = new(0, 52);
        var frame = Capture();
        ColorAssert.Near(White, frame[100, 36]);
        ColorAssert.Near(White, frame[100, 39]);
        ColorAssert.Near(Red, frame[47, 100]);
        window.Close();
    });

    [Fact]
    public void Disappears_With_The_Element() => RenderPlatformFixture.Run(() =>
    {
        ColorAssert.Near(White, RenderBox("outline-4 hidden")[47, 100]);
        ColorAssert.Near(White, RenderBox("outline-4 invisible")[47, 100]);
        ColorAssert.Near("#ff8080", RenderBox("outline-4 opacity-50")[47, 100]);

        var hiddenParent = new Canvas { Children = { Box("outline-4") }, IsVisible = false };
        ColorAssert.Near(White, Render(new Canvas { Children = { hiddenParent } })[47, 100]);

        var fadedParent = new Canvas { Children = { Box("outline-4") }, Opacity = 0.5 };
        ColorAssert.Near("#ff8080", Render(new Canvas { Children = { fadedParent } })[47, 100]);
    });

    [Fact]
    public void Follows_Later_Changes() => RenderPlatformFixture.Run(() =>
    {
        var box = Box("outline-4");
        var canvas = new Canvas { Children = { box } };
        var window = new Window { Width = 200, Height = 200, Background = Brushes.White, Content = WithLayer(canvas) };
        window.Show();

        RenderedFrame Capture()
        {
            using var bitmap = window.CaptureRenderedFrame()!;
            return new RenderedFrame(bitmap);
        }

        ColorAssert.Near(Red, Capture()[152, 100]);

        box.Width = 120;
        ColorAssert.Near(Red, Capture()[172, 100]);

        box.CornerRadius = new(20);
        ColorAssert.Near(White, Capture()[47, 47]);

        box.RenderTransform = new TranslateTransform(20, 0);
        ColorAssert.Near(White, Capture()[47, 100]);
        ColorAssert.Near(Red, Capture()[67, 100]);

        // An ancestor that is hidden and shown again.
        canvas.IsVisible = false;
        ColorAssert.Near(White, Capture()[67, 100]);
        canvas.IsVisible = true;

        box.IsVisible = false;
        ColorAssert.Near(White, Capture()[67, 100]);
        box.IsVisible = true;
        ColorAssert.Near(Red, Capture()[67, 100]);

        canvas.Children.Clear();
        ColorAssert.Near(White, Capture()[67, 100]);
        canvas.Children.Add(box);
        ColorAssert.Near(Red, Capture()[67, 100]);

        Tw.SetClass(box, null);
        ColorAssert.Near(White, Capture()[67, 100]);
        window.Close();
    });

    [Theory]
    [InlineData("", true)]
    [InlineData("outline-none", false)]
    [InlineData("outline-hidden", false)]
    [InlineData("focus-visible:outline-none", false)]
    [InlineData("focus-visible:outline-offset-[20px] focus-visible:outline-2", false)]
    public void An_Outline_Class_Replaces_The_Focus_Adorner_Of_The_Theme(string classes, bool isShown) => RenderPlatformFixture.Run(() =>
    {
        var button = new Button { Width = 100, Height = 100 };
        Canvas.SetLeft(button, 50);
        Canvas.SetTop(button, 50);
        Tw.SetClass(button, classes);
        var window = new Window { Width = 200, Height = 200, Background = Brushes.White };
        window.Styles.Add(new Style(static x => x.OfType<Button>())
        {
            Setters =
            {
                new Setter(Control.FocusAdornerProperty, new FuncTemplate<Control>(static () => new Border { Background = Brushes.Red })),
            },
        });
        window.Content = WithLayer(new Canvas { Children = { button } });
        window.Show();

        button.Focus(NavigationMethod.Tab);

        using var bitmap = window.CaptureRenderedFrame()!;
        ColorAssert.Near(isShown ? Red : White, new RenderedFrame(bitmap)[100, 100]);
        window.Close();
    });
}
