using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Effects;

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

    // The expected values are the red channel of the same CSS box-shadow in Edge: 0, 2, 10 and 20px below the box.
    [Theory]
    [InlineData("shadow-2xs", 214, 226, 226, 226)]
    [InlineData("shadow-sm", 205, 223, 226, 226)]
    [InlineData("shadow-md", 200, 210, 226, 226)]
    [InlineData("shadow-lg", 198, 205, 218, 226)]
    [InlineData("shadow-xl", 192, 197, 211, 218)]
    [InlineData("shadow-2xl", 192, 194, 199, 207)]
    public void Looks_Like_The_Css_Shadow_At_Every_Pixel_Density(
        string classes,
        int at0,
        int at2,
        int at10,
        int at20) => RenderPlatformFixture.Run(() =>
    {
        foreach (var scaling in new[] { 1, 3 })
        {
            // A 96x96 white box from (72,72) to (168,168) on slate-200, as on the sample page.
            var box = new Border { Width = 96, Height = 96, Background = Brushes.White, CornerRadius = new(8) };
            Tw.SetClass(box, classes);
            Canvas.SetLeft(box, 72);
            Canvas.SetTop(box, 72);
            var canvas = new Canvas { Background = Brush.Parse("#e2e8f0"), Children = { box } };

            var frame = RenderPlatformFixture.Render(canvas, 240, 240, scaling);

            foreach (var (distance, expected) in new[] { (0, at0), (2, at2), (10, at10), (20, at20) })
            {
                var actual = frame[120 * scaling, ((168 + distance) * scaling) + (scaling / 2)].R;
                Assert.True(
                    Math.Abs(expected - actual) <= 3,
                    $"{classes} at scaling {scaling}, {distance}px below the box: expected about {expected}, but got {actual}.");
            }
        }
    });

    [Fact]
    public void Inset_Shadow_Is_Visible_At_A_High_Pixel_Density() => RenderPlatformFixture.Run(() =>
    {
        var box = new Border { Width = 100, Height = 100, Background = Brushes.White };
        Tw.SetClass(box, "inset-shadow-2xs");

        var frame = RenderPlatformFixture.Render(new Canvas { Children = { box } }, 100, 100, scaling: 3);

        // The line is 1px high, which is three device pixels.
        ColorAssert.Near("#f2f2f2", frame[150, 2], tolerance: 2);
        ColorAssert.Near("#ffffff", frame[150, 4], tolerance: 2);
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

    [Fact]
    public void Ring_Is_Drawn_In_Front_Of_An_Opaque_Shadow() => RenderPlatformFixture.Run(() =>
        ColorAssert.Near("#0000ff", RenderBox("shadow-xl shadow-[#ff0000] ring-4 ring-[#0000ff]")[100, 152]));

    [Fact]
    public void Colored_Shadow_Is_As_Far_Down_At_Every_Pixel_Density() => RenderPlatformFixture.Run(() =>
    {
        foreach (var scaling in new[] { 1, 3 })
        {
            var box = new Border { Width = 100, Height = 100, Background = Brushes.White };
            Tw.SetClass(box, "shadow-2xs shadow-[#ff0000]");
            Canvas.SetLeft(box, 50);
            Canvas.SetTop(box, 50);

            var frame = RenderPlatformFixture.Render(new Canvas { Children = { box } }, 200, 200, scaling);

            // The line is 1px high, just below the box.
            ColorAssert.Near("#ff0000", frame[100 * scaling, (151 * scaling) - 1]);
            ColorAssert.Near("#ffffff", frame[100 * scaling, 151 * scaling]);
        }
    });

    [Theory]
    [InlineData("inset-ring-4 inset-ring-[#ff0000]", 0)]
    [InlineData("inset-ring-4 inset-ring-[#ff0000] border-2 border-[#0000ff]", 2)]
    public void Inset_Ring_Has_The_Exact_Width_Inside_The_Border(string classes, int borderWidth) => RenderPlatformFixture.Run(() =>
    {
        foreach (var scaling in new[] { 1, 3 })
        {
            var box = new Border { Width = 100, Height = 100, Background = Brushes.White };
            Tw.SetClass(box, classes);
            var frame = RenderPlatformFixture.Render(new Canvas { Children = { box } }, 100, 100, scaling);
            var y = 50 * scaling;

            if (borderWidth > 0)
            {
                ColorAssert.Near("#0000ff", frame[(borderWidth * scaling) - 1, y]);
            }

            ColorAssert.Near("#ff0000", frame[borderWidth * scaling, y]);
            ColorAssert.Near("#ff0000", frame[((borderWidth + 4) * scaling) - 1, y]);
            ColorAssert.Near("#ffffff", frame[(borderWidth + 4) * scaling, y]);
        }
    });

    [Fact]
    public void Inset_Shadow_Is_Drawn_In_Front_Of_The_Inset_Ring() => RenderPlatformFixture.Run(() =>
        ColorAssert.Near("#ff0000", RenderBox("inset-shadow-2xs inset-shadow-[#ff0000] inset-ring-4 inset-ring-[#0000ff]")[100, 50]));

    [Fact]
    public void Ring_Is_Drawn_Around_A_Button() => RenderPlatformFixture.Run(() =>
    {
        // There is no theme in these tests. As in FluentTheme, the presenter draws the button.
        var button = new Button
        {
            Width = 100,
            Height = 100,
            Template = new FuncControlTemplate<Button>(static (_, scope) =>
                new ContentPresenter { Name = "PART_ContentPresenter" }.RegisterInNameScope(scope)),
        };
        Tw.SetClass(button, "bg-white ring-4 ring-[#ff0000]");
        Canvas.SetLeft(button, 50);
        Canvas.SetTop(button, 50);

        var frame = RenderPlatformFixture.Render(new Canvas { Children = { button } }, 200, 200);

        ColorAssert.Near("#ffffff", frame[45, 100]);
        ColorAssert.Near("#ff0000", frame[46, 100]);
        ColorAssert.Near("#ff0000", frame[49, 100]);
        ColorAssert.Near("#ffffff", frame[50, 100]);
    });
}
