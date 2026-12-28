using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Core;

/// <summary>
/// Lengths in em, which are a multiple of the font size of the element.
/// </summary>
public class TwEmTests
{
    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    [Theory]
    [InlineData("text-5xl tracking-[-0.02em]")]
    [InlineData("tracking-[-0.02em] text-5xl")]
    [InlineData("text-5xl -tracking-[0.02em]")]
    [InlineData("text-xs tracking-[-0.02em] text-5xl")]
    public void Letter_Spacing_Uses_The_Font_Size_Of_The_Classes_In_Any_Order(string classes) =>
        Assert.Equal(-0.96, With<TextBlock>(classes).LetterSpacing, 3);

    [Fact]
    public void Box_Lengths_Use_The_Font_Size()
    {
        // A Border shows no text, but like in CSS it has a font size that its lengths can use.
        var border = With<Border>("text-xl p-[1em] mt-[-0.5em] w-[5em] min-h-[2em] rounded-[.5em] border-[0.1em]");

        Assert.Equal(new Thickness(20), border.Padding);
        Assert.Equal(new Thickness(0, -10, 0, 0), border.Margin);
        Assert.Equal((100, 40), (border.Width, border.MinHeight));
        Assert.Equal(new CornerRadius(10), border.CornerRadius);
        Assert.Equal(new Thickness(2), border.BorderThickness);
    }

    [Fact]
    public void Lengths_Inside_A_Longer_Value_Use_The_Font_Size()
    {
        var border = With<Border>("text-xl shadow-[0_1em_0_0.5em_red] translate-x-[2em]");
        var shadow = Assert.Single(Enumerable.Range(0, border.BoxShadow.Count).Select(index => border.BoxShadow[index]));

        Assert.Equal((0, 20, 10), (shadow.OffsetX, shadow.OffsetY, shadow.Spread));
        Assert.Equal(40, border.RenderTransform!.Value.M31);
        Assert.Equal(40, With<Grid>("text-xl grid-cols-[2em_1fr]").ColumnDefinitions[0].Width.Value);
        Assert.Equal(10, With<StackPanel>("text-xl gap-[0.5em]").Spacing);
        Assert.Equal(10, With<Rectangle>("text-xl stroke-[0.5em]").StrokeThickness);
        Assert.Equal(
            Assert.IsType<BlurEffect>(With<Border>("blur-[20px]").Effect).Radius,
            Assert.IsType<BlurEffect>(With<Border>("text-xl blur-[1em]").Effect).Radius);
    }

    [Fact]
    public void Decoration_Uses_The_Font_Size()
    {
        var line = Assert.Single(With<TextBlock>("text-xl underline decoration-[0.1em] underline-offset-[0.5em]").TextDecorations!);

        Assert.Equal(2, line.StrokeThickness);
        Assert.Equal(11, line.StrokeOffset);
    }

    [Theory]
    [InlineData("text-[1.5em]", 30)]
    [InlineData("text-[1.5em]/[2em]", 30)]
    [InlineData("text-[1.5em]/6", 30)]
    public void Font_Size_Uses_The_One_Of_The_Parent(string classes, double expected)
    {
        var text = With<TextBlock>(classes);
        var parent = new ContentControl { FontSize = 20, Content = text };
        Assert.Equal(expected, text.FontSize);

        parent.FontSize = 40;
        Assert.Equal(expected * 2, text.FontSize);
    }

    [Fact]
    public void Other_Lengths_Follow_A_Font_Size_From_The_Parent()
    {
        var text = With<TextBlock>("text-[2em] p-[1em]");
        _ = new ContentControl { FontSize = 20, Content = text };

        Assert.Equal((40, new Thickness(40)), (text.FontSize, text.Padding));
    }

    [Fact]
    public void Lengths_Follow_A_Font_Size_Set_Later()
    {
        var text = With<TextBlock>("tracking-[0.5em] p-[1em]");
        text.FontSize = 48;
        Assert.Equal((24, new Thickness(48)), (text.LetterSpacing, text.Padding));

        var border = With<Border>("p-[1em]");
        var parent = new ContentControl { Content = new StackPanel { Children = { border } } };
        parent.FontSize = 30;
        Assert.Equal(new Thickness(30), border.Padding);
        parent.FontSize = 10;
        Assert.Equal(new Thickness(10), border.Padding);
    }

    [Fact]
    public void Lengths_Follow_A_Font_Size_From_A_Variant()
    {
        var border = With<Border>("text-base p-[1em] hover:text-xl");
        ((IPseudoClasses)border.Classes).Set(":pointerover", true);
        Assert.Equal(new Thickness(20), border.Padding);

        ((IPseudoClasses)border.Classes).Set(":pointerover", false);
        Assert.Equal(new Thickness(16), border.Padding);
    }

    [Fact]
    public void Rem_Does_Not_Depend_On_The_Font_Size() =>
        Assert.Equal(new Thickness(16), With<Border>("text-5xl p-[1rem]").Padding);
}
