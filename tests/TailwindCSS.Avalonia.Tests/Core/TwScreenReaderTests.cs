using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Core;

public class TwScreenReaderTests
{
    [Theory]
    [InlineData("sr-only")]
    [InlineData("sr-only p-4 m-2 w-40 h-10 min-w-20 border-4")]
    [InlineData("p-4 m-2 w-40 h-10 min-w-20 border-4 sr-only")]
    public void SrOnly_Takes_No_Space_And_Stays_In_The_Automation_Tree(string classes)
    {
        var label = new Border { Child = new Border { Width = 60, Height = 16 } };
        var panel = new StackPanel { Children = { new Border { Height = 20 }, label, new Border { Height = 20 } } };

        Tw.SetClass(label, classes);
        panel.Measure(Size.Infinity);
        panel.Arrange(new Rect(0, 0, 100, 100));

        Assert.Equal(40, panel.DesiredSize.Height);
        Assert.Equal(20, panel.Children[2].Bounds.Y);
        Assert.Equal(new Size(1, 1), label.Bounds.Size);
        Assert.True(label.IsVisible);
        Assert.True(label.ClipToBounds);
        Assert.Contains(
            ControlAutomationPeer.CreatePeerForElement(label),
            ControlAutomationPeer.CreatePeerForElement(panel).GetChildren());
    }

    [Fact]
    public void SrOnly_Text_Does_Not_Wrap()
    {
        var text = new TextBlock { TextWrapping = TextWrapping.NoWrap };
        Tw.SetClass(text, "sr-only whitespace-normal");

        Assert.Equal(TextWrapping.NoWrap, text.TextWrapping);
        Assert.Equal(default, text.Padding);
    }

    [Fact]
    public void Removing_SrOnly_Restores_The_Element()
    {
        var border = new Border();
        Tw.SetClass(border, "sr-only");
        Tw.SetClass(border, "p-2");

        Assert.True(double.IsNaN(border.Width));
        Assert.Equal(default, border.Margin);
        Assert.Equal(new Thickness(2 * 4), border.Padding);
        Assert.Null(border.Clip);
    }

    [Fact]
    public void NotSrOnly_Undoes_It_While_The_State_Holds()
    {
        var button = new Button();
        Tw.SetClass(button, "sr-only p-4 disabled:not-sr-only disabled:m-2");
        Assert.Equal(1, button.Width);

        button.IsEnabled = false;
        Assert.True(double.IsNaN(button.Width));
        Assert.True(double.IsNaN(button.Height));
        Assert.Null(button.Clip);
        Assert.False(button.ClipToBounds);
        Assert.Equal(0, button.MinWidth);

        // As in Tailwind, not-sr-only also resets the padding and margin of the base, but not those of its own variant.
        Assert.Equal(default, button.Padding);
        Assert.Equal(new Thickness(8), button.Margin);

        button.IsEnabled = true;
        Assert.Equal(1, button.Width);
        Assert.Equal(new Thickness(-1), button.Margin);
        Assert.NotNull(button.Clip);
    }

    // Tailwind sorts sr-only and not-sr-only before padding, margin and size, wherever they are written.
    [Theory]
    [InlineData("not-sr-only p-4 w-40")]
    [InlineData("p-4 w-40 not-sr-only")]
    [InlineData("sr-only p-4 w-40 not-sr-only")]
    [InlineData("disabled:p-4 disabled:w-40 disabled:not-sr-only")]
    public void Other_Classes_Of_The_Same_Variant_Win_Over_NotSrOnly(string classes)
    {
        var border = new Border { IsEnabled = false };
        Tw.SetClass(border, classes);

        Assert.Equal(new Thickness(16), border.Padding);
        Assert.Equal(160, border.Width);
    }

    [Fact]
    public void A_Panel_Without_Padding_Accepts_Both()
    {
        var panel = new StackPanel();
        Tw.SetClass(panel, "sr-only");
        Assert.Equal(1, panel.Width);

        Tw.SetClass(panel, "not-sr-only");
        Assert.True(double.IsNaN(panel.Width));
    }
}
