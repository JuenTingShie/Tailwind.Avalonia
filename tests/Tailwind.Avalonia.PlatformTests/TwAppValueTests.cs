using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// A value that the application set on the element itself is there again when the class for the same property is gone.
/// </summary>
public class TwAppValueTests
{
    [Theory]
    [InlineData("bg-red-500")]
    [InlineData("bg-red-500 rounded-lg", "bg-blue-500", "bg-linear-to-r from-red-500 to-blue-500")]
    [InlineData("sm:bg-red-500", "bg-red-500", "sm:bg-red-500")]
    [InlineData("bg-red-500", "bg-red-500 hover:bg-blue-500", "bg-green-500", "", "bg-red-500")]
    public void Comes_Back(params string[] classes) => HeadlessPlatformFixture.Run(() =>
    {
        var box = new Border { Background = Brushes.Lime };
        var panel = new StackPanel { Children = { box } };
        var window = LayoutWindow.Show(panel);

        foreach (var list in classes)
        {
            Tw.SetClass(box, list);
            LayoutWindow.Settle(window);
        }

        panel.Children.Remove(box);
        panel.Children.Add(box);
        Tw.SetClass(box, null);
        Assert.Equal(Brushes.Lime, box.Background);

        box.ClearValue(Border.BackgroundProperty);
        Assert.Null(box.Background);
        window.Close();
    });

    [Fact]
    public void Every_Kind_Of_Value_Comes_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Width = 70, Opacity = 0.7, Margin = new Thickness(7), FontSize = 17, HorizontalAlignment = HorizontalAlignment.Right, IsVisible = false };
        Tw.SetClass(text, "w-40 opacity-50 m-4 text-xl self-center block");
        Assert.Equal((160, 0.5, new Thickness(16), 20), (text.Width, text.Opacity, text.Margin, text.FontSize));

        Tw.SetClass(text, null);
        Assert.Equal((70, 0.7, new Thickness(7), 17), (text.Width, text.Opacity, text.Margin, text.FontSize));
        Assert.Equal((HorizontalAlignment.Right, false), (text.HorizontalAlignment, text.IsVisible));
    });

    [Fact]
    public void A_Drawn_Border_Gives_The_Brush_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var box = new Border { BorderBrush = Brushes.Lime };

        foreach (var classes in new[] { "border-2 border-red-500", "border-2 border-dashed", "border-2 border-l-red-500", null })
        {
            Tw.SetClass(box, classes);
        }

        Assert.Equal(Brushes.Lime, box.BorderBrush);
    });

    [Fact]
    public void A_Value_Set_After_The_Class_Stays() => HeadlessPlatformFixture.Run(() =>
    {
        var box = new Border { Background = Brushes.Lime };
        Tw.SetClass(box, "bg-red-500");
        box.Background = Brushes.Blue;
        Tw.SetClass(box, null);
        Assert.Equal(Brushes.Blue, box.Background);

        Tw.SetClass(box, "bg-red-500");
        box.Background = Brushes.Teal;
        Tw.SetClass(box, "bg-green-500");
        Tw.SetClass(box, null);
        Assert.Equal(Brushes.Teal, box.Background);

        Tw.SetClass(box, "bg-red-500");
        box.ClearValue(Border.BackgroundProperty);
        Tw.SetClass(box, null);
        Assert.Null(box.Background);
    });

    [Theory]
    [InlineData(BindingMode.OneWay)]
    [InlineData(BindingMode.TwoWay)]
    public void A_Binding_Goes_On(BindingMode mode) => HeadlessPlatformFixture.Run(() =>
    {
        var source = new Border { Width = 70 };
        var box = new Border();
        box.Bind(Layoutable.WidthProperty, new Binding(nameof(Border.Width)) { Source = source, Mode = mode });
        Tw.SetClass(box, "w-40");
        Assert.Equal(160, box.Width);

        Tw.SetClass(box, null);
        Assert.Equal((70, 70), (box.Width, source.Width));

        source.Width = 80;
        Assert.Equal(80, box.Width);
        Tw.SetClass(box, "w-40");
        source.Width = 90;
        Tw.SetClass(box, null);
        Assert.Equal(90, box.Width);
    });

    // While a transition runs, Avalonia does not tell which value is under it.
    [Fact]
    public void Comes_Back_When_The_Class_Changes_During_A_Transition() => HeadlessPlatformFixture.Run(() =>
    {
        var box = new Border { Opacity = 0.7 };
        Tw.SetClass(box, "transition-opacity duration-1000");
        var window = LayoutWindow.Show(box);

        for (var i = 0; i < 3; i++)
        {
            Tw.SetClass(box, "transition-opacity duration-1000 opacity-20");
            Tw.SetClass(box, "transition-opacity duration-1000");
        }

        Assert.Equal(0.7, box.GetBaseValue(Visual.OpacityProperty).Value);
        Tw.SetClass(box, null);
        Assert.Equal(0.7, box.GetBaseValue(Visual.OpacityProperty).Value);
        window.Close();
    });

    [Fact]
    public void Transitions_Of_The_Application_Come_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var own = new global::Avalonia.Animation.Transitions();
        var box = new Border { Transitions = own };
        Tw.SetClass(box, "transition-opacity");
        Assert.NotSame(own, box.Transitions);
        Tw.SetClass(box, null);
        Assert.Same(own, box.Transitions);
    });
}
