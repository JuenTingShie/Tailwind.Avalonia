using Avalonia.Controls;
using Avalonia.Layout;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// Classes that depend on another property of the element, which changes while the element is in a window.
/// </summary>
public class TwLateValueTests
{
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
}
