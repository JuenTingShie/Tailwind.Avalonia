using Avalonia.Controls;
using Avalonia.Headless;

namespace TwClass.PlatformTests.Layout;

/// <summary>
/// A FlexPanel measures its children again with the length that is left for them after growing and shrinking. A
/// percentage has to stay a part of the panel all the same.
/// </summary>
public class TwFlexPercentageTests
{
    private static Border Item(string classes, Control? child = null)
    {
        var item = new Border { Child = child };
        Tw.SetClass(item, classes);
        return item;
    }

    private static Border Row(string classes, params Control[] children)
    {
        var panel = new FlexPanel();
        Tw.SetClass(panel, classes);
        panel.Children.AddRange(children);
        return new Border { Width = 400, Height = 400, Child = panel };
    }

    // Avalonia throws in RunJobs when the layout never ends.
    private static void Lay(Control content, Action<Window> check) => HeadlessPlatformFixture.Run(() =>
    {
        var window = new Window { Content = content, Width = 800, Height = 600 };

        try
        {
            window.Show();
            LayoutWindow.Settle(window);
            check(window);
        }
        finally
        {
            window.Content = null;
            window.Close();
        }
    });

    private static void CheckLengths(string panel, string first, string second, double firstLength, double secondLength, bool isColumn = false)
    {
        Border[] items = [];
        HeadlessPlatformFixture.Run(() => items = [Item(first), Item(second)]);
        Border row = null!;
        HeadlessPlatformFixture.Run(() => row = Row(panel, items));

        Lay(row, _ => Assert.Equal(
            (firstLength, secondLength),
            isColumn ? (items[0].Bounds.Height, items[1].Bounds.Height) : (items[0].Bounds.Width, items[1].Bounds.Width)));
    }

    [Theory]
    [InlineData("", "w-1/2 mr-6 h-5", "w-1/2 mr-6 h-5", 200, 200)]
    [InlineData("gap-4", "w-1/2 h-5", "w-1/2 h-5", 200, 200)]
    [InlineData("", "w-1/2 h-5", "w-80 h-5", 200, 320)]
    [InlineData("", "w-[50%] h-5 shrink-0", "w-80 h-5", 200, 320)]
    [InlineData("", "min-w-1/2 h-5", "w-80 h-5", 200, 320)]
    public void Percentage_Is_Of_The_Panel_When_The_Row_Is_Too_Long(string panel, string first, string second, double firstWidth, double secondWidth) =>
        CheckLengths(panel, first, second, firstWidth, secondWidth);

    [Fact]
    public void Percentage_Is_Of_The_Panel_When_The_Column_Is_Too_Long() =>
        CheckLengths("flex-col", "h-1/2 w-5", "h-80 w-5", 200, 320, isColumn: true);

    [Fact]
    public void Aspect_Ratio_Follows_A_Percentage_In_A_Row_That_Is_Too_Long() =>
        CheckLengths("", "aspect-square w-1/2", "w-80 h-5", 200, 320);

    [Theory]
    [InlineData("", "w-1/2 h-5", "flex-1 h-5", 200, 200)]
    [InlineData("", "min-w-1/2 h-5", "flex-1 h-5", 200, 200)]
    [InlineData("", "w-1/2 mr-6 h-5", "flex-1 h-5", 200, 176)]
    public void Sibling_That_Grows_Gets_What_A_Percentage_Leaves(string panel, string first, string second, double firstWidth, double secondWidth) =>
        CheckLengths(panel, first, second, firstWidth, secondWidth);

    [Fact]
    public void Sibling_That_Grows_Gets_What_A_Percentage_Leaves_In_A_Column() =>
        CheckLengths("flex-col", "h-1/2 w-5", "flex-1 w-5", 200, 200, isColumn: true);

    [Fact]
    public void Percentage_In_A_Row_Follows_The_Panel() => HeadlessPlatformFixture.Run(() =>
    {
        var (first, second) = (Item("w-1/2 mr-6 h-5"), Item("w-1/2 h-5"));
        var row = Row("", first, second);
        var window = LayoutWindow.Show(row);

        row.Width = 300;
        LayoutWindow.Settle(window);

        Assert.Equal((150, 150), (first.Bounds.Width, second.Bounds.Width));
        window.Close();
    });

    // A quarter of 390 is 97.5, which is rounded down to a third of a pixel.
    [Fact]
    public void Percentage_In_A_Row_Fits_The_Pixels_Of_A_Phone() => HeadlessPlatformFixture.Run(() =>
    {
        var (first, second, third) = (Item("w-1/2 mr-6 h-5"), Item("w-1/4 h-5"), Item("w-1/2 h-5"));
        var row = Row("", first, second, third);
        row.Width = 390;
        var window = new Window { Content = row, Width = 390, Height = 844 };
        window.SetRenderScaling(3);

        window.Show();
        LayoutWindow.Settle(window);

        Assert.Equal((195, 292 / 3.0, 195), (first.Bounds.Width, second.Bounds.Width, third.Bounds.Width));
        window.Close();
    });

    // The width of the item follows from the percentage inside it, and the other way around. The layout has to end.
    [Theory]
    [InlineData("", "w-1/2 h-5")]
    [InlineData("p-4", "w-[50%] h-5")]
    [InlineData("", "w-3/4 h-5")]
    public void Percentage_Inside_An_Item_That_Shrinks_Comes_To_Rest(string item, string inner)
    {
        Border child = null!;
        Border row = null!;
        HeadlessPlatformFixture.Run(() =>
        {
            child = Item(inner);
            row = Row("", Item(item, child), Item("w-80 h-5"));
        });

        Lay(row, window =>
        {
            var before = child.Bounds;
            Assert.InRange(before.Width, 1, 400);

            row.InvalidateMeasure();
            LayoutWindow.Settle(window);

            Assert.Equal(before, child.Bounds);
        });
    }

    // What stopped the endless layout must not outlast it.
    [Fact]
    public void Percentage_Inside_An_Item_Gets_Its_Size_Once_There_Is_Room() => HeadlessPlatformFixture.Run(() =>
    {
        var inner = Item("w-1/2 h-5");
        var other = Item("w-80 h-5");
        var window = new Window { Content = Row("", Item("", inner), other), Width = 800, Height = 600 };
        window.Show();
        LayoutWindow.Settle(window);

        Tw.SetClass(other, "w-20 h-5");
        LayoutWindow.Settle(window);

        Assert.Equal(200, inner.Bounds.Width);
        window.Close();
    });

    [Fact]
    public void Percentage_Follows_A_Window_That_Goes_Back_And_Forth() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-1/2 h-5");
        var row = new Border { Width = 400, Child = item };
        var window = LayoutWindow.Show(row);

        for (var i = 0; i < 20; i++)
        {
            row.Width = i % 2 == 0 ? 200 : 400;
            LayoutWindow.Settle(window);
            Assert.Equal(row.Width / 2, item.Bounds.Width);
        }

        window.Close();
    });
}
