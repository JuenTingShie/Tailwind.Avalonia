using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace Tailwind.Avalonia.RenderTests;

/// <summary>
/// Classes that change while the element is on screen. Whatever it had before, the element has to look like a new one
/// with the same classes.
/// </summary>
public class ClassChangeRenderTests
{
    private const int Width = 160;
    private const int Height = 100;

    private static readonly Dictionary<string, string[]> ClassesByElement = new()
    {
        ["Border"] =
        [
            "bg-red-500",
            "sm:bg-red-500 bg-blue-500",
            "bg-linear-to-r from-red-500 to-blue-500",
            "bg-red-500 bg-blend-multiply bg-linear-to-r from-sky-500",
            "border-4 border-green-500",
            "border-4 border-dashed",
            "border-2 border-dashed border-blue-500",
            "border-4 border-l-red-500 border-r-blue-500 rounded-lg",
            "bg-red-500 rounded-full",
            "bg-red-500 p-3 mask-radial-from-30% mask-clip-content",
            "shadow-lg bg-white",
            "ring-4 ring-red-500 inset-shadow-sm",
            "outline-4 outline-red-500",
            "outline-2 outline-dashed outline-blue-500 outline-offset-4",
            "bg-red-500 mask-r-from-50%",
            "bg-red-500 shadow-lg mask-b-from-20%",
            "bg-red-500 opacity-50",
            "bg-red-500 blur-sm",
            "bg-red-500 drop-shadow-lg",
            "bg-black/30 backdrop-blur-sm",
            "bg-red-500 rotate-45",
            "bg-red-500 translate-x-1/2 scale-50",
            "bg-red-500 perspective-near rotate-x-45",
            "bg-red-500 -rotate-y-135 backface-hidden",
            "bg-red-500 w-1/2 h-10",
            "bg-red-500 w-20 aspect-square",
            "bg-red-500 absolute top-2 left-4",
            "bg-red-500 absolute inset-x-2 bottom-1",
            "bg-red-500 self-center",
            "bg-red-500 relative left-2 -z-10",
            "invisible",
            "sm:hidden max-sm:bg-red-500 bg-blue-500",
        ],
        ["TextBlock"] =
        [
            "text-red-500",
            "text-xl font-bold",
            "uppercase",
            "indent-4",
            "tab-8",
            "line-clamp-1",
            "break-all w-10",
            "whitespace-pre-line",
            "underline decoration-red-500",
            "underline decoration-wavy",
            "text-shadow-lg",
            "text-shadow-lg drop-shadow-md",
            "leading-8 tracking-wide",
            "text-right",
            "break-all uppercase indent-4 w-16",
            "bg-current text-sky-500",
            "bg-clip-text text-transparent bg-linear-to-r from-red-500 to-blue-500",
        ],
        ["Image with a drawing"] =
        [
            "object-none object-bottom",
            "object-cover object-left w-10 h-10",
        ],
        ["Image"] =
        [
            "grayscale",
            "invert",
            "grayscale mix-blend-multiply",
            "mix-blend-multiply",
            "sepia object-cover",
            "object-none object-right",
            "invert object-none object-bottom",
            "invert mask-r-from-50%",
            "blur-sm invert",
            "sm:grayscale max-sm:invert",
            "hue-rotate-90 w-1/2",
        ],
        ["Grid"] =
        [
            "grid-cols-3",
            "grid-cols-2 gap-4",
            "grid-cols-[50px_1fr] grid-rows-2",
            "grid-flow-col grid-rows-2",
            "grid-cols-3 *:col-span-2",
            "grid-cols-3 *:col-span-full",
            "grid-cols-2 items-center justify-items-center",
            "grid-cols-2 items-end justify-items-end",
            "*:absolute *:right-0",
            "*:rotate-x-45 perspective-near",
            "*:opacity-50",
        ],
        ["StackPanel"] =
        [
            "gap-4",
            "space-y-4",
            "divide-y-4 divide-red-500",
            "divide-y-4 divide-dashed divide-blue-500",
            "flex-row gap-2",
            "items-center",
            "items-end",
            "*:rounded-lg",
            "text-red-500 uppercase",
        ],
        ["FlexPanel"] =
        [
            "flex-row-reverse",
            "flex-col gap-2",
            "justify-between items-center",
            "*:flex-1",
            "*:mx-auto",
            "*:last:order-first",
        ],
    };

    public static TheoryData<string, string> Rows()
    {
        var rows = new TheoryData<string, string>();

        foreach (var (element, lists) in ClassesByElement)
        {
            foreach (var classes in lists)
            {
                rows.Add(element, classes);
            }
        }

        return rows;
    }

    private static Border Box(double width, double height, IBrush color) => new() { Width = width, Height = height, BorderBrush = color, BorderThickness = new Thickness(5) };

    private static RenderTargetBitmap Picture(IBrush color, int height = 30)
    {
        var picture = new RenderTargetBitmap(new PixelSize(60, height));
        using var context = picture.CreateDrawingContext();
        context.FillRectangle(color, new Rect(0, 0, 60, height));
        context.FillRectangle(Brushes.Orange, new Rect(30, 10, 30, 20));
        return picture;
    }

    private static Control Create(string element) => element switch
    {
        "Border" => new Border { MinWidth = 30, MinHeight = 20, Child = new TextBlock { Text = "Text" } },
        "TextBlock" => new TextBlock { Text = "One  line\nand\tanother one" },
        "TextBlock with runs" => new TextBlock { Inlines = [new Run("One  line"), new Span { Inlines = [new Run(" and another") { Foreground = Brushes.Green }] }] },
        "Image with a drawing" => ImageWithDrawing(),
        "Image" => new Image { Source = Picture(Brushes.SteelBlue), MaxHeight = 60 },
        "Grid" => new Grid { Children = { Box(20, 20, Brushes.Red), Box(30, 10, Brushes.Green), Box(10, 30, Brushes.Blue), Box(15, 15, Brushes.Orange) } },
        "StackPanel" => new StackPanel { Children = { new Border { Child = new TextBlock { Text = "one" } }, new Border { MinHeight = 10, Background = Brushes.Teal }, new Border { MinHeight = 10 } } },
        "FlexPanel" => new FlexPanel { Children = { Box(20, 20, Brushes.Red), Box(30, 10, Brushes.Green), Box(10, 30, Brushes.Blue) } },
        _ => throw new ArgumentOutOfRangeException(nameof(element)),
    };

    private static Image ImageWithDrawing()
    {
        var drawing = new GeometryDrawing { Geometry = new RectangleGeometry(new Rect(0, 0, 60, 30)), Brush = Brushes.SteelBlue };
        return new Image { Source = new DrawingImage(drawing), Tag = drawing, MaxHeight = 60 };
    }

    /// <summary>
    /// What an application does while the classes stay: another text, another picture, and other children.
    /// </summary>
    private static void ChangeContent(Control element)
    {
        switch (element)
        {
            case Border border:
                border.Child = new TextBlock { Text = "Another text" };
                break;
            case TextBlock { Inlines: { Count: 2 } inlines }:
                ((Run)((Span)inlines[1]).Inlines[0]).Text = " and more";
                ((Run)inlines[0]).Text = "Two  words";
                break;
            case TextBlock text:
                text.Text = "Two  words\nand\tmore";
                break;
            case Image { Tag: GeometryDrawing drawing }:
                drawing.Brush = Brushes.Purple;
                break;
            case Image image:
                image.Source = Picture(Brushes.Purple, 50);
                break;
            case Panel panel:
                panel.Children.RemoveAt(0);
                panel.Children.Add(Box(25, 25, Brushes.Purple));
                break;
        }
    }

    private sealed class Stage : IDisposable
    {
        private readonly Panel _place = new() { Margin = new Thickness(10), Children = { new Border { Width = 40, Background = Brushes.Yellow } } };
        private readonly Window _window;

        public Stage(string element, string classes)
        {
            Element = Create(element);
            Tw.SetClass(Element, classes);
            _place.Children.Add(Element);
            _window = new Window { Width = Width, Height = Height, Background = Brushes.White, Content = new VisualLayerManager { Child = _place } };
            _window.Show();
        }

        public Control Element { get; }

        public void TakeOut()
        {
            _place.Children.Remove(Element);
            Draw();
        }

        public void PutBack() => _place.Children.Add(Element);

        /// <summary>
        /// The pixels once everything that a layout pass or a frame leads to is done.
        /// </summary>
        public RenderedFrame Draw()
        {
            for (var i = 0; i < 2; i++)
            {
                _window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                _window.CaptureRenderedFrame()?.Dispose();
            }

            using var bitmap = _window.CaptureRenderedFrame()!;
            return new RenderedFrame(bitmap);
        }

        public void Dispose() => _window.Close();
    }

    private static RenderedFrame DrawNew(string element, string classes)
    {
        using var stage = new Stage(element, classes);
        return stage.Draw();
    }

    private static RenderedFrame DrawNewWithOtherContent(string element, string classes)
    {
        using var stage = new Stage(element, "");
        ChangeContent(stage.Element);
        stage.TakeOut();
        Tw.SetClass(stage.Element, classes);
        stage.PutBack();
        return stage.Draw();
    }

    private static void AssertSame(RenderedFrame expected, Stage stage, string when)
    {
        var differences = stage.Draw().CountDifferences(expected);
        Assert.True(differences == 0, $"{differences} pixels differ from a new element {when}.");
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public void Classes_Can_Come_And_Go(string element, string classes) => RenderPlatformFixture.Run(() =>
    {
        var with = DrawNew(element, classes);
        var without = DrawNew(element, "");
        Assert.True(with.CountDifferences(without) > 0, "The classes change nothing that can be seen.");

        using var stage = new Stage(element, "");
        Tw.SetClass(stage.Element, classes);
        AssertSame(with, stage, "after the classes came");
        Tw.SetClass(stage.Element, "");
        AssertSame(without, stage, "after the classes went");
        Tw.SetClass(stage.Element, classes);
        AssertSame(with, stage, "after the classes came again");

        stage.TakeOut();
        stage.PutBack();
        AssertSame(with, stage, "after it was out of the window");

        stage.TakeOut();
        Tw.SetClass(stage.Element, "");
        stage.PutBack();
        AssertSame(without, stage, "after the classes went while it was out of the window");

        stage.TakeOut();
        Tw.SetClass(stage.Element, classes);
        stage.PutBack();
        AssertSame(with, stage, "after the classes came while it was out of the window");

        ChangeContent(stage.Element);
        AssertSame(DrawNewWithOtherContent(element, classes), stage, "after its content changed");
        Tw.SetClass(stage.Element, "");
        AssertSame(DrawNewWithOtherContent(element, ""), stage, "after the classes went from the other content");
    });

    [Theory]
    [InlineData("uppercase")]
    [InlineData("whitespace-pre-line capitalize")]
    [InlineData("indent-4")]
    [InlineData("break-all w-10")]
    public void Runs_Can_Change_While_The_Classes_Stay(string classes) => RenderPlatformFixture.Run(() =>
    {
        const string Element = "TextBlock with runs";
        using var stage = new Stage(Element, classes);
        stage.Draw();
        ChangeContent(stage.Element);
        AssertSame(DrawNewWithOtherContent(Element, classes), stage, "after its runs changed");
        Tw.SetClass(stage.Element, "");
        AssertSame(DrawNewWithOtherContent(Element, ""), stage, "after the classes went");
        Tw.SetClass(stage.Element, classes);
        AssertSame(DrawNewWithOtherContent(Element, classes), stage, "after the classes came again");
    });

    // Going through the list in both directions replaces classes for the same thing and for different ones.
    [Theory]
    [InlineData("Border")]
    [InlineData("TextBlock")]
    [InlineData("Image")]
    [InlineData("Image with a drawing")]
    [InlineData("Grid")]
    [InlineData("StackPanel")]
    [InlineData("FlexPanel")]
    public void Classes_Can_Replace_Each_Other(string element) => RenderPlatformFixture.Run(() =>
    {
        var lists = ClassesByElement[element];
        var expected = lists.ToDictionary(static classes => classes, classes => DrawNew(element, classes));
        using var stage = new Stage(element, "");
        var before = "";

        foreach (var classes in lists.Concat(lists.Reverse()).Concat(lists.Where(static (_, i) => i % 3 == 0)))
        {
            Tw.SetClass(stage.Element, classes);
            AssertSame(expected[classes], stage, $"after '{before}' became '{classes}'");
            before = classes;
        }
    });
}
