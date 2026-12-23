using Avalonia.Controls;

namespace Tailwind.Avalonia.RenderTests;

public class GradientRenderTests
{
    private static RenderedFrame RenderGradient(string classes)
    {
        var box = new Border();
        Tw.SetClass(box, classes);
        return RenderPlatformFixture.Render(box, 200, 100);
    }

    [Fact]
    public void Runs_From_Left_To_Right() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-linear-to-r from-[#ff0000] to-[#0000ff]");

        ColorAssert.Near("#ff0000", frame[0, 50]);
        ColorAssert.Near("#0000ff", frame[199, 50]);
        // The color changes along the x axis only.
        ColorAssert.Near(frame[60, 5].ToString(), frame[60, 95], tolerance: 1);
    });

    [Fact]
    public void Runs_From_Bottom_To_Top() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-linear-to-t from-[#ff0000] to-[#0000ff]");

        ColorAssert.Near("#ff0000", frame[100, 99]);
        ColorAssert.Near("#0000ff", frame[100, 0]);
    });

    [Fact]
    public void Via_Color_Is_Reached_In_The_Middle() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-linear-to-r from-[#ff0000] via-[#00ff00] to-[#0000ff]");

        ColorAssert.Near("#00ff00", frame[100, 50]);
    });

    // CSS fades red to transparent through half-transparent red, which is #ff8080 over the white window.
    [Theory]
    [InlineData("bg-linear-to-r from-[#ff0000]")]
    [InlineData("bg-linear-to-r from-[#ff0000] to-transparent")]
    [InlineData("bg-linear-to-l to-[#ff0000]")]
    [InlineData("bg-linear-to-l from-transparent to-[#ff0000]")]
    public void Fades_To_Transparent_Without_Changing_Hue(string classes) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient(classes);

        ColorAssert.Near("#ff8080", frame[100, 50]);
    });

    [Fact]
    public void Transparent_Via_Keeps_The_Hue_On_Both_Sides() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-linear-to-r from-[#ff0000] via-transparent to-[#0000ff]");

        ColorAssert.Near("#ff8080", frame[50, 50]);
        ColorAssert.Near("#ffffff", frame[100, 50]);
        ColorAssert.Near("#8080ff", frame[150, 50]);
    });
}
