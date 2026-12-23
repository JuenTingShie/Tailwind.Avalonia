using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Logging;
using Avalonia.Media;
using Tailwind.Avalonia.Colors;

namespace Tailwind.Avalonia.Tests;

public class TwDivideTests
{
    private static StackPanel PanelOf(int count, string classes)
    {
        var panel = new StackPanel();

        for (var i = 0; i < count; i++)
        {
            panel.Children.Add(new Border());
        }

        Tw.SetClass(panel, classes);
        return panel;
    }

    private static Border Child(Panel panel, int index) => (Border)panel.Children[index];

    private static Thickness[] Widths(Panel panel) =>
        panel.Children.Cast<Border>().Select(static child => child.BorderThickness).ToArray();

    private static Color? ColorOf(Border border) => (border.BorderBrush as ISolidColorBrush)?.Color;

    private static Color Palette(string name)
    {
        Assert.True(TailwindColorPalette.TryGetColor(name, out var color));
        return color;
    }

    [Theory]
    [InlineData("divide-x", 0, 0, 1, 0)]
    [InlineData("divide-x-4", 0, 0, 4, 0)]
    [InlineData("divide-x-3", 0, 0, 3, 0)]
    [InlineData("divide-x-[5px]", 0, 0, 5, 0)]
    [InlineData("divide-x-0", 0, 0, 0, 0)]
    [InlineData("divide-y", 0, 0, 0, 1)]
    [InlineData("divide-y-4", 0, 0, 0, 4)]
    [InlineData("divide-y-[0.5rem]", 0, 0, 0, 8)]
    [InlineData("divide-x-2 divide-y-4", 0, 0, 2, 4)]
    [InlineData("divide-x-2 divide-x-8", 0, 0, 8, 0)]
    [InlineData("divide-x-4 divide-x-reverse", 4, 0, 0, 0)]
    [InlineData("divide-x-reverse divide-x-4", 4, 0, 0, 0)]
    [InlineData("divide-y divide-y-reverse", 0, 1, 0, 0)]
    [InlineData("divide-x divide-y divide-y-reverse", 0, 1, 1, 0)]
    [InlineData("divide-x-reverse", 0, 0, 0, 0)]
    public void Divide_Puts_A_Border_On_Every_Child_But_The_Last(string classes, double left, double top, double right, double bottom)
    {
        var expected = new Thickness(left, top, right, bottom);

        Assert.Equal([expected, expected, default], Widths(PanelOf(3, classes)));
    }

    [Theory]
    [InlineData("divide-x--1")]
    [InlineData("divide-x-[-1px]")]
    [InlineData("-divide-x-2")]
    [InlineData("divide-x-1.5")]
    [InlineData("divide-x-(length:--w)")]
    [InlineData("divide-2")]
    [InlineData("divide-nope")]
    [InlineData("divide-dashed")]
    [InlineData("divide-inherit")]
    public void Unsupported_Values_Are_Ignored(string classes) =>
        Assert.Equal([default, default], Widths(PanelOf(2, classes)));

    [Theory]
    [InlineData("divide-y divide-red-500", "#fffb2c36")]
    [InlineData("divide-red-500 divide-y", "#fffb2c36")]
    [InlineData("divide-y divide-[#ff0080]", "#ffff0080")]
    [InlineData("divide-y divide-[#ff0080]/50", "#80ff0080")]
    [InlineData("divide-y divide-transparent", "#00ffffff")]
    public void Divide_Color_Colors_The_Divider(string classes, string color)
    {
        var panel = PanelOf(2, classes);

        Assert.Equal(Color.Parse(color), ColorOf(Child(panel, 0)));
        Assert.Null(Child(panel, 1).BorderBrush);
    }

    [Theory]
    [InlineData("divide-y")]
    [InlineData("divide-y divide-current")]
    public void Divider_Follows_The_Text_Color_Of_The_Child(string classes)
    {
        var panel = PanelOf(2, classes);
        TextElement.SetForeground(panel, Brushes.Green);

        Assert.Equal(global::Avalonia.Media.Colors.Green, ColorOf(Child(panel, 0)));

        Tw.SetClass(Child(panel, 0), "bg-white");
        TextElement.SetForeground(Child(panel, 0), Brushes.Blue);

        Assert.Equal(global::Avalonia.Media.Colors.Blue, ColorOf(Child(panel, 0)));
    }

    [Fact]
    public void Divide_Current_Takes_An_Opacity()
    {
        var panel = PanelOf(2, "divide-y divide-current/50");
        TextElement.SetForeground(panel, Brushes.Blue);

        var brush = Assert.IsType<ISolidColorBrush>(Child(panel, 0).BorderBrush, exactMatch: false);
        Assert.Equal(Color.Parse("#800000ff"), brush.Color);
    }

    [Fact]
    public void Divide_Color_Alone_Also_Colors_The_Border_A_Child_Has()
    {
        var panel = PanelOf(2, "divide-red-500");
        Child(panel, 0).BorderThickness = new Thickness(2);

        Assert.Equal(new Thickness(2), Child(panel, 0).BorderThickness);
        Assert.Equal(Palette("red-500"), ColorOf(Child(panel, 0)));
    }

    [Fact]
    public void Dividers_Follow_Added_Moved_And_Removed_Children()
    {
        var line = new Thickness(0, 0, 0, 1);
        var panel = PanelOf(2, "divide-y divide-red-500");
        var (first, last) = (Child(panel, 0), Child(panel, 1));

        var added = new Border();
        panel.Children.Add(added);
        Assert.Equal([line, line, default], Widths(panel));

        panel.Children.Move(2, 0);
        Assert.Equal([line, line, default], Widths(panel));
        Assert.Same(added, panel.Children[0]);

        panel.Children.Remove(last);
        Assert.Equal([line, default], Widths(panel));

        panel.Children.Remove(added);
        Assert.Equal(default, added.BorderThickness);
        Assert.Null(added.BorderBrush);

        panel.Children.Clear();
        Assert.Equal(default, first.BorderThickness);
    }

    // CSS :last-child also counts elements that are not displayed.
    [Fact]
    public void A_Hidden_Last_Child_Still_Counts()
    {
        var panel = PanelOf(2, "divide-y");
        Tw.SetClass(Child(panel, 1), "hidden");

        Assert.Equal(new Thickness(0, 0, 0, 1), Child(panel, 0).BorderThickness);
    }

    [Fact]
    public void Removing_The_Class_Restores_The_Children()
    {
        var panel = PanelOf(2, "divide-y divide-red-500");
        Tw.SetClass(panel, "");

        Assert.Equal(default, Child(panel, 0).BorderThickness);
        Assert.Null(Child(panel, 0).BorderBrush);

        panel.Children.Add(new Border());
        Assert.Equal(default, Child(panel, 1).BorderThickness);
    }

    [Fact]
    public void Values_Set_On_A_Child_Win_And_Survive()
    {
        var child = new Border { BorderThickness = new Thickness(3), BorderBrush = Brushes.Lime };
        var panel = new StackPanel { Children = { child, new Border() } };

        Tw.SetClass(panel, "divide-y divide-red-500");
        Assert.Equal(new Thickness(3), child.BorderThickness);
        Assert.Same(Brushes.Lime, child.BorderBrush);

        Tw.SetClass(panel, null);
        Assert.Equal(new Thickness(3), child.BorderThickness);
    }

    [Theory]
    [InlineData("border-t-2", 0, 2, 0, 1)]
    [InlineData("border-b-4", 0, 0, 0, 4)]
    [InlineData("border-0", 0, 0, 0, 0)]
    public void Border_Classes_Of_A_Child_Win_Per_Side(string childClasses, double left, double top, double right, double bottom)
    {
        var expected = new Thickness(left, top, right, bottom);

        var before = new StackPanel { Children = { new Border(), new Border() } };
        Tw.SetClass(before.Children[0], childClasses);
        Tw.SetClass(before, "divide-y");
        Assert.Equal(expected, Child(before, 0).BorderThickness);

        var after = PanelOf(2, "divide-y");
        Tw.SetClass(after.Children[0], childClasses);
        Assert.Equal(expected, Child(after, 0).BorderThickness);
    }

    [Fact]
    public void A_Child_Loses_Only_The_Divider_When_It_Becomes_The_Last()
    {
        var panel = PanelOf(2, "divide-y");
        var child = Child(panel, 0);
        Tw.SetClass(child, "border-t-2 border-blue-500");

        panel.Children.RemoveAt(1);

        Assert.Equal(new Thickness(0, 2, 0, 0), child.BorderThickness);
        Assert.Equal(Palette("blue-500"), ColorOf(child));
    }

    [Fact]
    public void Works_In_Variants_Of_The_Panel_And_Of_A_Child()
    {
        var panel = PanelOf(2, "divide-y divide-red-500 disabled:divide-y-4 disabled:divide-blue-500");
        Tw.SetClass(Child(panel, 0), "disabled:border-t-2");
        Assert.Equal(new Thickness(0, 0, 0, 1), Child(panel, 0).BorderThickness);
        Assert.Equal(Palette("red-500"), ColorOf(Child(panel, 0)));

        // The child is disabled together with the panel.
        panel.IsEnabled = false;
        Assert.Equal(new Thickness(0, 2, 0, 4), Child(panel, 0).BorderThickness);
        Assert.Equal(Palette("blue-500"), ColorOf(Child(panel, 0)));

        panel.IsEnabled = true;
        Assert.Equal(new Thickness(0, 0, 0, 1), Child(panel, 0).BorderThickness);
    }

    [Fact]
    public void A_Child_Without_A_Border_Is_Reported_Once()
    {
        var messages = Capture(() =>
        {
            var panel = new StackPanel { Children = { new TextBlock(), new Border(), new TextBlock() } };
            Tw.SetClass(panel, "divide-y disabled:divide-y-4");
            panel.IsEnabled = false;
            Assert.Equal(new Thickness(0, 0, 0, 4), Child(panel, 1).BorderThickness);
        });

        Assert.Contains(nameof(TextBlock), Assert.Single(messages));
    }

    [Fact]
    public void An_Element_That_Has_No_Children_To_Divide_Is_Reported() =>
        Assert.Contains("divide-*", Assert.Single(Capture(() => Tw.SetClass(new Border(), "divide-y"))));

    private static List<string> Capture(Action action)
    {
        var sink = new ListSink();
        var original = Logger.Sink;
        Logger.Sink = sink;

        try
        {
            action();
        }
        finally
        {
            Logger.Sink = original;
        }

        return sink.Messages;
    }

    private sealed class ListSink : ILogSink
    {
        public List<string> Messages { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => area == "Tailwind.Avalonia";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Messages.Add(messageTemplate);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            Messages.Add(messageTemplate + " " + string.Join(' ', propertyValues));
    }
}
