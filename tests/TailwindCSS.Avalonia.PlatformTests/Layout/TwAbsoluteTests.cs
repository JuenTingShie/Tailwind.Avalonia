using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace TailwindCSS.Avalonia.PlatformTests.Layout;

/// <summary>
/// absolute with top-*, right-*, bottom-*, left-* and inset-* in a Panel and a Grid.
/// </summary>
public class TwAbsoluteTests
{
    private static Border Box(string classes, double contentWidth = 30, double contentHeight = 20)
    {
        var box = new Border { UseLayoutRounding = false, Child = new Border { Width = contentWidth, Height = contentHeight } };
        Tw.SetClass(box, classes);
        return box;
    }

    private static Rect BoundsIn(Panel panel, Control child)
    {
        panel.Children.Add(child);
        var window = LayoutWindow.Show(panel);
        LayoutWindow.Settle(window);
        var bounds = child.Bounds;
        window.Close();
        return bounds;
    }

    private static Panel Create(bool isGrid) => isGrid
        ? new Grid { Width = 200, Height = 100, ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("*,*") }
        : new Panel { Width = 200, Height = 100 };

    [Theory]
    [InlineData("absolute", 0, 0, 30, 20)]
    [InlineData("absolute top-2 left-4", 16, 8, 30, 20)]
    [InlineData("absolute right-4 bottom-2", 154, 72, 30, 20)]
    [InlineData("absolute -top-2 -right-2", 178, -8, 30, 20)]
    [InlineData("absolute inset-0", 0, 0, 200, 100)]
    [InlineData("absolute inset-x-4 top-0", 16, 0, 168, 20)]
    [InlineData("absolute inset-0 size-10", 0, 0, 40, 40)]
    [InlineData("absolute inset-0 m-auto size-10", 80, 30, 40, 40)]
    [InlineData("absolute inset-x-0 w-fit", 0, 0, 30, 20)]
    [InlineData("absolute bottom-0 w-full", 0, 80, 200, 20)]
    [InlineData("absolute top-1/2 left-1/2", 100, 50, 30, 20)]
    [InlineData("absolute top-full left-[10%]", 20, 100, 30, 20)]
    [InlineData("absolute right-full", -30, 0, 30, 20)]
    [InlineData("absolute top-2 left-4 m-1", 20, 12, 30, 20)]
    [InlineData("absolute left-4 left-auto", 0, 0, 30, 20)]
    [InlineData("absolute inset-0 static size-10 self-start justify-self-start", 0, 0, 40, 40)]
    public void Places_A_Child(string classes, double x, double y, double width, double height) => HeadlessPlatformFixture.Run(() =>
    {
        foreach (var isGrid in new[] { false, true })
        {
            // Two stars, so the grid would give the child a quarter of the space without absolute.
            if (isGrid && classes.Contains("static"))
            {
                continue;
            }

            Assert.Equal(new Rect(x, y, width, height), BoundsIn(Create(isGrid), Box(classes)));
        }
    });

    [Fact]
    public void Stays_In_The_Cells_It_Is_Placed_In() => HeadlessPlatformFixture.Run(() =>
    {
        Assert.Equal(new Rect(170, 50, 30, 20), BoundsIn(Create(true), Box("absolute right-0 col-start-2 row-start-2")));

        var child = Box("absolute left-0");
        Grid.SetColumn(child, 1);
        Assert.Equal(new Rect(100, 0, 30, 20), BoundsIn(Create(true), child));
    });

    // left-full is as wide as the parent, so counting it in would make the parent wider with every layout.
    [Theory]
    [InlineData("absolute top-full left-full")]
    [InlineData("absolute right-full bottom-full")]
    [InlineData("absolute inset-3/4")]
    public void A_Part_Of_The_Parent_Does_Not_Make_It_Grow(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var panel = new Panel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        panel.Children.Add(new Border { Width = 100, Height = 50 });
        BoundsIn(panel, Box(classes));
        Assert.Equal(new Size(100, 50), panel.Bounds.Size);
    });

    [Fact]
    public void Follows_The_Classes_And_The_Parent() => HeadlessPlatformFixture.Run(() =>
    {
        var child = Box("absolute right-0 md:static md:hidden");
        var panel = Create(false);
        panel.Children.Add(child);
        var window = LayoutWindow.Show(panel, width: 400);
        Assert.Equal(170, child.Bounds.X);

        Tw.SetClass(child, "absolute right-1/2");
        LayoutWindow.Settle(window);
        Assert.Equal(70, child.Bounds.X);

        panel.Width = 300;
        LayoutWindow.Settle(window);
        LayoutWindow.Settle(window);
        Assert.Equal(120, child.Bounds.X);

        // A StackPanel keeps its children in a row.
        panel.Children.Clear();
        var stack = new StackPanel { Children = { child } };
        window.Content = stack;
        LayoutWindow.Settle(window);
        Assert.Equal(default, child.Margin);

        Tw.SetClass(child, null);
        Assert.Equal(HorizontalAlignment.Stretch, child.HorizontalAlignment);
        window.Close();
    });

    [Fact]
    public void Follows_The_Flow_Direction() => HeadlessPlatformFixture.Run(() =>
    {
        // Avalonia mirrors the coordinates of the panel, so the left side of the screen is at the right.
        var panel = Create(false);
        panel.FlowDirection = global::Avalonia.Media.FlowDirection.RightToLeft;
        Assert.Equal(166, BoundsIn(panel, Box("absolute left-1")).X);

        panel = Create(false);
        panel.FlowDirection = global::Avalonia.Media.FlowDirection.RightToLeft;
        Assert.Equal(4, BoundsIn(panel, Box("absolute inset-s-1")).X);
    });

    [Fact]
    public void A_Canvas_Goes_On_As_Before() => HeadlessPlatformFixture.Run(() =>
    {
        Assert.Equal(new Rect(16, 8, 30, 20), BoundsIn(new Canvas { Width = 200, Height = 100 }, Box("absolute top-2 left-4")));
        Assert.Equal(new Rect(0, 0, 30, 20), BoundsIn(new Canvas { Width = 200, Height = 100 }, Box("top-2 left-4 static")));
    });
}
