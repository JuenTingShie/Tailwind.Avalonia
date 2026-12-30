using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace TwClass.Tests.Effects;

public class TwTextShadowTests
{
    private static TextBlock Text(string classes)
    {
        var text = new TextBlock();
        Tw.SetClass(text, classes);
        return text;
    }

    private static DropShadowEffect ShadowOf(string classes) => Assert.IsType<DropShadowEffect>(Text(classes).Effect);

    // Tailwind's sm, md and lg have three layers, which become one: the average offset and the opacity of all together.
    [Theory]
    [InlineData("text-shadow-2xs", 1, 0.15)]
    [InlineData("text-shadow-xs", 1, 0.2)]
    [InlineData("text-shadow-sm", 1.333, 0.207)]
    [InlineData("text-shadow-md", 1.333, 0.275)]
    [InlineData("text-shadow-lg", 2.667, 0.275)]
    public void Sizes_Set_One_Black_Shadow(string classes, double offsetY, double opacity)
    {
        var shadow = ShadowOf(classes);

        Assert.Equal(0, shadow.OffsetX);
        Assert.Equal(offsetY, shadow.OffsetY, 0.01);
        Assert.Equal(opacity, shadow.Opacity, 0.01);
        Assert.Equal(Color.Parse("#000000"), shadow.Color);
    }

    [Fact]
    public void Larger_Sizes_Are_Softer()
    {
        double[] radii =
        [
            ShadowOf("text-shadow-2xs").BlurRadius,
            ShadowOf("text-shadow-xs").BlurRadius,
            ShadowOf("text-shadow-sm").BlurRadius,
            ShadowOf("text-shadow-md").BlurRadius,
            ShadowOf("text-shadow-lg").BlurRadius,
        ];

        Assert.Equal(0, radii[0]);
        Assert.Equal(radii.Order(), radii);
        Assert.Equal(radii.Length, radii.Distinct().Count());
    }

    [Theory]
    [InlineData("text-shadow-lg text-shadow-[#ff0000]", "#ff0000", 1)]
    [InlineData("text-shadow-[#ff0000] text-shadow-lg", "#ff0000", 1)]
    [InlineData("text-shadow-xs text-shadow-[#ff0000]/50", "#ff0000", 0.5)]
    [InlineData("text-shadow-xs/50", "#000000", 0.5)]
    [InlineData("text-shadow-xs/50 text-shadow-[#ff0000]", "#ff0000", 0.5)]
    [InlineData("text-[#00ff00] text-shadow-xs text-shadow-current", "#00ff00", 1)]
    [InlineData("text-shadow-xs text-shadow-white", "#ffffff", 1)]
    public void Colors_And_Opacity(string classes, string color, double opacity)
    {
        var shadow = ShadowOf(classes);

        Assert.Equal(Color.Parse(color), shadow.Color);
        Assert.Equal(opacity, shadow.Opacity, 0.01);
    }

    [Theory]
    [InlineData("text-shadow-red-500")]
    [InlineData("text-shadow-none")]
    [InlineData("text-shadow-lg text-shadow-none")]
    [InlineData("text-shadow-lg text-shadow-transparent")]
    public void Draws_Nothing(string classes) => Assert.Null(Text(classes).Effect);

    [Fact]
    public void Shares_The_Effect_With_Filters_And_Wins_Over_Them()
    {
        Assert.IsType<DropShadowEffect>(Text("text-shadow-lg blur-sm").Effect);
        Assert.IsType<DropShadowEffect>(Text("blur-sm text-shadow-lg").Effect);
        Assert.IsType<BlurEffect>(Text("blur-sm text-shadow-none").Effect);
    }

    [Theory]
    [InlineData("text-shadow-xs dark:blur-none")]
    [InlineData("text-shadow-xs dark:blur-[0px]")]
    [InlineData("text-shadow-xs dark:drop-shadow-none")]
    [InlineData("text-shadow-xs dark:drop-shadow-lg dark:drop-shadow-transparent")]
    public void Stays_When_A_Filter_Is_Taken_Away(string classes)
    {
        var text = new TextBlock();
        _ = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Dark, Child = text };
        Tw.SetClass(text, classes);

        Assert.Equal(0.2, Assert.IsType<DropShadowEffect>(text.Effect).Opacity, 0.01);
    }

    // A TextBlock clips to its bounds by default, which would cut the shadow off. CSS does not.
    [Fact]
    public void Is_Not_Clipped_Unless_A_Class_Says_So()
    {
        Assert.False(Text("text-shadow-lg").ClipToBounds);
        Assert.True(Text("text-shadow-lg overflow-hidden").ClipToBounds);
        Assert.True(Text("text-shadow-none").ClipToBounds);
    }

    [Fact]
    public void Is_Removed_With_The_Class()
    {
        var text = Text("text-shadow-lg");

        Tw.SetClass(text, "font-bold");

        Assert.Null(text.Effect);
        Assert.True(text.ClipToBounds);
    }

    // The effect would give the whole box a shadow and not its text.
    [Fact]
    public void Is_Ignored_On_Other_Controls()
    {
        var border = new Border();

        Tw.SetClass(border, "text-shadow-lg");

        Assert.Null(border.Effect);
    }

    [Theory]
    [InlineData("text-shadow")]
    [InlineData("text-shadow-xl")]
    [InlineData("text-shadow-xs/101")]
    [InlineData("text-shadow-(--shadow,none)")]
    public void Unknown_Values_Are_Ignored(string classes) => Assert.Null(Text(classes).Effect);
}
