using Avalonia;
using Avalonia.Controls;

namespace TwClass.Tests.Variants;

/// <summary>
/// The not-*, in-*, has-* and arbitrary variants, also inside group-* and peer-*.
/// </summary>
public class TwRelatedElementVariantTests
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

    [Fact]
    public void Not_Is_The_Opposite()
    {
        var border = With<Border>("w-1 not-hover:w-2");
        Assert.Equal(8, border.Width);
        Set(border, Hover);
        Assert.Equal(4, border.Width);
    }

    [Theory]
    [InlineData("not-md:w-2")]
    [InlineData("not-max-md:w-2")]
    [InlineData("not-portrait:w-2")]
    public void Without_A_Window_No_Size_Applies(string classes) => Assert.Equal(double.NaN, With<Border>(classes).Width);

    [Fact]
    public void In_Looks_At_Every_Element_Around()
    {
        var child = With<Border>("w-1 in-hover:w-2 in-data-open:h-2");
        var outer = new Border { Child = new Border() };
        ((Border)outer.Child).Child = child;
        Set(child, Hover);
        Assert.Equal(4, child.Width);
        Set(outer, Hover);
        Assert.Equal(8, child.Width);
        outer.Classes.Add("data-open");
        Assert.Equal(8, child.Height);
        ((Border)child.Parent!).Child = null;
        Assert.Equal(4, child.Width);
    }

    [Fact]
    public void Has_Follows_What_Is_Inside()
    {
        var panel = With<StackPanel>("w-1 has-checked:w-2");
        var box = new CheckBox { IsChecked = true };
        var inner = new StackPanel();
        panel.Children.Add(new Border { Child = inner });
        Assert.Equal(4, panel.Width);
        inner.Children.Add(box);
        Assert.Equal(8, panel.Width);
        box.IsChecked = false;
        Assert.Equal(4, panel.Width);
        box.IsChecked = true;
        Assert.Equal(8, panel.Width);
        inner.Children.Clear();
        Assert.Equal(4, panel.Width);
    }

    [Fact]
    public void Has_Can_Ask_For_A_Type_Or_A_Direct_Child()
    {
        var panel = With<StackPanel>("has-[Button]:w-2 has-[>Button]:h-2");
        var inner = new StackPanel();
        panel.Children.Add(inner);
        Assert.Equal(double.NaN, panel.Width);
        inner.Children.Add(new Button());
        Assert.Equal(8, panel.Width);
        Assert.Equal(double.NaN, panel.Height);
        panel.Children.Add(new Button());
        Assert.Equal(8, panel.Height);
    }

    [Fact]
    public void Group_And_Peer_Take_The_Other_Variants()
    {
        var child = With<Border>("group-has-checked:w-2 group-not-checked/x:h-2 group-data-[size=large]:min-w-2 group-[.is-published]:min-h-2");
        var box = new CheckBox();
        var group = With<Border>("group group/x");
        var content = new StackPanel();
        group.Child = content;
        content.Children.AddRange([child, box]);
        var after = With<Border>("peer-has-checked:w-2");
        var peer = With<Border>("peer");
        var peerBox = new CheckBox { IsChecked = true };
        peer.Child = peerBox;
        _ = new StackPanel { Children = { peer, after } };

        Assert.Equal((double.NaN, 8), (child.Width, child.Height));
        Set(group, ":checked");
        Assert.Equal(double.NaN, child.Height);
        box.IsChecked = true;
        Assert.Equal(8, child.Width);
        Assert.Equal(8, after.Width);
        peerBox.IsChecked = false;
        Assert.Equal(double.NaN, after.Width);
        Assert.Equal(0, child.MinWidth);
        group.Classes.Add("data-size=large");
        Assert.Equal(8, child.MinWidth);
        group.Classes.Add("is-published");
        Assert.Equal(8, child.MinHeight);
    }

    [Theory]
    [InlineData("item")]
    [InlineData("a.b")]
    [InlineData("50%")]
    [InlineData("A_1-b")]
    public void Group_Name_Has_The_Characters_Of_Tailwind(string name)
    {
        var child = With<Border>($"group-hover/{name}:w-2");
        var group = With<Border>($"group/{name}");
        group.Child = child;
        Set(group, Hover);
        Assert.Equal(8, child.Width);
    }

    [Fact]
    public void Not_Group_Holds_Without_Such_A_Group()
    {
        var child = With<Border>("w-1 not-group-hover:w-2");
        Assert.Equal(8, child.Width);
        var group = With<Border>("group");
        group.Child = child;
        Assert.Equal(8, child.Width);
        Set(group, Hover);
        Assert.Equal(4, child.Width);
    }

    [Theory]
    [InlineData("[&.a]", true)]
    [InlineData("[.a]", true)]
    [InlineData("[&.b]", false)]
    [InlineData("[&.a.b]", false)]
    [InlineData("[Border]", true)]
    [InlineData("[Button]", false)]
    [InlineData("[Border.a:selected]", true)]
    [InlineData("[&:not(.b)]", true)]
    [InlineData("[&:not(.a)]", false)]
    [InlineData("[&:nth-child(2)]", true)]
    [InlineData("[&:nth-last-child(2n)]", false)]
    [InlineData("[&:last-child]", true)]
    [InlineData("[&:first-child]", false)]
    [InlineData("[#box]", true)]
    [InlineData("[#other]", false)]
    [InlineData("[&[data-active]]", true)]
    [InlineData("[&[data-active=no]]", false)]
    [InlineData("not-[.a]", false)]
    [InlineData("not-[.b]", true)]
    public void Arbitrary_Selector_Applies(string variant, bool expected)
    {
        var border = new Border { Name = "box", Classes = { "a", "data-active=yes" } };
        Set(border, ":selected");
        Tw.SetClass(border, $"{variant}:w-2");
        _ = new StackPanel { Children = { new Border(), border } };
        Assert.Equal(expected ? 8 : double.NaN, border.Width);
    }

    [Theory]
    [InlineData("data-active", "data-active", true)]
    [InlineData("data-active", "data-active=true", true)]
    [InlineData("data-active", "data-activated", false)]
    [InlineData("data-A_1-b", "data-A_1-b", true)]
    [InlineData("data-[active]", "data-active", true)]
    [InlineData("data-[é]", "data-é", true)]
    [InlineData("data-[size=é]", "data-size=é", true)]
    [InlineData("data-[size=large]", "data-size=large", true)]
    [InlineData("data-[size='large']", "data-size=large", true)]
    [InlineData("data-[size=large]", "data-size", false)]
    [InlineData("data-[size=large]", "data-size=larger", false)]
    public void Data_Attribute_Is_A_Style_Class(string variant, string styleClass, bool expected)
    {
        var border = With<Border>($"{variant}:w-2");
        Assert.Equal(double.NaN, border.Width);
        border.Classes.Add(styleClass);
        Assert.Equal(expected ? 8 : double.NaN, border.Width);
        border.Classes.Remove(styleClass);
        Assert.Equal(double.NaN, border.Width);
    }

    // Compared with the CSS of Tailwind 4.3.5: specificity first, then the order of the rules.
    [Theory]
    [InlineData("not-hover:w-4 hover:w-2 in-checked:w-6", 8)]
    [InlineData("in-checked:w-4 w-2", 16)]
    [InlineData("in-checked:w-4 last:w-2", 8)]
    [InlineData("has-checked:w-4 disabled:w-2", 16)]
    [InlineData("data-on:w-4 has-checked:w-2", 16)]
    [InlineData("nth-1:w-4 data-on:w-2", 16)]
    [InlineData("[.a]:w-4 nth-1:w-2", 16)]
    [InlineData("has-[CheckBox]:w-4 last:w-2", 8)]
    [InlineData("[Border]:w-4 w-2", 16)]
    [InlineData("[#x]:w-4 hover:last:data-on:w-2", 16)]
    [InlineData("ltr:w-4 last:w-2", 8)]
    [InlineData("nth-[1]:w-4 nth-1:w-2", 16)]
    public void Order_Matches_Tailwind(string classes, double expected)
    {
        var border = new Border { Name = "x", Classes = { "a", "data-on" }, Child = new CheckBox { IsChecked = true } };
        Tw.SetClass(border, classes);
        var parent = new StackPanel { Children = { border } };
        Set(parent, ":checked");
        Set(border, Hover);
        Set(border, ":disabled");
        Assert.Equal(expected, border.Width);
    }

    [Fact]
    public void Empty_Ends_With_A_Child_That_Has_Does_Not_Look_For()
    {
        var panel = With<StackPanel>("empty:h-2 has-[CheckBox]:w-2 not-has-[Button]:min-h-2");
        Assert.Equal((8, 8), (panel.Height, panel.MinHeight));
        panel.Children.Add(new Border());
        Assert.Equal((double.NaN, 8), (panel.Height, panel.MinHeight));
        panel.Children.Add(new Button());
        Assert.Equal(0, panel.MinHeight);
        panel.Children.RemoveAt(1);
        Assert.Equal(8, panel.MinHeight);
    }
}
