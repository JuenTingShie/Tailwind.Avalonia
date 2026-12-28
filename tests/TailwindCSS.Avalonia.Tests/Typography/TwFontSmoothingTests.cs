using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Typography;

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

    [Fact]
    public void Removing_The_Class_Keeps_A_Mode_That_Was_Set_Meanwhile()
    {
        var text = new TextBlock();

        Tw.SetClass(text, "antialiased");
        TextOptions.SetTextRenderingMode(text, TextRenderingMode.Alias);
        Tw.SetClass(text, "subpixel-antialiased");
        Assert.Equal(TextRenderingMode.SubpixelAntialias, TextOptions.GetTextRenderingMode(text));
        Tw.SetClass(text, "");
        Assert.Equal(TextRenderingMode.Alias, TextOptions.GetTextRenderingMode(text));

        Tw.SetClass(text, "antialiased");
        TextOptions.SetTextRenderingMode(text, TextRenderingMode.SubpixelAntialias);
        Tw.SetClass(text, "");
        Assert.Equal(TextRenderingMode.SubpixelAntialias, TextOptions.GetTextRenderingMode(text));
    }

    [Theory]
    [InlineData(0.7)]
    [InlineData(1.0)]
    public void Removing_The_Class_Keeps_A_Placeholder_Opacity_That_Was_Set_Meanwhile(double opacity)
    {
        const string Key = "TextControlPlaceholderOpacity";
        var box = new TextBox();
        Tw.SetClass(box, "placeholder:text-red-500");
        Assert.Equal(1.0, box.Resources[Key]);

        box.Resources[Key] = opacity;
        Tw.SetClass(box, "");
        Assert.Equal(opacity, box.Resources[Key]);

        box.Resources.Remove(Key);
        Tw.SetClass(box, "placeholder:text-red-500");
        Tw.SetClass(box, "");
        Assert.False(box.Resources.ContainsKey(Key));
    }
}
