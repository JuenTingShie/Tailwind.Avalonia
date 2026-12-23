using Avalonia;
using Avalonia.Controls;

namespace Tailwind.Avalonia.Tests;

public class TwTextSpacingTests
{
    [Theory]
    [InlineData("tracking-tighter", -0.8)]
    [InlineData("tracking-tight", -0.4)]
    [InlineData("tracking-normal", 0)]
    [InlineData("tracking-wide", 0.4)]
    [InlineData("tracking-wider", 0.8)]
    [InlineData("tracking-widest", 1.6)]
    public void SetClass_Tracking_Scales_With_Class_Font_Size(string className, double expected)
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, $"text-base {className}");

        Assert.Equal(expected, textBlock.LetterSpacing, 3);
    }

    [Fact]
    public void SetClass_Tracking_Uses_Element_Font_Size_When_No_Size_Class()
    {
        var textBlock = new TextBlock { FontSize = 20 };

        Tw.SetClass(textBlock, "tracking-widest");

        Assert.Equal(2, textBlock.LetterSpacing, 3);
    }

    [Theory]
    [InlineData("tracking-[3px]", 3)]
    [InlineData("tracking-[-1.5px]", -1.5)]
    public void SetClass_Applies_Arbitrary_Tracking(string className, double expected)
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, className);

        Assert.Equal(expected, textBlock.LetterSpacing);
    }

    [Theory]
    [InlineData("leading-none", 16)]
    public void SetClass_Leading_Keywords_Scale_With_Font_Size(string className, double expected)
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, $"text-base {className}");

        Assert.Equal(expected, textBlock.LineHeight, 3);
    }

    [Theory]
    [InlineData("leading-6", 24)]
    [InlineData("leading-10", 40)]
    [InlineData("leading-[18px]", 18)]
    public void SetClass_Applies_Fixed_Leading(string className, double expected)
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, className);

        Assert.Equal(expected, textBlock.LineHeight);
    }

    [Fact]
    public void SetClass_Clears_Tracking_And_Leading_When_Classes_Removed()
    {
        var textBlock = new TextBlock();
        var letterSpacing = textBlock.LetterSpacing;
        var lineHeight = textBlock.LineHeight;

        Tw.SetClass(textBlock, "tracking-wide leading-6");
        Tw.SetClass(textBlock, null);

        Assert.Equal(letterSpacing, textBlock.LetterSpacing);
        Assert.Equal(lineHeight, textBlock.LineHeight);
    }

    [Fact]
    public void SetClass_Ignores_Unknown_Tracking_And_Leading()
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, "tracking-foo leading-bar");

        Assert.Equal(0, textBlock.LetterSpacing);
        Assert.True(double.IsNaN(textBlock.LineHeight));
    }

    /// <summary>
    /// Avalonia rejects a line height of 0, which used to throw. The closest it can show is a line of almost no height.
    /// </summary>
    [Theory]
    [InlineData("leading-0")]
    [InlineData("leading-[0]")]
    [InlineData("leading-[0px]")]
    [InlineData("leading-[0em]")]
    [InlineData("text-sm/0")]
    [InlineData("text-[14px]/[0]")]
    public void SetClass_Zero_Leading_Collapses_The_Line(string className)
    {
        foreach (var control in new Control[] { new TextBlock(), new SelectableTextBlock(), new TextBox() })
        {
            Tw.SetClass(control, className);

            Assert.InRange(control.GetValue(TextBlock.LineHeightProperty), double.Epsilon, 0.01);
        }
    }

    /// <summary>
    /// Avalonia rejects a font size of 0 as well.
    /// </summary>
    [Theory]
    [InlineData("text-[0px]")]
    [InlineData("text-[0]")]
    [InlineData("text-[0rem] leading-none")]
    [InlineData("text-[0px]/[1.5]")]
    public void SetClass_Zero_Font_Size_Makes_The_Text_Vanish(string className)
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, className);

        Assert.InRange(textBlock.FontSize, double.Epsilon, 0.01);
    }

    [Fact]
    public void SetClass_Zero_Font_Size_Keeps_A_Fixed_Leading()
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, "text-[0px] leading-6");

        Assert.Equal(24, textBlock.LineHeight);
    }

    [Fact]
    public void SetClass_Zero_Leading_In_A_Variant_Applies_And_Clears()
    {
        var textBlock = new TextBlock();
        var pseudoClasses = (IPseudoClasses)textBlock.Classes;

        Tw.SetClass(textBlock, "leading-6 hover:leading-0");
        pseudoClasses.Set(":pointerover", true);
        Assert.InRange(textBlock.LineHeight, double.Epsilon, 0.01);

        pseudoClasses.Set(":pointerover", false);
        Assert.Equal(24, textBlock.LineHeight);
    }

    /// <summary>
    /// A property can be stricter than the class allows, for example on a control of the application.
    /// </summary>
    [Fact]
    public void SetClass_Ignores_A_Value_The_Property_Rejects()
    {
        var control = new StrictControl();

        Tw.SetClass(control, "opacity-50 max-w-10 line-clamp-3");
        Assert.Equal(2, control.MaxLines);
        Assert.Equal(40, control.MaxWidth);

        Tw.SetClass(control, "line-clamp-1");
        Assert.Equal(1, control.MaxLines);

        Tw.SetClass(control, "line-clamp-3");
        Assert.Equal(2, control.MaxLines);
    }

    private sealed class StrictControl : Control
    {
        public static readonly StyledProperty<int> MaxLinesProperty =
            AvaloniaProperty.Register<StrictControl, int>(nameof(MaxLines), 2, validate: static lines => lines <= 2);

        public int MaxLines => GetValue(MaxLinesProperty);
    }
}
