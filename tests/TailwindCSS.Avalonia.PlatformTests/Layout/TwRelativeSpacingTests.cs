using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace TailwindCSS.Avalonia.PlatformTests.Layout;

/// <summary>
/// Lays elements out in a window and checks the padding, margin, offset and translation that are a part of a size.
/// </summary>
public class TwRelativeSpacingTests
{
    private static Border Item(string classes)
    {
        var item = new Border { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        Tw.SetClass(item, classes);
        return item;
    }

    private static Window Show(Control content)
    {
        var window = new Window { Content = content, Width = 800, Height = 600 };
        window.Show();
        Settle(window);
        return window;
    }

    // A value that depends on the layout is written after a layout pass and used in the next one.
    private static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static Point TranslationOf(Visual item) =>
        item.RenderTransform is { } transform ? new Point(transform.Value.M31, transform.Value.M32) : default;

    // As in CSS, the top and bottom are a part of the width too.
    [Theory]
    [InlineData("p-[10%]", 40, 40, 40, 40)]
    [InlineData("px-[10%] py-[5%]", 40, 20, 40, 20)]
    [InlineData("pt-[1%] pr-[2%] pb-[3%] pl-[12.5%]", 50, 4, 8, 12)]
    [InlineData("ps-[1%] pe-[2%] pbs-[3%] pbe-[4%]", 4, 12, 8, 16)]
    [InlineData("p-[10%] pt-2", 40, 8, 40, 40)]
    [InlineData("p-2 pt-[10%]", 8, 40, 8, 8)]
    [InlineData("p-[10%] p-2", 8, 8, 8, 8)]
    public void Padding_Is_A_Part_Of_The_Parents_Width(string classes, double left, double top, double right, double bottom) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var item = Item(classes);

            var window = Show(new Border { Width = 420, Height = 220, Padding = new Thickness(10), Child = item });

            Assert.Equal(new Thickness(left, top, right, bottom), item.Padding);
            window.Close();
        });

    [Theory]
    [InlineData("m-[10%]", 40, 40, 40, 40)]
    [InlineData("-m-[10%]", -40, -40, -40, -40)]
    [InlineData("mx-[-10%] my-[5%]", -40, 20, -40, 20)]
    [InlineData("mt-[1%] mr-[2%] mb-[3%] ml-[12.5%]", 50, 4, 8, 12)]
    [InlineData("ms-[1%] me-[2%] mbs-[3%] mbe-[4%]", 4, 12, 8, 16)]
    [InlineData("m-4 ml-[10%] mt-1", 40, 4, 16, 16)]
    public void Margin_Is_A_Part_Of_The_Parents_Width(string classes, double left, double top, double right, double bottom) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var item = Item(classes);

            var window = Show(new Border { Width = 420, Height = 220, Padding = new Thickness(10), Child = item });

            Assert.Equal(new Thickness(left, top, right, bottom), item.Margin);
            window.Close();
        });

    [Fact]
    public void Start_Padding_Is_On_The_Right_Of_A_Right_To_Left_Text() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { FlowDirection = FlowDirection.RightToLeft };
        Tw.SetClass(text, "ps-[10%]");

        var window = Show(new Border { Width = 400, Child = text });

        Assert.Equal(new Thickness(0, 0, 40, 0), text.Padding);
        window.Close();
    });

    // The parent grows with the padding here. Measured against that, the padding would grow with every layout.
    [Fact]
    public void Spacing_Is_Stable_In_A_Parent_That_Is_Sized_By_Its_Content() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("p-[10%] m-[5%]");
        var window = Show(new Border { Width = 400, Child = new Border { HorizontalAlignment = HorizontalAlignment.Left, Child = item } });

        Settle(window);
        Settle(window);

        Assert.Equal((new Thickness(40), new Thickness(20)), (item.Padding, item.Margin));
        window.Close();
    });

    [Fact]
    public void Spacing_Of_An_Unknown_Width_Is_Zero() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("p-[10%] m-[10%]");

        var window = Show(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { item } });

        Assert.Equal((default(Thickness), default(Thickness)), (item.Padding, item.Margin));
        window.Close();
    });

    [Theory]
    [InlineData("left-1/2 top-1/4", 200, 50, double.NaN, double.NaN)]
    [InlineData("right-1/2 bottom-3/4", double.NaN, double.NaN, 200, 150)]
    [InlineData("left-full top-full", 400, 200, double.NaN, double.NaN)]
    [InlineData("-left-1/2 -top-full", -200, -200, double.NaN, double.NaN)]
    [InlineData("left-[12.5%] top-[-10%]", 50, -20, double.NaN, double.NaN)]
    [InlineData("-left-[10%]", -40, double.NaN, double.NaN, double.NaN)]
    [InlineData("inset-1/2", 200, 100, 200, 100)]
    [InlineData("inset-x-1/4 inset-y-[5%]", 100, 10, 100, 10)]
    [InlineData("inset-1/2 left-4", 16, 100, 200, 100)]
    [InlineData("left-4 left-1/2", 200, double.NaN, double.NaN, double.NaN)]
    public void Offsets_Are_A_Part_Of_The_Canvas(string classes, double left, double top, double right, double bottom) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var item = Item(classes + " w-8 h-8");

            var window = Show(new Canvas { Width = 400, Height = 200, Children = { item } });

            Assert.Equal(
                (left, top, right, bottom),
                (Canvas.GetLeft(item), Canvas.GetTop(item), Canvas.GetRight(item), Canvas.GetBottom(item)));
            window.Close();
        });

    // The canvas takes no space of its own here, so the size it could have taken does not count.
    [Fact]
    public void Offset_Is_Of_The_Real_Size_Of_The_Canvas() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("left-1/2 w-8 h-8");

        var window = Show(new Canvas { MinWidth = 100, HorizontalAlignment = HorizontalAlignment.Left, Children = { item } });

        Assert.Equal(50, Canvas.GetLeft(item));
        window.Close();
    });

    [Theory]
    [InlineData("translate-x-1/2", 50, 0)]
    [InlineData("translate-y-1/4", 0, 10)]
    [InlineData("translate-1/2", 50, 20)]
    [InlineData("translate-full", 100, 40)]
    [InlineData("-translate-x-full -translate-y-1/2", -100, -20)]
    [InlineData("translate-x-[12.5%] translate-y-[150%]", 12.5, 60)]
    [InlineData("-translate-[10%]", -10, -4)]
    [InlineData("translate-x-[-50%]", -50, 0)]
    [InlineData("translate-1/2 translate-x-2", 8, 20)]
    [InlineData("translate-2 translate-x-1/2", 50, 8)]
    // The translation is not scaled.
    [InlineData("translate-x-1/2 scale-200", 50, 0)]
    public void Translation_Is_A_Part_Of_The_Element_Itself(string classes, double x, double y) => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item(classes + " w-[100px] h-[40px]");

        var window = Show(new Border { Child = item });

        Assert.Equal(new Point(x, y), TranslationOf(item));
        window.Close();
    });

    [Fact]
    public void Offset_And_Translation_Center_An_Element() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("left-1/2 top-1/2 -translate-1/2 w-[100px] h-[40px]");
        var canvas = new Canvas { Width = 400, Height = 200, Children = { item } };

        var window = Show(canvas);

        Assert.Equal(new Point(200, 100), item.TranslatePoint(new Point(50, 20), canvas));
        window.Close();
    });

    [Fact]
    public void Everything_Follows_The_Layout() => HeadlessPlatformFixture.Run(() =>
    {
        var (spaced, moved) = (Item("p-[10%] m-[5%]"), Item("left-1/2 translate-x-1/2 w-1/4 h-4"));
        var parent = new Border { Width = 400, Child = spaced };
        var canvas = new Canvas { Width = 400, Children = { moved } };
        var window = Show(new StackPanel { Children = { parent, canvas } });

        parent.Width = canvas.Width = 200;
        Settle(window);
        Settle(window);

        Assert.Equal((new Thickness(20), new Thickness(10)), (spaced.Padding, spaced.Margin));
        Assert.Equal((100, 25), (Canvas.GetLeft(moved), TranslationOf(moved).X));
        window.Close();
    });

    // Only a change of style animates in CSS, not a change of the size behind a percentage.
    [Fact]
    public void Translation_Follows_The_Size_Without_Animating() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("translate-x-1/2 transition duration-1000 h-4");
        item.Width = 100;
        var window = Show(new Border { Child = item });
        Assert.Equal(50, TranslationOf(item).X);

        item.Width = 200;
        Settle(window);

        Assert.Equal(100, TranslationOf(item).X);
        window.Close();
    });

    [Fact]
    public void Variant_Switches_To_A_Part_And_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("p-2 left-4 w-[100px] h-4 disabled:p-[10%] disabled:left-1/2 disabled:translate-x-1/2");
        var window = Show(new Canvas { Width = 400, Height = 200, Children = { item } });
        Assert.Equal((new Thickness(8), 16, 0), (item.Padding, Canvas.GetLeft(item), TranslationOf(item).X));

        item.IsEnabled = false;
        Settle(window);
        Assert.Equal((new Thickness(40), 200, 50), (item.Padding, Canvas.GetLeft(item), TranslationOf(item).X));

        item.IsEnabled = true;
        Settle(window);
        Assert.Equal((new Thickness(8), 16, 0), (item.Padding, Canvas.GetLeft(item), TranslationOf(item).X));
        window.Close();
    });

    [Fact]
    public void Removed_Classes_Leave_Nothing_Behind() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("p-[10%] m-[10%] left-1/2 translate-1/2 w-8 h-8");
        var window = Show(new Canvas { Width = 400, Height = 200, Children = { item } });

        Tw.SetClass(item, "w-8 h-8");
        Settle(window);

        Assert.Equal((default(Thickness), default(Thickness)), (item.Padding, item.Margin));
        Assert.Equal((double.NaN, null), (Canvas.GetLeft(item), item.RenderTransform));
        window.Close();
    });

    [Fact]
    public void Not_Sr_Only_Resets_A_Relative_Margin() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("m-[10%] p-[10%] disabled:not-sr-only");
        item.IsEnabled = false;

        var window = Show(new Border { Width = 400, Child = item });

        Assert.Equal((default(Thickness), default(Thickness)), (item.Margin, item.Padding));
        window.Close();
    });

    // Tailwind has fractions for offsets and translations, but not for padding and margin.
    [Theory]
    [InlineData("p-1/2")]
    [InlineData("p-full")]
    [InlineData("p-[-10%]")]
    [InlineData("-p-[10%]")]
    [InlineData("p-[%]")]
    [InlineData("m-1/2")]
    [InlineData("m-full")]
    [InlineData("-m-[-10%]")]
    [InlineData("left-1/0")]
    [InlineData("-left-[-10%]")]
    [InlineData("left-[1.%]")]
    [InlineData("translate-x-1/0")]
    [InlineData("-translate-x-[-10%]")]
    [InlineData("translate-z-1/2")]
    [InlineData("translate-z-full")]
    [InlineData("translate-z-[50%]")]
    public void Ignores_What_Tailwind_Does_Not_Have(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item(classes + " w-8 h-8");

        var window = Show(new Canvas { Width = 400, Height = 200, Children = { item } });

        Assert.Equal((default(Thickness), default(Thickness)), (item.Padding, item.Margin));
        Assert.Equal((double.NaN, null), (Canvas.GetLeft(item), item.RenderTransform));
        window.Close();
    });
}
