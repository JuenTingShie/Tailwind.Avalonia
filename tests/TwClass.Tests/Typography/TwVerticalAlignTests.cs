using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace TwClass.Tests.Typography;

public class TwVerticalAlignTests
{
    [Theory]
    [InlineData("align-baseline", BaselineAlignment.Baseline)]
    [InlineData("align-middle", BaselineAlignment.Center)]
    [InlineData("align-bottom", BaselineAlignment.Bottom)]
    [InlineData("align-text-bottom", BaselineAlignment.TextBottom)]
    [InlineData("align-sub", BaselineAlignment.Subscript)]
    [InlineData("align-super", BaselineAlignment.Superscript)]
    public void SetClass_Applies_Baseline_Alignment(string className, BaselineAlignment expected)
    {
        var run = new Run { BaselineAlignment = expected == BaselineAlignment.Baseline ? BaselineAlignment.Top : BaselineAlignment.Baseline };

        Tw.SetClass(run, className);

        Assert.Equal(expected, run.BaselineAlignment);
    }

    [Fact]
    public void SetClass_Uses_One_Align_Class()
    {
        var run = new Run();

        Tw.SetClass(run, "align-super align-sub");

        Assert.Equal(BaselineAlignment.Superscript, run.BaselineAlignment);
    }

    [Fact]
    public void SetClass_Clears_Baseline_Alignment_When_Class_Removed()
    {
        var run = new Run();

        Tw.SetClass(run, "align-super");
        Tw.SetClass(run, null);

        Assert.False(run.IsSet(Inline.BaselineAlignmentProperty));
    }

    [Fact]
    public void SetClass_Leaves_The_Vertical_Alignment_Of_A_Control_Alone()
    {
        var textBlock = new TextBlock();

        Tw.SetClass(textBlock, "align-middle");

        Assert.False(textBlock.IsSet(TextBlock.VerticalAlignmentProperty));
    }
}
