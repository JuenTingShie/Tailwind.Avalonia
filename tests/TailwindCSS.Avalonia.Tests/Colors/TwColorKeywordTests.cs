using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Colors;

/// <summary>
/// The colors current and inherit, which stand for the text color of the element and the color of its parent.
/// </summary>
public class TwColorKeywordTests
{
    private const string Red500 = "#fffb2c36";

    private static readonly IBrush Lime = new SolidColorBrush(Color.Parse("#00ff00"));

    private static T With<T>(T element, string classes)
        where T : AvaloniaObject
    {
        Tw.SetClass(element, classes);
        return element;
    }

    private static Color? ColorOf(IBrush? brush) => (brush as ISolidColorBrush)?.Color;

    private static Color ShadowColor(Border border, int index = 0) => border.BoxShadow[index].Color;

    [Theory]
    [InlineData("text-red-500 bg-current", Red500)]
    [InlineData("bg-current text-red-500", Red500)]
    [InlineData("text-red-500 bg-current/50", "#80fb2c36")]
    [InlineData("text-red-500/50 bg-current", "#80fb2c36")]
    [InlineData("text-red-500 bg-sky-500 bg-current", Red500)]
    [InlineData("text-red-500 bg-current bg-[#00ff00]", "#ff00ff00")]
    public void Background_Current(string classes, string expected) =>
        Assert.Equal(Color.Parse(expected), ColorOf(With(new Button(), classes).Background));

    [Fact]
    public void Border_Current() =>
        Assert.Equal(Color.Parse(Red500), ColorOf(With(new Button(), "text-red-500 border-current").BorderBrush));

    [Fact]
    public void Caret_Current() =>
        Assert.Equal(Color.Parse(Red500), ColorOf(With(new TextBox(), "text-red-500 caret-current").CaretBrush));

    [Fact]
    public void Placeholder_And_Selection_Current()
    {
        var box = With(new TextBox(), "text-red-500 placeholder:text-current/50 selection:bg-current selection:text-current");

        Assert.Equal(Color.Parse("#80fb2c36"), ColorOf(box.PlaceholderForeground));
        Assert.Equal(Color.Parse(Red500), ColorOf(box.SelectionBrush));
        Assert.Equal(Color.Parse(Red500), ColorOf(box.SelectionForegroundBrush));
    }

    [Theory]
    [InlineData("underline decoration-sky-500 decoration-current", null)]
    [InlineData("text-red-500 underline decoration-current/50", "#80fb2c36")]
    public void Decoration_Current(string classes, string? expected)
    {
        var decoration = Assert.Single(With(new TextBlock(), classes).TextDecorations!);

        // Without a stroke, Avalonia draws the line in the text color.
        Assert.Equal(expected is null ? null : Color.Parse(expected), ColorOf(decoration.Stroke));
    }

    [Fact]
    public void Fill_And_Stroke_Current_Follow_The_Text_Color_Around_The_Shape()
    {
        var shape = With(new Rectangle(), "fill-current stroke-current/50");
        var button = With(new Border { Child = new StackPanel { Children = { shape } } }, "");
        TextElement.SetForeground(button, Lime);

        Assert.Equal(Color.Parse("#00ff00"), ColorOf(shape.Fill));
        Assert.Equal(Color.Parse("#8000ff00"), ColorOf(shape.Stroke));

        TextElement.SetForeground(button, Brushes.Blue);

        Assert.Equal(Color.Parse("#0000ff"), ColorOf(shape.Fill));
    }

    [Fact]
    public void Current_Follows_A_Variant_Of_The_Text_Color()
    {
        var button = With(new Button(), "text-red-500 hover:text-[#00ff00] bg-current");

        ((IPseudoClasses)button.Classes).Set(":pointerover", true);
        Assert.Equal(Color.Parse("#00ff00"), ColorOf(button.Background));

        ((IPseudoClasses)button.Classes).Set(":pointerover", false);
        Assert.Equal(Color.Parse(Red500), ColorOf(button.Background));
    }

    [Theory]
    [InlineData("ring-2")]
    [InlineData("inset-ring-2 inset-ring-current")]
    [InlineData("shadow-2xl shadow-current")]
    [InlineData("inset-shadow-sm inset-shadow-current")]
    public void Shadows_In_The_Current_Color_Follow_The_Text_Color(string classes)
    {
        var border = With(new Border(), classes);
        TextElement.SetForeground(border, Lime);
        Assert.Equal(Color.Parse("#00ff00"), ShadowColor(border));

        TextElement.SetForeground(border, Brushes.Blue);
        Assert.Equal(Color.Parse("#0000ff"), ShadowColor(border));
    }

    [Theory]
    [InlineData("text-inherit")]
    [InlineData("text-current")]
    [InlineData("text-red-500 text-inherit")]
    public void Text_Inherit_Replaces_The_Own_Color_With_That_Of_The_Parent(string classes)
    {
        var text = With(new TextBlock { Foreground = Brushes.Gray }, classes);
        var parent = new StackPanel { Children = { text } };
        TextElement.SetForeground(parent, Lime);
        Assert.Equal(Color.Parse("#00ff00"), ColorOf(text.Foreground));

        TextElement.SetForeground(parent, Brushes.Blue);
        Assert.Equal(Color.Parse("#0000ff"), ColorOf(text.Foreground));
    }

    [Fact]
    public void Text_Current_Takes_An_Opacity()
    {
        var text = With(new TextBlock(), "text-current/50");
        TextElement.SetForeground(new StackPanel { Children = { text } }, Lime);

        Assert.Equal(Color.Parse("#8000ff00"), ColorOf(text.Foreground));
    }

    [Fact]
    public void Background_Inherit_Follows_The_Parent()
    {
        var child = With(new Border(), "bg-inherit");
        var parent = With(new Border { Child = child }, "bg-red-500");
        Assert.Equal(Color.Parse(Red500), ColorOf(child.Background));

        Tw.SetClass(parent, "bg-[#00ff00]");
        Assert.Equal(Color.Parse("#00ff00"), ColorOf(child.Background));

        // As in CSS, only a color is inherited and not a picture or gradient.
        Tw.SetClass(parent, "bg-linear-to-r from-red-500 to-sky-500");
        Assert.Equal(0, ColorOf(child.Background)!.Value.A);

        parent.Child = null;
        Assert.Equal(0, ColorOf(child.Background)!.Value.A);

        Tw.SetClass(parent, "bg-red-500");
        Assert.Equal(0, ColorOf(child.Background)!.Value.A);
    }

    [Fact]
    public void Background_Inherit_Takes_The_Closest_Parent_Only()
    {
        var child = With(new Border(), "bg-inherit");
        _ = With(new Border { Child = new Border { Child = child } }, "bg-red-500");

        Assert.Equal(0, ColorOf(child.Background)!.Value.A);
    }

    [Fact]
    public void Border_Inherit_Passes_Over_Parents_That_Have_No_Border()
    {
        var child = With(new Border(), "border-inherit");
        var panel = new StackPanel { Children = { child } };
        var first = With(new Border { Child = panel }, "border-red-500");
        Assert.Equal(Color.Parse(Red500), ColorOf(child.BorderBrush));

        first.Child = null;
        _ = new Border { BorderBrush = Lime, Child = panel };
        Assert.Equal(Color.Parse("#00ff00"), ColorOf(child.BorderBrush));
    }

    [Fact]
    public void Border_Inherit_Is_The_Text_Color_When_The_Parent_Has_No_Color()
    {
        var child = With(new Border(), "border-inherit");
        TextElement.SetForeground(new Border { Child = child }, Lime);

        Assert.Equal(Color.Parse("#00ff00"), ColorOf(child.BorderBrush));
    }

    [Theory]
    [InlineData("shadow-red-500", "shadow-2xl shadow-inherit")]
    [InlineData("inset-shadow-red-500", "inset-shadow-sm inset-shadow-inherit")]
    [InlineData("ring-red-500", "ring-2 ring-inherit")]
    [InlineData("inset-ring-red-500", "inset-ring-2 inset-ring-inherit")]
    [InlineData("shadow-red-500", "shadow-2xl/50 shadow-sky-500 shadow-inherit")]
    public void Shadow_Colors_Inherit_The_Class_Of_The_Parent(string parentClasses, string childClasses)
    {
        var child = With(new Border(), childClasses);
        var parent = With(new Border { Child = new StackPanel { Children = { child } } }, parentClasses);
        Assert.Equal(Color.Parse(Red500), ShadowColor(child));

        Tw.SetClass(parent, parentClasses.Replace("red-500", "[#00ff00]", StringComparison.Ordinal));
        Assert.Equal(Color.Parse("#00ff00"), ShadowColor(child));
    }

    // The opacity after the size is part of the color that the parent hands down.
    [Fact]
    public void Shadow_Inherit_Includes_The_Opacity_Of_The_Parent()
    {
        var child = With(new Border(), "shadow-2xl shadow-inherit");
        _ = With(new Border { Child = child }, "shadow-lg/50 shadow-red-500");

        Assert.Equal(Color.Parse("#80fb2c36"), ShadowColor(child));
    }

    [Fact]
    public void Inherit_Without_A_Color_On_The_Parent_Is_The_Default()
    {
        var child = With(new Border(), "text-red-500 shadow-2xl shadow-inherit ring-2 ring-inherit");
        _ = With(new Border { Child = new Border { Child = child } }, "shadow-sky-500 ring-sky-500");

        Assert.Contains(Enumerable.Range(0, 2), index => ShadowColor(child, index) == Color.Parse("#40000000"));
        Assert.Contains(Enumerable.Range(0, 2), index => ShadowColor(child, index) == Color.Parse(Red500));
    }

    [Fact]
    public void Ring_Inherit_Passes_On_Through_Several_Elements()
    {
        var child = With(new Border(), "ring-2 ring-inherit");
        var middle = With(new Border { Child = child }, "ring-inherit");
        _ = With(new Border { Child = middle }, "ring-red-500");

        Assert.Equal(Color.Parse(Red500), ShadowColor(child));
    }

    [Fact]
    public void Text_Shadow_Inherit()
    {
        var text = With(new TextBlock(), "text-shadow-xs text-shadow-inherit");
        _ = With(new StackPanel { Children = { text } }, "text-shadow-red-500");

        Assert.Equal(Color.Parse(Red500), Assert.IsType<DropShadowEffect>(text.Effect).Color);
    }

    [Fact]
    public void Outline_Inherit()
    {
        var child = With(new Border(), "text-[#00ff00] outline outline-inherit");
        var parent = With(new Border { Child = child }, "outline-red-500");
        Assert.Equal(Color.Parse(Red500), Tw.GetOutline(child)!.Color);

        Tw.SetClass(parent, "");
        Assert.Equal(Color.Parse("#00ff00"), Tw.GetOutline(child)!.Color);
    }

    [Fact]
    public void Decoration_Inherit()
    {
        var run = With(new Run("text"), "underline decoration-inherit");
        var text = With(new TextBlock { Inlines = [run] }, "decoration-red-500");
        Assert.Equal(Color.Parse(Red500), ColorOf(Assert.Single(run.TextDecorations!).Stroke));

        Tw.SetClass(text, "");
        Assert.Null(Assert.Single(run.TextDecorations!).Stroke);
    }

    [Fact]
    public void Divide_Inherit_Takes_The_Border_Color_Around_The_Children()
    {
        var first = new Border();
        var panel = With(new StackPanel { Children = { first, new Border() } }, "divide-y divide-inherit");
        var parent = With(new Border { Child = panel }, "border-red-500");
        Assert.Equal(Color.Parse(Red500), ColorOf(first.BorderBrush));

        Tw.SetClass(parent, "border-[#00ff00]");
        Assert.Equal(Color.Parse("#00ff00"), ColorOf(first.BorderBrush));
    }

    [Fact]
    public void Divide_Inherit_Takes_The_Border_Color_Of_A_List_Itself()
    {
        var first = new Border();
        var list = With(new ItemsControl { BorderBrush = Lime }, "divide-inherit");
        var panel = With(new StackPanel { Children = { first, new Border() } }, "divide-y divide-inherit");
        list.Items.Add(panel);

        Assert.Equal(Color.Parse("#00ff00"), ColorOf(first.BorderBrush));
    }

    [Theory]
    [InlineData("bg-inherit/50")]
    [InlineData("bg-current/101")]
    [InlineData("bg-currentcolor")]
    [InlineData("border-t-currentcolor")]
    [InlineData("from-inherit")]
    public void Malformed_Keywords_Are_Ignored(string className)
    {
        var button = With(new Button(), className);

        Assert.Null(button.Background);
        Assert.Null(button.BorderBrush);
    }

    // No parent of a shape or text box has these colors, so there is nothing to inherit.
    [Theory]
    [InlineData("fill-inherit")]
    [InlineData("stroke-inherit")]
    public void Shapes_Have_Nothing_To_Inherit(string className)
    {
        var shape = With(new Rectangle(), className);

        Assert.Null(shape.Fill);
        Assert.Null(shape.Stroke);
    }

    [Fact]
    public void Removing_The_Classes_Restores_The_Element()
    {
        var child = With(new Border(), "bg-inherit border-inherit ring-2");
        var parent = With(new Border { Child = child }, "bg-red-500");

        Tw.SetClass(child, null);
        Tw.SetClass(parent, "bg-sky-500");

        Assert.Null(child.Background);
        Assert.Null(child.BorderBrush);
        Assert.Equal(0, child.BoxShadow.Count);
    }
}
