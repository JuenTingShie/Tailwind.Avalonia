using Avalonia;
using Avalonia.Controls;

namespace TailwindCSS.Avalonia.RenderTests.Typography;

/// <summary>
/// Lays text out with real font metrics to check where the white-space and overflow-wrap classes break a line.
/// </summary>
public class TextWrappingRenderTests
{
    private const double BoxWidth = 100;

    /// <summary>
    /// A word that is wider than the box in any font.
    /// </summary>
    private const string LongWord = "abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyz";

    private static string[] LinesOf(string classes, string text)
    {
        var textBlock = new TextBlock { Text = text, Width = BoxWidth };
        Tw.SetClass(textBlock, classes);
        textBlock.Measure(Size.Infinity);
        textBlock.Arrange(new Rect(textBlock.DesiredSize));

        // The length of a line can count the end of the paragraph, which is not part of the string.
        return textBlock.TextLayout.TextLines
            .Select(line => text[line.FirstTextSourceIndex..Math.Min(text.Length, line.FirstTextSourceIndex + line.Length)])
            .ToArray();
    }

    [Theory]
    [InlineData("whitespace-pre")]
    [InlineData("whitespace-pre-wrap")]
    public void Pre_Keeps_Spaces_And_Newlines(string classes) => RenderPlatformFixture.Run(() =>
        Assert.Equal(["a    b\n", "  c"], LinesOf(classes, "a    b\n  c")));

    [Fact]
    public void Pre_Does_Not_Wrap() => RenderPlatformFixture.Run(() =>
        Assert.Single(LinesOf("whitespace-pre", "one two three four five six seven eight nine ten")));

    [Fact]
    public void Pre_Wrap_Wraps() => RenderPlatformFixture.Run(() =>
        Assert.True(LinesOf("whitespace-pre-wrap", "one two three four five six seven eight nine ten").Length > 1));

    [Theory]
    [InlineData("wrap-break-word")]
    [InlineData("wrap-anywhere")]
    public void Break_Word_Breaks_A_Long_Word(string classes) => RenderPlatformFixture.Run(() =>
        Assert.DoesNotContain(LinesOf(classes, $"one {LongWord} two"), line => line.Contains(LongWord)));

    [Fact]
    public void Normal_Lets_A_Long_Word_Overflow() => RenderPlatformFixture.Run(() =>
        Assert.Equal(["one ", LongWord + " ", "two"], LinesOf("wrap-normal", $"one {LongWord} two")));

    /// <summary>
    /// Records a gap of Avalonia that the README mentions. When this fails after an Avalonia update, remove the note.
    /// </summary>
    [Fact]
    public void Normal_Still_Breaks_A_Long_Word_At_The_End() => RenderPlatformFixture.Run(() =>
        Assert.DoesNotContain(LinesOf("wrap-normal", $"one {LongWord}"), line => line.Contains(LongWord)));
}
