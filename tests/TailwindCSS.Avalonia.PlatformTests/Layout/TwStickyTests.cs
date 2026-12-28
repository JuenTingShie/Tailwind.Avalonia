using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.PlatformTests.Layout;

/// <summary>
/// sticky with top-*, right-*, bottom-* and left-* in a ScrollViewer.
/// </summary>
public class TwStickyTests
{
    private static Border Box(string? classes, double height = 20)
    {
        var box = new Border { Height = height, Background = Brushes.Red };
        Tw.SetClass(box, classes);
        return box;
    }

    /// <summary>
    /// A 200 by 100 ScrollViewer without visible scroll bars.
    /// </summary>
    private static (Window Window, ScrollViewer Viewer) Show(Control content)
    {
        HeadlessPlatformFixture.UseTheme();
        var viewer = new ScrollViewer
        {
            Width = 200,
            Height = 100,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            Content = content,
        };
        return (LayoutWindow.Show(viewer), viewer);
    }

    private static Point PlaceAt(Window window, ScrollViewer viewer, Control element, double x, double y)
    {
        viewer.Offset = new Vector(x, y);
        LayoutWindow.Settle(window);
        var place = element.TranslatePoint(default, viewer)!.Value;
        return new Point(Math.Round(place.X, 3), Math.Round(place.Y, 3));
    }

    // The group is 30 to 230 high in the content, with the header at 50.
    [Theory]
    [InlineData("sticky top-0", 40, 10)]
    [InlineData("sticky top-0", 80, 0)]
    [InlineData("sticky top-0", 220, -10)]
    [InlineData("sticky top-2", 80, 8)]
    [InlineData("sticky -top-2", 80, -8)]
    [InlineData("sticky top-1/4", 80, 25)]
    [InlineData("sticky top-[10%]", 80, 10)]
    [InlineData("sticky inset-y-0", 80, 0)]
    [InlineData("sticky top-0 my-1", 220, -14)]
    [InlineData("sticky", 80, -30)]
    [InlineData("top-0", 80, -30)]
    [InlineData("sticky top-0 static", 80, -30)]
    public void Stays_In_Sight_Inside_Its_Parent(string classes, double offset, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        var header = Box(classes);
        var hasMargin = classes.Contains("my-1");
        var group = new StackPanel { Children = { Box(null, hasMargin ? 16 : 20), header, Box(null, hasMargin ? 156 : 160) } };
        var (window, viewer) = Show(new StackPanel { Children = { Box(null, 30), group, Box(null, 300) } });

        Assert.Equal(expected, PlaceAt(window, viewer, header, 0, offset).Y);
        Assert.Equal(50, PlaceAt(window, viewer, header, 0, 0).Y);
        window.Close();
    });

    [Fact]
    public void Stays_At_The_Bottom_Until_Its_Own_Place_Shows() => HeadlessPlatformFixture.Run(() =>
    {
        var footer = Box("sticky bottom-0");
        var (window, viewer) = Show(new StackPanel { Children = { Box(null, 300), footer, Box(null, 100) } });

        Assert.Equal(80, PlaceAt(window, viewer, footer, 0, 0).Y);
        Assert.Equal(80, PlaceAt(window, viewer, footer, 0, 100).Y);
        Assert.Equal(50, PlaceAt(window, viewer, footer, 0, 250).Y);
        window.Close();
    });

    [Theory]
    [InlineData(FlowDirection.LeftToRight, "left-0", 50, 0)]
    [InlineData(FlowDirection.LeftToRight, "right-0", 0, 150)]
    [InlineData(FlowDirection.RightToLeft, "inset-s-0", 50, 0)]
    [InlineData(FlowDirection.RightToLeft, "right-0", 50, 0)]
    public void Sticks_Along_A_Row(FlowDirection direction, string classes, double offset, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        var cell = Box("sticky w-12.5 " + classes);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { cell, new Border { Width = 600 } } };

        if (classes == "right-0" && direction == FlowDirection.LeftToRight)
        {
            row.Children.Move(0, 1);
        }

        var (window, viewer) = Show(row);
        viewer.FlowDirection = direction;

        // In the coordinates of the ScrollViewer, which are mirrored from right to left.
        Assert.Equal(expected, PlaceAt(window, viewer, cell, offset, 0).X);
        window.Close();
    });

    // The first row is as high as the header is allowed to go.
    [Fact]
    public void Stays_Inside_Its_Cell_Of_A_Grid() => HeadlessPlatformFixture.Run(() =>
    {
        var side = Box("sticky top-0 self-start");
        var grid = new Grid { RowDefinitions = new RowDefinitions("150,300"), Children = { side } };
        var (window, viewer) = Show(grid);

        Assert.Equal(0, PlaceAt(window, viewer, side, 0, 100).Y);
        Assert.Equal(-10, PlaceAt(window, viewer, side, 0, 140).Y);
        window.Close();
    });

    // The new row is as high as the way the header was moved, so its new place in the stack is where it already is.
    [Fact]
    public void Follows_Changes_Of_The_Layout() => HeadlessPlatformFixture.Run(() =>
    {
        var header = Box("sticky top-0");
        var stack = new StackPanel { Children = { Box(null, 20), header, Box(null, 500) } };
        var (window, viewer) = Show(stack);
        Assert.Equal(0, PlaceAt(window, viewer, header, 0, 60).Y);
        Assert.Equal(60, Math.Round(header.Bounds.Y, 3));

        stack.Children.Insert(0, Box(null, 40));
        Assert.Equal(0, PlaceAt(window, viewer, header, 0, 60).Y);
        Assert.Equal(60, PlaceAt(window, viewer, header, 0, 0).Y);
        window.Close();
    });

    [Fact]
    public void Follows_The_Classes() => HeadlessPlatformFixture.Run(() =>
    {
        var header = Box("sticky top-0");
        var (window, viewer) = Show(new StackPanel { Children = { header, Box(null, 500) } });
        Assert.Equal(0, PlaceAt(window, viewer, header, 0, 60).Y);

        Tw.SetClass(header, "sticky top-1");
        Assert.Equal(64, header.Bounds.Y, 3);

        Tw.SetClass(header, "md:sticky top-1");
        Assert.Equal(64, header.Bounds.Y, 3);

        Tw.SetClass(header, "top-1");
        Assert.Equal(0, header.Bounds.Y);
        Assert.Equal(0, header.ZIndex);

        Tw.SetClass(header, "sticky top-0");
        Assert.Equal(0, PlaceAt(window, viewer, header, 0, 80).Y);
        window.Close();
    });

    [Fact]
    public void Lies_Above_The_Elements_After_It() => HeadlessPlatformFixture.Run(() =>
    {
        var header = Box("sticky top-0");
        var (window, viewer) = Show(new StackPanel { Children = { header, Box(null, 500) } });
        PlaceAt(window, viewer, header, 0, 60);
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        var corner = viewer.TranslatePoint(new Point(10, 10), window)!.Value;
        Assert.Same(header, window.InputHitTest(corner));

        Tw.SetClass(header, "sticky top-0 z-10");
        Assert.Equal(10, header.ZIndex);

        Tw.SetClass(header, "sticky top-0 z-auto");
        Assert.Equal(1, header.ZIndex);
        window.Close();

        var own = new Border { ZIndex = 5 };
        Tw.SetClass(own, "sticky top-0");
        Assert.Equal(5, own.ZIndex);
    });

    [Fact]
    public void Leaves_The_Transform_Of_The_Application_Alone() => HeadlessPlatformFixture.Run(() =>
    {
        var header = Box("sticky top-0");
        var own = header.RenderTransform = new TranslateTransform(5, 3);
        var (window, viewer) = Show(new StackPanel { Children = { header, Box(null, 500) } });

        Assert.Equal(new Point(5, 3), PlaceAt(window, viewer, header, 0, 60));
        Assert.Same(own, header.RenderTransform);
        window.Close();
    });

    [Fact]
    public void Works_Inside_Another_Sticky_Element() => HeadlessPlatformFixture.Run(() =>
    {
        var inner = Box("sticky top-4");
        var outer = new StackPanel { Children = { inner, Box(null, 50) } };
        Tw.SetClass(outer, "sticky top-0");
        var (window, viewer) = Show(new StackPanel { Children = { outer, Box(null, 500) } });

        Assert.Equal(16, PlaceAt(window, viewer, inner, 0, 60).Y);
        Assert.Equal(16, PlaceAt(window, viewer, inner, 0, 200).Y);
        window.Close();
    });

    [Fact]
    public void Does_Nothing_In_A_Canvas_Or_Without_A_ScrollViewer() => HeadlessPlatformFixture.Run(() =>
    {
        var header = Box("sticky top-1");
        var window = LayoutWindow.Show(new StackPanel { Children = { Box(null, 30), header } });
        Assert.Equal(30, header.Bounds.Y);
        window.Close();

        header = Box("sticky top-1");
        window = LayoutWindow.Show(new Canvas { Children = { header } });
        Assert.Equal(4, header.Bounds.Y);
        Assert.Equal(0, header.ZIndex);
        window.Close();
    });
}
