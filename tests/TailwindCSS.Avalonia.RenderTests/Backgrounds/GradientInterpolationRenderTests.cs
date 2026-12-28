using Avalonia.Controls;

namespace TailwindCSS.Avalonia.RenderTests.Backgrounds;

/// <summary>
/// The colors between two stops. The expected values are those that browsers paint for the same CSS.
/// </summary>
public class GradientInterpolationRenderTests
{
    private static RenderedFrame Render(string classes)
    {
        var box = new Border();
        Tw.SetClass(box, classes);
        return RenderPlatformFixture.Render(box, 200, 100);
    }

    // Halfway between red and blue.
    [Theory]
    [InlineData("bg-linear-to-r", "#8c53a2")]
    [InlineData("bg-linear-to-r/oklab", "#8c53a2")]
    [InlineData("bg-linear-to-r/srgb", "#800080")]
    [InlineData("bg-linear-to-r/hsl", "#ff00ff")]
    [InlineData("bg-linear-to-r/oklch", "#ba00c2")]
    [InlineData("bg-linear-to-r/shorter", "#ba00c2")]
    [InlineData("bg-linear-to-r/decreasing", "#ba00c2")]
    [InlineData("bg-linear-to-r/longer", "#009300")]
    [InlineData("bg-linear-to-r/increasing", "#009300")]
    [InlineData("bg-linear-to-r/[in_hsl_longer_hue]", "#00ff00")]
    [InlineData("bg-linear-90/srgb", "#800080")]
    public void Middle_Has_The_Color_Of_The_Interpolation_Mode(string shape, string middle) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(shape + " from-[#ff0000] to-[#0000ff]");

        ColorAssert.Near("#ff0000", frame[0, 50]);
        ColorAssert.Near(middle, frame[100, 50]);
        ColorAssert.Near("#0000ff", frame[199, 50]);
    });

    [Theory]
    [InlineData("bg-radial/srgb from-[#ff0000] to-[#0000ff]", "#4b00b4")]
    [InlineData("bg-conic/srgb from-[#ff0000] to-[#0000ff]", "#bf0040")]
    [InlineData("bg-conic-0/srgb from-[#ff0000] to-[#0000ff]", "#bf0040")]
    public void Radial_And_Conic_Take_A_Mode_Too(string classes, string right) => RenderPlatformFixture.Run(() =>
        ColorAssert.Near(right, Render(classes)[199, 50]));

    // As in CSS, brackets without a mode mix in sRGB if every color is written in the old way, and in Oklab if not.
    [Theory]
    [InlineData("bg-linear-[90deg] from-[#ff0000] to-[#0000ff]", "#800080")]
    [InlineData("bg-linear-[90deg,red,blue]", "#800080")]
    [InlineData("bg-linear-[90deg,red,oklch(45.2%_0.3132_264.05)]", "#8c53a2")]
    [InlineData("bg-linear-[in_oklab_90deg,red,blue]", "#8c53a2")]
    [InlineData("bg-linear-[90deg_in_oklab,red,blue]", "#8c53a2")]
    [InlineData("bg-linear-[to_right_in_hsl_longer_hue,red,blue]", "#00ff00")]
    public void Brackets_Have_Their_Own_Mode(string classes, string middle) => RenderPlatformFixture.Run(() =>
        ColorAssert.Near(middle, Render(classes)[100, 50]));

    // A gray has no hue, so it takes the one of the other color instead of passing through red.
    [Fact]
    public void Gray_Keeps_The_Hue_Of_The_Other_Color() => RenderPlatformFixture.Run(() =>
    {
        var color = Render("bg-linear-to-r/hsl from-white to-[#0000ff]")[100, 50];

        Assert.Equal(color.R, color.G);
        Assert.True(color.B > color.R, $"{color} is not blue.");
    });

    // CSS weighs each color by its opacity.
    [Fact]
    public void Colors_Are_Weighed_By_Their_Opacity() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("bg-linear-to-r/srgb from-[#ff0000]/80 to-[#0000ff]/20");

        // Halfway: 0.5 opaque, with 0.4 red and 0.1 blue, over white.
        ColorAssert.Near("#e68099", frame[100, 50]);
    });

    [Theory]
    [InlineData("bg-linear-to-r/nonsense")]
    [InlineData("bg-linear-to-r/50")]
    [InlineData("bg-linear-to-r/[hsl]")]
    [InlineData("bg-linear-to-r/[in_srgb_longer_hue]")]
    [InlineData("bg-linear-[90deg]/hsl")]
    [InlineData("bg-radial-[at_top]/hsl")]
    public void Unknown_Mode_Is_Ignored(string shape) => RenderPlatformFixture.Run(() =>
    {
        var box = new Border();
        Tw.SetClass(box, shape + " from-white to-black");

        Assert.Null(box.Background);
    });
}
