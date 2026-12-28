using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Effects;

public class DropShadowRenderTests
{
    // A 200x200 white box from (100,100) to (300,300) on a white 400x400 window.
    private static RenderedFrame RenderBox(string classes)
    {
        var box = new Border { Width = 200, Height = 200, Background = Brushes.White };
        Tw.SetClass(box, classes);
        Canvas.SetLeft(box, 100);
        Canvas.SetTop(box, 100);
        return RenderPlatformFixture.Render(new Canvas { Children = { box } }, 400, 400);
    }

    [Theory]
    [InlineData("drop-shadow-sm", 1, 2, 0.15)]
    [InlineData("drop-shadow-md", 3, 3, 0.12)]
    [InlineData("drop-shadow-lg", 4, 4, 0.15)]
    [InlineData("drop-shadow-xl", 9, 7, 0.1)]
    [InlineData("drop-shadow-2xl", 25, 25, 0.15)]
    public void Is_As_Strong_As_The_Css_Drop_Shadow(
        string classes,
        int offsetY,
        int cssRadius,
        double opacity) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderBox(classes);

        // The CSS radius is the standard deviation, so one radius past the edge of the shadow 15.9% of it shows.
        var expected = (byte)Math.Round(255 * (1 - (0.159 * opacity)));
        ColorAssert.Near(Color.FromRgb(expected, expected, expected).ToString(), frame[200, 300 + offsetY + cssRadius], tolerance: 2);
    });

    [Fact]
    public void Drop_Shadow_None_Draws_Nothing() => RenderPlatformFixture.Run(() =>
        ColorAssert.Near("#ffffff", RenderBox("drop-shadow-xl drop-shadow-none")[200, 305], tolerance: 0));
}
