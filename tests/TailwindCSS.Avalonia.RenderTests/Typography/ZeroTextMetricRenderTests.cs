using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Typography;

/// <summary>
/// Avalonia has no line height or font size of 0, so Tw uses a very small one. These check that it looks like 0.
/// </summary>
public class ZeroTextMetricRenderTests
{
    [Theory]
    [InlineData("leading-0")]
    [InlineData("text-[0px]")]
    [InlineData("text-[0px] leading-none")]
    public void Lines_Take_Up_No_Height(string classes) => RenderPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "one\ntwo\nthree" };
        Tw.SetClass(text, classes);

        RenderPlatformFixture.Render(new StackPanel { Children = { text } }, 100, 100);

        // Layout rounds any height up to a whole pixel.
        Assert.InRange(text.Bounds.Height, 0, 1);
    });

    [Fact]
    public void Text_Of_Size_Zero_Is_Not_Visible() => RenderPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "MMMMMMMM", Foreground = Brushes.Black };
        Tw.SetClass(text, "text-[0px] leading-6");

        var frame = RenderPlatformFixture.Render(new Canvas { Children = { text } }, 40, 40);

        Assert.Equal(24, text.Bounds.Height);

        for (var x = 0; x < 40; x++)
        {
            for (var y = 0; y < 40; y++)
            {
                ColorAssert.Near("#ffffff", frame[x, y]);
            }
        }
    });
}
