using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.PlatformTests.Colors;

/// <summary>
/// accent-*, scrollbar-thumb-* and scrollbar-track-*, which color parts that the theme draws.
/// </summary>
public class TwThemeColorTests
{
    private static readonly string[] States = ["", ":pointerover", ":pressed"];

    // Avalonia has two transparent colors, which look the same.
    private static Color? ColorOf(object? brush) => brush is ISolidColorBrush { Color.A: 0 } ? default(Color) : (brush as ISolidColorBrush)?.Color;

    private static Color? PartColor(Control control, string name) =>
        control.GetVisualDescendants().OfType<Control>().First(part => part.Name == name) switch
        {
            Border border => ColorOf(border.Background),
            Shape shape => ColorOf(shape.Fill),
            Button button => ColorOf(button.Background),
            _ => null,
        };

    private static void InEveryState(Window window, Control control, Action check)
    {
        foreach (var state in States)
        {
            foreach (var part in control.GetVisualDescendants().OfType<Control>().Append(control))
            {
                part.Transitions = null;

                foreach (var other in States.Skip(1))
                {
                    ((IPseudoClasses)part.Classes).Set(other, other == state);
                }
            }

            LayoutWindow.Settle(window);
            check();
        }
    }

    private static (Control Control, string Part) Create(string kind) => kind switch
    {
        "check box" => (new CheckBox { IsChecked = true }, "NormalRectangle"),
        "mixed check box" => (new CheckBox { IsThreeState = true, IsChecked = null }, "NormalRectangle"),
        "radio button" => (new RadioButton { IsChecked = true }, "CheckOuterEllipse"),
        "switch" => (new ToggleSwitch { IsChecked = true }, "SwitchKnobBounds"),
        "slider" => (new Slider { Value = 50, Width = 200 }, "PART_DecreaseButton"),
        _ => (new ProgressBar { Value = 50, Width = 200 }, "PART_Indicator"),
    };

    [Theory]
    [InlineData("check box")]
    [InlineData("mixed check box")]
    [InlineData("radio button")]
    [InlineData("switch")]
    [InlineData("slider")]
    [InlineData("progress bar")]
    public void Accent_Colors_The_Control_In_Every_State(string kind) => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var (control, part) = Create(kind);
        var window = LayoutWindow.Show(control);
        var themed = PartColor(control, part);

        Tw.SetClass(control, "accent-[#123456]");
        InEveryState(window, control, () => Assert.Equal(Color.Parse("#123456"), PartColor(control, part)));

        Tw.SetClass(control, "accent-[#123456] accent-auto");
        LayoutWindow.Settle(window);
        InEveryState(window, control, () => Assert.NotEqual(Color.Parse("#123456"), PartColor(control, part)));

        Tw.SetClass(control, null);
        InEveryState(window, control, () => { });
        Assert.Empty(control.Resources.MergedDictionaries);
        window.Close();

        (control, part) = Create(kind);
        window = LayoutWindow.Show(control);
        Assert.Equal(themed, PartColor(control, part));
        window.Close();
    });

    [Theory]
    [InlineData("accent-white", "#000000")]
    [InlineData("accent-yellow-300", "#000000")]
    [InlineData("accent-black", "#ffffff")]
    [InlineData("accent-blue-700", "#ffffff")]
    [InlineData("accent-blue-700/10", "#000000")]
    public void The_Check_Mark_Stands_Out_From_The_Accent(string classes, string mark) => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var box = new CheckBox { IsChecked = true };
        Tw.SetClass(box, classes);
        var window = LayoutWindow.Show(new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = box });
        InEveryState(window, box, () => Assert.Equal(Color.Parse(mark), PartColor(box, "CheckGlyph")));
        window.Close();
    });

    [Fact]
    public void Accent_Is_Inherited_And_Follows_Variants() => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var plain = new CheckBox { IsChecked = true };
        var inherit = new CheckBox { IsChecked = true };
        var auto = new CheckBox { IsChecked = true };
        var current = new CheckBox { IsChecked = true };
        Tw.SetClass(inherit, "accent-red-500 accent-inherit");
        Tw.SetClass(auto, "accent-auto");
        Tw.SetClass(current, "accent-current text-[#0000ff] hover:accent-[#00ff00]");
        var panel = new StackPanel { Children = { plain, inherit, auto, current } };
        Tw.SetClass(panel, "accent-[#123456]");
        var window = LayoutWindow.Show(panel);

        Assert.Equal(Color.Parse("#123456"), PartColor(plain, "NormalRectangle"));
        Assert.Equal(Color.Parse("#123456"), PartColor(inherit, "NormalRectangle"));
        Assert.NotEqual(Color.Parse("#123456"), PartColor(auto, "NormalRectangle"));
        Assert.Equal(Color.Parse("#0000ff"), PartColor(current, "NormalRectangle"));

        InEveryState(window, current, () => { });
        ((IPseudoClasses)current.Classes).Set(":pointerover", true);
        LayoutWindow.Settle(window);
        Assert.Equal(Color.Parse("#00ff00"), PartColor(current, "NormalRectangle"));
        window.Close();
    });

    [Fact]
    public void Resources_Of_The_App_Win() => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var box = new CheckBox { IsChecked = true };
        box.Resources["CheckBoxCheckBackgroundFillChecked"] = Brushes.Lime;
        Tw.SetClass(box, "accent-[#123456]");
        var window = LayoutWindow.Show(box);
        Assert.Equal(Brushes.Lime.Color, PartColor(box, "NormalRectangle"));
        Tw.SetClass(box, null);
        Assert.Single(box.Resources);
        window.Close();
    });

    private static ScrollViewer Scroller(string classes)
    {
        var viewer = new ScrollViewer
        {
            Width = 100,
            Height = 100,
            AllowAutoHide = false,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Visible,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
            Content = new Border { Width = 500, Height = 500 },
        };
        Tw.SetClass(viewer, classes);
        return viewer;
    }

    private static void AssertBars(ScrollViewer viewer, string thumb, string track)
    {
        foreach (var bar in viewer.GetVisualDescendants().OfType<ScrollBar>())
        {
            var handle = bar.GetVisualDescendants().OfType<Thumb>().Single();
            Assert.Equal(Color.Parse(thumb), ColorOf(handle.GetVisualDescendants().OfType<Border>().First().Background));
            Assert.Equal(Color.Parse(track), PartColor(bar, "TrackRect"));
        }
    }

    [Theory]
    [InlineData("scrollbar-thumb-[#112233] scrollbar-track-[#445566]", "#112233", "#445566")]
    [InlineData("scrollbar-thumb-[#112233]", "#112233", "#00000000")]
    [InlineData("scrollbar-track-[#445566]", "#00000000", "#445566")]
    [InlineData("scrollbar-thumb-current text-[#112233]", "#112233", "#00000000")]
    [InlineData("scrollbar-thumb-black/50 scrollbar-track-transparent", "#80000000", "#00000000")]
    public void Scroll_Bars_Take_Both_Colors(string classes, string thumb, string track) => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var viewer = Scroller(classes);
        var window = LayoutWindow.Show(viewer);
        InEveryState(window, viewer, () => AssertBars(viewer, thumb, track));

        Tw.SetClass(viewer, null);
        LayoutWindow.Settle(window);
        Assert.All(viewer.GetVisualDescendants().OfType<ScrollBar>(), static bar => Assert.Empty(bar.Resources.MergedDictionaries));
        window.Close();
    });

    [Fact]
    public void Scroll_Bar_Colors_Are_Inherited() => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var plain = Scroller("");
        var track = Scroller("scrollbar-track-[#abcdef]");
        var inherit = Scroller("scrollbar-thumb-inherit scrollbar-track-[#abcdef]");
        var panel = new StackPanel { Children = { plain, track, inherit } };
        Tw.SetClass(panel, "scrollbar-thumb-[#112233] scrollbar-track-[#445566]");
        var window = LayoutWindow.Show(panel);
        InEveryState(window, panel, () => { });
        AssertBars(plain, "#112233", "#445566");
        AssertBars(track, "#00000000", "#abcdef");
        AssertBars(inherit, "#112233", "#abcdef");
        window.Close();
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Accent_Stays_When_The_Application_Replaces_The_Resources(bool isEmpty) => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var (box, part) = Create("check box");
        Tw.SetClass(box, "accent-red-500");
        var window = LayoutWindow.Show(box);
        var red = PartColor(box, part);
        var own = new ResourceDictionary();

        if (!isEmpty)
        {
            own["Own"] = 1;
        }

        var before = box.Resources;
        box.Resources = own;
        LayoutWindow.Settle(window);
        InEveryState(window, box, () => Assert.Equal(red, PartColor(box, part)));

        // What the application put aside can be used elsewhere.
        window.Resources = before;
        Tw.SetClass(box, null);
        LayoutWindow.Settle(window);
        InEveryState(window, box, () => Assert.NotEqual(red, PartColor(box, part)));
        Assert.Empty(own.MergedDictionaries);
        window.Close();
        window.Resources = new ResourceDictionary();
    });
}
