using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using TailwindCSS.Avalonia.Colors;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TailwindCSS.Avalonia.Tests.Core;

public class TwArbitraryValuesTests
{
    [Fact]
    public void SetClass_Applies_Arbitrary_Border_Width()
    {
        var border = new Border();

        Tw.SetClass(border, "border-[3px]");

        Assert.Equal(new Thickness(3), border.BorderThickness);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Border_Radius()
    {
        var border = new Border();

        Tw.SetClass(border, "rounded-[6px]");

        Assert.Equal(new CornerRadius(6), border.CornerRadius);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Spacing_With_Px_Unit()
    {
        var border = new Border();

        Tw.SetClass(border, "p-[10px] m-[20px]");

        Assert.Equal(new Thickness(10), border.Padding);
        Assert.Equal(new Thickness(20), border.Margin);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Spacing_With_Rem_Unit()
    {
        var border = new Border();

        Tw.SetClass(border, "p-[1.5rem] m-[2rem]");

        // 1.5rem = 1.5 * 16 = 24px, 2rem = 2 * 16 = 32px
        Assert.Equal(new Thickness(24), border.Padding);
        Assert.Equal(new Thickness(32), border.Margin);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Spacing_With_Em_Unit()
    {
        var border = new Border();

        Tw.SetClass(border, "px-[1em] py-[2em]");

        // 1em is the font size, which is 12px here.
        Assert.Equal(new Thickness(12, 24, 12, 24), border.Padding);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Spacing_Unitless()
    {
        var border = new Border();

        Tw.SetClass(border, "p-[15] m-[25]");

        // Unitless values treated as px
        Assert.Equal(new Thickness(15), border.Padding);
        Assert.Equal(new Thickness(25), border.Margin);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Spacing_With_Decimal()
    {
        var border = new Border();

        Tw.SetClass(border, "p-[12.5px] m-[7.25rem]");

        // 12.5px = 12.5, 7.25rem = 7.25 * 16 = 116px
        Assert.Equal(new Thickness(12.5), border.Padding);
        Assert.Equal(new Thickness(116), border.Margin);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Negative_Spacing()
    {
        var border = new Border();

        Tw.SetClass(border, "-m-[10px]");

        Assert.Equal(new Thickness(-10), border.Margin);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Spacing_To_All_Edges()
    {
        var border = new Border();

        Tw.SetClass(border, "pt-[5px] pr-[10px] pb-[15px] pl-[20px]");

        Assert.Equal(new Thickness(20, 5, 10, 15), border.Padding);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Spacing_X_And_Y()
    {
        var border = new Border();

        Tw.SetClass(border, "px-[8px] py-[12px]");

        Assert.Equal(new Thickness(8, 12, 8, 12), border.Padding);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Sizing_With_Px_Unit()
    {
        var border = new Border();

        Tw.SetClass(border, "w-[100px] h-[50px] min-w-[25px] max-h-[200px]");

        Assert.Equal(100d, border.Width);
        Assert.Equal(50d, border.Height);
        Assert.Equal(25d, border.MinWidth);
        Assert.Equal(200d, border.MaxHeight);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Sizing_With_Rem_Unit()
    {
        var border = new Border();

        Tw.SetClass(border, "w-[6.25rem] h-[3.125rem]");

        // 6.25rem = 6.25 * 16 = 100px, 3.125rem = 3.125 * 16 = 50px
        Assert.Equal(100d, border.Width);
        Assert.Equal(50d, border.Height);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Sizing_With_Em_Unit()
    {
        var border = new Border();

        Tw.SetClass(border, "w-[5em] h-[2.5em]");

        // 1em is the font size, which is 12px here.
        Assert.Equal(60d, border.Width);
        Assert.Equal(30d, border.Height);
    }

    [Fact]
    public void SetClass_Ignores_Arbitrary_Sizing_With_Negative_Value()
    {
        var border = new Border();

        Tw.SetClass(border, "w-[-10px]");

        Assert.True(double.IsNaN(border.Width));
    }

    [Fact]
    public void SetClass_Ignores_Arbitrary_Value_That_Overflows_To_Infinity()
    {
        var border = new Border();
        var hugeNumber = new string('9', 400);

        Tw.SetClass(border, $"w-[{hugeNumber}px] m-[{hugeNumber}px] p-[{hugeNumber}px]");

        Assert.True(double.IsNaN(border.Width));
        Assert.Equal(default, border.Margin);
        Assert.Equal(default, border.Padding);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Sizing_Unitless()
    {
        var border = new Border();

        Tw.SetClass(border, "w-[120] h-[80]");

        // Unitless values treated as px
        Assert.Equal(120d, border.Width);
        Assert.Equal(80d, border.Height);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Sizing_All_Properties()
    {
        var border = new Border();

        Tw.SetClass(border, "w-[100px] min-w-[50px] max-w-[150px] h-[75px] min-h-[40px] max-h-[120px]");

        Assert.Equal(100d, border.Width);
        Assert.Equal(50d, border.MinWidth);
        Assert.Equal(150d, border.MaxWidth);
        Assert.Equal(75d, border.Height);
        Assert.Equal(40d, border.MinHeight);
        Assert.Equal(120d, border.MaxHeight);
    }

    [Theory]
    [InlineData("text-[14px]", 14d)]
    [InlineData("text-[1.5rem]", 24d)]
    [InlineData("text-[2em]", 24d)]
    [InlineData("text-[18]", 18d)]
    public void SetClass_Applies_Arbitrary_Font_Size_With_Supported_Units(string className, double expectedFontSize)
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, className);

        Assert.Equal(expectedFontSize, textBlock.FontSize);
    }

    [Theory]
    [InlineData("w-[1.px]")]
    [InlineData("w-[3.rem]")]
    [InlineData("w-[-2.em]")]
    [InlineData("w-[1..5px]")]
    public void SetClass_Ignores_Arbitrary_Values_With_Malformed_Decimal_Point(string className)
    {
        var border = new Border();

        Tw.SetClass(border, className);

        Assert.True(double.IsNaN(border.Width));
    }

    [Theory]
    [InlineData("w-[1.5px]", 1.5d)]
    [InlineData("w-[.5px]", 0.5d)]
    [InlineData("w-[2.25rem]", 36d)]
    public void SetClass_Applies_Arbitrary_Values_With_Valid_Decimal_Point(string className, double expectedWidth)
    {
        var border = new Border();

        Tw.SetClass(border, className);

        Assert.Equal(expectedWidth, border.Width);
    }

    [Theory]
    [InlineData("bg-[#f00]", 255, 255, 0, 0)]
    [InlineData("bg-[#f008]", 136, 255, 0, 0)]
    [InlineData("bg-[#FF0000]", 255, 255, 0, 0)]
    [InlineData("bg-[#00ff0080]", 128, 0, 255, 0)]
    public void SetClass_Applies_Arbitrary_Hex_Color_Forms(string className, byte a, byte r, byte g, byte b)
    {
        var border = new Border();

        Tw.SetClass(border, className);
        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;

        Assert.Equal(Color.FromArgb(a, r, g, b), background);
    }

    [Theory]
    [InlineData("bg-[#gg0000]")]
    [InlineData("bg-[#ff00zz]")]
    [InlineData("bg-[#12345]")]
    [InlineData("bg-[#1234567]")]
    [InlineData("bg-[#]")]
    [InlineData("bg-[#+f0000]")]
    public void SetClass_Ignores_Malformed_Arbitrary_Hex_Colors(string className)
    {
        var border = new Border();

        Tw.SetClass(border, className);
        border.ApplyStyling();

        Assert.Null(border.Background);
    }

    [Theory]
    [InlineData("bg-[red]", 255, 255, 0, 0)]
    [InlineData("bg-[RED]", 255, 255, 0, 0)]
    [InlineData("bg-[rebeccapurple]", 255, 102, 51, 153)]
    [InlineData("bg-[transparent]", 0, 0, 0, 0)]
    [InlineData("bg-[red]/50", 128, 255, 0, 0)]
    public void SetClass_Applies_Arbitrary_Named_Colors(string className, byte a, byte r, byte g, byte b)
    {
        var border = new Border();

        Tw.SetClass(border, className);
        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;

        Assert.Equal(Color.FromArgb(a, r, g, b), background);
    }

    [Theory]
    [InlineData("bg-[notacolor]")]
    [InlineData("bg-[red1]")]
    [InlineData("bg-[re d]")]
    public void SetClass_Ignores_Unknown_Arbitrary_Named_Colors(string className)
    {
        var border = new Border();

        Tw.SetClass(border, className);
        border.ApplyStyling();

        Assert.Null(border.Background);
    }

    [Fact]
    public void SetClass_Ignores_Border_Width_That_Overflows_To_Infinity()
    {
        var border = new Border();

        var exception = Record.Exception(() => Tw.SetClass(border, "border-" + new string('9', 400)));

        Assert.Null(exception);
        Assert.Equal(new Thickness(0), border.BorderThickness);
    }

    [Theory]
    [InlineData("p-[-10px]")]
    [InlineData("px-[-10px]")]
    [InlineData("py-[-1rem]")]
    [InlineData("pt-[-4px]")]
    [InlineData("pl-[-4px]")]
    public void SetClass_Ignores_Negative_Arbitrary_Padding(string className)
    {
        var border = new Border();

        Tw.SetClass(border, className);

        Assert.Equal(new Thickness(0), border.Padding);
    }

    [Fact]
    public void SetClass_Still_Accepts_Negative_Arbitrary_Margin()
    {
        var border = new Border();

        Tw.SetClass(border, "m-[-10px]");

        Assert.Equal(new Thickness(-10), border.Margin);
    }

    [Fact]
    public void SetClass_Ignores_CustomProperty_Shorthand_For_Sizing()
    {
        var border = new Border();

        Tw.SetClass(border, "w-(--my-width) h-(--my-height) min-w-(--my-min-width)");

        Assert.True(double.IsNaN(border.Width));
        Assert.True(double.IsNaN(border.Height));
        Assert.Equal(0d, border.MinWidth);
    }

    [Fact]
    public void SetClass_Ignores_CustomProperty_Shorthand_For_Spacing()
    {
        var border = new Border();

        Tw.SetClass(border, "p-(--my-padding) m-(--my-margin) -m-(--my-negative-margin)");

        Assert.Equal(default, border.Padding);
        Assert.Equal(default, border.Margin);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Color_Hex_6Digit()
    {
        var border = new Border();
        var textBlock = new TextBlock();

        Tw.SetClass(border, "bg-[#ff0000] border-[#00ff00]");
        Tw.SetClass(textBlock, "text-[#0000ff]");

        border.ApplyStyling();
        textBlock.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var borderBrush = Assert.IsType<SolidColorBrush>(border.BorderBrush).Color;
        var foreground = Assert.IsType<SolidColorBrush>(textBlock.Foreground).Color;

        Assert.Equal(AvaloniaColors.Red, background);
        Assert.Equal(AvaloniaColors.Lime, borderBrush);
        Assert.Equal(AvaloniaColors.Blue, foreground);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Color_Hex_8Digit_With_Alpha()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-[#ff0000ff] border-[#00ff0080]");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var borderBrush = Assert.IsType<SolidColorBrush>(border.BorderBrush).Color;

        Assert.Equal((byte)255, background.A);
        Assert.Equal(AvaloniaColors.Red.R, background.R);
        Assert.Equal(AvaloniaColors.Red.G, background.G);
        Assert.Equal(AvaloniaColors.Red.B, background.B);

        Assert.Equal((byte)128, borderBrush.A);
        Assert.Equal(AvaloniaColors.Lime.R, borderBrush.R);
        Assert.Equal(AvaloniaColors.Lime.G, borderBrush.G);
        Assert.Equal(AvaloniaColors.Lime.B, borderBrush.B);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Color_With_Opacity()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-[#ff0000]/50");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;

        Assert.Equal((byte)128, background.A);
        Assert.Equal(AvaloniaColors.Red.R, background.R);
        Assert.Equal(AvaloniaColors.Red.G, background.G);
        Assert.Equal(AvaloniaColors.Red.B, background.B);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Color_With_Different_Opacities()
    {
        var border = new Border();
        var textBlock = new TextBlock();

        Tw.SetClass(border, "bg-[#ffffff]/75");
        Tw.SetClass(textBlock, "text-[#000000]/25");

        border.ApplyStyling();
        textBlock.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var foreground = Assert.IsType<SolidColorBrush>(textBlock.Foreground).Color;

        // 75% opacity
        Assert.Equal((byte)191, background.A);
        Assert.Equal(AvaloniaColors.White.R, background.R);
        Assert.Equal(AvaloniaColors.White.G, background.G);
        Assert.Equal(AvaloniaColors.White.B, background.B);

        // 25% opacity
        Assert.Equal((byte)64, foreground.A);
        Assert.Equal(AvaloniaColors.Black.R, foreground.R);
        Assert.Equal(AvaloniaColors.Black.G, foreground.G);
        Assert.Equal(AvaloniaColors.Black.B, foreground.B);
    }

    [Fact]
    public void SetClass_Ignores_CustomProperty_Shorthand_For_Colors()
    {
        var border = new Border();
        var textBlock = new TextBlock();
        var originalForeground = textBlock.Foreground;

        Tw.SetClass(border, "bg-(--my-bg) border-(--my-border)");
        Tw.SetClass(textBlock, "text-(--my-text)");

        Assert.Null(border.Background);
        Assert.Null(border.BorderBrush);
        Assert.Equal(originalForeground, textBlock.Foreground);
    }

    [Fact]
    public void SetClass_Ignores_Invalid_Arbitrary_Values()
    {
        var border = new Border();

        Tw.SetClass(border, "p-[invalid] w-[abc] bg-[#gggggg]");

        // Invalid arbitrary values should be ignored, properties remain default
        Assert.Equal(default, border.Padding);
        Assert.True(double.IsNaN(border.Width));
        Assert.Null(border.Background);
    }

    [Fact]
    public void SetClass_Applies_Mixed_Scale_And_Arbitrary_Values()
    {
        var border = new Border();
        var textBlock = new TextBlock();

        Tw.SetClass(border, "p-4 px-[10px] bg-blue-700");
        Tw.SetClass(textBlock, "text-[#ffffff]");

        border.ApplyStyling();
        textBlock.ApplyStyling();

        // p-4 sets all sides to 16px, then px-[10px] overrides horizontal to 10px
        // Final: left/right = 10px (from px-[10px]), top/bottom = 16px (from p-4)
        Assert.Equal(new Thickness(10, 16, 10, 16), border.Padding);

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var foreground = Assert.IsType<SolidColorBrush>(textBlock.Foreground).Color;

        Assert.True(TailwindColorPalette.TryGetColor("blue-700", out var blue700));
        Assert.Equal(blue700, background);
        Assert.Equal(AvaloniaColors.White, foreground);
    }

    [Fact]
    public void SetClass_Applies_Multiple_Arbitrary_Values_In_Sequence()
    {
        var border = new Border();
        var textBlock = new TextBlock();

        Tw.SetClass(border, "p-[8px] m-[10px] w-[200px] h-[150px] bg-[#333333]");
        Tw.SetClass(textBlock, "text-[#cccccc]");

        border.ApplyStyling();
        textBlock.ApplyStyling();

        Assert.Equal(new Thickness(8), border.Padding);
        Assert.Equal(new Thickness(10), border.Margin);
        Assert.Equal(200d, border.Width);
        Assert.Equal(150d, border.Height);

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var foreground = Assert.IsType<SolidColorBrush>(textBlock.Foreground).Color;

        Assert.Equal(0x33, background.R);
        Assert.Equal(0x33, background.G);
        Assert.Equal(0x33, background.B);
        Assert.Equal(0xcc, foreground.R);
        Assert.Equal(0xcc, foreground.G);
        Assert.Equal(0xcc, foreground.B);
    }

    [Fact]
    public void SetClass_Arbitrary_Color_Takes_Precedence_Over_Tailwind_Palette()
    {
        var border = new Border();

        // First apply Tailwind palette color, then override with arbitrary
        Tw.SetClass(border, "bg-blue-700 bg-[#ff0000]");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;

        // Should use the arbitrary value (red) as last value wins
        Assert.Equal(AvaloniaColors.Red, background);
    }

    [Fact]
    public void SetClass_Clears_Previously_Applied_Arbitrary_Values_When_Class_Removed()
    {
        var border = new Border();

        Tw.SetClass(border, "p-[20px] w-[100px] bg-[#ff0000]");
        Tw.SetClass(border, null);

        Assert.Equal(default, border.Padding);
        Assert.True(double.IsNaN(border.Width));
        Assert.Null(border.Background);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Color_Case_Insensitive_Hex()
    {
        var border = new Border();
        var textBlock = new TextBlock();

        Tw.SetClass(border, "bg-[#FF0000] border-[#00FF00]");
        Tw.SetClass(textBlock, "text-[#0000fF]");

        border.ApplyStyling();
        textBlock.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var borderBrush = Assert.IsType<SolidColorBrush>(border.BorderBrush).Color;
        var foreground = Assert.IsType<SolidColorBrush>(textBlock.Foreground).Color;

        Assert.Equal(AvaloniaColors.Red, background);
        Assert.Equal(AvaloniaColors.Lime, borderBrush);
        Assert.Equal(AvaloniaColors.Blue, foreground);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Color_Hex_3Digit_Shorthand()
    {
        var border = new Border();
        var textBlock = new TextBlock();

        // #rgb shorthand expands to #rrggbb (e.g., #fff → #ffffff, #f00 → #ff0000)
        Tw.SetClass(border, "bg-[#f00] border-[#0f0]");
        Tw.SetClass(textBlock, "text-[#00f]");

        border.ApplyStyling();
        textBlock.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var borderBrush = Assert.IsType<SolidColorBrush>(border.BorderBrush).Color;
        var foreground = Assert.IsType<SolidColorBrush>(textBlock.Foreground).Color;

        Assert.Equal(AvaloniaColors.Red, background);
        Assert.Equal(AvaloniaColors.Lime, borderBrush);
        Assert.Equal(AvaloniaColors.Blue, foreground);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Color_Hex_4Digit_Shorthand_With_Alpha()
    {
        var border = new Border();

        // #rgba shorthand expands to #rrggbbaa (e.g., #f00f → #ff0000ff, #f008 → #ff000088)
        Tw.SetClass(border, "bg-[#f00f] border-[#0f08]");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var borderBrush = Assert.IsType<SolidColorBrush>(border.BorderBrush).Color;

        Assert.Equal((byte)255, background.A);
        Assert.Equal(AvaloniaColors.Red.R, background.R);
        Assert.Equal(AvaloniaColors.Red.G, background.G);
        Assert.Equal(AvaloniaColors.Red.B, background.B);

        Assert.Equal((byte)136, borderBrush.A);  // 0x88 = 136
        Assert.Equal(AvaloniaColors.Lime.R, borderBrush.R);
        Assert.Equal(AvaloniaColors.Lime.G, borderBrush.G);
        Assert.Equal(AvaloniaColors.Lime.B, borderBrush.B);
    }

    [Fact]
    public void SetClass_Applies_Arbitrary_Color_Hex_3Digit_Shorthand_Case_Insensitive()
    {
        var border = new Border();

        // Test case insensitivity with shorthand
        Tw.SetClass(border, "bg-[#FFF] border-[#000]");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;
        var borderBrush = Assert.IsType<SolidColorBrush>(border.BorderBrush).Color;

        Assert.Equal(AvaloniaColors.White, background);
        Assert.Equal(AvaloniaColors.Black, borderBrush);
    }

    [Fact]
    public void SetClass_Applies_Rgb_Function_Color_To_Background()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-[rgb(255,0,0)]");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;

        Assert.Equal(AvaloniaColors.Red, background);
    }

    [Fact]
    public void SetClass_Applies_Hsl_Function_Color_To_Background()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-[hsl(0,100%,50%)]");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;

        Assert.Equal(AvaloniaColors.Red, background);
    }

    [Fact]
    public void SetClass_Applies_Oklch_Function_Color_To_Background()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-[oklch(0%,0,0)]");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;

        Assert.Equal(AvaloniaColors.Black, background);
    }

    [Fact]
    public void SetClass_Applies_Rgb_Function_Color_To_Foreground()
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, "text-[rgb(0,0,255)]");

        textBlock.ApplyStyling();

        var foreground = Assert.IsType<SolidColorBrush>(textBlock.Foreground).Color;

        Assert.Equal(AvaloniaColors.Blue, foreground);
    }

    [Fact]
    public void SetClass_Applies_Rgb_Function_Color_To_BorderBrush()
    {
        var border = new Border();

        Tw.SetClass(border, "border-[rgb(0,255,0)]");

        border.ApplyStyling();

        var borderBrush = Assert.IsType<SolidColorBrush>(border.BorderBrush).Color;

        Assert.Equal(AvaloniaColors.Lime, borderBrush);
    }

    [Fact]
    public void SetClass_Applies_Opacity_Modifier_On_Function_Color()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-[rgb(255,0,0)]/50");

        border.ApplyStyling();

        var background = Assert.IsType<SolidColorBrush>(border.Background).Color;

        Assert.Equal((byte)128, background.A);
        Assert.Equal(AvaloniaColors.Red.R, background.R);
        Assert.Equal(AvaloniaColors.Red.G, background.G);
        Assert.Equal(AvaloniaColors.Red.B, background.B);
    }

    [Fact]
    public void SetClass_Rejects_CustomProperty_Shorthand_When_Function_Colors_Are_Reachable()
    {
        var border = new Border();

        // bg-(--my-color) must stay rejected even though bg-[rgb(...)] is now reachable.
        Tw.SetClass(border, "bg-(--my-color)");

        Assert.Null(border.Background);
    }

    [Fact]
    public void SetClass_Ignores_Function_Color_With_Internal_Whitespace()
    {
        var border = new Border();

        // ApplyUtilities splits the class list on whitespace, so a space inside the function
        // call breaks the token apart before it ever reaches the color parser.
        Tw.SetClass(border, "bg-[rgb(255, 0, 0)]");

        border.ApplyStyling();

        Assert.Null(border.Background);
    }

    [Theory]
    [InlineData("[rgb(255_0_0)]", "#ffff0000")]
    [InlineData("[rgb(255_0_0_/_0.5)]", "#80ff0000")]
    [InlineData("[rgb(255_0_0/50%)]", "#80ff0000")]
    [InlineData("[rgb(255_0_0)]/50", "#80ff0000")]
    [InlineData("[rgb(255_0_0_/_0.2)]/50", "#1aff0000")]
    [InlineData("[rgb(255,_0,_0)]", "#ffff0000")]
    [InlineData("[hsl(0_100%_50%)]", "#ffff0000")]
    [InlineData("[oklch(0%_0_0)]", "#ff000000")]
    [InlineData("[oklch(0.6_0.2_30)]", "#ffde3e2d")]
    [InlineData("[oklch(0%_0_0/50%)]/[0.2]", "#1a000000")]
    public void Underscores_Are_Spaces_In_A_Color(string color, string expected)
    {
        var border = new Border();
        var textBlock = new TextBlock();

        Tw.SetClass(border, $"bg-{color} border-{color}");
        Tw.SetClass(textBlock, $"text-{color}");

        foreach (var brush in new[] { border.Background, border.BorderBrush, textBlock.Foreground })
        {
            Assert.Equal(Color.Parse(expected), Assert.IsType<SolidColorBrush>(brush).Color);
        }
    }

    [Theory]
    [InlineData("transparent/50", "#00ffffff")]
    [InlineData("[transparent]/50", "#00000000")]
    [InlineData("[#ff000080]/50", "#40ff0000")]
    [InlineData("[#ff000080]/100", "#80ff0000")]
    [InlineData("red-500/50", "#80fb2c36")]
    public void An_Opacity_Modifier_Multiplies_The_Alpha_Of_The_Color(string color, string expected)
    {
        var border = new Border();
        var textBlock = new TextBlock();

        Tw.SetClass(border, $"bg-{color} border-{color} ring-2 ring-{color}");
        Tw.SetClass(textBlock, $"text-{color}");

        foreach (var brush in new[] { border.Background, border.BorderBrush, textBlock.Foreground })
        {
            Assert.Equal(Color.Parse(expected), Assert.IsType<SolidColorBrush>(brush).Color);
        }

        Assert.Equal(Color.Parse(expected), border.BoxShadow[0].Color);

        Tw.SetClass(border, $"bg-linear-to-r/srgb from-{color} to-{color} shadow-lg shadow-{color}");
        Assert.All(Assert.IsType<LinearGradientBrush>(border.Background).GradientStops, stop => Assert.Equal(Color.Parse(expected), stop.Color));
        Assert.Equal(Color.Parse(expected), border.BoxShadow[0].Color);
    }
}
