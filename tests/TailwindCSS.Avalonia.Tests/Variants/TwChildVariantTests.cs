using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Logging;
using Avalonia.LogicalTree;

namespace TailwindCSS.Avalonia.Tests.Variants;

/// <summary>
/// The * and ** variants, which set a class on the elements inside.
/// </summary>
public class TwChildVariantTests
{
    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static void Hover(StyledElement element, bool on = true) => ((IPseudoClasses)element.Classes).Set(":pointerover", on);

    [Fact]
    public void Star_Reaches_Children_And_Double_Star_Everything()
    {
        var grandchild = new Border();
        var child = new Border { Child = grandchild };
        var panel = With<StackPanel>("*:w-2 **:h-2");
        panel.Children.Add(child);
        Assert.Equal((8, 8), (child.Width, child.Height));
        Assert.Equal((double.NaN, 8), (grandchild.Width, grandchild.Height));
        Assert.Equal((double.NaN, double.NaN), (panel.Width, panel.Height));
    }

    [Fact]
    public void Children_Come_And_Go()
    {
        var child = With<Border>("h-1");
        var inner = new Border();
        var panel = With<StackPanel>("**:w-2");
        panel.Children.Add(inner);
        inner.Child = child;
        Assert.Equal(8, child.Width);
        inner.Child = null;
        Assert.Equal((double.NaN, 4), (child.Width, child.Height));
        inner.Child = child;
        Tw.SetClass(panel, "**:w-3");
        Assert.Equal(12, child.Width);
        Tw.SetClass(panel, null);
        Assert.Equal((double.NaN, 4), (child.Width, child.Height));
    }

    [Fact]
    public void States_Before_The_Star_Are_Those_Of_The_Parent()
    {
        var child = new Border();
        var other = new Border();
        var panel = With<StackPanel>("hover:*:w-2 *:hover:h-2 *:first:min-w-2");
        panel.Children.AddRange([child, other]);
        Assert.Equal((8, 0), (child.MinWidth, other.MinWidth));
        Hover(panel);
        Assert.Equal((8, double.NaN), (child.Width, child.Height));
        Hover(panel, false);
        Hover(child);
        Assert.Equal((double.NaN, 8), (child.Width, child.Height));
        Assert.Equal(double.NaN, other.Height);
    }

    [Fact]
    public void Group_Before_The_Star_Is_Around_The_Parent()
    {
        var child = new Border();
        var panel = With<StackPanel>("group-hover:*:w-2");
        panel.Children.Add(child);
        var group = new Border { Child = panel };
        Tw.SetClass(group, "group");
        Hover(group);
        Assert.Equal(8, child.Width);
    }

    [Theory]
    [InlineData("w-1", 8)]
    [InlineData("first:w-1", 4)]
    [InlineData("ltr:w-1", 4)]
    public void Star_Wins_Over_The_Base_Classes_Of_The_Child(string classes, double expected)
    {
        var child = With<Border>(classes);
        var panel = With<StackPanel>("*:w-2");
        panel.Children.Add(child);
        Assert.Equal(expected, child.Width);
    }

    [Fact]
    public void Text_Of_A_Button_Is_Not_A_Child()
    {
        var button = With<Button>("*:w-2");
        var text = new TextBlock();
        button.Content = text;
        Assert.Equal(8, text.Width);
        button.Content = "Save";
        Assert.Equal(double.NaN, text.Width);
    }

    [Theory]
    [InlineData("*:foo", 1)]
    [InlineData("*:fill-red-500", 0)]
    [InlineData("*:w-2", 0)]
    public void Only_Unknown_Classes_Are_Reported(string classes, int expected)
    {
        var sink = new WarningCounter();
        var before = Logger.Sink;
        Logger.Sink = sink;

        try
        {
            With<StackPanel>(classes).Children.AddRange([new Border(), new Border()]);
        }
        finally
        {
            Logger.Sink = before;
        }

        Assert.Equal(expected, sink.Count);
    }

    private sealed class WarningCounter : ILogSink
    {
        public int Count { get; private set; }

        public bool IsEnabled(LogEventLevel level, string area) => area == "TailwindCSS.Avalonia";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Count++;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) => Count++;
    }

    [Fact]
    public void Selector_Reaches_The_Matching_Elements_Inside()
    {
        var button = new Button();
        var inner = new Border { Classes = { "tag" }, Child = button };
        var direct = new Button();
        var panel = With<StackPanel>("[&_Button]:w-2 [&>Button]:h-2 [&_.tag]:h-3 [&>_*]:min-w-1");
        panel.Children.AddRange([inner, direct]);
        Assert.Equal((8, double.NaN, 0), (button.Width, button.Height, button.MinWidth));
        Assert.Equal((8, 8, 4), (direct.Width, direct.Height, direct.MinWidth));
        Assert.Equal((double.NaN, 12, 4), (inner.Width, inner.Height, inner.MinWidth));
        inner.Classes.Remove("tag");
        Assert.Equal(double.NaN, inner.Height);
    }

    [Fact]
    public void Selector_Can_Ask_For_States_Of_Both_Elements()
    {
        var child = new Border();
        var panel = With<StackPanel>("[&:hover_Border]:w-2 [&_Border:hover]:h-2 focus:[&_Border]:min-w-2 [&_Border]:focus:min-h-2");
        panel.Children.Add(child);
        Assert.Equal((double.NaN, double.NaN), (child.Width, child.Height));
        Hover(panel);
        Assert.Equal((8, double.NaN), (child.Width, child.Height));
        Hover(panel, false);
        Hover(child);
        Assert.Equal((double.NaN, 8), (child.Width, child.Height));
        ((IPseudoClasses)panel.Classes).Set(":focus", true);
        Assert.Equal((8, 0), (child.MinWidth, child.MinHeight));
        ((IPseudoClasses)child.Classes).Set(":focus", true);
        Assert.Equal(8, child.MinHeight);
    }

    // [&_Border]:w-2 weighs a class and a type, so only a state on the child itself weighs more.
    [Theory]
    [InlineData("w-1", 8)]
    [InlineData("first:w-1", 4)]
    [InlineData("w-1!", 4)]
    public void Selector_Wins_As_In_Css(string classes, double expected)
    {
        var child = With<Border>(classes);
        var panel = With<StackPanel>("[&_Border]:w-2 *:w-3 **:w-5");
        panel.Children.Add(child);
        Assert.Equal(expected, child.Width);
    }

    [Fact]
    public void Elements_That_Move_Keep_Only_What_Fits_Their_New_Place()
    {
        var grandchild = new Border();
        var child = new Border { Child = grandchild };
        var other = new Border();
        var panel = With<StackPanel>("*:w-2 **:h-2");
        panel.Children.AddRange([child, other]);

        child.Child = null;
        other.Child = grandchild;
        Assert.Equal((double.NaN, 8), (grandchild.Width, grandchild.Height));

        other.Child = null;
        panel.Children.Insert(0, grandchild);
        Assert.Equal((8, 8), (grandchild.Width, grandchild.Height));

        panel.Children.Move(0, 2);
        Assert.All([child, other, grandchild], element => Assert.Equal((8, 8), (element.Width, element.Height)));

        var replacement = new Border();
        panel.Children[0] = replacement;
        Assert.Equal((8, 8), (replacement.Width, replacement.Height));
        Assert.Equal((double.NaN, double.NaN), (child.Width, child.Height));

        panel.Children.Clear();
        Assert.All([replacement, other, grandchild], element => Assert.Equal((double.NaN, double.NaN), (element.Width, element.Height)));
    }

    [Fact]
    public void Removed_Elements_Are_No_Longer_Followed()
    {
        var inner = new StackPanel();
        var child = new Border { Child = inner };
        var panel = With<StackPanel>("**:w-2 has-[Button]:h-2");
        panel.Children.Add(child);
        panel.Children.Remove(child);

        var late = new Button();
        inner.Children.Add(late);
        Assert.Equal((double.NaN, double.NaN), (inner.Width, late.Width));
        Assert.Equal(double.NaN, panel.Height);

        panel.Children.Add(child);
        Assert.Equal((8, 8), (inner.Width, late.Width));
        Assert.Equal(8, panel.Height);
    }

    [Fact]
    public void Text_That_Replaces_An_Element_Is_Not_A_Child()
    {
        var child = new Border();
        var button = new Button { Content = child };
        var panel = With<StackPanel>("**:w-2");
        panel.Children.Add(button);
        Assert.Equal(8, child.Width);
        button.Content = "Text";
        Assert.Equal(double.NaN, child.Width);
        button.Content = child;
        Assert.Equal(8, child.Width);
    }

    // A control can list an element that also has another parent.
    [Fact]
    public void An_Element_Listed_Twice_Stays_Until_It_Is_Gone_From_Both()
    {
        var shown = new Button();
        var item = new Border { Child = shown };
        var panel = With<ShowingPanel>("*:w-1 **:w-2 has-[Button]:h-2");
        panel.Children.Add(item);

        panel.Show(shown);
        Assert.Equal((8, 8), (shown.Width, panel.Height));
        panel.Hide(shown);
        Assert.Equal((8, 8), (shown.Width, panel.Height));
        item.Child = null;
        Assert.Equal((double.NaN, double.NaN), (shown.Width, panel.Height));
    }

    [Theory]
    [InlineData("*:w-2")]
    [InlineData("**:w-2")]
    [InlineData("has-checked:w-2")]
    [InlineData("has-[CheckBox]:w-2")]
    [InlineData("has-[>CheckBox]:w-2")]
    public void Adding_And_Removing_Leaves_The_Other_Children_Alone(string classes)
    {
        var first = new CountingBorder();
        var nested = new CountingBorder();
        first.Child = nested;
        var panel = With<StackPanel>(classes);
        panel.Children.Add(first);
        var before = (first.Reads, nested.Reads);

        for (var i = 0; i < 10; i++)
        {
            panel.Children.Add(new Border { Child = new Border() });
        }

        Assert.Equal(before, (first.Reads, nested.Reads));

        panel.Children.RemoveAt(5);
        panel.Children.Move(3, 1);

        // Whether one of the others still fits has to be asked again, but not where they are.
        Assert.Equal(before.Item1.Children, first.Reads.Children);
        Assert.Equal(before.Item2.Children, nested.Reads.Children);
    }

    private sealed class ShowingPanel : Panel
    {
        public void Show(Control control) => LogicalChildren.Add(control);

        public void Hide(Control control) => LogicalChildren.Remove(control);
    }

    /// <summary>
    /// Counts how often something looks at the children and the type of the element.
    /// </summary>
    private sealed class CountingBorder : Border, ILogical
    {
        private int _children;
        private int _types;

        public (int Children, int Types) Reads => (_children, _types);

        protected override Type StyleKeyOverride
        {
            get
            {
                _types++;
                return typeof(Border);
            }
        }

        IAvaloniaReadOnlyList<ILogical> ILogical.LogicalChildren
        {
            get
            {
                _children++;
                return LogicalChildren;
            }
        }
    }
}
