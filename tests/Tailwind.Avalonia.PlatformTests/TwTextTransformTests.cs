using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// uppercase, lowercase, capitalize and normal-case.
/// </summary>
public class TwTextTransformTests
{
    private static T With<T>(T control, string classes)
        where T : Control
    {
        Tw.SetClass(control, classes);
        return control;
    }

    private static string? TextIn(Control control) => control.GetVisualDescendants().OfType<TextBlock>().First().Text;

    [Theory]
    [InlineData("uppercase", "HELLO big-World, DON'T 3D")]
    [InlineData("lowercase", "hello big-world, don't 3d")]
    [InlineData("capitalize", "Hello Big-World, Don't 3d")]
    [InlineData("normal-case", "hello big-World, don't 3d")]
    [InlineData("uppercase normal-case", "hello big-World, don't 3d")]
    public void Changes_The_Letters(string classes, string expected) => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "hello big-World, don't 3d" }, classes);

        Assert.Equal(classes == "uppercase" ? expected.ToUpperInvariant() : expected, text.Text);
    });

    [Fact]
    public void Removing_The_Class_Brings_The_Text_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "Hello" }, "uppercase");
        Tw.SetClass(text, "lowercase");
        Assert.Equal("hello", text.Text);

        text.Text = "World";
        Assert.Equal("world", text.Text);

        Tw.SetClass(text, null);
        Assert.Equal("World", text.Text);

        text.Text = "Again";
        Assert.Equal("Again", text.Text);
    });

    [Fact]
    public void A_Binding_And_A_Style_Go_On() => HeadlessPlatformFixture.Run(() =>
    {
        var source = new TextBox { Text = "one" };
        var bound = With(new TextBlock(), "uppercase");
        bound.Bind(TextBlock.TextProperty, new Binding(nameof(TextBox.Text)) { Source = source });
        var styled = With(new TextBlock(), "uppercase");
        styled.Styles.Add(new Style(x => x.OfType<TextBlock>()) { Setters = { new Setter(TextBlock.TextProperty, "plain") } });
        styled.Styles.Add(new Style(x => x.OfType<TextBlock>().Class("on")) { Setters = { new Setter(TextBlock.TextProperty, "on") } });
        var window = LayoutWindow.Show(new StackPanel { Children = { bound, styled } });
        Assert.Equal("ONE", bound.Text);
        Assert.Equal("PLAIN", styled.Text);

        source.Text = "two";
        styled.Classes.Add("on");
        Assert.Equal("TWO", bound.Text);
        Assert.Equal("two", source.Text);
        Assert.Equal("ON", styled.Text);

        Tw.SetClass(bound, null);
        Tw.SetClass(styled, null);
        source.Text = "three";
        Assert.Equal("three", bound.Text);
        Assert.Equal("on", styled.Text);
        window.Close();
    });

    [Fact]
    public void The_Content_Of_A_Button_Follows() => HeadlessPlatformFixture.Run(() =>
    {
        var button = With(new Button { Content = "_save" }, "capitalize");
        var window = LayoutWindow.Show(button);
        Assert.Equal("_Save", TextIn(button));

        button.Content = "send all";
        LayoutWindow.Settle(window);
        Assert.Equal("Send All", TextIn(button));
        Assert.Equal("send all", button.Content);

        Tw.SetClass(button, null);
        Assert.Equal("send all", TextIn(button));
        window.Close();
    });

    // As in a browser, where button, input and select have text-transform: none.
    [Fact]
    public void Text_Inside_Follows_But_Not_In_Form_Controls() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "text" };
        var kept = With(new TextBlock { Text = "kept" }, "normal-case");
        var box = new CheckBox { Content = "check" };
        var plain = new Button { Content = "plain" };
        var toggled = With(new Button { Content = "toggled" }, "uppercase");
        var input = new TextBox { Text = "typed", PlaceholderText = "placeholder" };
        var panel = new StackPanel { Children = { text, kept, box, plain, toggled, input } };
        var window = LayoutWindow.Show(panel);

        Tw.SetClass(panel, "uppercase");
        LayoutWindow.Settle(window);

        Assert.Equal("TEXT", text.Text);
        Assert.Equal("kept", kept.Text);
        Assert.Equal("CHECK", TextIn(box));
        Assert.Equal("plain", TextIn(plain));
        Assert.Equal("TOGGLED", TextIn(toggled));
        Assert.Equal("typed", input.Text);

        Tw.SetClass(toggled, null);
        Assert.Equal("toggled", TextIn(toggled));

        var added = new Button { Content = "added" };
        panel.Children.Add(added);
        LayoutWindow.Settle(window);
        Assert.Equal("added", TextIn(added));

        panel.Children.Remove(text);
        Assert.Equal("text", text.Text);
        window.Close();
    });

    [Fact]
    public void Runs_Follow() => HeadlessPlatformFixture.Run(() =>
    {
        var first = new Run("one ");
        var second = new Run("two");
        var text = new TextBlock { Inlines = [first, new Bold { Inlines = [second] }] };
        Tw.SetClass(text, "uppercase");
        Assert.Equal(("ONE ", "TWO"), (first.Text, second.Text));

        second.Text = "three";
        Assert.Equal("THREE", second.Text);

        Tw.SetClass(text, null);
        Assert.Equal(("one ", "three"), (first.Text, second.Text));
    });

    // Run.Text binds in both directions by default, so changing it would change the data.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_Run_With_A_Binding_Keeps_The_Data(bool isBoundFirst) => HeadlessPlatformFixture.Run(() =>
    {
        var source = new TextBox { Text = "one" };
        var run = new Run();
        var text = new TextBlock { Inlines = [run] };

        if (!isBoundFirst)
        {
            Tw.SetClass(text, "uppercase");
        }

        run.Bind(Run.TextProperty, new Binding(nameof(TextBox.Text)) { Source = source });
        Tw.SetClass(text, "uppercase");
        Assert.Equal(("one", "one"), (source.Text, run.Text));

        source.Text = "two";
        Assert.Equal(("two", "two"), (source.Text, run.Text));
    });

    [Fact]
    public void Works_With_A_Variant() => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "wide" }, "md:uppercase");
        var window = LayoutWindow.Show(text);
        Assert.Equal("WIDE", text.Text);

        window.Width = 400;
        LayoutWindow.Settle(window);
        Assert.Equal("wide", text.Text);
        window.Close();
    });
}
