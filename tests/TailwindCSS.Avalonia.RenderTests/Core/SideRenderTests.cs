using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Core;

/// <summary>
/// Checks on which side of the screen the classes for one side land: start and end follow the direction, left and right
/// do not. Avalonia draws a right-to-left element mirrored, so the side in a Thickness is not always the side the user sees.
/// </summary>
public class SideRenderTests
{
    private const FlowDirection Ltr = FlowDirection.LeftToRight;
    private const FlowDirection Rtl = FlowDirection.RightToLeft;

    private const int WindowWidth = 200;
    private const int WindowHeight = 40;

    // The panel around the element goes from 40 to 160, and every class under test is 20 wide.
    private const int PanelLeft = 40;
    private const int PanelRight = 160;

    /// <summary>
    /// The direction of the parent and of the element, and whether the start of the element is on the right. As in CSS,
    /// only the direction of the element itself decides that.
    /// </summary>
    public static TheoryData<FlowDirection, FlowDirection, bool> Directions => new()
    {
        { Ltr, Ltr, false },
        { Rtl, Rtl, true },
        { Ltr, Rtl, true },
        { Rtl, Ltr, false },
    };

    /// <summary>
    /// The direction of the parent and of the element, for classes that neither of them may change.
    /// </summary>
    public static TheoryData<FlowDirection, FlowDirection> DirectionPairs => new()
    {
        { Ltr, Ltr },
        { Rtl, Rtl },
        { Ltr, Rtl },
        { Rtl, Ltr },
    };

    private static Panel Host(Control child, FlowDirection direction) =>
        new() { Children = { child }, FlowDirection = direction, Margin = new(PanelLeft, 0) };

    private static RenderedFrame Render(Control child, FlowDirection parentDirection) =>
        RenderPlatformFixture.Render(new Panel { Children = { Host(child, parentDirection) } }, WindowWidth, WindowHeight);

    private static Border Box(string classes, FlowDirection? direction)
    {
        var box = new Border { Background = Brushes.Lime, BorderBrush = Brushes.Red };
        if (direction is { } own)
        {
            box.FlowDirection = own;
        }

        Tw.SetClass(box, classes);
        return box;
    }

    private static void AssertSides(RenderedFrame frame, string left, string right)
    {
        ColorAssert.Near(left, frame[PanelLeft + 10, WindowHeight / 2]);
        ColorAssert.Near(right, frame[PanelRight - 10, WindowHeight / 2]);
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public void Border_Is_On_The_Side_Of_The_Text_Direction(FlowDirection parent, FlowDirection own, bool isStartOnRight) =>
        RenderPlatformFixture.Run(() =>
        {
            AssertSides(Render(Box(isStartOnRight ? "border-e-[20px]" : "border-s-[20px]", own), parent), "red", "lime");
            AssertSides(Render(Box(isStartOnRight ? "border-s-[20px]" : "border-e-[20px]", own), parent), "lime", "red");
        });

    [Theory]
    [MemberData(nameof(Directions))]
    public void Padding_Is_On_The_Side_Of_The_Text_Direction(FlowDirection parent, FlowDirection own, bool isStartOnRight) =>
        RenderPlatformFixture.Run(() =>
        {
            RenderedFrame Padded(string classes)
            {
                var box = Box(classes, own);
                box.Child = new Border { Background = Brushes.Blue };
                return Render(box, parent);
            }

            AssertSides(Padded(isStartOnRight ? "pe-5" : "ps-5"), "lime", "blue");
            AssertSides(Padded(isStartOnRight ? "ps-5" : "pe-5"), "blue", "lime");
        });

    [Theory]
    [MemberData(nameof(Directions))]
    public void Margin_Is_On_The_Side_Of_The_Text_Direction(FlowDirection parent, FlowDirection own, bool isStartOnRight) =>
        RenderPlatformFixture.Run(() =>
        {
            AssertSides(Render(Box(isStartOnRight ? "me-5" : "ms-5", own), parent), "white", "lime");
            AssertSides(Render(Box(isStartOnRight ? "ms-5" : "me-5", own), parent), "lime", "white");

            var negative = Render(Box(isStartOnRight ? "-ms-5" : "-me-5", own), parent);
            ColorAssert.Near("white", negative[PanelLeft - 10, WindowHeight / 2]);
            ColorAssert.Near("lime", negative[PanelRight + 10, WindowHeight / 2]);
        });

    // Avalonia never mirrors a TextBlock, so its padding needs the opposite side of that of a Border.
    [Theory]
    [MemberData(nameof(Directions))]
    public void TextBlock_Padding_And_Margin_Are_On_The_Side_Of_The_Text_Direction(
        FlowDirection parent,
        FlowDirection own,
        bool isStartOnRight) => RenderPlatformFixture.Run(() =>
    {
        (int First, int Last) Ink(string classes)
        {
            var text = new TextBlock { Text = "|", FontSize = 30, Foreground = Brushes.Black, FlowDirection = own };
            Tw.SetClass(text, classes);
            var frame = Render(text, parent);
            var dark = Enumerable.Range(0, WindowWidth).Where(x => frame[x, WindowHeight / 2].G < 128).ToArray();
            Assert.NotEmpty(dark);
            return (dark[0], dark[^1]);
        }

        foreach (var classes in new[] { "ps-5", "ms-5" })
        {
            var (first, last) = Ink(classes);
            Assert.InRange(isStartOnRight ? PanelRight - last : first - PanelLeft, 20, 29);
        }

        foreach (var classes in new[] { "text-start pe-5", "text-start me-5" })
        {
            var (first, last) = Ink(classes);
            Assert.InRange(isStartOnRight ? PanelRight - last : first - PanelLeft, 0, 9);
        }
    });

    [Theory]
    [MemberData(nameof(Directions))]
    public void Divider_Is_On_The_Side_Of_The_Text_Direction(FlowDirection parent, FlowDirection own, bool isStartOnRight) =>
        RenderPlatformFixture.Run(() =>
        {
            // Both children cover the whole panel. The last one gets no divider and draws nothing.
            RenderedFrame Divided(string classes, string childClasses)
            {
                var panel = Host(Box(childClasses, own), parent);
                panel.Children.Add(new Border());
                Tw.SetClass(panel, "divide-[#ff0000] " + classes);
                return RenderPlatformFixture.Render(new Panel { Children = { panel } }, WindowWidth, WindowHeight);
            }

            var (start, end) = isStartOnRight ? ("lime", "red") : ("red", "lime");
            AssertSides(Divided("divide-x-[20px]", ""), end, start);
            AssertSides(Divided("divide-x-[20px] divide-x-reverse", ""), start, end);

            // The child's own class replaces the divider on that side only.
            AssertSides(Divided("divide-x-[20px]", "border-e-0"), "lime", "lime");
            AssertSides(Divided("divide-x-[20px]", "border-s-[20px]"), "red", "red");
        });

    // The corners as the user sees them: top left, top right, bottom right, bottom left.
    [Theory]
    [MemberData(nameof(Directions))]
    public void Corners_Are_On_The_Side_Of_The_Text_Direction(FlowDirection parent, FlowDirection own, bool isStartOnRight) =>
        RenderPlatformFixture.Run(() =>
        {
            AssertRounded("rounded-s-[20px]", start: true, end: false, top: true, bottom: true);
            AssertRounded("rounded-e-[20px]", start: false, end: true, top: true, bottom: true);
            AssertRounded("rounded-ss-[20px]", start: true, end: false, top: true, bottom: false);
            AssertRounded("rounded-se-[20px]", start: false, end: true, top: true, bottom: false);
            AssertRounded("rounded-ee-[20px]", start: false, end: true, top: false, bottom: true);
            AssertRounded("rounded-es-[20px]", start: true, end: false, top: false, bottom: true);

            void AssertRounded(string classes, bool start, bool end, bool top, bool bottom)
            {
                var frame = Render(Box(classes, own), parent);
                var (left, right) = isStartOnRight ? (end, start) : (start, end);

                Assert.Equal(left && top, IsCut(PanelLeft + 1, 1));
                Assert.Equal(right && top, IsCut(PanelRight - 2, 1));
                Assert.Equal(right && bottom, IsCut(PanelRight - 2, WindowHeight - 2));
                Assert.Equal(left && bottom, IsCut(PanelLeft + 1, WindowHeight - 2));

                bool IsCut(int x, int y) => frame[x, y].R > 128;
            }
        });

    [Theory]
    [MemberData(nameof(DirectionPairs))]
    public void Left_And_Right_Stay_Where_They_Are(FlowDirection parent, FlowDirection own) =>
        RenderPlatformFixture.Run(() =>
        {
            RenderedFrame Drawn(string classes)
            {
                var box = Box(classes, own);
                box.Child = new Border { Background = Brushes.Blue };
                return Render(box, parent);
            }

            AssertSides(Drawn("border-l-[20px]"), "red", "blue");
            AssertSides(Drawn("border-r-[20px]"), "blue", "red");
            AssertSides(Drawn("pl-5"), "lime", "blue");
            AssertSides(Drawn("pr-5"), "blue", "lime");
            AssertSides(Drawn("pl-[20%]"), "lime", "blue");
            AssertSides(Drawn("ml-5"), "white", "blue");
            AssertSides(Drawn("mr-5"), "blue", "white");
            AssertSides(Drawn("mr-[20%]"), "blue", "white");
            AssertSides(Drawn("w-15 ml-auto"), "white", "blue");
            AssertSides(Drawn("w-15 mr-auto"), "blue", "white");

            var negative = Drawn("-mr-5");
            ColorAssert.Near("white", negative[PanelLeft - 10, WindowHeight / 2]);
            ColorAssert.Near("blue", negative[PanelRight + 10, WindowHeight / 2]);
        });

    [Theory]
    [MemberData(nameof(DirectionPairs))]
    public void Later_Class_Wins_Between_A_Physical_And_A_Logical_Side(FlowDirection parent, FlowDirection own) =>
        RenderPlatformFixture.Run(() =>
        {
            var sameSide = own == Rtl ? "e" : "s";
            AssertSides(Render(Box($"border-l-[20px] border-{sameSide}-0", own), parent), "lime", "lime");
            AssertSides(Render(Box($"border-{sameSide}-0 border-l-[20px]", own), parent), "red", "lime");
        });

    [Theory]
    [MemberData(nameof(DirectionPairs))]
    public void Left_And_Right_Corners_Stay_Where_They_Are(FlowDirection parent, FlowDirection own) =>
        RenderPlatformFixture.Run(() =>
        {
            AssertCut("rounded-l-[20px]", topLeft: true, bottomLeft: true);
            AssertCut("rounded-r-[20px]", topRight: true, bottomRight: true);
            AssertCut("rounded-l-[50%]", topLeft: true, bottomLeft: true);
            AssertCut("rounded-tl-[20px]", topLeft: true);
            AssertCut("rounded-tr-[20px]", topRight: true);
            AssertCut("rounded-br-[20px]", bottomRight: true);
            AssertCut("rounded-bl-[20px]", bottomLeft: true);

            void AssertCut(
                string classes,
                bool topLeft = false,
                bool topRight = false,
                bool bottomRight = false,
                bool bottomLeft = false)
            {
                var frame = Render(Box(classes, own), parent);

                Assert.Equal(topLeft, IsCut(PanelLeft + 1, 1));
                Assert.Equal(topRight, IsCut(PanelRight - 2, 1));
                Assert.Equal(bottomRight, IsCut(PanelRight - 2, WindowHeight - 2));
                Assert.Equal(bottomLeft, IsCut(PanelLeft + 1, WindowHeight - 2));

                bool IsCut(int x, int y) => frame[x, y].R > 128;
            }
        });

    [Theory]
    [MemberData(nameof(DirectionPairs))]
    public void Left_And_Right_In_A_Canvas_Stay_Where_They_Are(FlowDirection parent, FlowDirection own) =>
        RenderPlatformFixture.Run(() =>
        {
            AssertSides(Drawn("left-0"), "lime", "white");
            AssertSides(Drawn("right-0"), "white", "lime");
            AssertSides(Drawn("-left-0 right-auto"), "lime", "white");
            AssertSides(Drawn("left-2/3"), "white", "lime");

            // As in CSS, a box with a width that is given both sides takes the one where its container starts.
            AssertSides(Drawn("left-0 right-0"), parent == Rtl ? "white" : "lime", parent == Rtl ? "lime" : "white");

            RenderedFrame Drawn(string classes)
            {
                var canvas = new Canvas { FlowDirection = parent, Margin = new(PanelLeft, 0) };
                canvas.Children.Add(Box(classes + " w-10 h-10", own));
                return RenderPlatformFixture.Render(new Panel { Children = { canvas } }, WindowWidth, WindowHeight);
            }
        });

    // The template of a button passes the values on to a part, and a TextBlock is never mirrored.
    [Theory]
    [MemberData(nameof(DirectionPairs))]
    public void Left_Stays_Where_It_Is_On_A_Button_And_A_TextBlock(FlowDirection parent, FlowDirection own) =>
        RenderPlatformFixture.Run(() =>
        {
            var button = new Button
            {
                BorderBrush = Brushes.Red,
                Background = Brushes.Lime,
                FlowDirection = own,
                Template = new FuncControlTemplate<Button>(static (_, _) => new ContentPresenter
                {
                    [~ContentPresenter.BackgroundProperty] = new TemplateBinding(Button.BackgroundProperty),
                    [~ContentPresenter.BorderBrushProperty] = new TemplateBinding(Button.BorderBrushProperty),
                    [~ContentPresenter.BorderThicknessProperty] = new TemplateBinding(Button.BorderThicknessProperty),
                }),
            };
            Tw.SetClass(button, "border-l-[20px] justify-self-stretch");
            AssertSides(Render(button, parent), "red", "lime");

            foreach (var classes in new[] { "text-left pl-5", "text-left ml-5" })
            {
                var text = new TextBlock { Text = "|", FontSize = 30, Foreground = Brushes.Black, FlowDirection = own };
                Tw.SetClass(text, classes);
                var frame = Render(text, parent);
                var first = Enumerable.Range(0, WindowWidth).First(x => frame[x, WindowHeight / 2].G < 128);
                Assert.InRange(first - PanelLeft, 20, 29);
            }
        });

    [Theory]
    [InlineData(null)]
    [InlineData(Ltr)]
    [InlineData(Rtl)]
    public void Left_Stays_Where_It_Is_When_The_Parent_Direction_Changes(FlowDirection? own) => RenderPlatformFixture.Run(() =>
    {
        var box = Box("ml-5 border-l-[20px]", own);
        var host = Host(box, Ltr);
        var window = new Window
        {
            Width = WindowWidth,
            Height = WindowHeight,
            Background = Brushes.White,
            Content = new Panel { Children = { host } },
        };
        window.Show();

        foreach (var parent in new[] { Ltr, Rtl, Ltr })
        {
            host.FlowDirection = parent;
            using var bitmap = window.CaptureRenderedFrame()!;
            var frame = new RenderedFrame(bitmap);

            AssertSides(frame, "white", "lime");
            ColorAssert.Near("red", frame[PanelLeft + 30, WindowHeight / 2]);
        }

        // Moving to a parent with the other direction is not a change of the direction of the box when it has its own.
        host.Children.Clear();
        ((Panel)window.Content).Children[0] = Host(box, Rtl);
        using var moved = window.CaptureRenderedFrame()!;
        AssertSides(new RenderedFrame(moved), "white", "lime");

        window.Close();
    });

    [Theory]
    [InlineData(null)]
    [InlineData(Ltr)]
    [InlineData(Rtl)]
    public void Follows_A_Later_Change_Of_The_Parent_Direction(FlowDirection? own) => RenderPlatformFixture.Run(() =>
    {
        var box = Box("ms-5 border-s-[20px]", own);
        var host = Host(box, Ltr);
        var window = new Window
        {
            Width = WindowWidth,
            Height = WindowHeight,
            Background = Brushes.White,
            Content = new Panel { Children = { host } },
        };
        window.Show();

        foreach (var parent in new[] { Ltr, Rtl, Ltr })
        {
            host.FlowDirection = parent;
            using var bitmap = window.CaptureRenderedFrame()!;
            var frame = new RenderedFrame(bitmap);
            var isStartOnRight = (own ?? parent) == Rtl;

            AssertSides(frame, isStartOnRight ? "lime" : "white", isStartOnRight ? "white" : "lime");
            ColorAssert.Near("red", frame[isStartOnRight ? PanelRight - 30 : PanelLeft + 30, WindowHeight / 2]);
        }

        window.Close();
    });
}
