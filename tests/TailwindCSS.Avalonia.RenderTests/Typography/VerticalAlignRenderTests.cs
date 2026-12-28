using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Typography;

/// <summary>
/// Measures where a small box sits in a line of large text. The names of Avalonia's BaselineAlignment values do not
/// all say where the inline ends up, so these tests check the pixels.
/// </summary>
public class VerticalAlignRenderTests
{
    private const int BoxSize = 10;

    private const int FrameSize = 200;

    private readonly record struct Placement(int Top, int LineHeight, double Baseline)
    {
        public int Bottom => Top + BoxSize;
    }

    // The line starts at the top of the window, so pixel rows are offsets into the line.
    private static Placement Place(string classes)
    {
        var inline = new InlineUIContainer(new Border { Width = BoxSize, Height = BoxSize, Background = Brushes.Red });
        Tw.SetClass(inline, classes);
        var textBlock = new TextBlock { VerticalAlignment = VerticalAlignment.Top };
        textBlock.Inlines!.Add(new Run("X") { FontSize = 40 });
        textBlock.Inlines.Add(inline);
        var frame = RenderPlatformFixture.Render(textBlock, FrameSize, FrameSize);
        var line = textBlock.TextLayout.TextLines[0];

        var top = Enumerable.Range(0, FrameSize)
            .First(y => Enumerable.Range(0, FrameSize).Any(x => frame[x, y] is { R: > 200, G: < 60, B: < 60 }));
        return new Placement(top, (int)Math.Round(line.Height), line.Baseline);
    }

    [Theory]
    [InlineData("align-top")]
    [InlineData("align-text-top")]
    [InlineData("align-super")]
    public void Sits_At_The_Top_Of_The_Line(string classes) => RenderPlatformFixture.Run(() =>
        Assert.InRange(Place(classes).Top, 0, 1));

    [Theory]
    [InlineData("align-bottom")]
    [InlineData("align-text-bottom")]
    [InlineData("align-sub")]
    public void Sits_At_The_Bottom_Of_The_Line(string classes) => RenderPlatformFixture.Run(() =>
    {
        var placement = Place(classes);
        Assert.InRange(placement.Bottom, placement.LineHeight - 1, placement.LineHeight + 1);
    });

    [Fact]
    public void Middle_Sits_In_The_Middle_Of_The_Line() => RenderPlatformFixture.Run(() =>
    {
        var placement = Place("align-middle");
        Assert.InRange(placement.Top + (BoxSize / 2.0), (placement.LineHeight / 2.0) - 1, (placement.LineHeight / 2.0) + 1);
    });

    [Fact]
    public void Baseline_Sits_On_The_Baseline() => RenderPlatformFixture.Run(() =>
    {
        var placement = Place("align-top align-baseline");
        Assert.InRange(placement.Bottom, placement.Baseline - 1, placement.Baseline + 1);
    });
}
