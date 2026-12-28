using Avalonia.Controls;

namespace TailwindCSS.Avalonia.RenderTests.Transforms;

public class PerspectiveRenderTests
{
    private static RenderedFrame Render(string parentClasses, string childClasses)
    {
        var child = new Border();
        var parent = new Border { Child = child };
        Tw.SetClass(child, $"w-25 h-25 bg-[#ff0000] {childClasses}");
        Tw.SetClass(parent, parentClasses);
        return RenderPlatformFixture.Render(parent, 200, 200);
    }

    [Fact]
    public void The_Near_Edge_Is_Drawn_Taller_Than_The_Far_Edge() => RenderPlatformFixture.Run(() =>
    {
        var flat = Render("", "rotate-y-60");
        var deep = Render("perspective-near", "rotate-y-60");

        // Flat, the box covers 75 to 125 by 50 to 150.
        ColorAssert.Near("#ffffff", flat[73, 100]);
        ColorAssert.Near("#ff0000", flat[121, 52]);
        ColorAssert.Near("#ffffff", flat[78, 47]);
        // In perspective, its left edge is at 65, 34 to 166 high, and its right edge at 122, 56 to 144 high.
        ColorAssert.Near("#ff0000", deep[73, 100]);
        ColorAssert.Near("#ffffff", deep[119, 52]);
        ColorAssert.Near("#ff0000", deep[78, 47]);
    });

    [Fact]
    public void Draws_Nothing_Edge_On() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("perspective-near", "rotate-y-90");

        ColorAssert.Near("#ffffff", frame[97, 100]);
        ColorAssert.Near("#ffffff", frame[103, 100]);
    });

    [Fact]
    public void Draws_A_Child_Larger_When_It_Is_Closer() => RenderPlatformFixture.Run(() =>
    {
        // 100px closer to a viewer at 300px, the box covers 25 to 175 instead of 50 to 150.
        var frame = Render("perspective-near", "translate-z-25");

        ColorAssert.Near("#ff0000", frame[30, 30]);
        ColorAssert.Near("#ff0000", frame[170, 170]);
        ColorAssert.Near("#ffffff", frame[20, 100]);
    });

    [Theory]
    [InlineData("translate-z-75")]
    [InlineData("translate-z-100")]
    public void Draws_Nothing_At_Or_Behind_The_Viewer(string classes) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("perspective-near", classes);

        ColorAssert.Near("#ffffff", frame[100, 100]);
        ColorAssert.Near("#ffffff", frame[10, 10]);
    });

    // The left part of the box is behind the viewer and the rest reaches far beyond the left edge of the window.
    [Theory]
    [InlineData("rotate-y-60 translate-z-20", 20, 150)]
    // Here the center of the box is behind the viewer too.
    [InlineData("rotate-y-60 translate-z-30 -translate-x-7.5", 40, 120)]
    public void Draws_The_Part_In_Front_Of_The_Viewer(string classes, int inside, int outside) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("perspective-dramatic", classes);

        ColorAssert.Near("#ff0000", frame[inside, 100]);
        ColorAssert.Near("#ffffff", frame[outside, 100]);
    });
}
