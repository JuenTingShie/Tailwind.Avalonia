using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace TwClass.PlatformTests.Layout;

/// <summary>
/// Lays a FlexPanel out in a window and checks where the children end up, so the utilities are verified through
/// Avalonia's own flex algorithm and through the parent change that self-* depends on.
/// </summary>
public class TwFlexPanelLayoutTests
{
    private static Border Item(string classes)
    {
        var item = new Border();
        Tw.SetClass(item, classes);
        return item;
    }

    private static Window Show(Panel panel, params Control[] children)
    {
        panel.Children.AddRange(children);
        var host = new Canvas();
        host.Children.Add(panel);
        var window = new Window { Content = host };
        window.Show();
        window.UpdateLayout();
        return window;
    }

    [Theory]
    [InlineData("justify-start", 0, 50)]
    [InlineData("justify-end", 200, 250)]
    [InlineData("justify-center", 100, 150)]
    [InlineData("justify-between", 0, 250)]
    [InlineData("justify-around", 50, 200)]
    [InlineData("flex-row-reverse", 250, 200)]
    public void Main_Axis_Placement(string classes, double firstX, double secondX) => HeadlessPlatformFixture.Run(() =>
    {
        var panel = new FlexPanel();
        Tw.SetClass(panel, "w-[300px] h-[100px] " + classes);
        var (first, second) = (Item("w-[50px]"), Item("w-[50px]"));

        var window = Show(panel, first, second);

        Assert.Equal((firstX, secondX), (first.Bounds.X, second.Bounds.X));
        window.Close();
    });

    [Fact]
    public void Flex_And_Grow_Share_The_Free_Space() => HeadlessPlatformFixture.Run(() =>
    {
        var panel = new FlexPanel();
        Tw.SetClass(panel, "w-[320px] h-[100px] gap-[10px]");
        var (one, two, fixedItem) = (Item("flex-1"), Item("flex-2"), Item("flex-none w-[60px]"));

        var window = Show(panel, one, two, fixedItem);

        Assert.Equal((80, 160, 60), (one.Bounds.Width, two.Bounds.Width, fixedItem.Bounds.Width));
        window.Close();
    });

    [Fact]
    public void Order_Changes_The_Visual_Position() => HeadlessPlatformFixture.Run(() =>
    {
        var panel = new FlexPanel();
        Tw.SetClass(panel, "w-[300px] h-[100px]");
        var (first, second) = (Item("w-[50px] order-last"), Item("w-[50px]"));

        var window = Show(panel, first, second);

        Assert.Equal((50, 0), (first.Bounds.X, second.Bounds.X));
        window.Close();
    });

    [Theory]
    [InlineData("flex-row items-start", "self-end", 0, 80)]
    [InlineData("flex-row", "self-center", 0, 40)]
    [InlineData("flex-col", "self-center", 140, 0)]
    [InlineData("flex-col items-start", "place-self-end", 280, 0)]
    [InlineData("flex-row items-start", "justify-self-end", 0, 0)]
    public void Self_Alignment_Uses_The_Cross_Axis(string container, string self, double x, double y) => HeadlessPlatformFixture.Run(() =>
    {
        var panel = new FlexPanel();
        Tw.SetClass(panel, "w-[300px] h-[100px] " + container);
        var item = Item("size-5 " + self);

        var window = Show(panel, item);

        Assert.Equal(new Point(x, y), item.Bounds.Position);
        window.Close();
    });

    [Fact]
    public void Self_Alignment_Follows_The_Element_Out_Of_A_FlexPanel() => HeadlessPlatformFixture.Run(() =>
    {
        var flex = new FlexPanel();
        var grid = new Grid();
        var item = Item("size-5 self-end");
        flex.Children.Add(item);
        var window = Show(new StackPanel(), flex, grid);

        Assert.Equal(FlexAlignItems.FlexEnd, Flex.GetAlignSelf(item));
        Assert.False(item.IsSet(Layoutable.VerticalAlignmentProperty));

        flex.Children.Remove(item);
        grid.Children.Add(item);

        Assert.Null(Flex.GetAlignSelf(item));
        Assert.Equal(VerticalAlignment.Bottom, item.VerticalAlignment);
        window.Close();
    });

    [Fact]
    public void Halves_Share_A_Row() => HeadlessPlatformFixture.Run(() =>
    {
        var panel = new FlexPanel();
        Tw.SetClass(panel, "w-[300px] h-[100px]");
        var (first, second) = (Item("basis-1/2"), Item("basis-1/2"));

        var window = Show(panel, first, second);

        Assert.Equal((150, 150), (first.Bounds.Width, second.Bounds.X));
        window.Close();
    });

    // Avalonia measures the item with the length it had in the panel, so the panel does not hear that it wants more.
    [Fact]
    public void Item_That_Grows_Follows_The_Size_Of_Its_Neighbor() => HeadlessPlatformFixture.Run(() =>
    {
        var panel = new FlexPanel();
        Tw.SetClass(panel, "w-[400px] h-[100px]");
        var (first, second) = (Item("w-10 disabled:w-50"), Item("flex-1"));
        var window = Show(panel, first, second);
        Assert.Equal((40, 360), (first.Bounds.Width, second.Bounds.Width));

        first.IsEnabled = false;
        window.UpdateLayout();

        Assert.Equal((200, 200), (first.Bounds.Width, second.Bounds.Width));
        window.Close();
    });
}
