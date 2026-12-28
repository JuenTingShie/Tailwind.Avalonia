using Avalonia.Controls;
using Avalonia.Media.Imaging;

namespace TailwindCSS.Avalonia.Tests.Effects;

public class TwMixBlendTests
{
    [Theory]
    [InlineData("normal", BitmapBlendingMode.SourceOver)]
    [InlineData("multiply", BitmapBlendingMode.Multiply)]
    [InlineData("screen", BitmapBlendingMode.Screen)]
    [InlineData("overlay", BitmapBlendingMode.Overlay)]
    [InlineData("darken", BitmapBlendingMode.Darken)]
    [InlineData("lighten", BitmapBlendingMode.Lighten)]
    [InlineData("color-dodge", BitmapBlendingMode.ColorDodge)]
    [InlineData("color-burn", BitmapBlendingMode.ColorBurn)]
    [InlineData("hard-light", BitmapBlendingMode.HardLight)]
    [InlineData("soft-light", BitmapBlendingMode.SoftLight)]
    [InlineData("difference", BitmapBlendingMode.Difference)]
    [InlineData("exclusion", BitmapBlendingMode.Exclusion)]
    [InlineData("hue", BitmapBlendingMode.Hue)]
    [InlineData("saturation", BitmapBlendingMode.Saturation)]
    [InlineData("color", BitmapBlendingMode.Color)]
    [InlineData("luminosity", BitmapBlendingMode.Luminosity)]
    [InlineData("plus-lighter", BitmapBlendingMode.Plus)]
    public void Image_Gets_The_Blend_Mode(string mode, BitmapBlendingMode expected)
    {
        var image = new Image { BlendMode = BitmapBlendingMode.Xor };
        Tw.SetClass(image, "mix-blend-" + mode);

        Assert.Equal(expected, image.BlendMode);
    }
}
