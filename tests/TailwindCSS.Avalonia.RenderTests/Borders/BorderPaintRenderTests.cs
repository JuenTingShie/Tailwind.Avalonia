using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Borders;

/// <summary>
/// Borders with a color for each side and with lines that are not solid.
/// </summary>
public class BorderPaintRenderTests
{
    private const string Red = "#ff0000";
    private const string Lime = "#00ff00";
    private const string Blue = "#0000ff";
    private const string White = "#ffffff";

    // A 100x80 box from (50,50) to (150,130) on a white 200x200 window.
    private static RenderedFrame RenderBox(string classes, Border? box = null, int scaling = 1)
    {
        box ??= new Border();
        (box.Width, box.Height) = (100, 80);
        Tw.SetClass(box, classes);
        Canvas.SetLeft(box, 50);
        Canvas.SetTop(box, 50);
        return RenderPlatformFixture.Render(new Canvas { Background = Brushes.White, Children = { box } }, 200, 200, scaling);
    }

    private static void AssertSides(RenderedFrame frame, string left, string top, string right, string bottom, int inset = 4)
    {
        ColorAssert.Near(left, frame[50 + inset, 90]);
        ColorAssert.Near(top, frame[100, 50 + inset]);
        ColorAssert.Near(right, frame[149 - inset, 90]);
        ColorAssert.Near(bottom, frame[100, 129 - inset]);
        ColorAssert.Near(White, frame[100, 90]);
        ColorAssert.Near(White, frame[100, 45]);
        ColorAssert.Near(White, frame[100, 134]);
    }

    [Theory]
    [InlineData("border-8 border-[red] border-t-[lime]", Red, Lime, Red, Red)]
    [InlineData("border-8 border-[red] border-t-[lime] rounded-2xl", Red, Lime, Red, Red)]
    [InlineData("border-8 border-[red] border-x-[lime] border-b-[blue]", Lime, Red, Lime, Blue)]
    [InlineData("border-8 border-[red] border-s-[lime] border-be-[blue]", Lime, Red, Red, Blue)]
    [InlineData("border-8 border-[red] border-e-[lime] border-bs-[blue]", Red, Blue, Lime, Red)]
    [InlineData("border-8 border-y-[lime] border-l-[red] border-r-transparent", Red, Lime, White, Lime)]
    [InlineData("border-8 border-t-[lime] border-[red]", Red, Red, Red, Red)]
    [InlineData("border-x-8 border-t-8 border-[red] border-r-[lime]", Red, Red, Lime, White)]
    [InlineData("border-8 border-[red] border-t-[lime] border-double", Red, Lime, Red, Red, 1)]
    [InlineData("border-8 border-[red] border-t-[lime] border-double", White, White, White, White)]
    [InlineData("border-8 border-[red] border-t-[lime] border-double", Red, Lime, Red, Red, 6)]
    [InlineData("border-x-8 border-t-8 border-[red] border-r-[lime] border-double", Red, Red, Lime, White, 1)]
    [InlineData("border-x-8 border-t-8 border-[red] border-r-[lime] border-double", Red, Red, Lime, White, 6)]
    [InlineData("border-8 border-[red] border-none", White, White, White, White)]
    [InlineData("border-8 border-[red] border-hidden", White, White, White, White)]
    [InlineData("border-8 border-[red] border-none border-solid", Red, Red, Red, Red)]
    [InlineData("border-8 border-t-[lime] text-[red]", Red, Lime, Red, Red)]
    public void Every_Side_Has_Its_Color(string classes, string left, string top, string right, string bottom, int inset = 4) =>
        RenderPlatformFixture.Run(() => AssertSides(RenderBox(classes), left, top, right, bottom, inset));

    // Avalonia places the brush in the box around the visible part of the border, which is a strip for a single side.
    [Theory]
    [InlineData("border-t-8", 100, 54)]
    [InlineData("border-r-8", 145, 90)]
    [InlineData("border-b-8", 100, 125)]
    [InlineData("border-l-8", 54, 90)]
    public void A_Single_Side_Is_In_Its_Place(string side, int x, int y) => RenderPlatformFixture.Run(() =>
    {
        foreach (var corners in new[] { "", " rounded-xl", " rounded-tl-2xl", " rounded-br-3xl", " rounded-full" })
        {
            var solid = RenderBox(side + " border-[red]" + corners);
            var painted = RenderBox($"{side} border-[red] border-{(side[7] == 't' ? 'b' : 't')}-[lime]{corners}");
            ColorAssert.Near(Red, painted[x, y]);

            for (var i = 40; i < 160; i += 3)
            {
                for (var j = 40; j < 140; j += 3)
                {
                    // What is left of the other side at a round corner may have its color.
                    if (painted[i, j].G <= 200 || painted[i, j].R >= 200)
                    {
                        ColorAssert.Near(solid[i, j].ToString(), painted[i, j], tolerance: 40);
                    }
                }
            }
        }
    });

    [Theory]
    [InlineData("border-dashed", 0.55, 0.8)]
    [InlineData("border-dashed rounded-2xl", 0.5, 0.8)]
    [InlineData("border-dotted", 0.35, 0.65)]
    [InlineData("border-t-[blue] border-dashed", 0.55, 0.8)]
    [InlineData("border-solid", 1, 1)]
    public void Dashes_Leave_Gaps_On_Every_Side(string classes, double smallest, double largest) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderBox("border-4 border-[red] " + classes);

        foreach (var side in new Func<int, Color>[]
        {
            i => frame[70 + i, 52],
            i => frame[70 + i, 127],
            i => frame[52, 70 + (i * 2 / 3)],
            i => frame[147, 70 + (i * 2 / 3)],
        })
        {
            var share = Enumerable.Range(0, 60).Count(i => side(i) is { G: < 128 }) / 60.0;
            Assert.InRange(share, smallest, largest);
        }
    });

    [Fact]
    public void Keeps_The_Brush_Of_The_Element() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderBox("border-8 border-double border-t-[red]", new Border { BorderBrush = Brushes.Lime });

        AssertSides(frame, Lime, Red, Lime, Lime, inset: 1);
    });

    [Fact]
    public void Dividers_Can_Be_Dashed() => RenderPlatformFixture.Run(() =>
    {
        var panel = new StackPanel { Children = { new Border { Height = 50 }, new Border { Height = 50 } } };
        Tw.SetClass(panel, "divide-y-4 divide-[red] divide-dashed");

        var frame = RenderPlatformFixture.Render(panel, 200, 200);

        var red = Enumerable.Range(0, 200).Count(x => frame[x, 48] is { G: < 128 });
        Assert.InRange(red, 110, 160);
        ColorAssert.Near(White, frame[100, 44]);
        ColorAssert.Near(White, frame[100, 98]);
    });
}
