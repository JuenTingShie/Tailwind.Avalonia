using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media.Imaging;

namespace TailwindCSS.Avalonia.PlatformTests.Layout;

/// <summary>
/// aspect-*, where one side of the element follows the other.
/// </summary>
public class TwAspectRatioTests
{
    private static T With<T>(T control, string classes)
        where T : Control
    {
        Tw.SetClass(control, classes);
        return control;
    }

    private static void AssertSize(double width, double height, Control control)
    {
        Assert.Equal(width, control.Bounds.Width, 1.0);
        Assert.Equal(height, control.Bounds.Height, 1.0);
    }

    [Theory]
    [InlineData("aspect-square", 320, 320)]
    [InlineData("aspect-video", 320, 180)]
    [InlineData("aspect-video w-full", 320, 180)]
    [InlineData("aspect-3/2 w-60", 240, 160)]
    [InlineData("aspect-[4/3]", 320, 240)]
    [InlineData("aspect-[4_/_3]", 320, 240)]
    [InlineData("aspect-[1.6]", 320, 200)]
    [InlineData("aspect-square w-1/2", 160, 160)]
    [InlineData("aspect-square max-w-48", 192, 192)]
    [InlineData("aspect-square m-4", 288, 288)]
    [InlineData("aspect-video h-18", 128, 72)]
    [InlineData("aspect-square h-1/4", 100, 100)]
    [InlineData("aspect-square h-full max-w-none", 400, 400)]
    [InlineData("aspect-square w-20 h-10", 80, 40)]
    [InlineData("aspect-square h-10 aspect-auto w-20", 80, 40)]
    [InlineData("aspect-square aspect-video", 320, 180)]
    public void One_Side_Follows_The_Other(string classes, double width, double height) => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border(), classes);
        var window = LayoutWindow.Show(new Panel { Width = 320, Height = 400, Children = { box } });

        AssertSize(width, height, box);
        window.Close();
    });

    [Fact]
    public void Follows_The_Width_Of_The_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border(), "aspect-video");
        var window = LayoutWindow.Show(new StackPanel { Children = { box } });
        AssertSize(800, 450, box);

        window.Width = 400;
        LayoutWindow.Settle(window);

        AssertSize(400, 225, box);
        window.Close();
    });

    [Fact]
    public void Uses_The_Size_That_Is_Set_On_The_Element() => HeadlessPlatformFixture.Run(() =>
    {
        var wide = With(new Border { Width = 200 }, "aspect-video");
        var high = With(new Border { Height = 90 }, "aspect-video");
        var both = With(new Border { Width = 50, Height = 90 }, "aspect-video");
        var window = LayoutWindow.Show(new StackPanel { Children = { wide, high, both } });

        AssertSize(200, 112.5, wide);
        AssertSize(160, 90, high);
        AssertSize(50, 90, both);
        window.Close();
    });

    [Fact]
    public void A_Variant_Changes_The_Ratio_And_Removing_It_Frees_The_Height() => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border { Child = new Border { Height = 30 } }, "aspect-square md:aspect-video");
        var window = LayoutWindow.Show(new StackPanel { Children = { box } });
        AssertSize(800, 450, box);

        window.Width = 400;
        LayoutWindow.Settle(window);
        AssertSize(400, 400, box);

        Tw.SetClass(box, string.Empty);
        LayoutWindow.Settle(window);
        AssertSize(400, 30, box);
        window.Close();
    });

    // A picture that is fitted into its box is narrower than its place, which must not make the box smaller and smaller.
    [Theory]
    [InlineData("aspect-video", false)]
    [InlineData("aspect-video object-cover", false)]
    [InlineData("aspect-video", true)]
    [InlineData("aspect-video object-cover", true)]
    public void A_Picture_Keeps_Its_Size(string classes, bool isInWrapPanel) => HeadlessPlatformFixture.Run(() =>
    {
        using var bitmap = new RenderTargetBitmap(new PixelSize(320, 320));
        var image = With(new Image { Source = bitmap }, classes);
        var panel = isInWrapPanel ? new WrapPanel() : new Panel();
        panel.Width = 320;
        panel.Children.Add(image);
        var window = LayoutWindow.Show(panel);

        for (var pass = 0; pass < 5; pass++)
        {
            image.InvalidateMeasure();
            LayoutWindow.Settle(window);
        }

        Assert.Equal(180, image.Height, 1.0);
        window.Close();
    });

    [Fact]
    public void The_Height_Follows_The_Content_In_A_Row() => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border { Child = new Border { Width = 60, Height = 10 } }, "aspect-square");
        var window = LayoutWindow.Show(new StackPanel { Orientation = Orientation.Horizontal, Children = { box } });

        AssertSize(60, 60, box);
        window.Close();
    });

    [Theory]
    [InlineData("aspect-0/1")]
    [InlineData("aspect-3")]
    [InlineData("aspect-[4/0]")]
    [InlineData("aspect-[-1]")]
    [InlineData("aspect-[4/3/2]")]
    [InlineData("aspect-(--ratio)")]
    [InlineData("aspect-wide")]
    public void Ignores_What_Tailwind_Does_Not_Have(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var box = With(new Border(), classes);
        var window = LayoutWindow.Show(new Panel { Children = { box } });

        Assert.True(double.IsNaN(box.Height));
        window.Close();
    });
}
