using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TwClass.Tests.Core;

/// <summary>
/// Scales and defaults that follow Tailwind CSS v4.3 values.
/// </summary>
public class TwV4ValueTests
{
    [Theory]
    [InlineData("p-13", 52)]
    [InlineData("p-17", 68)]
    [InlineData("w-0.75", 3)]
    [InlineData("p-100", 400)]
    public void Spacing_Accepts_Any_Quarter_Step(string className, double expected)
    {
        var border = new Border();
        Tw.SetClass(border, className + " " + className.Replace("p-", "w-"));
        Assert.Equal(expected, className.StartsWith("p-", StringComparison.Ordinal) ? border.Padding.Left : border.Width);
    }

    [Theory]
    [InlineData("p-1.3")]
    [InlineData("p-1.")]
    [InlineData("p-.5")]
    public void Spacing_Rejects_Non_Quarter_Steps(string className)
    {
        var border = new Border();
        Tw.SetClass(border, className);
        Assert.Equal(default, border.Padding);
    }

    [Theory]
    [InlineData("text-xs", 12, 16)]
    [InlineData("text-sm", 14, 20)]
    [InlineData("text-base", 16, 24)]
    [InlineData("text-xl", 20, 28)]
    [InlineData("text-4xl", 36, 40)]
    [InlineData("text-6xl", 60, 60)]
    public void Named_Text_Sizes_Set_Their_Line_Height(string className, double size, double lineHeight)
    {
        var text = new TextBlock();
        Tw.SetClass(text, className);
        Assert.Equal(size, text.FontSize);
        Assert.Equal(lineHeight, text.LineHeight, 3);
    }

    [Theory]
    [InlineData("leading-8 text-sm", 32)]
    [InlineData("text-sm leading-8", 32)]
    [InlineData("text-sm/6", 24)]
    public void Leading_Wins_Over_The_Size_Line_Height(string className, double expected)
    {
        var text = new TextBlock();
        Tw.SetClass(text, className);
        Assert.Equal(expected, text.LineHeight, 3);
    }

    // The line height of a named size is a multiple of the font size, whichever class sets that.
    [Theory]
    [InlineData("text-sm text-[18px]", 18, 25.714286)]
    [InlineData("text-[18px] text-sm", 18, 25.714286)]
    [InlineData("text-5xl text-[18px]", 18, 18)]
    [InlineData("text-sm text-[length:21px]", 21, 30)]
    [InlineData("text-sm text-[18px] leading-6", 18, 24)]
    [InlineData("text-sm/6 text-[18px]", 18, 24)]
    [InlineData("text-sm/[1.5] text-[18px]", 18, 27)]
    [InlineData("text-[18px]/6 text-sm", 14, 20)]
    public void Arbitrary_Text_Size_Keeps_The_Line_Height_Of_A_Named_One(string classes, double size, double lineHeight)
    {
        var text = new TextBlock();
        Tw.SetClass(text, classes);
        Assert.Equal(size, text.FontSize);
        Assert.Equal(lineHeight, text.LineHeight, 6);
    }

    [Fact]
    public void Arbitrary_Text_Size_Leaves_Line_Height_Alone()
    {
        var text = new TextBlock();
        Tw.SetClass(text, "text-[14px]");
        Assert.True(double.IsNaN(text.LineHeight));
    }

    [Fact]
    public void Ring_Defaults_To_Current_Color()
    {
        var border = new Border();
        Tw.SetClass(border, "ring-2");
        border.ApplyStyling();
        var ring = border.BoxShadow[0];
        Assert.Equal(2, ring.Spread);
        Assert.Equal(AvaloniaColors.Black, ring.Color);
    }

    [Fact]
    public void Ring_Uses_The_Text_Color_In_The_Same_List()
    {
        var border = new Border();
        Tw.SetClass(border, "ring text-sky-500");
        Assert.Equal(Color.Parse("#00a6f4"), border.BoxShadow[0].Color);
    }

    [Theory]
    [InlineData("ring-3", 3)]
    [InlineData("ring-6", 6)]
    public void Ring_Accepts_Any_Width(string className, double expected)
    {
        var border = new Border();
        Tw.SetClass(border, className + " ring-red-500");
        Assert.Equal(expected, border.BoxShadow[0].Spread);
    }

    [Fact]
    public void Decoration_Metrics_Accept_Any_Number()
    {
        var text = new TextBlock();
        Tw.SetClass(text, "underline decoration-3 underline-offset-6");
        var decoration = Assert.Single(text.TextDecorations!);
        Assert.Equal(3, decoration.StrokeThickness);
        Assert.Equal(6 + 1.5, decoration.StrokeOffset);
    }

    [Fact]
    public void Stroke_Accepts_Any_Width()
    {
        var shape = new Rectangle();
        Tw.SetClass(shape, "stroke-5");
        Assert.Equal(5, shape.StrokeThickness);
    }

    [Fact]
    public void Drop_Shadow_None_Removes_The_Shadow()
    {
        var border = new Border();
        Tw.SetClass(border, "drop-shadow-none");
        var effect = Assert.IsType<DropShadowEffect>(border.Effect);
        Assert.Equal(0, effect.Opacity);
    }
}
