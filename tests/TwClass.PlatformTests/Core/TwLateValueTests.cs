using Avalonia.Controls;
using Avalonia.Layout;

namespace TwClass.PlatformTests.Core;

/// <summary>
/// Classes that depend on another property of the element, which changes while the element is in a window.
/// </summary>
public class TwLateValueTests
{
    [Fact]
    public void Text_Metrics_Follow_The_Font_Size_Of_The_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "Text" };
        Tw.SetClass(text, "leading-[1.5] tracking-wide");
        var window = LayoutWindow.Show(new StackPanel { Children = { text } });

        window.FontSize = 48;
        LayoutWindow.Settle(window);

        Assert.Equal((72, 72), (text.LineHeight, text.Bounds.Height));
        Assert.Equal(1.2, text.LetterSpacing, 3);
        window.Close();
    });

    [Fact]
    public void Spacing_Moves_The_Children_When_The_Orientation_Changes() => HeadlessPlatformFixture.Run(() =>
    {
        var second = new Border { Width = 20, Height = 20 };
        var panel = new StackPanel { Children = { new Border { Width = 20, Height = 20 }, second } };
        Tw.SetClass(panel, "gap-x-4 gap-y-2");
        var window = LayoutWindow.Show(panel);
        Assert.Equal(28, second.Bounds.Y);

        panel.Orientation = Orientation.Horizontal;
        LayoutWindow.Settle(window);

        Assert.Equal(36, second.Bounds.X);
        window.Close();
    });

    [Fact]
    public void Line_Height_Arrives_After_An_Animated_Font_Size() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "Text" };
        Tw.SetClass(text, "leading-[1.5] transition-[font-size] duration-100 hover:text-[40px]");
        var (window, clock) = LayoutWindow.ShowWithClock(new StackPanel { Children = { text } });
        window.FontSize = 20;
        clock.Advance(100);
        Assert.Equal((20, 30), (text.FontSize, text.LineHeight));

        ((IPseudoClasses)text.Classes).Set(":pointerover", true);
        clock.Advance(100);
        Assert.Equal((40, 60), (text.FontSize, text.LineHeight));

        // The font size of the element is still on its way back when the class is gone.
        ((IPseudoClasses)text.Classes).Set(":pointerover", false);
        clock.Advance(100);
        Assert.Equal((20, 30), (text.FontSize, text.LineHeight));

        var changes = 0;
        text.PropertyChanged += (_, _) => changes++;
        clock.Advance(100);
        LayoutWindow.Settle(window);
        Assert.Equal(0, changes);
        window.Close();
    });
}
