using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace TwClass.Tests.Theme;

/// <summary>
/// The variables for text in a theme. The expected values are what Chrome shows for the style sheet of Tailwind, for text in
/// an element with a font size of 20px.
/// </summary>
public sealed class TwThemeTextTests : IDisposable
{
    private const string Huge =
        "--text-huge: 5rem; --text-huge--line-height: 1.1; --text-huge--letter-spacing: -0.02em; --text-huge--font-weight: 600; --text-plain: 10px;";

    private const string Display =
        "--font-display: Oswald, sans-serif; --font-display--font-feature-settings: \"cv02\", \"cv03\"; --font-bold: Arial; --font-weight-book: 450;";

    private readonly Application _application = new();

    // The theme is the same for all tests.
    public void Dispose() => Tw.SetTheme(_application, null);

    private static TextBlock Text(string classes)
    {
        var text = new TextBlock();
        var parent = new Border { Child = text };
        TextElement.SetFontSize(parent, 20);
        Tw.SetClass(text, classes);
        return text;
    }

    [Theory]
    [InlineData(Huge, "text-huge", 80, 88, -1.6, 600)]
    [InlineData(Huge, "text-huge/6", 80, 24, 0, 400)]
    [InlineData(Huge, "text-huge/tight", 80, 100, 0, 400)]
    [InlineData(Huge, "text-huge/none", 80, 80, 0, 400)]
    [InlineData(Huge, "text-huge/[18px]", 80, 18, 0, 400)]
    [InlineData(Huge, "text-huge/(--leading-loose)", 80, 160, 0, 400)]
    [InlineData(Huge, "text-huge leading-6", 80, 24, -1.6, 600)]
    [InlineData(Huge, "text-huge tracking-wide", 80, 88, 2, 600)]
    [InlineData(Huge, "font-bold leading-6 tracking-wide text-huge", 80, 24, 2, 700)]
    [InlineData(Huge, "text-plain", 10, double.NaN, 0, 400)]
    [InlineData(Huge, "text-plain text-huge", 10, 11, -0.2, 600)]
    [InlineData(Huge, "text-huge text-sm", 14, 20, -0.28, 600)]
    [InlineData(Huge, "text-[10px] text-huge", 10, 11, -0.2, 600)]
    [InlineData(Huge, "text-huge/6 text-huge", 80, 24, -1.6, 600)]
    [InlineData(Huge, "text-huge text-sm/6", 14, 24, -0.28, 600)]
    [InlineData(Huge, "leading-6 text-huge/tight", 80, 24, 0, 400)]
    [InlineData("--text-sm: 20px;", "text-sm", 20, 28.5714, 0, 400)]
    [InlineData("--text-sm: 20px;", "text-sm/6", 20, 24, 0, 400)]
    [InlineData("--text-lg--line-height: 2;", "text-lg", 18, 36, 0, 400)]
    [InlineData("--text-base--line-height: initial;", "text-base", 16, double.NaN, 0, 400)]
    [InlineData("--text-xl: initial;", "text-xl", 20, double.NaN, 0, 400)]
    [InlineData("--text-xs--font-weight: 900;", "text-xs", 12, 16, 0, 900)]
    [InlineData("--text-xs--font-weight: 900;", "text-xs/6", 12, 24, 0, 400)]
    [InlineData("--text-2xl--line-height: 18px;", "text-2xl", 24, 18, 0, 400)]
    [InlineData("--text-3xl--line-height: 150%;", "text-3xl", 30, 45, 0, 400)]
    [InlineData("--text-4xl--line-height: 2em;", "text-4xl", 36, 72, 0, 400)]
    [InlineData("--text-a: red;", "text-lg text-a", 20, 28 / 18.0 * 20, 0, 400)]
    [InlineData("--text-c: 1.5em;", "text-c", 30, double.NaN, 0, 400)]
    [InlineData("--text-d: 120%;", "text-d", 24, double.NaN, 0, 400)]
    [InlineData("--text-f: larger;", "text-f", 24, double.NaN, 0, 400)]
    [InlineData("--text-g: small;", "text-g", 13, double.NaN, 0, 400)]
    [InlineData("--text-sm: red;", "text-sm", 20, 28.5714, 0, 400)]
    [InlineData("--text-lg--line-height: red;", "text-lg", 18, double.NaN, 0, 400)]
    [InlineData("--text-xl--letter-spacing: red; --text-xl--font-weight: red;", "text-xl", 20, 28, 0, 400)]
    [InlineData("--text-1_5: 9px;", "text-1.5", 9, double.NaN, 0, 400)]
    [InlineData("--text-j--line-height: 3;", "text-j", 20, double.NaN, 0, 400)]
    [InlineData("--text-t: 16px; --text-t--line-height: normal; --text-t--letter-spacing: .1em; --text-t--font-weight: bold;", "text-t", 16, double.NaN, 1.6, 700)]
    [InlineData("--text-a: 20px; --text-a--line-height: var(--leading-loose);", "text-a", 20, 40, 0, 400)]
    [InlineData("--text-b: var(--text-sm);", "text-b", 14, double.NaN, 0, 400)]
    [InlineData("--text-*: initial;", "text-sm", 20, double.NaN, 0, 400)]
    [InlineData("--text-*: initial;", "text-[10px]", 10, double.NaN, 0, 400)]
    [InlineData("--*: initial; --text-a: 20px;", "text-a font-bold tracking-wide leading-tight", 20, double.NaN, 0, 400)]
    public void Sizes(string theme, string classes, double size, double lineHeight, double letterSpacing, int weight)
    {
        Tw.SetTheme(_application, theme);

        var text = Text(classes);
        Assert.Equal(size, text.FontSize, 1e-3);
        Assert.Equal(lineHeight, text.LineHeight, 1e-3);
        Assert.Equal(letterSpacing, text.LetterSpacing, 1e-3);
        Assert.Equal((FontWeight)weight, text.FontWeight);
    }

    [Theory]
    [InlineData("", "leading-tight", 25)]
    [InlineData("", "leading-snug", 27.5)]
    [InlineData("", "leading-normal", 30)]
    [InlineData("", "leading-relaxed", 32.5)]
    [InlineData("", "leading-loose", 40)]
    [InlineData("", "text-sm/tight", 17.5)]
    [InlineData("", "text-[10px]/loose", 20)]
    [InlineData("--leading-tight: 1.1;", "leading-tight", 22)]
    [InlineData("--leading-6: 99px;", "leading-6", 99)]
    [InlineData("--leading-6: 99px;", "text-sm/6", 99)]
    [InlineData("--leading-none: 3;", "leading-none", 60)]
    [InlineData("--leading-none: 3;", "text-sm/none", 42)]
    [InlineData("--leading-a: 18px;", "leading-a", 18)]
    [InlineData("--leading-a: 18px;", "text-sm/a", 18)]
    [InlineData("--leading-b: 150%;", "leading-b", 30)]
    [InlineData("--leading-b: 150%;", "text-sm/b", 21)]
    [InlineData("--leading-c: normal;", "leading-6 leading-c", double.NaN)]
    [InlineData("--leading-d: red;", "leading-6 leading-d", double.NaN)]
    [InlineData("--leading-d: red;", "text-sm/d", double.NaN)]
    [InlineData("--leading-e: 2em;", "leading-e", 40)]
    [InlineData("--leading-1_5: 7px;", "leading-1.5", 7)]
    [InlineData("--leading-1_5: 7px;", "text-sm/1.5", 7)]
    [InlineData("--leading-px: 9px;", "leading-px", 9)]
    [InlineData("--leading-tight: 1.1;", "text-[10px]/tight", 11)]
    [InlineData("--leading-*: initial;", "leading-tight", double.NaN)]
    [InlineData("--leading-*: initial;", "text-sm/tight", double.NaN)]
    [InlineData("--leading-*: initial;", "leading-6", 24)]
    [InlineData("--leading-*: initial;", "leading-none", 20)]
    [InlineData("--leading-*: initial;", "text-sm/none", 14)]
    [InlineData("--leading-*: initial;", "text-sm", 20)]
    [InlineData("--spacing-g: 2em; --leading-g: 5px;", "leading-g", 5)]
    [InlineData("--spacing-h: 3em;", "leading-h", 60)]
    [InlineData("--spacing-h: 3em;", "text-sm/h", double.NaN)]
    public void Line_Heights(string theme, string classes, double expected)
    {
        Tw.SetTheme(_application, theme);

        Assert.Equal(expected, Text(classes).LineHeight, 1e-3);
    }

    [Theory]
    [InlineData("--tracking-big: 0.2em;", "tracking-big", 4)]
    [InlineData("--tracking-big: 0.2em;", "-tracking-big", -4)]
    [InlineData("--tracking-tight: -1px;", "tracking-tight", -1)]
    [InlineData("--tracking-tight: -1px;", "-tracking-tight", 1)]
    [InlineData("--tracking-c: normal;", "tracking-c", 0)]
    [InlineData("--tracking-d: red;", "tracking-wide tracking-d", 0.5)]
    [InlineData("--tracking-z: red;", "tracking-wide tracking-z", 0)]
    [InlineData("--tracking-f: 5;", "tracking-f", 0)]
    [InlineData("--tracking-normal: 1px;", "tracking-normal", 1)]
    [InlineData("--tracking-*: initial;", "tracking-wide", 0)]
    public void Letter_Spacings(string theme, string classes, double expected)
    {
        Tw.SetTheme(_application, theme);

        Assert.Equal(expected, Text(classes).LetterSpacing, 1e-9);
    }

    [Theory]
    [InlineData("--font-weight-book: 450;", "font-book", 450)]
    [InlineData("--font-weight-bold: 650;", "font-bold", 650)]
    [InlineData("--font-weight-a: bold;", "font-a", 700)]
    [InlineData("--font-weight-a: normal;", "font-a", 400)]
    [InlineData("--font-weight-a: 1200;", "font-a", 400)]
    [InlineData("--font-weight-z: red;", "font-light font-z", 400)]
    [InlineData("--font-weight-light: 350.6;", "font-light", 351)]
    [InlineData("--font-*: initial;", "font-bold", 700)]
    [InlineData("--font-weight-*: initial;", "font-bold", 400)]
    [InlineData("--font-weight-*: initial;", "font-[650]", 650)]
    [InlineData(Display, "font-bold", 400)]
    [InlineData(Display, "font-semibold font-display", 600)]
    public void Weights(string theme, string classes, int expected)
    {
        Tw.SetTheme(_application, theme);

        Assert.Equal((FontWeight)expected, Text(classes).FontWeight);
    }

    [Theory]
    [InlineData(Display, "font-display", "font-[Oswald,sans-serif] font-features-[\"cv02\",\"cv03\"]")]
    [InlineData(Display, "font-bold", "font-[Arial]")]
    [InlineData(Display, "font-sans font-display", "font-sans font-features-[\"cv02\",\"cv03\"]")]
    [InlineData(Display, "font-display tabular-nums", "font-[Oswald,sans-serif] font-features-[\"cv02\",\"cv03\"] tabular-nums")]
    [InlineData(Display, "font-display font-features-['smcp']", "font-[Oswald,sans-serif] font-features-['smcp']")]
    [InlineData(Display, "font-display normal-nums", "font-[Oswald,sans-serif] font-features-[\"cv02\",\"cv03\"]")]
    [InlineData("--font-sans: Verdana;", "font-sans", "font-[Verdana]")]
    [InlineData("--font-sans: Verdana;", "font-mono", "font-mono")]
    [InlineData("--font-title: var(--font-mono);", "font-title", "font-mono")]
    [InlineData("--font-a: \"Open Sans\", Arial;", "font-a", "font-[Open_Sans,Arial]")]
    [InlineData("--font-a: avares://App/Assets/Fonts#Oswald, serif;", "font-a", "font-[avares://App/Assets/Fonts#Oswald,serif]")]
    [InlineData("--font-a: 12px;", "font-mono font-a", "font-mono")]
    [InlineData("--font-z: 12px;", "font-mono font-z", "")]
    [InlineData("--font-serif--font-feature-settings: \"smcp\";", "font-serif", "font-serif font-features-[\"smcp\"]")]
    [InlineData("--font-i: Arial; --font-i--font-feature-settings: red;", "font-i", "font-[Arial]")]
    [InlineData("--font-*: initial;", "font-sans", "")]
    [InlineData("--font-weight-*: initial;", "font-sans", "font-sans")]
    public void Fonts(string theme, string classes, string same)
    {
        var expected = Text(same);
        var (font, features) = (expected.FontFamily, expected.FontFeatures);

        Tw.SetTheme(_application, theme);

        var text = Text(classes);
        Assert.Equal(font, text.FontFamily);
        Assert.Equal(features, text.FontFeatures);
    }

    [Fact]
    public void Same_Names()
    {
        Tw.SetTheme(_application, "--text-c: 10px; --color-c: #ff0000; --text-*: initial; --text-c: 10px; --color-red-500: #ff0000;");

        Assert.Equal(20, Text("text-c").FontSize);
        Assert.Equal(Avalonia.Media.Colors.Red, ((ISolidColorBrush)Text("text-c").Foreground!).Color);
        Assert.Equal(Avalonia.Media.Colors.Red, ((ISolidColorBrush)Text("text-red-500").Foreground!).Color);
        Assert.NotNull(Text("text-shadow-sm").Effect);

        Tw.SetTheme(_application, "--color-lg: #ff0000;");
        Assert.Equal(20, Text("text-lg").FontSize);
    }

    [Fact]
    public void Text_Follows_A_New_Theme()
    {
        var text = Text("text-huge font-display leading-tight");

        Tw.SetTheme(_application, Huge + Display);
        Assert.Equal(80, text.FontSize);
        Assert.Equal(100, text.LineHeight);
        Assert.Equal(FontWeight.SemiBold, text.FontWeight);
        Assert.NotNull(text.FontFeatures);

        Tw.SetTheme(_application, null);
        Assert.Equal(20, text.FontSize);
        Assert.Equal(25, text.LineHeight);
        Assert.Equal(FontWeight.Normal, text.FontWeight);
        Assert.Null(text.FontFeatures);
        Assert.False(text.IsSet(TextBlock.LetterSpacingProperty));
    }

    /// <summary>
    /// The variables of a size only count where the control has the property.
    /// </summary>
    [Fact]
    public void Controls_Without_Line_Height_Take_The_Rest()
    {
        Tw.SetTheme(_application, Huge);
        var button = new Button();
        Tw.SetClass(button, "text-huge");

        Assert.Equal(80, button.FontSize);
        Assert.Equal(FontWeight.SemiBold, button.FontWeight);
    }
}
