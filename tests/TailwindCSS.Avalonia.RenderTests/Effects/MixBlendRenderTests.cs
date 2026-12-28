using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace TailwindCSS.Avalonia.RenderTests.Effects;

/// <summary>
/// The left half of mask.png on a colored background.
/// </summary>
public class MixBlendRenderTests
{
    // The image is #000000 where it is opaque, so the result shows what the mode does with black.
    [Theory]
    [InlineData("mix-blend-normal", "#000000")]
    [InlineData("mix-blend-multiply", "#000000")]
    [InlineData("mix-blend-screen", "#4080c0")]
    [InlineData("mix-blend-lighten", "#4080c0")]
    [InlineData("mix-blend-difference", "#4080c0")]
    [InlineData("mix-blend-exclusion", "#4080c0")]
    [InlineData("mix-blend-plus-lighter", "#4080c0")]
    [InlineData("mix-blend-screen mix-blend-normal", "#000000")]
    public void Image_Is_Mixed_With_What_Is_Behind_It(string classes, string expected) => RenderPlatformFixture.Run(() =>
    {
        using var stream = AssetLoader.Open(new Uri("avares://TailwindCSS.Avalonia.RenderTests/Assets/mask.png"));
        var image = new Image { Source = new Bitmap(stream), Width = 20, Height = 20 };
        Tw.SetClass(image, classes);
        var box = new Border { Child = image };
        Tw.SetClass(box, "bg-[#4080c0]");

        ColorAssert.Near(expected, RenderPlatformFixture.Render(box, 20, 20)[4, 4]);
    });
}
