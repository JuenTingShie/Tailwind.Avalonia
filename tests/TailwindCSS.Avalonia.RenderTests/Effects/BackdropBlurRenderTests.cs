using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Effects;

public class BackdropBlurRenderTests
{
    // A black left half and a white right half meet at x = 100, with a 100x100 panel over the middle (50,50)-(150,150).
    private static RenderedFrame RenderPanelOverEdge(string classes)
    {
        var black = new Border { Width = 100, Height = 200, Background = Brushes.Black };
        var panel = new Border { Width = 100, Height = 100, Background = Brushes.Transparent };
        Tw.SetClass(panel, classes);
        Canvas.SetLeft(panel, 50);
        Canvas.SetTop(panel, 50);
        return RenderPlatformFixture.Render(new Canvas { Children = { black, panel } }, 200, 200);
    }

    [Fact]
    public void Without_The_Class_The_Edge_Stays_Sharp() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderPanelOverEdge("");

        ColorAssert.Near("#000000", frame[97, 100], tolerance: 0);
        ColorAssert.Near("#ffffff", frame[102, 100], tolerance: 0);
    });

    [Fact]
    public void Blurs_What_Is_Behind_The_Panel_Only() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderPanelOverEdge("backdrop-blur-md");

        Assert.InRange(frame[97, 100].R, 40, 215);
        Assert.InRange(frame[102, 100].R, 40, 215);
        // Above the panel the edge is untouched.
        ColorAssert.Near("#000000", frame[97, 25], tolerance: 0);
        ColorAssert.Near("#ffffff", frame[102, 25], tolerance: 0);
    });

    [Fact]
    public void Larger_Radius_Blurs_Further() => RenderPlatformFixture.Run(() =>
    {
        var (small, large) = (RenderPanelOverEdge("backdrop-blur-xs"), RenderPanelOverEdge("backdrop-blur-xl"));

        // 15px into the black half: beyond the reach of xs, inside that of xl.
        ColorAssert.Near("#000000", small[85, 100]);
        Assert.InRange(large[85, 100].R, 30, 127);
    });

    [Theory]
    [InlineData("backdrop-blur-sm", 8)]
    [InlineData("backdrop-blur-md", 12)]
    [InlineData("backdrop-blur-lg", 16)]
    public void Is_As_Strong_As_The_Css_Blur(string classes, int cssRadius) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderPanelOverEdge(classes);

        // The CSS radius is the standard deviation, so one radius from the edge 15.9% of the white shows through.
        ColorAssert.Near("#282828", frame[100 - cssRadius, 100], tolerance: 10);
    });

    [Fact]
    public void Overflow_Hidden_Clips_The_Blur_To_The_Rounded_Corners() => RenderPlatformFixture.Run(() =>
    {
        // (60,55) and (140,55) are inside the panel bounds but outside the circle.
        var frame = RenderPanelOverEdge("backdrop-blur-3xl rounded-full overflow-hidden");

        ColorAssert.Near("#000000", frame[60, 55], tolerance: 0);
        ColorAssert.Near("#ffffff", frame[140, 55], tolerance: 0);
        Assert.InRange(frame[97, 100].R, 40, 215);
    });
}
