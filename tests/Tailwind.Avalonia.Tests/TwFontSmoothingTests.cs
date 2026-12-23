using Avalonia.Controls;
using Avalonia.Media;

namespace Tailwind.Avalonia.Tests;

public class TwFontSmoothingTests
{
    [Theory]
    [InlineData("antialiased", TextRenderingMode.Antialias)]
    [InlineData("subpixel-antialiased", TextRenderingMode.SubpixelAntialias)]
    [InlineData("antialiased subpixel-antialiased", TextRenderingMode.SubpixelAntialias)]
    [InlineData("subpixel-antialiased antialiased", TextRenderingMode.Antialias)]
    public void Sets_The_Text_Rendering_Mode(string classes, TextRenderingMode expected)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Equal(expected, TextOptions.GetTextRenderingMode(border));
    }

    [Fact]
    public void Removing_The_Class_Restores_The_Own_Mode_And_Keeps_Other_Options()
    {
        var text = new TextBlock();
        TextOptions.SetTextRenderingMode(text, TextRenderingMode.Alias);
        TextOptions.SetTextHintingMode(text, TextHintingMode.Light);

        Tw.SetClass(text, "antialiased");
        Tw.SetClass(text, "subpixel-antialiased");
        Tw.SetClass(text, "font-bold");

        Assert.Equal(TextRenderingMode.Alias, TextOptions.GetTextRenderingMode(text));
        Assert.Equal(TextHintingMode.Light, TextOptions.GetTextHintingMode(text));
    }

    [Fact]
    public void Works_With_Variants()
    {
        var button = new Button { IsEnabled = false };

        Tw.SetClass(button, "antialiased disabled:subpixel-antialiased");
        Assert.Equal(TextRenderingMode.SubpixelAntialias, TextOptions.GetTextRenderingMode(button));

        button.IsEnabled = true;
        Assert.Equal(TextRenderingMode.Antialias, TextOptions.GetTextRenderingMode(button));
    }
}
