using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Platform;
using Avalonia.Threading;

namespace TailwindCSS.Avalonia.PlatformTests.Layout;

/// <summary>
/// Lays elements out in a window and checks the sizes that depend on it: fractions and percentages of the parent, and
/// viewport sizes.
/// </summary>
public class TwRelativeSizeTests
{
    private static Border Item(string classes)
    {
        var item = new Border { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        Tw.SetClass(item, classes);
        return item;
    }

    private static Window Show(Control content, double width = 800, double height = 600)
    {
        var window = new Window { Content = content, Width = width, Height = height };
        window.Show();
        Settle(window);
        return window;
    }

    // A size that depends on the layout is written after a layout pass and used in the next one.
    private static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    [Theory]
    [InlineData("w-1/2 h-1/4", 200, 50)]
    [InlineData("w-3/4 h-2/2", 300, 200)]
    [InlineData("w-[25%] h-[12.5%]", 100, 25)]
    [InlineData("size-1/2", 200, 100)]
    [InlineData("size-[50%]", 200, 100)]
    [InlineData("inline-1/2 block-1/2", 200, 100)]
    [InlineData("min-w-1/2 min-h-1/2", 200, 100)]
    [InlineData("min-inline-[50%] min-block-[50%]", 200, 100)]
    [InlineData("min-w-full min-h-full", 400, 200)]
    [InlineData("w-96 h-48 max-w-1/2 max-h-1/2", 200, 100)]
    [InlineData("w-96 h-48 max-inline-1/2 max-block-1/2", 200, 100)]
    public void Fractions_And_Percentages_Are_Of_The_Parents_Content_Box(string classes, double width, double height) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var item = Item(classes);
            var window = Show(new Border
            {
                Width = 430,
                Height = 230,
                Padding = new Thickness(10),
                BorderThickness = new Thickness(5),
                Child = item,
            });

            Assert.Equal(new Size(width, height), item.Bounds.Size);
            window.Close();
        });

    [Theory]
    [InlineData("w-screen h-screen", 800, 600)]
    [InlineData("w-dvw h-dvh", 800, 600)]
    [InlineData("w-lvw h-lvh", 800, 600)]
    [InlineData("w-svw h-svh", 800, 600)]
    [InlineData("w-dvh h-svw", 600, 800)]
    [InlineData("size-dvw", 800, 800)]
    [InlineData("size-svh", 600, 600)]
    [InlineData("inline-screen block-screen", 800, 600)]
    [InlineData("min-w-screen min-h-screen", 800, 600)]
    [InlineData("w-[1000px] h-[1000px] max-w-screen max-h-dvh", 800, 600)]
    [InlineData("w-[50vw] h-[25dvh]", 400, 150)]
    public void Viewport_Sizes_Are_Of_The_Window(string classes, double width, double height) => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item(classes);
        var canvas = new Canvas { Width = 100, Height = 100, Children = { item } };

        var window = Show(canvas);

        Assert.Equal(new Size(width, height), item.Bounds.Size);
        window.Close();
    });

    [Fact]
    public void Sizes_Follow_The_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var (fraction, viewport) = (Item("w-1/2 h-4"), Item("w-screen h-4"));
        var window = Show(new Canvas { Children = { fraction, viewport } });
        Assert.Equal((400, 800), (fraction.Bounds.Width, viewport.Bounds.Width));

        window.Width = 500;
        Settle(window);

        Assert.Equal((250, 500), (fraction.Bounds.Width, viewport.Bounds.Width));
        window.Close();
    });

    [Fact]
    public void Fraction_Follows_The_Element_To_Another_Parent() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-1/2 h-4");
        var (first, second) = (new Border { Width = 200, Child = item }, new Border { Width = 100 });
        var window = Show(new StackPanel { Children = { first, second } });
        Assert.Equal(100, item.Bounds.Width);

        first.Child = null;
        second.Child = item;
        Settle(window);

        Assert.Equal(50, item.Bounds.Width);
        window.Close();
    });

    // A stack offers unlimited space along its direction, but it has a size of its own.
    [Fact]
    public void Fraction_Along_A_Stack_Is_Of_The_Stack() => HeadlessPlatformFixture.Run(() =>
    {
        var (first, second) = (Item("w-1/4 h-1/2"), Item("w-1/2 h-4"));
        var stack = new StackPanel { Orientation = Orientation.Horizontal, Children = { first, second } };

        var window = Show(new Border { Width = 400, Height = 100, Child = stack });

        Assert.Equal((100, 50, 200), (first.Bounds.Width, first.Bounds.Height, second.Bounds.Width));
        window.Close();
    });

    [Fact]
    public void Fraction_In_A_Scroll_Viewer_Is_Of_Its_Viewport() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-3/2 h-1/2");
        var presenter = new global::Avalonia.Controls.Presenters.ScrollContentPresenter
        {
            Width = 200,
            Height = 100,
            CanHorizontallyScroll = true,
            CanVerticallyScroll = true,
            Content = item,
        };

        var window = Show(presenter);

        Assert.Equal(new Size(300, 50), item.Bounds.Size);
        window.Close();
    });

    [Fact]
    public void Fraction_In_A_Grid_Is_Of_The_Cell() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-1/2 h-1/2");
        Grid.SetColumn(item, 1);
        var grid = new Grid { Width = 400, Height = 100, ColumnDefinitions = new ColumnDefinitions("100,*"), Children = { item } };

        var window = Show(grid);

        Assert.Equal(new Size(150, 50), item.Bounds.Size);
        window.Close();
    });

    [Fact]
    public void Fraction_In_An_Auto_Track_Is_Auto() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-1/2 h-4");
        item.Child = new Border { Width = 30 };
        var grid = new Grid { Width = 400, ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { item } };

        var window = Show(grid);

        Assert.Equal(30, item.Bounds.Width);
        window.Close();
    });

    [Fact]
    public void Fraction_In_A_Dock_Panel_Is_Of_The_Space_That_Is_Left() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-1/2 h-4");

        var window = Show(new DockPanel { Width = 400, Children = { new Border { Width = 100 }, item } });

        Assert.Equal(150, item.Bounds.Width);
        window.Close();
    });

    [Fact]
    public void Fraction_In_A_Flex_Panel_Is_Of_The_Panel() => HeadlessPlatformFixture.Run(() =>
    {
        var (first, second) = (Item("w-1/4 h-1/2"), Item("w-1/2 h-1/2"));

        var window = Show(new FlexPanel { Width = 400, Height = 100, Children = { first, second } });

        Assert.Equal((100, 50, 200), (first.Bounds.Width, first.Bounds.Height, second.Bounds.Width));
        window.Close();
    });

    // The parent is as wide as the child here. Measured against that, the child would halve with every layout.
    [Fact]
    public void Fraction_Is_Stable_In_A_Parent_That_Is_Sized_By_Its_Content() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-1/2 h-4");
        var parent = new Border { HorizontalAlignment = HorizontalAlignment.Left, Child = item };
        var window = Show(new Border { Width = 400, Child = parent });

        Settle(window);
        Settle(window);

        Assert.Equal((200, 200), (parent.Bounds.Width, item.Bounds.Width));
        window.Close();
    });

    // As in CSS, a percentage of a height that depends on the content counts as auto.
    [Fact]
    public void Fraction_Of_An_Unknown_Height_Is_Auto() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("h-1/2 min-h-1/2 max-h-1/2");
        item.Child = new Border { Height = 30 };

        var window = Show(new StackPanel { Children = { new Border { Child = item } } });

        Assert.Equal(30, item.Bounds.Height);
        window.Close();
    });

    // 1/3 of 800 is 266.67. Avalonia rounds sizes up to whole pixels, so three of them would not fit in a row.
    [Fact]
    public void Thirds_Fit_In_One_Row() => HeadlessPlatformFixture.Run(() =>
    {
        Border[] items = [Item("w-1/3 h-4"), Item("w-1/3 h-4"), Item("w-1/3 h-4")];
        var panel = new WrapPanel();
        panel.Children.AddRange(items);

        var window = Show(panel);

        Assert.All(items, item => Assert.Equal((266, 0), (item.Bounds.Width, item.Bounds.Y)));
        window.Close();
    });

    [Fact]
    public void Last_Class_Wins_Between_Fixed_And_Relative() => HeadlessPlatformFixture.Run(() =>
    {
        var (relative, fixedSize) = (Item("w-20 w-1/2 h-4"), Item("w-1/2 w-20 h-4"));

        var window = Show(new Canvas { Children = { relative, fixedSize } });
        Assert.Equal((400, 80), (relative.Bounds.Width, fixedSize.Bounds.Width));

        Tw.SetClass(relative, "h-4");
        Settle(window);

        Assert.Equal(0, relative.Bounds.Width);
        window.Close();
    });

    [Fact]
    public void Variant_Switches_To_A_Fraction() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-20 h-4 disabled:w-1/2");
        var window = Show(new Canvas { Children = { item } });
        Assert.Equal(80, item.Bounds.Width);

        item.IsEnabled = false;
        Settle(window);
        Assert.Equal(400, item.Bounds.Width);

        item.IsEnabled = true;
        Settle(window);
        Assert.Equal(80, item.Bounds.Width);
        window.Close();
    });

    // The popup is as large as its content, so it cannot be the viewport. The headless platform opens no popups by
    // itself, but its windows can act as one.
    [Fact]
    public void Viewport_Size_In_A_Popup_Is_Of_The_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-[50vw] h-4");
        var window = Show(new Canvas());
        var popup = new PopupRoot(window, Assert.IsAssignableFrom<IPopupImpl>(new Window { Width = 300 }.PlatformImpl))
        {
            Content = item,
        };

        popup.Show();
        popup.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        popup.UpdateLayout();

        Assert.Same(popup, TopLevel.GetTopLevel(item));
        Assert.Equal(400, item.Bounds.Width);
        popup.Dispose();
        window.Close();
    });
}
