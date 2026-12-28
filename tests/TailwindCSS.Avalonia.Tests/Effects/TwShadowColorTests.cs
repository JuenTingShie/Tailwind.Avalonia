using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Effects;

public class TwShadowColorTests
{
    private static BoxShadow[] ShadowsOf(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return Enumerable.Range(0, border.BoxShadow.Count).Select(index => border.BoxShadow[index]).ToArray();
    }

    [Theory]
    [InlineData("shadow-lg shadow-red-500", "#fffb2c36")]
    [InlineData("shadow-red-500 shadow-lg", "#fffb2c36")]
    [InlineData("shadow-lg shadow-red-500/50", "#80fb2c36")]
    [InlineData("shadow-lg shadow-[#243c5a]", "#ff243c5a")]
    [InlineData("shadow-lg shadow-black", "#ff000000")]
    [InlineData("shadow-lg shadow-transparent", "#00ffffff")]
    [InlineData("shadow-lg shadow-red-500 shadow-[#243c5a]", "#ff243c5a")]
    [InlineData("text-red-500 shadow-lg shadow-current", "#fffb2c36")]
    [InlineData("text-red-500 shadow-lg shadow-current/50", "#80fb2c36")]
    public void Shadow_Color_Replaces_The_Color_Of_Every_Layer(string classes, string expected)
    {
        var shadows = ShadowsOf(classes);

        Assert.Equal(2, shadows.Length);
        Assert.Equal(Color.Parse(expected), shadows[0].Color);
        Assert.Equal(Color.Parse(expected), shadows[1].Color);
        Assert.Equal(10, shadows[0].OffsetY);
    }

    // The modifier on a size replaces the opacity of the theme's black, but multiplies with a color class.
    [Theory]
    [InlineData("shadow-lg/50", "#80000000")]
    [InlineData("shadow-lg/[0.5]", "#80000000")]
    [InlineData("shadow-lg/50 shadow-[#ff0000]", "#80ff0000")]
    [InlineData("shadow-lg/50 shadow-[#ff0000]/50", "#40ff0000")]
    [InlineData("shadow-lg/50 shadow-lg", "#1a000000")]
    public void Size_Takes_An_Opacity_Modifier(string classes, string expected)
    {
        var shadows = ShadowsOf(classes);

        Assert.Equal(2, shadows.Length);
        Assert.Equal(Color.Parse(expected), shadows[0].Color);
        Assert.Equal(Color.Parse(expected), shadows[1].Color);
    }

    [Theory]
    [InlineData("inset-shadow-sm inset-shadow-red-500", "#fffb2c36")]
    [InlineData("inset-shadow-sm inset-shadow-indigo-500/50", "#80615fff")]
    [InlineData("inset-shadow-sm/50", "#80000000")]
    [InlineData("inset-shadow-sm shadow-red-500", "#0d000000")]
    [InlineData("text-red-500 inset-shadow-sm inset-shadow-current", "#fffb2c36")]
    public void Inset_Shadow_Has_Its_Own_Color(string classes, string expected)
    {
        var shadows = ShadowsOf(classes);

        var shadow = Assert.Single(shadows);
        Assert.True(shadow.IsInset);
        Assert.Equal(Color.Parse(expected), shadow.Color);
    }

    [Theory]
    [InlineData("shadow-red-500")]
    [InlineData("inset-shadow-red-500")]
    [InlineData("shadow-none shadow-red-500")]
    [InlineData("shadow-none/50")]
    [InlineData("shadow-lg/101")]
    [InlineData("shadow-lg/")]
    [InlineData("shadow-current")]
    [InlineData("inset-shadow-none/50")]
    public void Nothing_Is_Drawn_Without_A_Valid_Size(string classes) =>
        Assert.Empty(ShadowsOf(classes));

    [Fact]
    public void Ring_Current_Undoes_An_Earlier_Color() =>
        Assert.Equal(Color.Parse("#fb2c36"), ShadowsOf("text-red-500 ring-2 ring-sky-500 ring-current")[0].Color);

    [Fact]
    public void Shadow_Color_Does_Not_Color_The_Ring()
    {
        var shadows = ShadowsOf("ring-2 ring-sky-500 shadow-2xl shadow-red-500");

        Assert.Single(shadows, shadow => shadow.Spread == 2 && shadow.Color == Color.Parse("#00a6f4"));
        Assert.Single(shadows, shadow => shadow.OffsetY == 25 && shadow.Color == Color.Parse("#fb2c36"));
    }

    [Fact]
    public void A_Variant_Recolors_The_Base_Shadow()
    {
        var border = new Border();
        Tw.SetClass(border, "shadow-2xl hover:shadow-[#ff0000]");
        Assert.Equal(Color.Parse("#40000000"), border.BoxShadow[0].Color);

        ((IPseudoClasses)border.Classes).Set(":pointerover", true);

        Assert.Equal(Color.Parse("#ff0000"), border.BoxShadow[0].Color);
    }
}
