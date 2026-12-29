using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace TwClass.Sample.Tests;

/// <summary>
/// The light, dark and system switch, and whether every page stays readable in both themes.
/// </summary>
public class SampleThemeTests
{
    /// <summary>
    /// The lowest <see cref="Readability"/> of text, about what a label needs.
    /// </summary>
    private const double MinimumReadability = 45;

    /// <summary>
    /// The same for pages with examples that are about faded or inherited colors.
    /// </summary>
    private const double MinimumReadabilityOfFadedColors = 5;

    private static readonly string[] PagesWithFadedColors = ["opacity", "color", "background-color", "Colors"];

    public static TheoryData<string, string, bool> PagesInBothThemes()
    {
        var data = new TheoryData<string, string, bool>();

        foreach (var section in SampleShell.CreateSections())
        {
            foreach (var page in section.Pages)
            {
                data.Add(section.Header, page.Header, false);
                data.Add(section.Header, page.Header, true);
            }
        }

        return data;
    }

    private static void RunWithTheme(ThemeVariant theme, Action test) => SampleHeadless.Run(() =>
    {
        var app = Application.Current!;
        var before = app.RequestedThemeVariant;
        app.RequestedThemeVariant = theme;

        try
        {
            test();
        }
        finally
        {
            app.RequestedThemeVariant = before;
        }
    });

    [Theory]
    [MemberData(nameof(PagesInBothThemes))]
    public void Text_Is_Readable(string section, string page, bool dark)
    {
        var problems = new List<string>();
        var minimum = PagesWithFadedColors.Contains(page) ? MinimumReadabilityOfFadedColors : MinimumReadability;

        RunWithTheme(dark ? ThemeVariant.Dark : ThemeVariant.Light, () =>
        {
            var view = SamplePageTests.Open(section, page);

            foreach (var text in view.GetVisualDescendants().OfType<TextBlock>())
            {
                if (text is
                    {
                        IsEffectivelyVisible: true,
                        IsEffectivelyEnabled: true,
                        Text.Length: > 0,
                        Foreground: ISolidColorBrush foreground,
                    } &&
                    OpacityOf(text) > 0 &&
                    BackgroundBehind(text) is { } background &&
                    Readability(Blend(foreground.Color, background, OpacityOf(text) * foreground.Opacity), background) is var readability && readability < minimum)
                {
                    problems.Add($"{readability:F0} {foreground.Color} on {background}: {text.Text}");
                }
            }
        });

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Distinct()));
    }

    [Fact]
    public void Code_Follows_The_Theme_And_Stays_Readable() => RunWithTheme(ThemeVariant.Light, () =>
    {
        var code = new AxamlCodeBlock { Code = "<Border Width=\"{Binding Size}\" tw:Tw.Class=\"p-4 bg-white\" />" };
        var footer = new Border { Classes = { "docs-codeFooter" }, Child = code };
        var window = new Window { Width = 800, Height = 200, Content = footer };
        window.Show();

        try
        {
            // The first pass and the switches back and forth, because the colors are set for one theme at a time.
            var (lightBackground, lightText) = CodeColors(footer);
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            var (darkBackground, darkText) = CodeColors(footer);
            Application.Current.RequestedThemeVariant = ThemeVariant.Light;

            Assert.True(lightText.Count >= 4, "The code should be highlighted.");
            Assert.Empty(lightText.Intersect(darkText));
            Assert.NotEqual(lightBackground, darkBackground);
            Assert.Equal(lightText, CodeColors(footer).Text);

            // Small text, so the WCAG AA minimum applies here.
            Assert.All(lightText, color => Assert.True(Contrast(color, lightBackground) >= 4.5, $"{color} on {lightBackground}"));
            Assert.All(darkText, color => Assert.True(Contrast(color, darkBackground) >= 4.5, $"{color} on {darkBackground}"));
        }
        finally
        {
            window.Close();
        }
    });

    private static (Color Background, HashSet<Color> Text) CodeColors(Border footer)
    {
        Dispatcher.UIThread.RunJobs();
        var text = footer.GetVisualDescendants().OfType<SelectableTextBlock>().Single().Inlines!
            .Select(inline => inline.Foreground)
            .OfType<ISolidColorBrush>()
            .Select(brush => brush.Color)
            .ToHashSet();
        return (Assert.IsAssignableFrom<ISolidColorBrush>(footer.Background).Color, text);
    }

    [Fact]
    public void Switch_Starts_On_System_And_Changes_The_Application_Theme() => RunWithTheme(ThemeVariant.Default, () =>
    {
        var app = Application.Current!;
        var shell = new SampleShell();
        var window = new Window { Width = 1280, Height = 900, Content = shell };
        window.Show();

        try
        {
            var options = shell
                .GetVisualDescendants()
                .OfType<RadioButton>()
                .Where(option => option.GroupName == "Theme")
                .ToDictionary(option => ToolTip.GetTip(option)!);
            Assert.True(options["System theme"].IsChecked);

            options["Dark theme"].IsChecked = true;
            Assert.Equal(ThemeVariant.Dark, app.RequestedThemeVariant);
            Assert.False(options["System theme"].IsChecked);

            options["Light theme"].IsChecked = true;
            Assert.Equal(ThemeVariant.Light, app.RequestedThemeVariant);

            options["System theme"].IsChecked = true;
            Assert.Equal(ThemeVariant.Default, app.RequestedThemeVariant);
        }
        finally
        {
            window.Close();
        }
    });

    // Null when something other than a plain color is behind the text.
    private static Color? BackgroundBehind(Visual visual)
    {
        var layers = new List<Color>();

        foreach (var ancestor in visual.GetSelfAndVisualAncestors())
        {
            var brush = ancestor switch
            {
                TextBlock text => text.Background,
                Border border => border.Background,
                Panel panel => panel.Background,
                ContentPresenter presenter => presenter.Background,
                _ => null,
            };

            // The page ground is drawn by layers next to the content instead of behind it in the tree.
            if (ancestor is Docs.DocsPage docsPage)
            {
                brush = docsPage.GetVisualDescendants().OfType<Border>().First().Background;
            }

            switch (brush)
            {
                case null:
                    continue;
                case ISolidColorBrush solid:
                    layers.Add(solid.Color);
                    break;
                default:
                    return null;
            }

            if (layers[^1].A == byte.MaxValue)
            {
                break;
            }
        }

        layers.Reverse();
        return layers.Aggregate((below, above) => Blend(above, below));
    }

    private static double OpacityOf(Visual visual) =>
        visual.GetSelfAndVisualAncestors().Aggregate(1d, static (opacity, ancestor) => opacity * ancestor.Opacity);

    private static Color Blend(Color above, Color below, double opacity = 1)
    {
        var alpha = above.A / 255d * opacity;
        return Color.FromRgb(Mix(above.R, below.R), Mix(above.G, below.G), Mix(above.B, below.B));

        byte Mix(byte top, byte bottom) => (byte)Math.Round((top * alpha) + (bottom * (1 - alpha)));
    }

    /// <summary>
    /// How well text can be read, from 0 to about 108, by the APCA method. The ratio of WCAG calls black text on sky-600 more
    /// readable than white text, which is the other way round for the eye.
    /// </summary>
    private static double Readability(Color text, Color background)
    {
        var (textLuminance, backgroundLuminance) = (Luminance(text), Luminance(background));
        var contrast = backgroundLuminance > textLuminance
            ? Math.Pow(backgroundLuminance, 0.56) - Math.Pow(textLuminance, 0.57)
            : Math.Pow(textLuminance, 0.62) - Math.Pow(backgroundLuminance, 0.65);
        return Math.Max(0, (contrast * 114) - 2.7);

        static double Luminance(Color color)
        {
            var value = (0.2126729 * Linear(color.R)) + (0.7151522 * Linear(color.G)) + (0.072175 * Linear(color.B));
            return value < 0.022 ? value + Math.Pow(0.022 - value, 1.414) : value;
        }

        static double Linear(byte channel) => Math.Pow(channel / 255d, 2.4);
    }

    // https://www.w3.org/TR/WCAG22/#dfn-contrast-ratio
    private static double Contrast(Color a, Color b)
    {
        var (first, second) = (Luminance(a), Luminance(b));
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);

        static double Luminance(Color color) => (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));

        static double Linear(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }
    }
}
