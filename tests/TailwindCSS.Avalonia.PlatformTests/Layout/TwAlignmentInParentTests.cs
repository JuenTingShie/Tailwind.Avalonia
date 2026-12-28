using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.PlatformTests.Layout;

/// <summary>
/// Lays elements out in a window and checks auto margins, sizes that follow the content, container and h-lh.
/// </summary>
public class TwAlignmentInParentTests
{
    // Its content is 60x20.
    private static Border Item(string classes)
    {
        var item = new Border { Child = new Border { Width = 60, Height = 20 } };
        Tw.SetClass(item, classes);
        return item;
    }

    private static Rect BoundsIn(Decorator parent, Control item)
    {
        parent.Width = 400;
        parent.Height = 200;
        parent.Child = item;
        return Bounds(parent, item);
    }

    private static Rect BoundsIn(Panel parent, Control item)
    {
        parent.Width = 400;
        parent.Height = 200;
        parent.Children.Add(item);
        return Bounds(parent, item);
    }

    private static Rect Bounds(Control parent, Control item)
    {
        var window = LayoutWindow.Show(parent);
        var bounds = item.Bounds;
        window.Close();
        return bounds;
    }

    [Theory]
    [InlineData("mx-auto w-32", 136, 0, 128, 200)]
    [InlineData("mx-auto max-w-32", 136, 0, 128, 200)]
    [InlineData("mx-auto w-full max-w-32", 136, 0, 128, 200)]
    [InlineData("mx-auto w-fit", 170, 0, 60, 200)]
    [InlineData("mx-auto", 0, 0, 400, 200)]
    [InlineData("ml-auto", 340, 0, 60, 200)]
    [InlineData("ms-auto", 340, 0, 60, 200)]
    [InlineData("mr-auto", 0, 0, 60, 200)]
    [InlineData("ml-auto mr-4", 324, 0, 60, 200)]
    [InlineData("ml-auto w-full max-w-32", 272, 0, 128, 200)]
    [InlineData("mt-auto", 0, 180, 400, 20)]
    [InlineData("mb-auto", 0, 0, 400, 20)]
    [InlineData("my-auto", 0, 90, 400, 20)]
    [InlineData("m-auto w-fit", 170, 90, 60, 20)]
    [InlineData("mx-auto justify-self-end w-32", 136, 0, 128, 200)]
    [InlineData("mx-auto mx-4 w-fit", 16, 0, 60, 200)]
    [InlineData("w-fit", 0, 0, 60, 200)]
    [InlineData("w-fit justify-self-end", 340, 0, 60, 200)]
    [InlineData("w-fit w-full", 0, 0, 400, 200)]
    [InlineData("h-fit", 0, 0, 400, 20)]
    [InlineData("h-min", 0, 0, 400, 20)]
    [InlineData("h-max", 0, 0, 400, 20)]
    [InlineData("size-fit", 0, 0, 60, 20)]
    public void In_A_Border(string classes, double x, double y, double width, double height) => HeadlessPlatformFixture.Run(() =>
        Assert.Equal(new Rect(x, y, width, height), BoundsIn(new Border(), Item(classes))));

    [Theory]
    [InlineData("mx-auto", 170, 0, 60, 200)]
    [InlineData("mx-auto max-w-32", 170, 0, 60, 200)]
    [InlineData("mx-auto w-full max-w-32", 136, 0, 128, 200)]
    [InlineData("m-auto", 170, 90, 60, 20)]
    public void In_A_Grid(string classes, double x, double y, double width, double height) => HeadlessPlatformFixture.Run(() =>
        Assert.Equal(new Rect(x, y, width, height), BoundsIn(new Grid(), Item(classes))));

    [Theory]
    [InlineData("", "ml-auto", 340, 0, 60, 200)]
    [InlineData("", "m-auto", 170, 90, 60, 20)]
    [InlineData("items-start", "mt-auto", 0, 180, 60, 20)]
    [InlineData("items-start", "my-auto", 0, 90, 60, 20)]
    [InlineData("items-start", "mx-auto", 170, 0, 60, 20)]
    [InlineData("flex-col", "mt-auto", 0, 180, 400, 20)]
    [InlineData("flex-col items-start", "mx-auto", 170, 0, 60, 20)]
    [InlineData("flex-col items-start", "mt-auto", 0, 180, 60, 20)]
    [InlineData("justify-end", "w-fit", 340, 0, 60, 200)]
    [InlineData("", "h-fit", 0, 0, 60, 20)]
    [InlineData("items-center", "h-fit", 0, 90, 60, 20)]
    [InlineData("flex-col", "w-fit", 0, 0, 60, 20)]
    [InlineData("flex-col justify-end", "h-fit", 0, 180, 400, 20)]
    public void In_A_FlexPanel(string panelClasses, string classes, double x, double y, double width, double height) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var panel = new FlexPanel();
            Tw.SetClass(panel, panelClasses);

            Assert.Equal(new Rect(x, y, width, height), BoundsIn(panel, Item(classes)));
        });

    [Fact]
    public void An_Auto_Margin_Follows_The_Direction_Of_The_FlexPanel() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("mt-auto");
        var panel = new FlexPanel { Width = 400, Height = 200, AlignItems = FlexAlignItems.FlexStart, Children = { item } };
        var window = LayoutWindow.Show(panel);
        Assert.Equal(FlexAlignItems.Stretch, Flex.GetAlignSelf(item));

        Tw.SetClass(panel, "flex-col");
        LayoutWindow.Settle(window);

        Assert.Null(Flex.GetAlignSelf(item));
        Assert.Equal(new Rect(0, 180, 60, 20), item.Bounds);
        window.Close();
    });

    // Like in HTML, a button does not fill its parent.
    [Fact]
    public void A_Button_Is_Centered_At_The_Size_Of_Its_Content() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();
        Tw.SetClass(button, "mx-auto");

        Assert.Equal(HorizontalAlignment.Center, button.HorizontalAlignment);
    });

    [Fact]
    public void Start_Is_The_Right_Side_Of_A_Right_To_Left_Text() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { FlowDirection = FlowDirection.RightToLeft };

        Tw.SetClass(text, "ms-auto");
        Assert.Equal(HorizontalAlignment.Left, text.HorizontalAlignment);

        Tw.SetClass(text, null);
        Assert.Equal(HorizontalAlignment.Stretch, text.HorizontalAlignment);
    });

    [Theory]
    [InlineData("-m-auto")]
    [InlineData("p-auto")]
    [InlineData("w-lh")]
    [InlineData("size-lh")]
    [InlineData("w-min")]
    [InlineData("size-max")]
    [InlineData("max-h-fit")]
    [InlineData("max-w-auto")]
    public void Other_Combinations_Are_Ignored(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var item = new Border { Width = 50, Height = 50 };

        Tw.SetClass(item, classes);

        Assert.Equal((50, 50, default), (item.Width, item.Height, item.Margin));
        Assert.Equal((HorizontalAlignment.Stretch, VerticalAlignment.Stretch), (item.HorizontalAlignment, item.VerticalAlignment));
    });

    [Fact]
    public void An_Automatic_Minimum_Is_Zero() => HeadlessPlatformFixture.Run(() =>
    {
        var item = new Border { MinWidth = 50, MinHeight = 50 };

        Tw.SetClass(item, "min-w-4 min-w-auto min-h-auto");

        Assert.Equal((0, 0), (item.MinWidth, item.MinHeight));
    });

    [Theory]
    [InlineData("container", 600, 0, 600)]
    [InlineData("container", 640, 0, 640)]
    [InlineData("container", 800, 0, 768)]
    [InlineData("container mx-auto", 800, 16, 768)]
    [InlineData("container", 1300, 0, 1280)]
    [InlineData("container", 3000, 0, 1536)]
    [InlineData("max-w-32 container", 800, 0, 128)]
    [InlineData("container w-32", 800, 336, 128)]
    [InlineData("w-32 container mx-auto", 800, 336, 128)]
    public void A_Container_Is_As_Wide_As_The_Breakpoint(string classes, double windowWidth, double x, double width) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var item = Item(classes);

            var window = LayoutWindow.Show(new Border { Child = item }, windowWidth);

            Assert.Equal((x, width), (item.Bounds.X, item.Bounds.Width));
            window.Close();
        });

    [Fact]
    public void A_Container_Follows_The_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("container");
        var window = LayoutWindow.Show(new Border { Child = item }, 800);

        window.Width = 1100;
        LayoutWindow.Settle(window);

        Assert.Equal(1024, item.Bounds.Width);
        window.Close();
    });

    [Fact]
    public void Breakpoints_And_Important_Classes_Apply_On_Top() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("w-32 mx-auto md:ml-0 md:mr-auto lg:w-fit h-8! h-fit");
        var window = LayoutWindow.Show(new Border { Child = item }, 700);
        Assert.Equal(new Rect(286, 284, 128, 32), item.Bounds);

        window.Width = 800;
        LayoutWindow.Settle(window);
        Assert.Equal(new Rect(0, 284, 128, 32), item.Bounds);

        window.Width = 1100;
        LayoutWindow.Settle(window);
        Assert.Equal(new Rect(0, 284, 60, 32), item.Bounds);
        window.Close();
    });

    [Theory]
    [InlineData("h-lh leading-6", 24)]
    [InlineData("leading-6 h-lh", 24)]
    [InlineData("h-lh text-lg", 28)]
    [InlineData("h-lh text-[20px]/[1.5]", 30)]
    [InlineData("block-lh leading-[18px]", 18)]
    public void A_Line_Is_As_High_As_The_Line_Height(string classes, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock();

        Tw.SetClass(text, classes);

        Assert.Equal(expected, text.Height);
    });

    [Fact]
    public void A_Line_Follows_A_Font_Size_Set_Later() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock();
        Tw.SetClass(text, "h-lh leading-[1.5]");

        text.FontSize = 48;

        Assert.Equal((72, 72), (text.LineHeight, text.Height));
    });

    [Fact]
    public void A_Line_Limits_The_Smallest_And_Largest_Height() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock();

        Tw.SetClass(text, "min-h-lh max-h-lh leading-7");

        Assert.Equal((28, 28), (text.MinHeight, text.MaxHeight));
    });

    [Fact]
    public void Another_Element_Uses_The_Line_Height_It_Inherits() => HeadlessPlatformFixture.Run(() =>
    {
        var icon = new Border();
        Tw.SetClass(icon, "h-lh");
        var parent = new StackPanel { Children = { icon } };
        TextBlock.SetLineHeight(parent, 32);
        var window = LayoutWindow.Show(parent);
        Assert.Equal(32, icon.Height);

        TextBlock.SetLineHeight(parent, 40);
        LayoutWindow.Settle(window);
        Assert.Equal(40, icon.Height);
        window.Close();
    });

    [Theory]
    [InlineData("h-lh")]
    [InlineData("h-lh text-[30px]")]
    public void Without_A_Line_Height_The_Font_Decides(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var plain = new TextBlock { Text = "Text" };
        Tw.SetClass(plain, classes.Replace("h-lh", string.Empty));
        var text = new TextBlock { Text = "Text" };
        Tw.SetClass(text, classes);

        var window = LayoutWindow.Show(new StackPanel { Children = { plain, text } });

        Assert.True(text.Height > 0);
        Assert.Equal(plain.Bounds.Height, text.Bounds.Height, 1d);
        window.Close();
    });

    [Fact]
    public void Collapse_Hides_The_Element_And_Keeps_Its_Place() => HeadlessPlatformFixture.Run(() =>
    {
        var item = Item("collapse");
        Assert.Equal((0, false, true), (item.Opacity, item.IsHitTestVisible, item.IsVisible));

        Tw.SetClass(item, "collapse visible");
        Assert.Equal((1, true), (item.Opacity, item.IsHitTestVisible));
    });

    [Fact]
    public void Variants_Change_The_Margin_And_Size() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();
        Tw.SetClass(button, "w-fit self-center disabled:ml-auto disabled:self-auto");
        var window = LayoutWindow.Show(new Border { Child = button });
        Assert.Equal((HorizontalAlignment.Left, VerticalAlignment.Center), (button.HorizontalAlignment, button.VerticalAlignment));

        button.IsEnabled = false;
        Assert.Equal((HorizontalAlignment.Right, VerticalAlignment.Stretch), (button.HorizontalAlignment, button.VerticalAlignment));

        button.IsEnabled = true;
        Assert.Equal((HorizontalAlignment.Left, VerticalAlignment.Center), (button.HorizontalAlignment, button.VerticalAlignment));
        window.Close();
    });
}
