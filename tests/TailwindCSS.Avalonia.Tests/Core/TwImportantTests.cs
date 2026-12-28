using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Core;

public class TwImportantTests
{
    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static void Set(Control control, string pseudoClass) => ((IPseudoClasses)control.Classes).Set(pseudoClass, true);

    [Theory]
    [InlineData("p-4! p-8")]
    [InlineData("p-8 p-4!")]
    [InlineData("p-4! pt-8 px-2")]
    [InlineData("p-2! p-4!")]
    [InlineData("p-[16px]! p-8")]
    public void Important_Class_Wins_Wherever_It_Is_Written(string classes) =>
        Assert.Equal(new Thickness(16), With<Border>(classes).Padding);

    [Fact]
    public void Important_Class_Only_Overrides_What_It_Sets() =>
        Assert.Equal(new Thickness(4, 32, 4, 4), With<Border>("pt-8! p-1").Padding);

    [Fact]
    public void Important_Class_Wins_Over_A_Variant()
    {
        var border = With<Border>("p-4! hover:p-8 hover:opacity-50");
        Set(border, ":pointerover");
        Assert.Equal(new Thickness(16), border.Padding);
        Assert.Equal(0.5, border.Opacity);
    }

    [Fact]
    public void Variants_Order_Important_Classes_Among_Themselves()
    {
        var border = With<Border>("hover:p-8! p-4! disabled:p-2");
        Assert.Equal(new Thickness(16), border.Padding);
        Set(border, ":pointerover");
        Set(border, ":disabled");
        Assert.Equal(new Thickness(32), border.Padding);
    }

    [Fact]
    public void Important_Works_On_Pseudo_Element_Colors()
    {
        var box = With<TextBox>("placeholder:text-black! placeholder:text-white");
        Assert.Equal(Brushes.Black.Color, Assert.IsAssignableFrom<ISolidColorBrush>(box.PlaceholderForeground).Color);
    }
}
