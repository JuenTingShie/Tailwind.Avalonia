using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Backgrounds;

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

    [Fact]
    public void Linear_Angle_Is_Not_Skewed_By_The_Shape_Of_The_Element() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-linear-45 from-[#ff0000] to-[#0000ff]");

        ColorAssert.Near("#ff0000", frame[0, 99]);
        ColorAssert.Near("#0000ff", frame[199, 0]);
        // Points on a line at a right angle to 45 degrees have the same color.
        ColorAssert.Near(frame[70, 20].ToString(), frame[130, 80], tolerance: 2);
    });

    [Fact]
    public void Radial_Reaches_The_Last_Color_In_The_Corners() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-radial/srgb from-[#ff0000] to-[#0000ff]");

        ColorAssert.Near("#ff0000", frame[100, 50]);
        ColorAssert.Near("#0000ff", frame[0, 0]);
        ColorAssert.Near("#0000ff", frame[199, 99]);
        // 1 / sqrt(2) of the way at the edges.
        ColorAssert.Near("#4b00b4", frame[199, 50]);
        ColorAssert.Near("#4b00b4", frame[100, 99]);
    });

    [Fact]
    public void Conic_Starts_At_The_Top_And_Runs_Clockwise() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-conic/srgb from-[#ff0000] to-[#0000ff]");

        ColorAssert.Near("#ff0000", frame[101, 5]);
        ColorAssert.Near("#bf0040", frame[199, 50]);
        ColorAssert.Near("#800080", frame[100, 95]);
        ColorAssert.Near("#4000bf", frame[0, 50]);
    });

    [Fact]
    public void Conic_Angle_Turns_The_Start() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-conic-90/srgb from-[#ff0000] to-[#0000ff]");

        ColorAssert.Near("#ff0000", frame[199, 51]);
        ColorAssert.Near("#bf0040", frame[100, 95]);
    });

    [Fact]
    public void Colors_Are_Solid_Outside_The_Stop_Positions() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderGradient("bg-linear-to-r/srgb from-[#ff0000] from-25% to-[#0000ff] to-75%");

        ColorAssert.Near("#ff0000", frame[45, 50]);
        ColorAssert.Near("#800080", frame[100, 50]);
        ColorAssert.Near("#0000ff", frame[155, 50]);
    });

    [Fact]
    public void Linear_Angle_Is_Redrawn_When_The_Element_Is_Resized() => RenderPlatformFixture.Run(() =>
    {
        var box = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 200 };
        Tw.SetClass(box, "bg-linear-45 from-[#ff0000] to-[#0000ff]");
        var window = new Window { Width = 200, Height = 100, Background = Brushes.White, Content = box };
        window.Show();

        try
        {
            window.CaptureRenderedFrame()?.Dispose();
            box.Width = 50;
            using var bitmap = window.CaptureRenderedFrame();
            var frame = new RenderedFrame(bitmap!);

            ColorAssert.Near("#ff0000", frame[0, 99]);
            ColorAssert.Near("#0000ff", frame[49, 0]);
        }
        finally
        {
            window.Close();
        }
    });
}
