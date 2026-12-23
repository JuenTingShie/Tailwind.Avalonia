using Avalonia.Controls;
using Avalonia.Media;

namespace Tailwind.Avalonia.PlatformTests;

// Effects are thread-affine Avalonia objects, so these tests run on the headless UI thread.
public class TwBackdropBlurTests
{
    [Theory]
    [InlineData("backdrop-blur-none", 0)]
    [InlineData("backdrop-blur-xs", 4)]
    [InlineData("backdrop-blur-sm", 8)]
    [InlineData("backdrop-blur-md", 12)]
    [InlineData("backdrop-blur-lg", 16)]
    [InlineData("backdrop-blur-xl", 24)]
    [InlineData("backdrop-blur-2xl", 40)]
    [InlineData("backdrop-blur-3xl", 64)]
    [InlineData("backdrop-blur-[2.5px]", 2.5)]
    [InlineData("backdrop-blur-lg backdrop-blur-sm", 8)]
    public void Sets_The_Backdrop_Radius_Only(string classes, double radius) => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Equal(radius, Assert.IsType<BlurEffect>(border.BackdropEffect).Radius);
        Assert.Null(border.Effect);
    });

    [Fact]
    public void Combines_With_An_Element_Effect() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();

        Tw.SetClass(border, "backdrop-blur-md drop-shadow-lg");

        Assert.IsType<BlurEffect>(border.BackdropEffect);
        Assert.IsType<DropShadowEffect>(border.Effect);
    });

    [Fact]
    public void Removing_The_Class_Clears_The_Effect() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        Tw.SetClass(border, "backdrop-blur-md");

        Tw.SetClass(border, null);

        Assert.Null(border.BackdropEffect);
    });

    [Theory]
    [InlineData("backdrop-blur")]
    [InlineData("backdrop-blur-")]
    [InlineData("backdrop-blur-foo")]
    [InlineData("backdrop-blur-[-4px]")]
    [InlineData("backdrop-blur-(--my-blur)")]
    public void Ignores_Invalid_Tokens(string token) => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();

        Tw.SetClass(border, token);

        Assert.Null(border.BackdropEffect);
    });
}
