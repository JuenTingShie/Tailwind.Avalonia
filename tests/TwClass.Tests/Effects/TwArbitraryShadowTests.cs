using Avalonia.Controls;
using Avalonia.Media;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TwClass.Tests.Effects;

/// <summary>
/// Shadows written out in brackets.
/// </summary>
public class TwArbitraryShadowTests
{
    private static BoxShadows ShadowsOf(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return border.BoxShadow;
    }

    private static DropShadowEffect EffectOf(Control control, string classes)
    {
        Tw.SetClass(control, classes);
        return Assert.IsType<DropShadowEffect>(control.Effect);
    }

    [Theory]
    [InlineData("shadow-[1px_2px_#ff0000]", 1, 2, 0, "#ff0000")]
    [InlineData("shadow-[0_35px_rgba(255,0,0,0.5)]", 0, 35, 0, "#80ff0000")]
    [InlineData("shadow-[0_35px_rgb(255_0_0_/_50%)]", 0, 35, 0, "#80ff0000")]
    [InlineData("shadow-[red_-1px_0.5rem]", -1, 8, 0, "#ff0000")]
    [InlineData("shadow-[0_0_0_4px_#ff0000]", 0, 0, 4, "#ff0000")]
    [InlineData("shadow-[0_0_0_-4px_#ff0000]", 0, 0, -4, "#ff0000")]
    // Without a color it is the text color.
    [InlineData("text-[#00ff00] shadow-[0_1px]", 0, 1, 0, "#00ff00")]
    [InlineData("text-[#00ff00] shadow-[0_1px_currentColor]", 0, 1, 0, "#00ff00")]
    [InlineData("text-[#00ff00] shadow-[0_1px]/50", 0, 1, 0, "#8000ff00")]
    // A color class replaces the color, and the opacity after the slash applies to either.
    [InlineData("shadow-[0_1px_#ff0000] shadow-[#0000ff]", 0, 1, 0, "#0000ff")]
    [InlineData("shadow-[0_1px_#ff0000]/50", 0, 1, 0, "#80ff0000")]
    [InlineData("shadow-[0_1px_rgb(255_0_0_/_10%)]/50", 0, 1, 0, "#80ff0000")]
    [InlineData("shadow-[0_0_#0000ff] shadow-[0_1px_#ff0000]", 0, 1, 0, "#ff0000")]
    public void One_Shadow(string classes, double x, double y, double spread, string color)
    {
        var shadows = ShadowsOf(classes);

        Assert.Equal(1, shadows.Count);
        Assert.Equal(new BoxShadow { OffsetX = x, OffsetY = y, Spread = spread, Color = Color.Parse(color) }, shadows[0]);
    }

    [Fact]
    public void Blur_Is_The_One_Of_The_Theme_Sizes() =>
        Assert.Equal(ShadowsOf("shadow-2xl"), ShadowsOf("shadow-[0_25px_50px_-12px_rgb(0_0_0_/_0.25)]"));

    [Fact]
    public void First_Shadow_Is_In_Front()
    {
        var shadows = ShadowsOf("shadow-[0_1px_#ff0000,inset_0_2px_#00ff00,0_3px_#0000ff_inset]");

        Assert.Equal(
            [(3d, true, AvaloniaColors.Blue), (2d, true, AvaloniaColors.Lime), (1d, false, AvaloniaColors.Red)],
            Enumerable.Range(0, shadows.Count).Select(i => shadows[i]).Select(shadow => (shadow.OffsetY, shadow.IsInset, shadow.Color)).ToArray());
    }

    [Fact]
    public void Inset_Shadow_Is_Inside()
    {
        Assert.Equal(ShadowsOf("inset-shadow-sm"), ShadowsOf("inset-shadow-[0_2px_4px_rgb(0_0_0_/_0.05)]"));
        var both = ShadowsOf("inset-shadow-[0_1px_red,0_2px_blue]");
        Assert.Equal((2, true, true), (both.Count, both[0].IsInset, both[1].IsInset));
    }

    [Theory]
    [InlineData("shadow-[1px]")]
    [InlineData("shadow-[1px_red]")]
    [InlineData("shadow-[1px_2px_-3px_red]")]
    [InlineData("shadow-[1px_2px_3px_4px_5px_red]")]
    [InlineData("shadow-[1px_red_2px]")]
    [InlineData("shadow-[1px_2px_red_blue]")]
    [InlineData("shadow-[1px_10%_red]")]
    [InlineData("shadow-[1px_2px_red,]")]
    [InlineData("shadow-[inset]")]
    [InlineData("shadow-[inset_1px_2px_inset]")]
    [InlineData("shadow-[1px_inset_2px]")]
    [InlineData("inset-shadow-[inset_1px_2px_red]")]
    [InlineData("shadow-[1px_2px_red]/x")]
    public void Invalid_Shadow_Is_Ignored(string classes) => Assert.Equal(0, ShadowsOf(classes).Count);

    [Theory]
    [InlineData("text-shadow-[3px_2px_#ff0000]")]
    [InlineData("drop-shadow-[3px_2px_#ff0000]")]
    [InlineData("drop-shadow-[3px_2px_#0000ff] drop-shadow-[#ff0000]")]
    public void Effect_Has_Both_Offsets_And_The_Color(string classes)
    {
        var shadow = EffectOf(new TextBlock(), classes);

        Assert.Equal((3, 2, 0, 1), (shadow.OffsetX, shadow.OffsetY, shadow.BlurRadius, shadow.Opacity));
        Assert.Equal(AvaloniaColors.Red, shadow.Color);
    }

    // An element has one Effect, so the shadows become one between them.
    [Fact]
    public void Effect_Averages_Several_Shadows()
    {
        var shadow = EffectOf(new TextBlock(), "text-shadow-[2px_0_#ff0000,4px_6px_#0000ff]");

        Assert.Equal((3, 3), (shadow.OffsetX, shadow.OffsetY));
        Assert.Equal(Color.Parse("#800080"), shadow.Color);
        Assert.Equal(1, shadow.Opacity);
    }

    [Theory]
    [InlineData("text-shadow-[1px_2px_3px_4px_red]")]
    [InlineData("text-shadow-[inset_1px_2px_red]")]
    [InlineData("drop-shadow-[1px_2px_3px_4px_red]")]
    [InlineData("drop-shadow-[inset_1px_2px_red]")]
    [InlineData("drop-shadow-red-500")]
    [InlineData("drop-shadow-lg/x")]
    public void Effect_Is_Not_Set(string classes)
    {
        var text = new TextBlock();
        Tw.SetClass(text, classes);

        Assert.Null(text.Effect);
    }

    [Theory]
    [InlineData("drop-shadow-lg drop-shadow-[#ff0000]", "#ff0000", 1)]
    [InlineData("drop-shadow-[#ff0000] drop-shadow-lg", "#ff0000", 1)]
    [InlineData("drop-shadow-lg drop-shadow-[#ff0000]/50", "#ff0000", 0.5)]
    [InlineData("drop-shadow-lg/50", "#000000", 0.5)]
    [InlineData("drop-shadow-lg/50 drop-shadow-[#ff0000]", "#ff0000", 0.5)]
    [InlineData("text-[#00ff00] drop-shadow-lg drop-shadow-current", "#00ff00", 1)]
    [InlineData("drop-shadow-[0_35px_35px_#ff0000]/50", "#ff0000", 0.5)]
    public void Drop_Shadow_Colors(string classes, string color, double opacity)
    {
        var shadow = EffectOf(new TextBlock(), classes);

        Assert.Equal(Color.Parse(color), shadow.Color);
        Assert.Equal(opacity, shadow.Opacity, 0.01);
    }

    [Fact]
    public void Drop_Shadow_Inherits_The_Color_Class_Of_The_Parent()
    {
        var child = new Border();
        var parent = new Border { Child = child };
        Tw.SetClass(parent, "drop-shadow-[#ff0000]");

        Assert.Equal(AvaloniaColors.Red, EffectOf(child, "drop-shadow-lg drop-shadow-inherit").Color);

        Tw.SetClass(parent, "drop-shadow-[#0000ff]");

        Assert.Equal(AvaloniaColors.Blue, Assert.IsType<DropShadowEffect>(child.Effect).Color);
    }

    // CSS blurs with a standard deviation of half the length in text-shadow, and of the whole length in drop-shadow().
    [Fact]
    public void Drop_Shadow_Blurs_Twice_As_Much_As_A_Text_Shadow()
    {
        var text = EffectOf(new TextBlock(), "text-shadow-[0_1px_8px_red]").BlurRadius;
        var drop = EffectOf(new TextBlock(), "drop-shadow-[0_1px_4px_red]").BlurRadius;

        Assert.Equal(text, drop, 0.001);
    }

    [Theory]
    [InlineData("text-shadow-[1px_1px_red] drop-shadow-[2px_2px_red]", 1)]
    [InlineData("drop-shadow-[2px_2px_red] text-shadow-[1px_1px_red]", 1)]
    [InlineData("blur-sm drop-shadow-[2px_2px_red]", 2)]
    [InlineData("drop-shadow-[1px_1px_red] drop-shadow-[2px_2px_red]", 2)]
    [InlineData("drop-shadow-[2px_2px_red] text-shadow-none", 2)]
    public void One_Effect_Wins(string classes, double offset) => Assert.Equal(offset, EffectOf(new TextBlock(), classes).OffsetX);

    // A TextBlock clips to its bounds by default, which would cut the shadow off.
    [Fact]
    public void Drop_Shadow_Of_Text_Is_Not_Clipped()
    {
        var text = new TextBlock();
        EffectOf(text, "drop-shadow-lg");

        Assert.False(text.ClipToBounds);
    }

    [Fact]
    public void A_Drop_Shadow_Wins_Over_A_Blur()
    {
        var border = new Border();
        Tw.SetClass(border, "drop-shadow-lg blur-sm");

        Assert.IsType<DropShadowEffect>(border.Effect);
    }

    [Fact]
    public void Text_Shadow_Of_A_Container_Leaves_Its_Drop_Shadow() =>
        Assert.Equal(2, EffectOf(new Border(), "drop-shadow-[2px_2px_red] text-shadow-[1px_1px_red]").OffsetX);
}
