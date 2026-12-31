using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace TwClass.Tests.Typography;

/// <summary>
/// Arbitrary font families, relative font sizes, font widths in percent and negative text metrics.
/// </summary>
public class TwTypographyValueTests
{
    private static TextBlock TextWith(string classes)
    {
        var text = new TextBlock();
        Tw.SetClass(text, classes);
        return text;
    }

    [Theory]
    [InlineData("font-[Open_Sans]", "Open Sans")]
    [InlineData("font-['Open_Sans']", "Open Sans")]
    [InlineData("font-[\"Open_Sans\",Arial]", "Open Sans", "Arial")]
    [InlineData("font-[My\\_Font]", "My_Font")]
    [InlineData("font-['Source_Sans_3',Arial]", "Source Sans 3", "Arial")]
    [InlineData("font-['3D']", "3D")]
    [InlineData("font-[-apple-system,Schriftgröße]", "-apple-system", "Schriftgröße")]
    [InlineData("font-[family-name:Open_Sans]", "Open Sans")]
    [InlineData("font-[Arial] font-[600]", "Arial")]
    public void Arbitrary_Font_Family(string classes, params string[] expected) =>
        Assert.Equal(expected, TextWith(classes).FontFamily.FamilyNames);

    [Theory]
    [InlineData("font-[monospace]", "font-mono")]
    [InlineData("font-[ui-serif]", "font-serif")]
    [InlineData("font-[sans-serif]", "font-sans")]
    public void Generic_Families_Are_The_Stacks_Of_The_Theme(string classes, string named) =>
        Assert.Equal(TextWith(named).FontFamily, TextWith(classes).FontFamily);

    [Fact]
    public void A_Font_File_Of_The_Application_Is_A_Family()
    {
        var family = TextWith("font-[avares://app/Assets/My\\_Fonts#Nunito_Sans]").FontFamily;

        Assert.Equal("Nunito Sans", family.Name);
        Assert.Equal("avares://app/Assets/My_Fonts", family.Key?.Source.ToString());
    }

    [Theory]
    [InlineData("font-[2xl]")]
    [InlineData("font-[Arial,3D]")]
    [InlineData("font-[Source_Sans_3]")]
    [InlineData("font-[10px]")]
    [InlineData("font-[-5]")]
    [InlineData("font-[Arial/2]")]
    [InlineData("font-['Arial]")]
    [InlineData("font-['Arial'_Bold]")]
    [InlineData("font-[]")]
    [InlineData("font-[,]")]
    [InlineData("font-['']")]
    [InlineData("font-[var(--x,Arial)]")]
    [InlineData("font-[/Assets/Fonts#Nunito]")]
    [InlineData("font-[my/fonts#Nunito]")]
    [InlineData("font-[Arial,my/fonts#Nunito]")]
    [InlineData("font-[avares://]")]
    [InlineData("font-[avares://app/Assets]")]
    [InlineData("font-[avares://#Nunito]")]
    [InlineData("font-[Open_Sans")]
    public void Malformed_Font_Family_Is_Ignored(string classes) =>
        Assert.Equal(FontFamily.Default, TextWith(classes).FontFamily);

    [Fact]
    public void Font_Size_In_Percent_Follows_The_Parent()
    {
        var text = TextWith("text-[120%]");
        var parent = new StackPanel { Children = { text } };
        TextElement.SetFontSize(parent, 20);
        Assert.Equal(24, text.FontSize, 6);

        Tw.SetClass(parent, "text-base");
        TextElement.SetFontSize(parent, 10);
        Assert.Equal(12, text.FontSize, 6);
    }

    [Fact]
    public void Font_Sizes_In_Percent_Multiply()
    {
        var inner = TextWith("text-[50%]");
        var outer = new Button { Content = inner };
        Tw.SetClass(outer, "text-[200%]");
        TextElement.SetFontSize(new StackPanel { Children = { outer } }, 20);

        Assert.Equal(40, outer.FontSize, 6);
    }

    [Theory]
    [InlineData("text-[50%]/6", 24)]
    [InlineData("text-[50%]/[1.5]", 15)]
    [InlineData("text-[50%] leading-[2]", 20)]
    [InlineData("text-xl text-[50%]", 14)]
    [InlineData("text-xl text-[0.5em]", 14)]
    public void Font_Size_In_Percent_With_A_Line_Height(string classes, double lineHeight)
    {
        var text = TextWith(classes);
        TextElement.SetFontSize(new StackPanel { Children = { text } }, 20);

        Assert.Equal(10, text.FontSize, 6);
        Assert.Equal(lineHeight, text.LineHeight, 6);
    }

    [Fact]
    public void Another_Size_Replaces_The_Percentage()
    {
        var text = TextWith("text-[50%] text-[60px]");
        TextElement.SetFontSize(new StackPanel { Children = { text } }, 40);

        Assert.Equal(60, text.FontSize);
    }

    [Fact]
    public void A_Negative_Percentage_Is_Ignored() =>
        Assert.Equal(new TextBlock().FontSize, TextWith("text-[-50%]").FontSize);

    [Theory]
    [InlineData("font-stretch-50%", FontStretch.UltraCondensed)]
    [InlineData("font-stretch-75%", FontStretch.Condensed)]
    [InlineData("font-stretch-125%", FontStretch.Expanded)]
    [InlineData("font-stretch-150%", FontStretch.ExtraExpanded)]
    [InlineData("font-stretch-200%", FontStretch.UltraExpanded)]
    [InlineData("font-stretch-50% font-stretch-100%", FontStretch.Normal)]
    [InlineData("font-stretch-[62.5%]", FontStretch.ExtraCondensed)]
    [InlineData("font-stretch-[87.5%]", FontStretch.SemiCondensed)]
    [InlineData("font-stretch-[112.5%]", FontStretch.SemiExpanded)]
    [InlineData("font-stretch-90%", FontStretch.SemiCondensed)]
    [InlineData("font-stretch-[66.66%]", FontStretch.ExtraCondensed)]
    [InlineData("font-stretch-105%", FontStretch.SemiExpanded)]
    [InlineData("font-stretch-[30%]", FontStretch.UltraCondensed)]
    [InlineData("font-stretch-[300%]", FontStretch.UltraExpanded)]
    public void Font_Stretch_In_Percent(string classes, FontStretch expected) =>
        Assert.Equal(expected, TextWith(classes).FontStretch);

    [Theory]
    [InlineData("font-stretch-62.5%")]
    [InlineData("font-stretch-050%")]
    [InlineData("font-stretch-49%")]
    [InlineData("font-stretch-201%")]
    [InlineData("font-stretch-50")]
    [InlineData("font-stretch-[50]")]
    [InlineData("font-stretch-[-50%]")]
    public void A_Width_Without_A_Name_Is_Ignored(string classes) =>
        Assert.Equal(FontStretch.Normal, TextWith(classes).FontStretch);

    [Theory]
    [InlineData("-tracking-[2px]", -2)]
    [InlineData("text-[20px] -tracking-wide", -0.5)]
    [InlineData("text-[20px] -tracking-tight", 0.5)]
    [InlineData("-tracking-[-2px]", 0)]
    [InlineData("-tracking-nope", 0)]
    public void Negative_Letter_Spacing(string classes, double expected) =>
        Assert.Equal(expected, TextWith(classes).LetterSpacing, 6);

    [Theory]
    [InlineData("-underline-offset-2", -2)]
    [InlineData("-underline-offset-[3px]", -3)]
    [InlineData("underline-offset-[-3px]", -3)]
    [InlineData("-underline-offset-4 underline-offset-[-1px]", -1)]
    public void Negative_Underline_Offset(string classes, double expected) =>
        // Half of the line is above the place that Avalonia is given.
        Assert.Equal(expected + 1, Assert.Single(TextWith("underline decoration-2 " + classes).TextDecorations!).StrokeOffset);

    [Theory]
    [InlineData("-underline-offset-auto")]
    [InlineData("-underline-offset-[-3px]")]
    [InlineData("-decoration-2")]
    [InlineData("decoration-[-2px]")]
    public void Malformed_Negative_Decorations_Are_Ignored(string classes)
    {
        var expected = Assert.Single(TextWith("underline").TextDecorations!);
        var actual = Assert.Single(TextWith("underline " + classes).TextDecorations!);

        Assert.Equal(expected.StrokeOffset, actual.StrokeOffset);
        Assert.Equal(expected.StrokeThickness, actual.StrokeThickness);
    }
}
