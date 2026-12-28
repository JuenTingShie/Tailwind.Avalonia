using System.Collections;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.PlatformTests.Typography;

/// <summary>
/// uppercase, lowercase, capitalize and normal-case. They change what a TextBlock shows and not its Text.
/// </summary>
public class TwTextTransformTests
{
    private static T With<T>(T control, string classes)
        where T : Control
    {
        Tw.SetClass(control, classes);
        return control;
    }

    private static TextBlock TextIn(Control control) => control.GetVisualDescendants().OfType<TextBlock>().First();

    private static string Shown(TextBlock text)
    {
        if (!text.IsMeasureValid)
        {
            text.Measure(Size.Infinity);
        }

        return string.Concat(text.TextLayout.TextLines.SelectMany(static line => line.TextRuns).Select(static run => run.Text.ToString()));
    }

    [Theory]
    [InlineData("uppercase", "HELLO BIG-WORLD, DON'T 3D")]
    [InlineData("lowercase", "hello big-world, don't 3d")]
    [InlineData("capitalize", "Hello Big-World, Don't 3d")]
    [InlineData("normal-case", "hello big-World, don't 3d")]
    [InlineData("uppercase normal-case", "hello big-World, don't 3d")]
    public void Changes_The_Letters(string classes, string expected) => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "hello big-World, don't 3d" }, classes);

        Assert.Equal(expected, Shown(text));
        Assert.Equal("hello big-World, don't 3d", text.Text);
    });

    [Fact]
    public void Removing_The_Class_Brings_The_Text_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "Hello" }, "uppercase");
        Tw.SetClass(text, "lowercase");
        Assert.Equal("hello", Shown(text));

        text.Text = "World";
        Assert.Equal("world", Shown(text));

        Tw.SetClass(text, null);
        Assert.Equal("World", Shown(text));

        text.Text = "Again";
        Assert.Equal("Again", Shown(text));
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
        Assert.Equal("ONE", Shown(bound));
        Assert.Equal("PLAIN", Shown(styled));

        source.Text = "two";
        styled.Classes.Add("on");
        Assert.Equal("TWO", Shown(bound));
        Assert.Equal("two", bound.Text);
        Assert.Equal("two", source.Text);
        Assert.Equal("ON", Shown(styled));

        Tw.SetClass(bound, null);
        Tw.SetClass(styled, null);
        source.Text = "three";
        Assert.Equal("three", Shown(bound));
        Assert.Equal("on", Shown(styled));
        window.Close();
    });

    [Fact]
    public void The_Content_Of_A_Button_Follows() => HeadlessPlatformFixture.Run(() =>
    {
        var button = With(new Button { Content = "_save" }, "capitalize");
        var window = LayoutWindow.Show(button);
        Assert.Equal("_Save", Shown(TextIn(button)));
        Assert.Equal("_save", TextIn(button).Text);

        button.Content = "send all";
        LayoutWindow.Settle(window);
        Assert.Equal("Send All", Shown(TextIn(button)));
        Assert.Equal("send all", button.Content);

        Tw.SetClass(button, null);
        Assert.Equal("send all", Shown(TextIn(button)));
        window.Close();
    });

    [Fact]
    public void An_Access_Key_Stays() => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new AccessText { Text = "_save as" }, "uppercase");
        Assert.Equal(("SAVE AS", "s"), (Shown(text), text.AccessKey?.ToLowerInvariant()));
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

        Assert.Equal("TEXT", Shown(text));
        Assert.Equal("kept", Shown(kept));
        Assert.Equal("CHECK", Shown(TextIn(box)));
        Assert.Equal("plain", Shown(TextIn(plain)));
        Assert.Equal("TOGGLED", Shown(TextIn(toggled)));
        Assert.Equal("typed", input.Text);

        Tw.SetClass(toggled, null);
        Assert.Equal("toggled", Shown(TextIn(toggled)));

        var added = new Button { Content = "added" };
        panel.Children.Add(added);
        LayoutWindow.Settle(window);
        Assert.Equal("added", Shown(TextIn(added)));

        panel.Children.Remove(text);
        Assert.Equal("text", Shown(text));
        window.Close();
    });

    [Fact]
    public void Runs_Follow() => HeadlessPlatformFixture.Run(() =>
    {
        var first = new Run("one ");
        var second = new Run("two");
        var bold = new Bold { Inlines = [second] };
        var text = new TextBlock { Inlines = [first, new LineBreak(), new Run(), bold] };
        var window = LayoutWindow.Show(text);
        Tw.SetClass(text, "uppercase");
        Assert.Equal($"ONE {Environment.NewLine}TWO", Shown(text));
        Assert.Equal(("one ", "two"), (first.Text, second.Text));

        second.Text = "three";
        Assert.Equal($"ONE {Environment.NewLine}THREE", Shown(text));
        second.FontSize = 40;
        bold.Inlines.Add(new Run(" four"));
        LayoutWindow.Settle(window);
        Assert.Equal($"ONE {Environment.NewLine}THREE FOUR", Shown(text));

        text.Inlines.Remove(first);
        LayoutWindow.Settle(window);
        Assert.Equal($"{Environment.NewLine}THREE FOUR", Shown(text));

        Tw.SetClass(text, null);
        Assert.Equal($"{Environment.NewLine}three four", Shown(text));
        window.Close();
    });

    [Fact]
    public void A_Run_Can_Have_A_Class_Of_Its_Own() => HeadlessPlatformFixture.Run(() =>
    {
        var run = new Run("one");
        Tw.SetClass(run, "uppercase");
        var span = new Span { Inlines = [run, new Run(" two")] };
        var text = new TextBlock { Inlines = [span] };
        Assert.Equal("ONE two", Shown(text));

        Tw.SetClass(text, "uppercase");
        Tw.SetClass(run, "normal-case");
        Assert.Equal("one TWO", Shown(text));

        Tw.SetClass(text, null);
        Tw.SetClass(run, null);
        Assert.Equal("one two", Shown(text));
    });

    // Run.Text binds in both directions by default.
    [Fact]
    public void A_Run_With_A_Binding_Keeps_The_Data() => HeadlessPlatformFixture.Run(() =>
    {
        var source = new TextBox { Text = "one" };
        var run = new Run();
        var text = new TextBlock { Inlines = [run] };
        Tw.SetClass(text, "uppercase");
        run.Bind(Run.TextProperty, new Binding(nameof(TextBox.Text)) { Source = source });
        Assert.Equal(("one", "one", "ONE"), (source.Text, run.Text, Shown(text)));

        source.Text = "two";
        Assert.Equal(("two", "two", "TWO"), (source.Text, run.Text, Shown(text)));
    });

    [Fact]
    public void Text_Is_Measured_As_It_Is_Shown() => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "iiii llll", HorizontalAlignment = HorizontalAlignment.Left }, "uppercase");
        var expected = new TextBlock { Text = "IIII LLLL", HorizontalAlignment = HorizontalAlignment.Left };
        var window = LayoutWindow.Show(new StackPanel { Children = { text, expected } });

        foreach (var size in new[] { 12, 30, 17 })
        {
            text.FontSize = expected.FontSize = size;
            text.Foreground = expected.Foreground = Brushes.Red;
            text.LetterSpacing = expected.LetterSpacing = size / 10d;
            LayoutWindow.Settle(window);
            Assert.Equal(expected.Bounds.Size, text.Bounds.Size);
            Assert.Equal("IIII LLLL", Shown(text));
        }

        window.Close();
    });

    [Fact]
    public void Lines_That_Did_Not_Fit_Follow_When_There_Is_Room() => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "one two\nthree\nfour", TextWrapping = TextWrapping.Wrap, MaxLines = 2 }, "uppercase");
        var box = new Border { Child = text, Width = 30, Height = 20 };
        var window = LayoutWindow.Show(box);

        box.Width = box.Height = 300;
        LayoutWindow.Settle(window);
        Assert.Equal("ONE TWO\nTHREE\n", Shown(text));

        text.MaxLines = 0;
        LayoutWindow.Settle(window);
        Assert.Equal("ONE TWO\nTHREE\nFOUR", Shown(text));

        box.Child = null;
        box.Child = text;
        LayoutWindow.Settle(window);
        Assert.Equal("ONE TWO\nTHREE\nFOUR", Shown(text));
        window.Close();
    });

    // It lays its text out again for every selection, straight from the Text.
    [Fact]
    public void Selectable_Text_Follows_In_Runs_Only() => HeadlessPlatformFixture.Run(() =>
    {
        var plain = With(new SelectableTextBlock { Text = "plain" }, "uppercase");
        var run = With(new SelectableTextBlock { Inlines = [new Run("in a run")] }, "uppercase");
        var window = LayoutWindow.Show(new StackPanel { Children = { plain, run } });

        Assert.Equal(("plain", "plain"), (plain.Text, Shown(plain)));
        run.SelectAll();
        LayoutWindow.Settle(window);
        Assert.Equal("IN A RUN", Shown(run));
        Assert.Equal("in a run", run.SelectedText);
        window.Close();
    });

    [Fact]
    public void Works_With_A_Variant() => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "wide" }, "md:uppercase");
        var window = LayoutWindow.Show(text);
        Assert.Equal("WIDE", Shown(text));

        window.Width = 400;
        LayoutWindow.Settle(window);
        Assert.Equal("wide", Shown(text));
        window.Close();
    });

    // Avalonia makes the text of runs anew when their styles may have changed, and tells nobody.
    [Theory]
    [InlineData("uppercase", "ONE  TWO")]
    [InlineData("whitespace-pre-line", "one \u2060two")]
    public void Runs_Stay_Changed_When_Styles_Are_Applied_Again(string classes, string expected) => HeadlessPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Inlines = [new Run("one  "), new Span { Inlines = [new Run("two")] }] }, classes);
        var panel = new StackPanel { Children = { text } };
        var window = LayoutWindow.Show(panel);
        var shown = Shown(text);
        Assert.Equal(expected.Replace("\u2060", ""), shown.Replace("\u2060", ""));

        panel.Children.Remove(text);
        LayoutWindow.Settle(window);
        panel.Children.Add(text);
        LayoutWindow.Settle(window);
        Assert.Equal(shown, Shown(text));

        window.Styles.Add(new Style(static x => x.OfType<Run>()) { Setters = { new Setter(TextElement.FontSizeProperty, 30d) } });
        LayoutWindow.Settle(window);
        Assert.Equal(shown, Shown(text));

        window.Styles.Add(new Style(static x => x.OfType<Button>()));
        LayoutWindow.Settle(window);
        Assert.Equal(shown, Shown(text));

        Tw.SetClass(text, null);
        LayoutWindow.Settle(window);
        Assert.Equal("one  two", Shown(text));
        window.Close();
    });

    /// <summary>
    /// Avalonia keeps every value below a local one until it is taken off, so each of them would be there for good.
    /// </summary>
    [Theory]
    [InlineData("uppercase")]
    [InlineData("lowercase")]
    [InlineData("capitalize")]
    [InlineData("indent-4")]
    public void Form_Controls_Keep_No_Value_For_Each_Change(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        foreach (var control in new Control[] { new Button(), new TextBox(), new ComboBox() })
        {
            Toggle(1);
            var first = CountOfValues(control);
            Toggle(20);
            Assert.Equal(first, CountOfValues(control));

            void Toggle(int times)
            {
                for (var i = 0; i < times; i++)
                {
                    Tw.SetClass(control, "disabled:" + classes);
                    control.IsEnabled = false;
                    control.IsEnabled = true;
                    Tw.SetClass(control, classes);
                    Tw.SetClass(control, null);
                }
            }
        }
    });

    [Theory]
    [InlineData("uppercase", "PLAIN", "plain")]
    [InlineData("indent-4", "plain", "plain")]
    public void A_Form_Control_Stays_Apart_From_Its_Parent_After_Its_Own_Class(string classes, string own, string expected) => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button { Content = "plain" };
        var panel = new StackPanel { Children = { button } };
        var window = LayoutWindow.Show(panel);

        for (var i = 0; i < 3; i++)
        {
            Tw.SetClass(button, classes);
            LayoutWindow.Settle(window);
            Assert.Equal(own, Shown(TextIn(button)));
            Tw.SetClass(button, null);

            Tw.SetClass(panel, classes);
            LayoutWindow.Settle(window);
            Assert.Equal(expected, Shown(TextIn(button)));
            Tw.SetClass(panel, null);
        }

        window.Close();
    });

    private static int CountOfValues(AvaloniaObject element)
    {
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
        var store = typeof(AvaloniaObject).GetField("_values", fields)!.GetValue(element)!;
        return ((ICollection)store.GetType().GetField("_frames", fields)!.GetValue(store)!).Count;
    }
}
