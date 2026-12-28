using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Effects;

public class BlurRenderTests
{
    [Theory]
    [InlineData("blur-xs", 4)]
    [InlineData("blur-md", 12)]
    [InlineData("blur-[16px]", 16)]
    public void Is_As_Strong_As_The_Css_Blur(string classes, int cssRadius) => RenderPlatformFixture.Run(() =>
    {
        // A 100x100 black box from (50,50) to (150,150) on a white window.
        var box = new Border { Width = 100, Height = 100, Background = Brushes.Black };
        Tw.SetClass(box, classes);
        Canvas.SetLeft(box, 50);
        Canvas.SetTop(box, 50);
        var frame = RenderPlatformFixture.Render(new Canvas { Children = { box } }, 200, 200);

        // The CSS radius is the standard deviation, so one radius outside the box 15.9% of the black shows.
        ColorAssert.Near("#d7d7d7", frame[150 + cssRadius, 100], tolerance: 10);
    });
}
