using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Backgrounds;

/// <summary>
/// Gradients written out in brackets, on an element of 200 by 100.
/// </summary>
public class ArbitraryGradientRenderTests
{
    private const int Width = 200;
    private const int Height = 100;

    private static RenderedFrame Render(string classes)
    {
        var box = new Border();
        Tw.SetClass(box, classes);
        return RenderPlatformFixture.Render(box, Width, Height);
    }

    // The colors at 1/8, 3/8, 5/8 and 7/8 of the width.
    [Theory]
    [InlineData("bg-linear-[90deg,red_50%,blue_50%]", "red", "red", "blue", "blue")]
    [InlineData("bg-linear-[to_right,red_50%,blue_50%]", "red", "red", "blue", "blue")]
    [InlineData("bg-linear-[to_left,red_50%,blue_50%]", "blue", "blue", "red", "red")]
    [InlineData("bg-linear-[90deg,red_50px,blue_50px]", "red", "blue", "blue", "blue")]
    [InlineData("bg-linear-[90deg,red_0%_50%,blue_50%_100%]", "red", "red", "blue", "blue")]
    [InlineData("bg-linear-[90deg,red_25%,lime_25%_75%,rgb(0,0,255)_75%]", "red", "lime", "lime", "blue")]
    [InlineData("bg-linear-[90deg,red,red,blue,blue]", "red", "#df0020", "#2000df", "blue")]
    [InlineData("bg-[linear-gradient(90deg,red_50%,blue_50%)]", "red", "red", "blue", "blue")]
    [InlineData("bg-[linear-gradient(90deg,#f00_50%,#00f_50%)]", "red", "red", "blue", "blue")]
    public void Linear_Stops(string classes, params string[] colors) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(classes);

        for (var i = 0; i < colors.Length; i++)
        {
            ColorAssert.Near(colors[i], frame[25 + (50 * i), 50]);
        }
    });

    [Fact]
    public void Without_A_Direction_It_Runs_Down() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("bg-linear-[red_50%,blue_50%]");

        ColorAssert.Near("red", frame[100, 40]);
        ColorAssert.Near("blue", frame[100, 60]);
    });

    // A position on its own is where the two colors around it are mixed half and half.
    [Fact]
    public void Color_Hint_Moves_The_Middle() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("bg-linear-[90deg,red,25%,blue]");

        ColorAssert.Near("#800080", frame[50, 50]);
        Assert.True(frame[100, 50].B > 170, $"The middle is {frame[100, 50]}.");
    });

    // How far the hard edge between the colors is from the center to the right and to the bottom.
    [Theory]
    [InlineData("bg-radial-[circle,red_50%,blue_50%]", 55.9, null)]
    [InlineData("bg-radial-[circle_closest-side,red_50%,blue_50%]", 25, 25d)]
    [InlineData("bg-radial-[closest-side,red_50%,blue_50%]", 50, 25d)]
    [InlineData("bg-radial-[farthest-side_circle_at_center,red_50%,blue_50%]", 50, null)]
    [InlineData("bg-radial-[closest-corner,red_50%,blue_50%]", 70.7, 35.4)]
    [InlineData("bg-radial-[40px,red_50%,blue_50%]", 20, 20d)]
    [InlineData("bg-radial-[60px_40px,red_50%,blue_50%]", 30, 20d)]
    [InlineData("bg-radial-[50%_90%,red_50%,blue_50%]", 50, 45d)]
    [InlineData("bg-radial-[circle,red_30px,blue_30px]", 30, 30d)]
    [InlineData("bg-radial-[red_50%,blue_50%]", 70.7, 35.4)]
    [InlineData("bg-[radial-gradient(circle,red_30px,blue_30px)]", 30, 30d)]
    public void Radial_Size(string classes, double right, double? bottom) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(classes);

        ColorAssert.Near("red", frame[(int)(100 + right - 3), 50]);
        ColorAssert.Near("blue", frame[(int)(100 + right + 3), 50]);

        if (bottom is { } distance)
        {
            ColorAssert.Near("red", frame[100, (int)(50 + distance - 3)]);
            ColorAssert.Near("blue", frame[100, (int)(50 + distance + 3)]);
        }
    });

    [Theory]
    [InlineData("bg-radial-[circle]")]
    [InlineData("bg-radial-[circle_at_center]")]
    [InlineData("bg-radial-[circle_farthest-corner]")]
    public void Radial_Shape_Takes_Its_Colors_From_The_Classes(string shape) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(shape + " from-[#ff0000] from-50% to-[#0000ff] to-50%");

        ColorAssert.Near("red", frame[152, 50]);
        ColorAssert.Near("blue", frame[160, 50]);
        ColorAssert.Near("red", frame[100, 98]);
    });

    [Fact]
    public void Radial_Center_Can_Be_A_Length() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("bg-radial-[20px_at_60px_30px,red_100%,blue_100%]");

        ColorAssert.Near("red", frame[60, 30]);
        ColorAssert.Near("red", frame[42, 30]);
        ColorAssert.Near("blue", frame[38, 30]);
        ColorAssert.Near("blue", frame[60, 52]);
    });

    [Theory]
    [InlineData("bg-conic-[red_25%,blue_25%]")]
    [InlineData("bg-conic-[red_90deg,blue_90deg]")]
    [InlineData("bg-conic-[from_0deg,red_0.25turn,blue_0]")]
    [InlineData("bg-[conic-gradient(red_25%,blue_25%)]")]
    public void Conic_Stops(string classes) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(classes);

        ColorAssert.Near("red", frame[150, 20]);
        ColorAssert.Near("blue", frame[150, 80]);
        ColorAssert.Near("blue", frame[50, 80]);
        ColorAssert.Near("blue", frame[50, 20]);
    });

    [Theory]
    [InlineData("bg-linear-[90deg,red]")]
    [InlineData("bg-linear-[90deg,red,nonsense]")]
    [InlineData("bg-linear-[90deg,red,,blue]")]
    [InlineData("bg-linear-[90deg,10%,red,blue]")]
    [InlineData("bg-linear-[90deg,red,blue,10%]")]
    [InlineData("bg-linear-[90deg,red_90deg,blue]")]
    [InlineData("-bg-linear-[90deg,red,blue]")]
    [InlineData("bg-linear-[90deg,red,blue]/hsl")]
    [InlineData("bg-linear-[to_middle,red,blue]")]
    [InlineData("bg-linear-[to_left_right,red,blue]")]
    [InlineData("bg-linear-[circle,red,blue]")]
    [InlineData("bg-radial-[90deg,red,blue]")]
    [InlineData("bg-radial-[circle_50%,red,blue]")]
    [InlineData("bg-radial-[circle_40px_40px,red,blue]")]
    [InlineData("bg-radial-[ellipse_40px,red,blue]")]
    [InlineData("bg-radial-[50%,red,blue]")]
    [InlineData("bg-radial-[-40px,red,blue]")]
    [InlineData("bg-conic-[red_10px,blue]")]
    [InlineData("bg-[linear-gradient(90deg)]")]
    [InlineData("bg-[linear-gradient(90deg,red,blue]")]
    public void Invalid_Gradient_Is_Ignored(string classes) => RenderPlatformFixture.Run(() =>
    {
        var box = new Border();
        Tw.SetClass(box, classes);

        Assert.Null(box.Background);
    });

    [Theory]
    [InlineData("bg-linear-[90deg,red_50px,blue_50px]")]
    [InlineData("bg-radial-[50px_at_0px_0px,red_100%,blue_100%]")]
    public void Lengths_Stay_The_Same_When_The_Element_Is_Resized(string classes) => RenderPlatformFixture.Run(() =>
    {
        var box = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 60 };
        Tw.SetClass(box, classes);
        var window = new Window { Width = Width, Height = Height, Background = Brushes.White, Content = box };
        window.Show();

        try
        {
            window.CaptureRenderedFrame()?.Dispose();
            box.Width = 200;
            using var bitmap = window.CaptureRenderedFrame();
            var frame = new RenderedFrame(bitmap!);

            ColorAssert.Near("red", frame[46, 2]);
            ColorAssert.Near("blue", frame[54, 2]);
        }
        finally
        {
            window.Close();
        }
    });

    [Theory]
    [InlineData("bg-linear-to-r from-white to-black bg-none")]
    [InlineData("bg-linear-[90deg,red,blue] bg-none")]
    [InlineData("bg-[linear-gradient(90deg,red,blue)] bg-none")]
    public void None_Takes_The_Gradient_Away(string classes) => RenderPlatformFixture.Run(() =>
    {
        ColorAssert.Near("white", Render(classes)[100, 50], tolerance: 0);
        ColorAssert.Near("lime", Render("bg-[#00ff00] " + classes)[100, 50], tolerance: 0);
    });

    [Fact]
    public void A_Gradient_After_None_Shows() => RenderPlatformFixture.Run(() =>
        ColorAssert.Near("black", Render("bg-none bg-linear-to-r from-black to-black")[100, 50]));

    private static RenderedFrame RenderRepeating(string classes)
    {
        var box = new Border();
        Tw.SetClass(box, classes);
        return RenderPlatformFixture.Render(box, 200, 100);
    }

    // Red for 10 pixels and then blue for 10.
    [Theory]
    [InlineData("repeating-linear-gradient(90deg,#f00_0_10px,#00f_10px_20px)", 0)]
    [InlineData("repeating-linear-gradient(to_right,#f00_0_10px,#00f_10px_20px)", 0)]
    [InlineData("repeating-linear-gradient(90deg,#f00_0%_5%,#00f_5%_10%)", 0)]
    [InlineData("repeating-linear-gradient(90deg,#f00_25px_35px,#00f_35px_45px)", 5)]
    [InlineData("repeating-radial-gradient(circle_at_0px_50px,#f00_0_10px,#00f_10px_20px)", 0)]
    [InlineData("repeating-radial-gradient(circle_at_0px_50px,#f00_25px_35px,#00f_35px_45px)", 5)]
    public void Repeating_Colors_Fill_The_Box(string gradient, int shift) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderRepeating($"bg-[{gradient}]");

        for (var x = 2; x < 200; x += 5)
        {
            var isRed = (x - shift + 20) % 20 < 10;
            var pixel = frame[x, 50];
            Assert.True(isRed ? pixel is { R: > 230, B: < 25 } : pixel is { R: < 25, B: > 230 }, $"{x}: {pixel}");
        }
    });

    [Fact]
    public void Repeating_Conic_Turns_All_The_Way() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderRepeating("bg-[repeating-conic-gradient(from_10deg,#f00_0deg_20deg,#00f_20deg_40deg)]");

        for (var degrees = 0; degrees < 360; degrees += 5)
        {
            // Not at the edges between the colors.
            if (degrees % 20 == 10)
            {
                continue;
            }

            var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
            var pixel = frame[(int)Math.Floor(100 + (40 * sin)), (int)Math.Floor(50 - (40 * cos))];
            var isRed = (degrees - 10 + 360) % 40 < 20;
            Assert.True(isRed ? pixel is { R: > 200, B: < 55 } : pixel is { R: < 55, B: > 200 }, $"{degrees}: {pixel}");
        }
    });

    // The example of CSS Images 3.
    [Fact]
    public void Repeating_Without_A_Length_Is_The_Average() => RenderPlatformFixture.Run(() =>
    {
        var pixel = RenderRepeating("bg-[repeating-linear-gradient(#f00_0px,#fff_0px,#00f_0px)]")[50, 50];

        Assert.InRange(pixel.R, 189, 193);
        Assert.InRange(pixel.G, 125, 130);
        Assert.InRange(pixel.B, 189, 193);
    });
}
