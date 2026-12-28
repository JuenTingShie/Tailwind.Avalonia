using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Effects;

public class TwInsetRingTests
{
    private static BoxShadow[] ShadowsOf(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return Enumerable.Range(0, border.BoxShadow.Count).Select(index => border.BoxShadow[index]).ToArray();
    }

    [Theory]
    [InlineData("inset-ring", 1)]
    [InlineData("inset-ring-2", 2)]
    [InlineData("inset-ring-[3px]", 3)]
    [InlineData("inset-ring-2 inset-ring-4", 4)]
    [InlineData("inset-ring-2 inset-ring-[-3px]", 2)]
    [InlineData("inset-ring-2 inset-ring-", 2)]
    [InlineData("inset-ring-2 inset-ring-notacolor", 2)]
    public void Width_Is_The_Spread_Of_An_Inset_Shadow(string classes, double width)
    {
        var shadow = Assert.Single(ShadowsOf(classes));

        Assert.True(shadow.IsInset);
        Assert.Equal(width, shadow.Spread);
        Assert.Equal((0d, 0d, 0d), (shadow.Blur, shadow.OffsetX, shadow.OffsetY));
    }

    [Theory]
    [InlineData("inset-ring-2 inset-ring-red-500", "#fffb2c36")]
    [InlineData("inset-ring-blue-500/50 inset-ring-2", "#802b7fff")]
    [InlineData("inset-ring-2 inset-ring-[#243c5a]", "#ff243c5a")]
    [InlineData("inset-ring-2 text-red-500", "#fffb2c36")]
    [InlineData("inset-ring-2 text-red-500 inset-ring-blue-500 inset-ring-current", "#fffb2c36")]
    public void Color_Defaults_To_The_Text_Color(string classes, string expected) =>
        Assert.Equal(Color.Parse(expected), Assert.Single(ShadowsOf(classes)).Color);

    [Theory]
    [InlineData("inset-ring-red-500")]
    [InlineData("inset-ring-2 inset-ring-0")]
    public void Nothing_Is_Drawn_Without_A_Width(string classes) =>
        Assert.Empty(ShadowsOf(classes));

    [Fact]
    public void Combines_With_Ring_And_Both_Kinds_Of_Shadow()
    {
        var shadows = ShadowsOf("shadow-2xl ring-2 inset-ring-4 inset-shadow-sm");

        Assert.Equal(4, shadows.Length);
        Assert.Single(shadows, shadow => shadow is { IsInset: true, Spread: 4 });
        Assert.Single(shadows, shadow => shadow is { IsInset: false, Spread: 2 });
    }
}
