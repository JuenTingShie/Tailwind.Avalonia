using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Media;

namespace TwClass.RenderTests.Typography;

/// <summary>
/// font-stretch-&lt;percentage&gt; on a variable font. Bahnschrift is part of Windows and has a width and a weight axis.
/// </summary>
public class FontWidthRenderTests
{
    private const string VariableFont = "Bahnschrift";

    private static void Run(Action test) => RenderPlatformFixture.Run(() =>
    {
        var isInstalled = FontManager.Current.TryGetGlyphTypeface(new Typeface(VariableFont), out var glyphs) && glyphs.FamilyName == VariableFont;
        Assert.SkipUnless(isInstalled, $"{VariableFont} is not installed.");
        test();
    });

    private static TextBlock TextWith(string? classes) => With(new TextBlock { Text = "Hamburgefonstiv", FontSize = 40, FontFamily = VariableFont }, classes);

    private static T With<T>(T element, string? classes)
        where T : AvaloniaObject
    {
        Tw.SetClass(element, classes);
        return element;
    }

    private static double WidthOf(TextBlock text)
    {
        text.Measure(Size.Infinity);
        return text.DesiredSize.Width;
    }

    [Fact]
    public void Every_Width_Is_Different() => Run(() =>
    {
        double[] widths = [.. new[] { "75%", "80%", "[85.5%]", "90%", "100%" }.Select(static width => WidthOf(TextWith("font-stretch-" + width)))];

        Assert.Equal(widths.Order().Distinct(), widths);
        Assert.Equal(WidthOf(TextWith("font-stretch-condensed")), widths[0]);
        Assert.Equal(WidthOf(TextWith(null)), widths[^1]);
    });

    [Fact]
    public void Text_Inside_Keeps_Its_Weight_And_Can_Have_Its_Own_Width() => Run(() =>
    {
        var bold = new TextBlock { FontWeight = FontWeight.Bold };
        var normal = With(new TextBlock(), "font-stretch-normal");
        var run = new Run("a") { FontWeight = FontWeight.Light };
        var parent = With(new ContentControl { FontFamily = VariableFont, Content = new StackPanel { Children = { bold, normal, new TextBlock { Inlines = [run] } } } }, "font-stretch-90%");
        RenderPlatformFixture.Render(parent, 200, 200);

        Assert.Equal(FontVariationSettings.Parse("wdth=90, wght=700"), bold.FontVariations);
        Assert.Equal(FontVariationSettings.Parse("wdth=100, wght=400"), normal.FontVariations);
        Assert.Equal(FontVariationSettings.Parse("wdth=90, wght=300"), run.FontVariations);

        bold.FontWeight = FontWeight.Normal;
        Assert.Equal(FontVariationSettings.Parse("wdth=90, wght=400"), bold.FontVariations);
        run.FontWeight = FontWeight.Bold;
        Assert.Equal(FontVariationSettings.Parse("wdth=90, wght=700"), run.FontVariations);

        Tw.SetClass(parent, null);
        Assert.Null(bold.FontVariations);
        Assert.Null(run.FontVariations);
    });

    // The part of a TextBox that draws its text.
    [Fact]
    public void Text_Of_A_TextBox_Follows_The_Width_And_The_Weight() => Run(() =>
    {
        var text = new TextPresenter { Text = "a" };
        var parent = With(new ContentControl { FontFamily = VariableFont, Content = text }, "font-stretch-90%");
        RenderPlatformFixture.Render(parent, 200, 200);
        Assert.Equal(FontVariationSettings.Parse("wdth=90, wght=400"), text.GetValue(TextElement.FontVariationsProperty));

        parent.FontWeight = FontWeight.Bold;
        Assert.Equal(FontVariationSettings.Parse("wdth=90, wght=700"), text.GetValue(TextElement.FontVariationsProperty));

        Tw.SetClass(parent, "font-stretch-80%");
        Assert.Equal(FontVariationSettings.Parse("wdth=80, wght=700"), text.GetValue(TextElement.FontVariationsProperty));
    });

    [Fact]
    public void Variations_Of_The_Application_Win() => Run(() =>
    {
        var text = new TextBlock { FontFamily = VariableFont, FontVariations = FontVariationSettings.Parse("wght=600") };
        With(text, "font-stretch-90%");

        Assert.Equal(FontVariationSettings.Parse("wght=600"), text.FontVariations);
    });

    /// <summary>
    /// The --font-*--font-variation-settings variable of a theme.
    /// </summary>
    [Theory]
    [InlineData("\"wdth\" 80", "font-body", "wdth=80, wght=400")]
    [InlineData("\"wdth\" 80, 'wght' 650.5", "font-body font-bold", "wdth=80, wght=650.5")]
    [InlineData("\"wdth\" 80", "font-body font-bold font-stretch-90%", "wdth=80, wght=700")]
    [InlineData("\"wght\" 300", "font-body font-stretch-90%", "wdth=90, wght=300")]
    [InlineData("\"opsz\" 32", "font-body", null)]
    [InlineData("\"opsz\" 32", "font-body font-stretch-90%", "wdth=90, wght=400")]
    [InlineData("normal", "font-body", null)]
    [InlineData("wdth 80", "font-body", null)]
    public void Variations_Of_A_Theme(string settings, string classes, string? expected) => Run(() =>
    {
        var application = Application.Current!;

        try
        {
            Tw.SetTheme(application, $"--font-body: {VariableFont}; --font-body--font-variation-settings: {settings};");
            var text = With(new TextBlock(), classes);
            var inner = new TextBlock();
            var parent = With(new ContentControl { Content = inner }, classes);
            RenderPlatformFixture.Render(new StackPanel { Children = { text, parent } }, 200, 200, change: () =>
            {
                Assert.Equal(expected is null ? null : FontVariationSettings.Parse(expected), text.FontVariations);
                Assert.Equal(text.FontVariations, inner.FontVariations);

                Tw.SetTheme(application, $"--font-body: {VariableFont};");
                Assert.Equal(classes.Contains("stretch", StringComparison.Ordinal), text.FontVariations is not null);
            });
        }
        finally
        {
            Tw.SetTheme(application, null);
        }
    });

    // The sizes that a browser has with the same classes.
    [Theory]
    [InlineData("text-[20px] w-[10ch] h-[10ex]", 110.344, 101.359)]
    [InlineData("text-[20px] font-bold w-[10ch] h-[10cap]", 110.344, 141.984)]
    [InlineData("text-[20px] font-stretch-75% w-[10ch] h-[1ch]", 83, 8.3)]
    public void Units_Of_The_Font_Follow_The_Width(string classes, double width, double height) => Run(() =>
    {
        var text = TextWith(classes);
        var window = new Window { Content = text };
        window.Show();
        window.UpdateLayout();
        Assert.Equal(width, text.Width, 0.02);
        Assert.Equal(height, text.Height, 0.02);
        window.Close();
    });

    [Fact]
    public void A_Font_Without_Widths_Is_Left_Alone() => RenderPlatformFixture.Run(() =>
        Assert.False(With(new TextBlock(), "font-stretch-90%").IsSet(TextBlock.FontVariationsProperty)));

    [Fact]
    public void A_Font_Without_Widths_Does_Not_Take_Those_Of_The_Text_Around_It() => Run(() =>
    {
        var run = new Run("a") { FontFamily = FontFamily.Default };
        With(new TextBlock { FontFamily = VariableFont, Inlines = [run] }, "font-stretch-90%");

        Assert.Null(run.FontVariations);
    });
}
