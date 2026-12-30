using Avalonia.Controls;
using Avalonia.Media;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TwClass.Tests.Core;

/// <summary>
/// Classes that the documentation of Tailwind CSS v4.3 does not have must be rejected, and those it has instead must
/// work. They are names from before v4, which Tailwind itself still accepts so that older pages keep working, and
/// names that Tailwind never had.
/// </summary>
public class TwV4AlignmentTests
{
    [Theory]
    [InlineData("rounded")]
    [InlineData("blur")]
    [InlineData("drop-shadow")]
    [InlineData("shadow-inner")]
    [InlineData("bg-gradient-to-r")]
    [InlineData("psv-4")]
    [InlineData("pev-4")]
    [InlineData("msv-4")]
    [InlineData("mev-4")]
    [InlineData("pressed:bg-red-500")]
    [InlineData("selection-sky-500")]
    [InlineData("placeholder-slate-400")]
    public void Non_V4_Classes_Are_Ignored(string className)
    {
        var border = new Border();
        var textBlock = new TextBlock();
        var textBox = new TextBox();

        Tw.SetClass(border, className);
        Tw.SetClass(textBlock, className);
        Tw.SetClass(textBox, className);

        Assert.Equal(default, border.CornerRadius);
        Assert.Null(border.Effect);
        Assert.Null(border.Background);
        Assert.Equal(default, border.Padding);
        Assert.Equal(default, border.Margin);
        Assert.True(double.IsNaN(textBlock.LineHeight));
        Assert.Empty(border.Styles);
    }

    [Fact]
    public void Active_Variant_Targets_Pressed_State()
    {
        var button = new Button();
        Tw.SetClass(button, "bg-sky-500 active:bg-sky-700");
        ((IPseudoClasses)button.Classes).Set(":pressed", true);
        Assert.Equal(Color.Parse("#0069a8"), ((ISolidColorBrush)button.Background!).Color);
    }

    [Fact]
    public void Selection_Variant_Sets_Selection_Brushes()
    {
        var textBox = new TextBox();
        Tw.SetClass(textBox, "selection:bg-sky-500 selection:text-white");
        Assert.Equal(Color.Parse("#00a6f4"), ((ISolidColorBrush)textBox.SelectionBrush!).Color);
        Assert.Equal(AvaloniaColors.White, ((ISolidColorBrush)textBox.SelectionForegroundBrush!).Color);
    }

    [Fact]
    public void Placeholder_Variant_Sets_Placeholder_Foreground()
    {
        var textBox = new TextBox();
        Tw.SetClass(textBox, "placeholder:text-rose-400");
        Assert.NotNull(textBox.PlaceholderForeground);
    }

    [Theory]
    [InlineData("placeholder:bg-rose-400")]
    [InlineData("selection:border-sky-500")]
    public void Pseudo_Element_Variants_Reject_Other_Utilities(string className)
    {
        var textBox = new TextBox();
        Tw.SetClass(textBox, className);
        Assert.Null(textBox.PlaceholderForeground);
        Assert.Null(textBox.SelectionBrush);
    }
}
