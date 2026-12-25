using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;

namespace Tailwind.Avalonia.RenderTests;

/// <summary>
/// Real font metrics for classes that change how a TextBlock lays out its Text and not the Text: whitespace-pre-line and break-*.
/// </summary>
public class TextFlowRenderTests
{
    private const string LongWord = "an extraordinarily long word";

    private static T With<T>(T control, string classes)
        where T : Control
    {
        Tw.SetClass(control, classes);
        return control;
    }

    /// <summary>
    /// How many characters are in each line, without the end of the paragraph.
    /// </summary>
    private static int[] LineLengths(TextBlock text)
    {
        var length = (text.Inlines is { Count: > 0 } inlines ? inlines.Text : text.Text)!.Length;
        return text.TextLayout.TextLines.Select(line => Math.Min(line.Length, length - line.FirstTextSourceIndex)).ToArray();
    }

    private static double[] LineWidths(TextBlock text) => text.TextLayout.TextLines.Select(static line => Math.Round(line.Width, 3)).ToArray();

    private static Window ShowAll(double width, params Control[] controls)
    {
        var panel = new StackPanel { Width = width };
        panel.Children.AddRange(controls);
        var window = new Window { Content = panel, Width = 1000, Height = 600 };
        window.Show();
        Settle(window);
        return window;
    }

    private static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    [Theory]
    [InlineData("one   two \t three", "one two three")]
    [InlineData("  one  \n   two\n\n three  ", "one\ntwo\n\nthree")]
    [InlineData("one \r\n  two", "one\r\ntwo")]
    [InlineData("one two", "one two")]
    public void PreLine_Collapses_Spaces_And_Keeps_Lines(string written, string expected) => RenderPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = written }, "whitespace-pre-line");
        var spaced = With(new TextBlock { Text = written, LetterSpacing = 3 }, "whitespace-pre-line");
        var reference = new TextBlock { Text = expected };
        var spacedReference = new TextBlock { Text = expected, LetterSpacing = 3 };
        var window = ShowAll(600, text, spaced, reference, spacedReference);

        Assert.Equal(LineWidths(reference), LineWidths(text));

        // Avalonia adds the letter spacing to a carriage return too, but not to one after a space.
        if (!written.Contains('\r'))
        {
            Assert.Equal(LineWidths(spacedReference), LineWidths(spaced));
        }

        Assert.Equal(written, text.Text);
        window.Close();
    });

    [Fact]
    public void PreLine_Wraps_Where_The_Collapsed_Text_Does() => RenderPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = "one   two   three   four   five   six" }, "whitespace-pre-line");
        var reference = new TextBlock { Text = "one two three four five six", TextWrapping = TextWrapping.Wrap };
        var window = ShowAll(70, text, reference);

        Assert.True(LineWidths(reference).Length > 1);
        Assert.Equal(LineWidths(reference), LineWidths(text));

        Tw.SetClass(text, "whitespace-pre-wrap");
        Settle(window);
        Assert.NotEqual(LineWidths(reference), LineWidths(text));
        window.Close();
    });

    [Fact]
    public void PreLine_Collapses_Across_Runs_And_Keeps_A_Selection_Right() => RenderPlatformFixture.Run(() =>
    {
        var text = With(new SelectableTextBlock { Inlines = [new Run("one  "), new Run("  two"), new LineBreak(), new Run("  three")] }, "whitespace-pre-line uppercase");
        var reference = new TextBlock { Inlines = [new Run("ONE "), new Run("TWO"), new LineBreak(), new Run("THREE")] };
        var window = ShowAll(600, text, reference);
        Assert.Equal(LineWidths(reference), LineWidths(text));

        text.SelectionStart = 7;
        text.SelectionEnd = 10;
        Settle(window);
        Assert.Equal("two", text.SelectedText);
        Assert.Equal(LineWidths(reference), LineWidths(text));
        window.Close();
    });

    [Fact]
    public void BreakAll_Fills_The_Line_And_Keeps_The_Glyphs() => RenderPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = LongWord }, "break-all");
        var plain = new TextBlock { Text = LongWord, TextWrapping = TextWrapping.Wrap };
        var window = ShowAll(60, text, plain);

        Assert.Equal(TextWrapping.Wrap, text.TextWrapping);
        Assert.Equal(3, LineLengths(plain)[0]);
        Assert.InRange(LineLengths(text)[0], 4, LongWord.Length - 1);
        Assert.Equal(LongWord.Length, LineLengths(text).Sum());
        Assert.Equal(LongWord, text.Text);

        ((StackPanel)text.Parent!).Width = 600;
        text.LetterSpacing = plain.LetterSpacing = 2;
        Settle(window);
        Assert.Equal(LineWidths(plain), LineWidths(text));

        Tw.SetClass(text, "break-normal");
        text.LetterSpacing = plain.LetterSpacing = 0;
        ((StackPanel)text.Parent!).Width = 60;
        Settle(window);
        Assert.Equal(3, LineLengths(text)[0]);
        window.Close();
    });

    // A break inside "e" and its accent, or inside a surrogate pair, would tear a letter apart.
    [Theory]
    [InlineData("e\u0301", 2)]
    [InlineData("\U00020000", 2)]
    [InlineData("\u1112\u1161\u11ab", 3)]
    public void BreakAll_Keeps_A_Letter_Whole(string letter, int length) => RenderPlatformFixture.Run(() =>
    {
        var text = With(new TextBlock { Text = string.Concat(Enumerable.Repeat(letter, 30)) }, "break-all");
        var window = ShowAll(61, text);

        Assert.True(LineLengths(text).Length > 1);
        Assert.All(LineLengths(text), line => Assert.Equal(0, line % length));
        window.Close();
    });

    [Fact]
    public void BreakAll_Works_In_Runs_And_Is_Handed_Down() => RenderPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Inlines = [new Run("an "), new Bold { Inlines = [new Run("extraordinarily")] }, new Run(" long word")], TextWrapping = TextWrapping.Wrap };
        var border = new Border { Child = text };
        var window = ShowAll(60, border);
        Assert.Equal(3, LineLengths(text)[0]);

        Tw.SetClass(border, "break-all");
        Settle(window);
        Assert.InRange(LineLengths(text)[0], 4, LongWord.Length - 1);
        window.Close();
    });

    [Fact]
    public void BreakKeep_Only_Breaks_At_Spaces() => RenderPlatformFixture.Run(() =>
    {
        const string written = "抗衡 不拘一格 降人才";
        var text = With(new TextBlock { Text = written, FontSize = 20 }, "break-keep");
        var plain = new TextBlock { Text = written, FontSize = 20, TextWrapping = TextWrapping.Wrap };
        var window = ShowAll(1000, text, plain);
        var width = plain.TextLayout.HitTestTextPosition(5).X;

        ((StackPanel)text.Parent!).Width = Math.Ceiling(width) + 1;
        Settle(window);
        Assert.Equal(5, LineLengths(plain)[0]);
        Assert.Equal(3, LineLengths(text)[0]);
        window.Close();
    });

    [Theory]
    [InlineData("break-all whitespace-nowrap", TextWrapping.NoWrap)]
    [InlineData("truncate break-all", TextWrapping.NoWrap)]
    [InlineData("break-keep", TextWrapping.Wrap)]
    [InlineData("break-all wrap-normal", TextWrapping.WrapWithOverflow)]
    [InlineData("break-normal", TextWrapping.WrapWithOverflow)]
    [InlineData("whitespace-pre-line", TextWrapping.Wrap)]
    public void Wrapping_Follows_The_Classes(string classes, TextWrapping expected) => RenderPlatformFixture.Run(() =>
        Assert.Equal(expected, With(new TextBlock(), classes).TextWrapping));

    [Fact]
    public void An_Access_Key_Stays() => RenderPlatformFixture.Run(() =>
    {
        var text = With(new AccessText { Text = "_save  as" }, "whitespace-pre-line break-all");
        var reference = new TextBlock { Text = "save as" };
        var window = ShowAll(600, text, reference);
        Assert.Equal(LineWidths(reference), LineWidths(text));
        window.Close();
    });
}
