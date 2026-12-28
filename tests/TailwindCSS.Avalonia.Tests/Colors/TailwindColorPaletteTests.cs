using Avalonia.Media;
using TailwindCSS.Avalonia.Colors;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TailwindCSS.Avalonia.Tests.Colors;

public class TailwindColorPaletteTests
{
    [Theory]
    [InlineData("mauve-500", "#79697b")]
    [InlineData("olive-500", "#7c7c67")]
    [InlineData("mist-500", "#67787c")]
    [InlineData("taupe-500", "#7c6d67")]
    public void TryGetColor_Resolves_The_Families_Added_In_Tailwind_4_2(string tokenName, string expectedHex)
    {
        Assert.True(TailwindColorPalette.TryGetColor(tokenName, out var color));
        Assert.Equal(Color.Parse(expectedHex), color);
    }

    [Theory]
    [InlineData("mauve")]
    [InlineData("olive")]
    [InlineData("mist")]
    [InlineData("taupe")]
    public void TryGetColor_Resolves_Every_Shade_Of_The_Families_Added_In_Tailwind_4_2(string family)
    {
        int[] shades = [50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950];

        Assert.All(shades, shade => Assert.True(TailwindColorPalette.TryGetColor($"{family}-{shade}", out _)));
    }

    [Fact]
    public void TryGetColor_Returns_False_For_Families_Tailwind_Does_Not_Have() =>
        Assert.False(TailwindColorPalette.TryGetColor("mint-500", out _));

    [Fact]
    public void TryGetColor_Still_Resolves_Real_Tailwind_Families()
    {
        Assert.True(TailwindColorPalette.TryGetColor("red-500", out _));
        Assert.True(TailwindColorPalette.TryGetColor("black", out var black));
        Assert.Equal(AvaloniaColors.Black, black);
    }

    [Theory]
    [InlineData("-red-500")]
    [InlineData("red--500")]
    [InlineData("red-500-")]
    [InlineData("red500")]
    public void TryGetColor_Returns_False_For_Malformed_Tokens_That_Would_Otherwise_Collapse_To_A_Valid_Suffix(string tokenName)
    {
        var resolved = TailwindColorPalette.TryGetColor(tokenName, out _);

        Assert.False(resolved);
    }
}
