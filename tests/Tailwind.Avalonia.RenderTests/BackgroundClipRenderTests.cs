using Avalonia.Controls;

namespace Tailwind.Avalonia.RenderTests;

public class BackgroundClipRenderTests
{
    [Theory]
    [InlineData("bg-clip-border", "#ff0000")]
    [InlineData("bg-clip-padding", "#ffffff")]
    public void Decides_What_Shows_Through_A_Transparent_Border(string classes, string underBorder) => RenderPlatformFixture.Run(() =>
    {
        var box = new Border();
        Tw.SetClass(box, classes + " bg-[#ff0000] border-20 border-transparent");

        var frame = RenderPlatformFixture.Render(box, 200, 100);

        ColorAssert.Near(underBorder, frame[2, 50]);
        ColorAssert.Near(underBorder, frame[17, 50]);
        ColorAssert.Near("#ff0000", frame[100, 50]);
    });

    [Fact]
    public void Text_Shows_The_Gradient_In_The_Letters_Only() => RenderPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "||||||||||||||||" };
        Tw.SetClass(text, "bg-linear-to-r from-[#ff0000] to-[#0000ff] bg-clip-text text-transparent text-[60px]");

        var frame = RenderPlatformFixture.Render(text, 400, 100);
        var row = Enumerable.Range(0, 400).Select(x => frame[x, 40]).ToArray();
        var painted = row.Where(static color => color.G < 60).ToArray();

        Assert.NotEmpty(painted);
        Assert.True(painted[0].R > 200, $"The first letter is {painted[0]}.");
        Assert.True(painted[^1].B > 200, $"The last letter is {painted[^1]}.");
        Assert.Contains(row, static color => color == global::Avalonia.Media.Colors.White);
    });
}
