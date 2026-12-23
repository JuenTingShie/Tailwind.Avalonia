using Avalonia.Controls;

namespace Tailwind.Avalonia.RenderTests;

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
}
