using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Typography;

/// <summary>
/// Checks what text-shadow-*, decoration-double and font smoothing draw around or inside real glyphs.
/// </summary>
public class TextEffectRenderTests
{
    private const int FrameSize = 200;

    private const int Margin = 50;

    private static (TextBlock Text, RenderedFrame Frame) Render(string text, string classes, double scaling = 1)
    {
        var block = new TextBlock { Text = text };
        Tw.SetClass(block, classes);
        Canvas.SetLeft(block, Margin);
        Canvas.SetTop(block, Margin);
        var frame = RenderPlatformFixture.Render(new Canvas { Children = { block } }, FrameSize, FrameSize, scaling);
        return (block, frame);
    }

    private static int[] RowsWith(RenderedFrame frame, int size, Func<Color, bool> isMatch) =>
        [.. Enumerable.Range(0, size).Where(y => Enumerable.Range(0, size).Any(x => isMatch(frame[x, y])))];

    private static bool IsReddish(Color color) => color.R - color.G > 40 && color.R - color.B > 40;

    private static bool IsRed(Color color) => color is { R: > 200, G: < 60, B: < 60 };

    // The shadow of a black H starts as far below its feet as the offset, on every pixel density.
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void Text_Shadow_Is_Moved_Down(double scaling) => RenderPlatformFixture.Run(() =>
    {
        var size = (int)(FrameSize * scaling);
        var plain = Render("H", "text-[80px] text-black", scaling).Frame;
        var shadow = Render("H", "text-[80px] text-black text-shadow-2xs text-shadow-[#ff0000]", scaling).Frame;

        var feet = RowsWith(plain, size, static color => color.R < 128)[^1];
        var end = RowsWith(shadow, size, IsReddish)[^1];

        Assert.InRange(end - feet, scaling - 1, scaling + 1);
        Assert.True(end > feet);
    });

    [Fact]
    public void Text_Shadow_Follows_The_Glyphs_And_Not_The_Box() => RenderPlatformFixture.Run(() =>
    {
        var (text, frame) = Render("H", "text-[80px] text-black text-shadow-lg text-shadow-[#ff0000]");

        Assert.Contains(RowsWith(frame, FrameSize, IsReddish), static _ => true);
        ColorAssert.Near("#ffffff", frame[Margin + (int)(text.Bounds.Width / 2), Margin + 2]);
    });

    // The line is lower than the glyph, so the shadow lies outside the bounds of the TextBlock.
    [Fact]
    public void Text_Shadow_Is_Not_Cut_Off_At_The_Bounds() => RenderPlatformFixture.Run(() =>
    {
        const string Classes = "text-[80px] leading-[40px] text-black text-shadow-lg text-shadow-[#ff0000] ";
        var (text, frame) = Render("g", Classes);
        var bottom = Margin + (int)Math.Ceiling(text.Bounds.Height);

        Assert.True(RowsWith(frame, FrameSize, IsReddish)[^1] > bottom);
        Assert.DoesNotContain(RowsWith(Render("g", Classes + "overflow-hidden").Frame, FrameSize, IsReddish), y => y > bottom);
    });

    [Theory]
    [InlineData("underline decoration-4")]
    [InlineData("overline decoration-4")]
    [InlineData("line-through decoration-4")]
    [InlineData("underline decoration-4 text-[12px]")]
    public void Double_Draws_Two_Lines_With_A_Gap(string classes) => RenderPlatformFixture.Run(() =>
    {
        // No part of an H goes below the baseline, where it would interrupt the line.
        var frame = Render("HHH", "text-black text-[40px] decoration-[#ff0000] decoration-double " + classes).Frame;
        var rows = RowsWith(frame, FrameSize, IsRed);

        var gaps = rows.Zip(rows.Skip(1), static (above, below) => below - above).Where(static step => step > 1);
        Assert.InRange(Assert.Single(gaps), 4, 6);
        Assert.InRange(rows.Length, 6, 8);
    });

    [Theory]
    [InlineData("underline", 4)]
    [InlineData("overline", 4)]
    [InlineData("line-through", 4)]
    [InlineData("underline underline-offset-8", 2)]
    public void Wavy_Goes_Up_And_Down(string classes, int thickness) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("......", $"text-black text-[40px] decoration-[#ff0000] decoration-wavy decoration-{thickness} {classes}").Frame;
        var rows = RowsWith(frame, FrameSize, IsRed);
        var columns = Enumerable.Range(0, FrameSize).Select(x => rows.Where(y => IsRed(frame[x, y])).ToArray()).Where(static column => column.Length > 0).ToArray();

        // The waves are about four lines high, and no column is filled from top to bottom.
        Assert.InRange(rows.Length, (3 * thickness) - 1, (4 * thickness) + 2);
        Assert.InRange(columns.Max(static column => column[^1] - column[0] + 1), thickness, (2.5 * thickness) + 1);
        Assert.InRange(columns.Length, 50, FrameSize);
    });

    [Fact]
    public void Wavy_Takes_The_Color_Of_The_Text() => RenderPlatformFixture.Run(() =>
        Assert.NotEmpty(RowsWith(Render("...", "text-[#ff0000] text-[40px] leading-[10px] underline underline-offset-8 decoration-wavy decoration-4").Frame, FrameSize, IsRed)));

    // The lines lie outside the low bounds. Avalonia interrupts an overline at tall letters, so the text has none.
    [Theory]
    [InlineData("underline underline-offset-8")]
    [InlineData("underline underline-offset-8 decoration-dashed")]
    [InlineData("underline underline-offset-8 decoration-dotted")]
    [InlineData("overline")]
    public void A_Line_Is_Not_Cut_Off_At_The_Bounds(string classes) => RenderPlatformFixture.Run(() =>
    {
        const string Classes = "antialiased text-black text-[20px] leading-[10px] decoration-[#ff0000] decoration-4 ";
        var rows = RowsWith(Render("...", Classes + classes).Frame, FrameSize, IsReddish);
        var clippedRows = RowsWith(Render("...", Classes + classes + " overflow-hidden").Frame, FrameSize, IsReddish);

        Assert.InRange(rows.Length, 4, 5);
        Assert.True(clippedRows.Length < rows.Length);
    });

    // As in CSS, the distance goes from the baseline, where an H ends, to the top of the line.
    [Theory]
    [InlineData("underline-offset-0", 0)]
    [InlineData("underline-offset-8", 8)]
    [InlineData("underline-offset-8 decoration-double", 8)]
    [InlineData("underline-offset-8 decoration-wavy", 8)]
    [InlineData("-underline-offset-4", -4)]
    public void An_Underline_Offset_Starts_At_The_Baseline(string classes, int expected) => RenderPlatformFixture.Run(() =>
    {
        const int Scaling = 4;
        const int Size = FrameSize * Scaling;
        const string Classes = "antialiased text-black text-[20px] ";
        var letters = RowsWith(Render("H H", Classes, Scaling).Frame, Size, static color => color.R < 128);
        var line = RowsWith(
            Render("H H", Classes + "underline decoration-2 decoration-[#ff0000] " + classes, Scaling).Frame,
            Size,
            IsReddish);

        Assert.InRange(line[0] - (letters[^1] + 1), (expected * Scaling) - 2, (expected * Scaling) + 2);
    });

    [Fact]
    public void Antialiased_Has_No_Colored_Edges() => RenderPlatformFixture.Run(() =>
    {
        static bool IsColored(Color color) => color.R != color.G || color.G != color.B;

        Assert.NotEmpty(RowsWith(Render("Wave", "text-black subpixel-antialiased").Frame, FrameSize, IsColored));
        Assert.Empty(RowsWith(Render("Wave", "text-black antialiased").Frame, FrameSize, IsColored));
    });

    // The place of the waves follows from the font, which can change after the classes or together with them.
    [Theory]
    [InlineData("underline")]
    [InlineData("overline")]
    public void Wavy_Follows_The_Font(string line) => RenderPlatformFixture.Run(() =>
    {
        var classes = $"text-[40px] decoration-wavy {line}";
        var place = PlaceIn(FontFamily.Default);
        var other = FontManager.Current.SystemFonts.FirstOrDefault(font => Math.Abs(PlaceIn(font) - place) > 1);
        Assert.SkipWhen(other is null, "All installed fonts have their lines in the same place.");

        var text = new TextBlock();
        Tw.SetClass(text, classes);
        Assert.Equal(place, PlaceOf(text));
        text.FontFamily = other;
        Assert.Equal(PlaceIn(other), PlaceOf(text));

        // Text inside an element has its font.
        var child = new TextBlock();
        Tw.SetClass(child, classes);
        var parent = new ContentControl { Content = child };
        RenderPlatformFixture.Render(parent, FrameSize, FrameSize, change: () => parent.FontFamily = other);
        Assert.Equal(PlaceIn(other), PlaceOf(child));

        foreach (var font in new[] { "font-mono", "font-serif", "font-bold", "italic" })
        {
            var changing = new TextBlock();
            Tw.SetClass(changing, $"{font} {classes}");
            var fresh = new TextBlock { FontFamily = changing.FontFamily, FontWeight = changing.FontWeight, FontStyle = changing.FontStyle };
            Tw.SetClass(fresh, classes);
            Assert.Equal(PlaceOf(fresh), PlaceOf(changing));

            Tw.SetClass(changing, classes);
            Assert.Equal(place, PlaceOf(changing));
        }

        double PlaceIn(FontFamily font)
        {
            var block = new TextBlock { FontFamily = font };
            Tw.SetClass(block, classes);
            return PlaceOf(block);
        }

        static double PlaceOf(TextBlock block) => block.TextDecorations![0].StrokeOffset;
    });
}
