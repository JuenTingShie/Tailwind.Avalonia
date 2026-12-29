using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace TwClass.PlatformTests.Layout;

/// <summary>
/// items-*, justify-items-* and place-items-* on a Grid, StackPanel and WrapPanel.
/// </summary>
public class TwItemsAlignmentTests
{
    private static T With<T>(T control, string? classes)
        where T : Control
    {
        Tw.SetClass(control, classes);
        return control;
    }

    private static Border Box() => new() { MinWidth = 20, MinHeight = 10 };

    [Theory]
    [InlineData("items-start", 0, 0, 200, 10)]
    [InlineData("items-center", 0, 45, 200, 10)]
    [InlineData("items-end", 0, 90, 200, 10)]
    [InlineData("items-stretch", 0, 0, 200, 100)]
    [InlineData("justify-items-start", 0, 0, 20, 100)]
    [InlineData("justify-items-center", 90, 0, 20, 100)]
    [InlineData("justify-items-end", 180, 0, 20, 100)]
    [InlineData("justify-items-center justify-items-normal", 0, 0, 200, 100)]
    [InlineData("justify-items-center justify-items-stretch", 0, 0, 200, 100)]
    [InlineData("place-items-center", 90, 45, 20, 10)]
    [InlineData("place-items-end", 180, 90, 20, 10)]
    [InlineData("place-items-end items-start", 180, 0, 20, 10)]
    [InlineData("md:place-items-center", 90, 45, 20, 10)]
    public void Aligns_The_Children_Of_A_Grid(string classes, double x, double y, double width, double height) => HeadlessPlatformFixture.Run(() =>
    {
        var box = Box();
        var grid = With(new Grid { Width = 200, Height = 100, Children = { box } }, classes);
        var window = LayoutWindow.Show(grid);
        Assert.Equal(new Rect(x, y, width, height), box.Bounds);

        Tw.SetClass(grid, null);
        LayoutWindow.Settle(window);
        Assert.Equal(new Rect(0, 0, 200, 100), box.Bounds);
        window.Close();
    });

    [Theory]
    [InlineData("items-center", 90, 0)]
    [InlineData("place-items-end", 180, 0)]
    [InlineData("flex-row items-center", 0, 45)]
    [InlineData("flex-row place-items-end", 0, 90)]
    public void Aligns_Across_A_StackPanel(string classes, double x, double y) => HeadlessPlatformFixture.Run(() =>
    {
        var box = Box();
        var window = LayoutWindow.Show(With(new StackPanel { Width = 200, Height = 100, Children = { box } }, classes));

        Assert.Equal(new Rect(x, y, 20, 10), box.Bounds);
        window.Close();
    });

    [Fact]
    public void Follows_The_Orientation_And_New_Children() => HeadlessPlatformFixture.Run(() =>
    {
        var panel = With(new StackPanel { Width = 200, Height = 100 }, "items-center");
        var window = LayoutWindow.Show(panel);
        var box = Box();
        panel.Children.Add(box);
        LayoutWindow.Settle(window);
        Assert.Equal(new Point(90, 0), box.Bounds.Position);

        panel.Orientation = Orientation.Horizontal;
        LayoutWindow.Settle(window);
        Assert.Equal(new Point(0, 45), box.Bounds.Position);

        panel.Children.Remove(box);
        Assert.Equal((HorizontalAlignment.Stretch, VerticalAlignment.Stretch), (box.HorizontalAlignment, box.VerticalAlignment));
        window.Close();
    });

    [Fact]
    public void Aligns_Inside_A_Line_Of_A_WrapPanel() => HeadlessPlatformFixture.Run(() =>
    {
        var box = Box();
        var window = LayoutWindow.Show(With(new WrapPanel { Children = { box, new Border { Width = 20, Height = 50 } } }, "items-end"));

        Assert.Equal(new Rect(0, 40, 20, 10), box.Bounds);
        window.Close();
    });

    [Fact]
    public void What_The_Child_Sets_Itself_Wins_But_Not_Its_Theme() => HeadlessPlatformFixture.Run(() =>
    {
        var themed = new Button { Width = 20, Height = 10 };
        var classes = With(Box(), "self-end");
        var auto = With(Box(), "place-self-end place-self-auto self-auto justify-self-auto");
        var margin = With(Box(), "ml-auto");
        var fit = With(Box(), "w-fit h-fit");
        var full = With(Box(), "w-full");
        var set = new Border { MinWidth = 20, MinHeight = 10, HorizontalAlignment = HorizontalAlignment.Right };
        var grid = With(new Grid { Width = 200, Height = 100, Children = { themed, classes, auto, margin, fit, full, set } }, "place-items-center");
        var window = LayoutWindow.Show(grid);

        Assert.Equal(new Rect(90, 45, 20, 10), themed.Bounds);
        Assert.Equal(new Rect(90, 90, 20, 10), classes.Bounds);
        Assert.Equal(new Rect(90, 45, 20, 10), auto.Bounds);
        Assert.Equal(new Rect(180, 45, 20, 10), margin.Bounds);
        Assert.Equal(new Rect(90, 45, 20, 10), fit.Bounds);
        Assert.Equal(new Rect(0, 45, 200, 10), full.Bounds);
        Assert.Equal(new Rect(180, 45, 20, 10), set.Bounds);
        window.Close();
    });

    [Fact]
    public void Place_Items_Aligns_The_Items_Of_A_FlexPanel() => HeadlessPlatformFixture.Run(() =>
        Assert.Equal(FlexAlignItems.Center, With(new FlexPanel(), "place-items-center").AlignItems));

    [Theory]
    [InlineData("items-baseline")]
    [InlineData("items-center-safe")]
    [InlineData("items-normal")]
    [InlineData("place-items-normal")]
    [InlineData("justify-items-between")]
    public void Ignores_What_Is_Not_Supported(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var box = Box();
        With(new Grid { Children = { box } }, classes);

        Assert.Equal((HorizontalAlignment.Stretch, VerticalAlignment.Stretch), (box.HorizontalAlignment, box.VerticalAlignment));
    });
}
