using Avalonia;
using Avalonia.Controls;
using Avalonia.Logging;

namespace TwClass.Tests.Variants;

/// <summary>
/// The group-* and peer-* variants, which look at the states of another element.
/// </summary>
public class TwGroupAndPeerTests
{
    private const string Hover = ":pointerover";

    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static void Set(StyledElement element, string pseudoClass, bool on = true) =>
        ((IPseudoClasses)element.Classes).Set(pseudoClass, on);

    [Theory]
    [InlineData("checked", ":checked")]
    [InlineData("focus-within", ":focus-within")]
    [InlineData("hover", ":pointerover")]
    [InlineData("focus", ":focus")]
    [InlineData("focus-visible", ":focus-visible")]
    [InlineData("active", ":pressed")]
    [InlineData("disabled", ":disabled")]
    public void State_Of_Another_Element_Applies(string variant, string pseudoClass)
    {
        var grandchild = With<Border>($"w-1 group-{variant}:w-2");
        var group = With<Border>("group");
        var child = new Border();
        group.Child = child;
        child.Child = grandchild;
        var peer = With<Border>("peer");
        var sibling = With<Border>($"w-1 peer-{variant}:w-2");
        _ = new StackPanel { Children = { peer, new Border(), sibling } };

        foreach (var (source, target) in new[] { (group, grandchild), (peer, sibling) })
        {
            Assert.Equal(4, target.Width);
            Set(source, pseudoClass);
            Assert.Equal(8, target.Width);
            Set(source, pseudoClass, false);
            Assert.Equal(4, target.Width);
        }
    }

    [Fact]
    public void Group_Enabled_Is_The_Opposite_Of_Disabled()
    {
        var child = With<Border>("w-1 group-enabled:w-2");
        var group = With<Border>("group");
        group.Child = child;
        Assert.Equal(8, child.Width);
        Set(group, ":disabled");
        Assert.Equal(4, child.Width);
    }

    [Fact]
    public void Group_Position_Follows_Its_Siblings()
    {
        var child = With<Border>("w-1 group-last:w-2 group-odd:h-2");
        var group = With<Border>("group");
        var panel = new StackPanel { Children = { group } };
        group.Child = child;
        Assert.Equal(8, child.Width);
        Assert.Equal(8, child.Height);
        panel.Children.Insert(0, new Border());
        Assert.Equal(8, child.Width);
        Assert.Equal(double.NaN, child.Height);
        panel.Children.Add(new Border());
        Assert.Equal(4, child.Width);
    }

    [Fact]
    public void Named_Variants_Only_Look_At_Their_Own_Group()
    {
        var child = With<Border>("group-hover/outer:w-2 group-hover:h-2");
        var inner = With<Border>("group");
        var outer = With<Border>("group/outer");
        outer.Child = inner;
        inner.Child = child;
        Set(outer, Hover);
        Assert.Equal(8, child.Width);
        Assert.Equal(double.NaN, child.Height);
        Set(outer, Hover, false);
        Set(inner, Hover);
        Assert.Equal(double.NaN, child.Width);
        Assert.Equal(8, child.Height);
    }

    [Fact]
    public void Any_Group_Around_The_Element_Counts()
    {
        var child = With<Border>("group-hover:w-3");
        var inner = With<Border>("group");
        var outer = With<Border>("group");
        outer.Child = inner;
        inner.Child = child;
        Set(outer, Hover);
        Assert.Equal(12, child.Width);
    }

    [Fact]
    public void Element_Is_Not_Its_Own_Group_Or_Peer()
    {
        var border = With<Border>("group peer group-hover:w-2 peer-hover:h-2");
        _ = new StackPanel { Children = { border } };
        Set(border, Hover);
        Assert.Equal(double.NaN, border.Width);
        Assert.Equal(double.NaN, border.Height);
    }

    [Fact]
    public void Peer_Must_Come_First_Among_The_Same_Children()
    {
        var target = With<Border>("w-1 peer-hover:w-2");
        var peer = With<Border>("peer");
        Set(peer, Hover);
        var panel = new StackPanel { Children = { target, peer } };
        Assert.Equal(4, target.Width);
        panel.Children.Move(1, 0);
        Assert.Equal(8, target.Width);
        panel.Children.Remove(peer);
        Assert.Equal(4, target.Width);
        panel.Children.Insert(0, new Border { Child = peer });
        Assert.Equal(4, target.Width);
    }

    [Fact]
    public void Marker_Can_Come_And_Go()
    {
        var child = With<Border>("w-1 group-hover:w-2");
        var group = new Border { Child = new Border { Child = child } };
        var target = With<Border>("w-1 peer-hover/x:w-2");
        var peer = new Border();
        _ = new StackPanel { Children = { peer, target } };
        Set(group, Hover);
        Set(peer, Hover);
        Assert.Equal(4, child.Width);
        Assert.Equal(4, target.Width);
        Tw.SetClass(group, "p-1 group");
        Tw.SetClass(peer, "peer/x");
        Assert.Equal(8, child.Width);
        Assert.Equal(8, target.Width);
        Tw.SetClass(group, "p-1");
        Tw.SetClass(peer, null);
        Assert.Equal(4, child.Width);
        Assert.Equal(4, target.Width);
    }

    [Fact]
    public void Child_That_Moves_Away_Leaves_The_Group()
    {
        var child = With<Border>("w-1 group-hover:w-2");
        var group = With<Border>("group");
        group.Child = child;
        Set(group, Hover);
        Assert.Equal(8, child.Width);
        group.Child = null;
        Assert.Equal(4, child.Width);
    }

    [Theory]
    [InlineData("hover:w-4 group-hover:w-2", 16)]
    [InlineData("peer-hover:w-4 group-focus:w-2", 16)]
    [InlineData("group-focus:w-4 group-hover:w-2", 16)]
    [InlineData("group-hover:hover:w-4 hover:w-2", 16)]
    [InlineData("hover:group-hover:w-4 disabled:w-2", 16)]
    [InlineData("group-hover:w-4! hover:w-2", 16)]
    [InlineData("group-hover/x:w-4 group-hover:w-2", 16)]
    public void Order_Matches_Tailwind(string classes, double expected)
    {
        var peer = With<Border>("peer");
        var group = With<Border>("group group/x");
        var child = With<Border>(classes);
        var panel = new StackPanel { Children = { peer } };
        group.Child = panel;
        panel.Children.Add(child);

        foreach (var element in new[] { peer, group, child })
        {
            Set(element, Hover);
        }

        Set(group, ":focus");
        Set(child, ":disabled");
        Assert.Equal(expected, child.Width);
    }

    [Theory]
    [InlineData("group", false)]
    [InlineData("peer", false)]
    [InlineData("group/item", false)]
    [InlineData("peer/item", false)]
    [InlineData("group/", true)]
    [InlineData("group/item:w-2", true)]
    [InlineData("peer/item:w-2", true)]
    [InlineData("hover:group", true)]
    [InlineData("group-dark:w-2", true)]
    [InlineData("group-md:w-2", true)]
    [InlineData("group-hover/:w-2", true)]
    [InlineData("hover/item:w-2", true)]
    [InlineData("groups-hover:w-2", true)]
    public void Only_Unknown_Classes_Are_Reported(string token, bool isReported)
    {
        var sink = new CountingSink();
        var border = new Border();
        var before = Logger.Sink;
        Logger.Sink = sink;

        try
        {
            Tw.SetClass(border, token);
        }
        finally
        {
            Logger.Sink = before;
        }

        Assert.Equal(isReported, sink.Sources.Contains(border));
    }

    private sealed class CountingSink : ILogSink
    {
        public List<object?> Sources { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => area == "TwClass";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Sources.Add(source);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            Sources.Add(source);
    }
}
