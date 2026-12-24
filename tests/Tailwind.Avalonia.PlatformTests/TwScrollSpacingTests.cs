using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Themes.Fluent;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// scroll-m-* and scroll-p-*: the space around an element that is scrolled into view.
/// </summary>
public class TwScrollSpacingTests
{
    private const double ItemHeight = 50;

    // The headless application has no theme, so a ScrollViewer would have no template without one.
    private static void Run(Action test) => HeadlessPlatformFixture.Run(() =>
    {
        if (!Application.Current!.Styles.OfType<FluentTheme>().Any())
        {
            Application.Current.Styles.Add(new FluentTheme());
        }

        test();
    });

    private static T With<T>(T control, string? classes)
        where T : Control
    {
        Tw.SetClass(control, classes);
        return control;
    }

    // 20 items of 50 in a viewport of 200.
    private static (Window Window, ScrollViewer Viewer, StackPanel Panel) Show(string? viewerClasses, string? itemClasses, FlowDirection direction = FlowDirection.LeftToRight)
    {
        var panel = new StackPanel();

        for (var index = 0; index < 20; index++)
        {
            panel.Children.Add(With(new Border { Height = ItemHeight }, itemClasses));
        }

        var viewer = With(new ScrollViewer { Width = 100, Height = 200, Content = panel, FlowDirection = direction }, viewerClasses);
        return (LayoutWindow.Show(viewer), viewer, panel);
    }

    [Theory]
    [InlineData(null, null, 350, 250)]
    [InlineData(null, "scroll-mb-4", 366, 250)]
    [InlineData(null, "scroll-mt-4", 350, 234)]
    [InlineData(null, "scroll-m-4", 366, 234)]
    [InlineData(null, "scroll-my-[10px]", 360, 240)]
    [InlineData(null, "scroll-mbs-px scroll-mbe-1", 354, 249)]
    [InlineData(null, "-scroll-m-1", 346, 254)]
    [InlineData(null, "scroll-m-4 scroll-mt-0", 366, 250)]
    [InlineData("scroll-p-4", null, 366, 234)]
    [InlineData("scroll-pt-4", null, 350, 234)]
    [InlineData("scroll-pbe-4", null, 366, 250)]
    [InlineData("scroll-p-[10%]", null, 370, 230)]
    [InlineData("scroll-p-4", "scroll-m-1", 370, 230)]
    [InlineData("md:scroll-p-4", null, 366, 234)]
    public void Keeps_A_Distance_When_Scrolling_Into_View(string? viewerClasses, string? itemClasses, double down, double up) => Run(() =>
    {
        var (window, viewer, panel) = Show(viewerClasses, itemClasses);

        panel.Children[10].BringIntoView();
        Assert.Equal(down, viewer.Offset.Y, 3);

        viewer.Offset = new Vector(0, 800);
        LayoutWindow.Settle(window);
        panel.Children[5].BringIntoView();
        Assert.Equal(up, viewer.Offset.Y, 3);
        window.Close();
    });

    [Theory]
    [InlineData(FlowDirection.LeftToRight, "scroll-ml-4", 250 - 16)]
    [InlineData(FlowDirection.LeftToRight, "scroll-ms-4", 250 - 16)]
    [InlineData(FlowDirection.LeftToRight, "scroll-mr-4", 250)]
    [InlineData(FlowDirection.RightToLeft, "scroll-ms-4", 250 - 16)]
    [InlineData(FlowDirection.RightToLeft, "scroll-ml-4", 250)]
    [InlineData(FlowDirection.RightToLeft, "scroll-mr-4", 250 - 16)]
    public void Follows_The_Flow_Direction(FlowDirection direction, string classes, double expected) => Run(() =>
    {
        var panel = new StackPanel { Orientation = global::Avalonia.Layout.Orientation.Horizontal };

        for (var index = 0; index < 20; index++)
        {
            panel.Children.Add(With(new Border { Width = 50 }, classes));
        }

        var viewer = new ScrollViewer
        {
            Width = 200,
            Height = 100,
            Content = panel,
            FlowDirection = direction,
            HorizontalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };
        var window = LayoutWindow.Show(viewer);
        viewer.Offset = new Vector(700, 0);
        LayoutWindow.Settle(window);

        panel.Children[5].BringIntoView();
        Assert.Equal(expected, viewer.Offset.X, 3);
        window.Close();
    });

    [Fact]
    public void The_Padding_Of_An_Inner_ScrollViewer_Does_Not_Reach_The_Outer_One() => Run(() =>
    {
        var target = new Border { Height = ItemHeight };
        var inner = With(new ScrollViewer { Height = 100, Content = new StackPanel { Children = { target } } }, "scroll-p-4");
        var outer = new ScrollViewer { Width = 100, Height = 200, Content = new StackPanel { Children = { new Border { Height = 400 }, inner, new Border { Height = 400 } } } };
        var window = LayoutWindow.Show(outer);

        target.BringIntoView();
        Assert.Equal(400 + ItemHeight - 200, outer.Offset.Y, 3);
        window.Close();
    });

    [Fact]
    public void A_ListBox_Passes_Its_Padding_On() => Run(() =>
    {
        var list = With(new ListBox { Width = 100, Height = 200, ItemsSource = Enumerable.Range(0, 50).ToArray() }, "scroll-pb-4");
        var window = LayoutWindow.Show(list);
        list.ScrollIntoView(20);
        LayoutWindow.Settle(window);

        var item = list.ContainerFromIndex(20)!;
        var bottom = item.TranslatePoint(new Point(0, item.Bounds.Height), list)!.Value.Y;
        Assert.InRange(bottom, 180, 185);
        window.Close();
    });

    [Theory]
    [InlineData("snap-y snap-start", "scroll-mt-4", 484)]
    [InlineData("snap-y snap-start scroll-pt-2", "scroll-mt-4", 476)]
    [InlineData("snap-y snap-end scroll-pb-4", null, 516)]
    [InlineData("snap-y snap-center scroll-pt-4", null, 467)]
    public void Snapping_Keeps_The_Distance(string viewerClasses, string? itemClasses, double expected) => Run(() =>
    {
        var (window, viewer, _) = Show(viewerClasses, itemClasses);
        viewer.Offset = new Vector(0, expected + 5);

        Assert.True(Tw.SnapScrollViewer(viewer));
        Assert.Equal(expected, viewer.Offset.Y, 3);
        window.Close();
    });

    [Fact]
    public void A_Removed_Class_Takes_The_Distance_With_It() => Run(() =>
    {
        var (window, viewer, panel) = Show("scroll-p-4", null);
        Tw.SetClass(viewer, null);

        panel.Children[10].BringIntoView();
        Assert.Equal(350, viewer.Offset.Y, 3);
        window.Close();
    });

    [Theory]
    [InlineData("scroll-m-auto")]
    [InlineData("scroll-m-[10%]")]
    [InlineData("scroll--m-4")]
    [InlineData("-scroll-p-4")]
    [InlineData("scroll-p-auto")]
    [InlineData("scroll-p-[-4px]")]
    public void Ignores_What_Tailwind_Does_Not_Have(string classes) => Run(() =>
    {
        var (window, viewer, panel) = Show(classes, classes);

        panel.Children[10].BringIntoView();
        Assert.Equal(350, viewer.Offset.Y, 3);
        window.Close();
    });
}
