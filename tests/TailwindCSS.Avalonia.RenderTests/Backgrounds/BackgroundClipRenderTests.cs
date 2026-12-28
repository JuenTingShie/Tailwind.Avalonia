using Avalonia.Controls;

namespace TailwindCSS.Avalonia.RenderTests.Backgrounds;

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

    // A border of 10 and a padding of 20 leave 140 by 40 of 200 by 100.
    [Theory]
    [InlineData("bg-[#ff0000]")]
    [InlineData("bg-[#ff0000] bg-clip-border")]
    [InlineData("bg-linear-to-r from-[#ff0000] to-[#ff0000]")]
    [InlineData("bg-[linear-gradient(#ff0000,#ff0000)]")]
    [InlineData("bg-[linear-gradient(#ff0000,#ff0000)] bg-origin-border bg-size-[7px_7px]")]
    public void Content_Leaves_The_Padding_Free(string background) => RenderPlatformFixture.Run(() =>
    {
        var box = new Border();
        Tw.SetClass(box, background + " bg-clip-content border-10 border-transparent p-5");
        var frame = RenderPlatformFixture.Render(box, 200, 100);

        Assert.Equal(Enumerable.Range(30, 140), Enumerable.Range(0, 200).Where(x => frame[x, 50].G < 128));
        Assert.Equal(Enumerable.Range(30, 40), Enumerable.Range(0, 100).Where(y => frame[100, y].G < 128));
    });

    [Fact]
    public void Content_Follows_The_Padding_And_The_Corners() => RenderPlatformFixture.Run(() =>
    {
        var box = new Border();
        Tw.SetClass(box, "bg-[#ff0000] bg-clip-content rounded-[40px] pl-[10px] pt-[10px]");
        var frame = RenderPlatformFixture.Render(box, 200, 100);

        // The corner has a radius of 40 - 10, so its middle is 8.8 away from the corner of the content.
        Assert.True(frame[16, 16].G > 240);
        Assert.True(frame[21, 21].G < 10);

        box = new Border();
        Tw.SetClass(box, "bg-[#ff0000] bg-clip-content");
        frame = RenderPlatformFixture.Render(box, 200, 160, change: () => box.Padding = new global::Avalonia.Thickness(60));
        Assert.True(frame[58, 80].G > 240);
        Assert.True(frame[61, 61].G < 10);
    });

    [Fact]
    public void Last_Clip_Class_Wins() => RenderPlatformFixture.Run(() =>
    {
        var box = new Border();
        Tw.SetClass(box, "bg-[#ff0000] bg-clip-content bg-clip-padding p-5");
        Assert.True(RenderPlatformFixture.Render(box, 200, 100)[2, 2].G < 10);
    });
}
