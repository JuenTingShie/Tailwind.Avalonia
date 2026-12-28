using Avalonia.Controls;
using Avalonia.Media;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TailwindCSS.Avalonia.Tests.Backgrounds;

public class TwGradientColorKeywordTests
{
    private static Color FirstColor(Border border) =>
        Assert.IsType<LinearGradientBrush>(border.Background).GradientStops[0].Color;

    [Theory]
    [InlineData("text-[#ff0000] bg-linear-to-r from-current", "#ff0000")]
    [InlineData("text-[#ff0000] bg-linear-to-r from-current/50", "#80ff0000")]
    [InlineData("text-[#ff0000] bg-linear-to-l to-current", null)]
    public void Current_Is_The_Text_Color(string classes, string? color)
    {
        var button = new Button();
        Tw.SetClass(button, classes);
        var stops = Assert.IsType<LinearGradientBrush>(button.Background).GradientStops;

        Assert.Equal(Color.Parse(color ?? "#ff0000"), stops[color is null ? ^1 : 0].Color);
    }

    [Fact]
    public void Current_Follows_The_Text_Color()
    {
        var button = new Button { Foreground = Brushes.Red };
        Tw.SetClass(button, "bg-linear-to-r from-current");
        button.Foreground = Brushes.Blue;

        Assert.Equal(AvaloniaColors.Blue, Assert.IsType<LinearGradientBrush>(button.Background).GradientStops[0].Color);
    }

    [Fact]
    public void Inherit_Is_The_Same_Stop_Of_The_Parent()
    {
        var child = new Border();
        var parent = new Border { Child = child };
        Tw.SetClass(parent, "from-[#ff0000] to-[#0000ff]");
        Tw.SetClass(child, "bg-linear-to-r from-inherit to-inherit");

        Assert.Equal(AvaloniaColors.Red, FirstColor(child));
        Assert.Equal(AvaloniaColors.Blue, ((LinearGradientBrush)child.Background!).GradientStops[^1].Color);

        Tw.SetClass(parent, "from-[#00ff00] to-[#0000ff]");

        Assert.Equal(AvaloniaColors.Lime, FirstColor(child));
    }

    [Fact]
    public void Inherit_Without_A_Color_On_The_Parent_Is_Transparent()
    {
        var child = new Border();
        _ = new Border { Child = child };
        Tw.SetClass(child, "bg-linear-to-r from-inherit to-[#0000ff]");

        Assert.Equal(0, FirstColor(child).A);
    }
}
