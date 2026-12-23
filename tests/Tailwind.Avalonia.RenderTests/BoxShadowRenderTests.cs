using Avalonia.Controls;
using Avalonia.Media;

namespace Tailwind.Avalonia.RenderTests;

public class BoxShadowRenderTests
{
    // A 100x100 white box from (50,50) to (150,150) on a white 200x200 window.
    private static RenderedFrame RenderBox(string classes)
    {
        var box = new Border { Width = 100, Height = 100, Background = Brushes.White };
        Tw.SetClass(box, classes);
        Canvas.SetLeft(box, 50);
        Canvas.SetTop(box, 50);
        return RenderPlatformFixture.Render(new Canvas { Children = { box } }, 200, 200);
    }

    [Fact]
    public void Shadow_Is_Drawn_Below_The_Box_Only() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderBox("shadow-xl");

        Assert.InRange(frame[100, 155].R, 200, 245);
        ColorAssert.Near("#ffffff", frame[100, 40]);
        ColorAssert.Near("#ffffff", frame[100, 100]);
    });

    [Fact]
    public void Larger_Shadows_Reach_Further() => RenderPlatformFixture.Run(() =>
    {
        var (small, large, extraLarge) = (RenderBox("shadow-sm"), RenderBox("shadow-lg"), RenderBox("shadow-2xl"));

        // 12px below the box: outside shadow-sm, inside shadow-lg and darker still in shadow-2xl.
        ColorAssert.Near("#ffffff", small[100, 162], tolerance: 0);
        Assert.True(large[100, 162].R < small[100, 162].R);
        Assert.True(extraLarge[100, 162].R < large[100, 162].R);
    });

    [Fact]
    public void Shadow_None_Draws_Nothing() => RenderPlatformFixture.Run(() =>
        ColorAssert.Near("#ffffff", RenderBox("shadow-xl shadow-none")[100, 155], tolerance: 0));

    [Fact]
    public void Ring_Has_The_Exact_Width_And_Color() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderBox("ring-4 ring-[#ff0000]");

        // The ring covers x = 46..49, just outside the box.
        ColorAssert.Near("#ffffff", frame[45, 100]);
        ColorAssert.Near("#ff0000", frame[46, 100]);
        ColorAssert.Near("#ff0000", frame[49, 100]);
        ColorAssert.Near("#ffffff", frame[50, 100]);
    });
}
