using Avalonia.Controls;
using Avalonia.Media;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TailwindCSS.Avalonia.Tests.Backgrounds;

public class TwBackgroundClipTests
{
    private const string Gradient = "bg-linear-to-r from-red-500 to-blue-500 ";

    private static TextBlock TextWithClass(string classes)
    {
        var text = new TextBlock();
        Tw.SetClass(text, classes);
        return text;
    }

    [Theory]
    [InlineData("bg-clip-border", BackgroundSizing.OuterBorderEdge)]
    [InlineData("bg-clip-padding", BackgroundSizing.InnerBorderEdge)]
    [InlineData("bg-clip-padding bg-clip-border", BackgroundSizing.OuterBorderEdge)]
    public void Border_And_Padding_Set_BackgroundSizing(string classes, BackgroundSizing expected)
    {
        var border = new Border();

        Tw.SetClass(border, classes);
        Assert.Equal(expected, border.BackgroundSizing);

        Tw.SetClass(border, "");
        Assert.False(border.IsSet(Border.BackgroundSizingProperty));
    }

    [Theory]
    [InlineData(Gradient + "bg-clip-text text-transparent")]
    [InlineData("text-transparent bg-clip-text " + Gradient)]
    [InlineData(Gradient + "bg-clip-border bg-clip-text text-transparent")]
    public void Text_Paints_Transparent_Text_With_The_Background(string classes)
    {
        var text = TextWithClass(classes);

        Assert.IsType<LinearGradientBrush>(text.Foreground);
        Assert.Null(text.Background);
    }

    [Fact]
    public void Text_Works_With_A_Plain_Background_Color()
    {
        var text = TextWithClass("bg-white bg-clip-text text-transparent");

        Assert.Equal(AvaloniaColors.White, Assert.IsAssignableFrom<ISolidColorBrush>(text.Foreground).Color);
    }

    [Fact]
    public void Text_With_A_Color_Of_Its_Own_Covers_The_Background()
    {
        var text = TextWithClass(Gradient + "bg-clip-text text-black");

        Assert.Equal(AvaloniaColors.Black, Assert.IsAssignableFrom<ISolidColorBrush>(text.Foreground).Color);
        Assert.Null(text.Background);
    }

    [Fact]
    public void A_Later_Class_Replaces_Text()
    {
        var text = TextWithClass(Gradient + "bg-clip-text bg-clip-border text-transparent");

        Assert.IsType<LinearGradientBrush>(text.Background);
        Assert.Equal(0, Assert.IsAssignableFrom<ISolidColorBrush>(text.Foreground).Color.A);
    }

    [Fact]
    public void Text_Without_A_Background_Stays_Transparent()
    {
        var text = TextWithClass("bg-clip-text text-transparent");

        Assert.Equal(0, Assert.IsAssignableFrom<ISolidColorBrush>(text.Foreground).Color.A);
    }
}
