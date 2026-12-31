using Avalonia;
using Avalonia.Controls;
using Avalonia.Logging;
using Avalonia.Media;

namespace TwClass.Tests.Theme;

/// <summary>
/// The theme variables of the application.
/// </summary>
public sealed class TwThemeTests : IDisposable
{
    private readonly Application _application = new();

    // The theme is the same for all tests.
    public void Dispose() => Tw.SetTheme(_application, null);

    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static Color? BackgroundOf(string classes) => (With<Border>(classes).Background as ISolidColorBrush)?.Color;

    private string[] ProblemsIn(string theme)
    {
        var sink = new ProblemSink();
        var original = Logger.Sink;
        Logger.Sink = sink;

        try
        {
            Tw.SetTheme(_application, theme);
            return [.. sink.Problems];
        }
        finally
        {
            Logger.Sink = original;
        }
    }

    [Fact]
    public void Spacing_Changes_Every_Step()
    {
        Tw.SetTheme(_application, "--spacing: 5px;");

        var border = With<Border>("px-4 w-10 -mt-2");
        Assert.Equal(new Thickness(20, 0), border.Padding);
        Assert.Equal(50, border.Width);
        Assert.Equal(new Thickness(0, -10, 0, 0), border.Margin);
        Assert.Equal(new Thickness(1), With<Border>("p-px").Padding);
        Assert.Equal(30, With<TextBlock>("leading-6").LineHeight);
        Assert.Equal(30, With<TextBlock>("text-sm/6").LineHeight);
    }

    [Theory]
    [InlineData("--spacing-gutter: 18px;", "p-gutter", 18)]
    [InlineData("--spacing-4: 1rem; --spacing: 5px;", "p-4", 16)]
    [InlineData("--spacing-2_5: 11px;", "p-2.5", 11)]
    [InlineData("--spacing-gutter: 1.5rem;", "p-gutter", 24)]
    [InlineData("--spacing-gutter: 0;", "p-gutter", 0)]
    [InlineData("--spacing-gutter: 18px; --spacing-gutter: 20px;", "p-gutter", 20)]
    public void Named_Spacing_Is_A_Class(string theme, string classes, double expected)
    {
        Assert.Empty(ProblemsIn(theme));

        Assert.Equal(new Thickness(expected), With<Border>("p-1 " + classes).Padding);
    }

    [Fact]
    public void Named_Spacing_Is_For_Sizes_Too()
    {
        Tw.SetTheme(_application, "--spacing-md: 70px;");

        // As in Tailwind, it wins over --container-md. The variant @md: is still about the container.
        Assert.Equal(70, With<Border>("w-md").Width);
        Assert.Equal(70, With<Border>("h-md").Height);
        Assert.Equal(512, With<Border>("w-lg").Width);
    }

    [Fact]
    public void Only_Leading_Takes_Named_Spacing_For_A_Line_Height()
    {
        Tw.SetTheme(_application, "--spacing-gutter: 18px;");

        Assert.Equal(18, With<TextBlock>("leading-gutter").LineHeight);
        Assert.NotEqual(18, With<TextBlock>("text-sm/gutter").LineHeight);
    }

    [Fact]
    public void Container_Adds_Sizes()
    {
        Tw.SetTheme(_application, "--container-8xl: 90rem; --container-md: 30rem;");

        Assert.Equal(1440, With<Border>("max-w-8xl").MaxWidth);
        Assert.Equal(480, With<Border>("w-md").Width);
    }

    [Theory]
    [InlineData("#0af", 0xFF00AAFF)]
    [InlineData("rgb(0 170 255 / 50%)", 0x8000AAFF)]
    [InlineData("oklch(63.7% 0.237 25.331)", 0xFFFB2C36)]
    [InlineData("rebeccapurple", 0xFF663399)]
    [InlineData("var(--color-red-500)", 0xFFFB2C36)]
    [InlineData("var( --color-later )", 0xFF010203)]
    public void Color_Is_A_Class(string value, uint expected)
    {
        Assert.Empty(ProblemsIn($"--color-brand: {value}; --color-later: #010203;"));

        Assert.Equal(Color.FromUInt32(expected), BackgroundOf("bg-brand"));
        Assert.Equal(Color.FromUInt32(expected), (With<TextBlock>("text-brand").Foreground as ISolidColorBrush)?.Color);
    }

    [Fact]
    public void Color_Takes_An_Opacity()
    {
        Tw.SetTheme(_application, "--color-brand: #0af;");

        Assert.Equal(Color.FromArgb(128, 0, 0xAA, 0xFF), BackgroundOf("bg-brand/50"));
    }

    [Fact]
    public void Color_Wins_Over_A_Font_Size_With_The_Same_Name()
    {
        Tw.SetTheme(_application, "--color-base: #0af;");

        var text = With<TextBlock>("text-2xl text-base");
        Assert.Equal(24, text.FontSize);
        Assert.Equal(Color.FromUInt32(0xFF00AAFF), (text.Foreground as ISolidColorBrush)?.Color);
    }

    [Fact]
    public void Initial_Takes_One_Variable_Away()
    {
        Tw.SetTheme(_application, "--color-red-500: initial; --spacing: initial; --container-md: initial;");

        Assert.Null(BackgroundOf("bg-red-500"));
        Assert.NotNull(BackgroundOf("bg-red-600"));
        Assert.Equal(default, With<Border>("p-4").Padding);
        Assert.Equal(new Thickness(1), With<Border>("p-px").Padding);
        Assert.Equal(new Thickness(16), With<Border>("p-[16px]").Padding);
        Assert.Equal(double.NaN, With<Border>("w-md").Width);
    }

    [Fact]
    public void Initial_Takes_A_Namespace_Away()
    {
        Tw.SetTheme(_application, "--color-first: #111; --color-*: initial; --color-brand: #0af;");

        Assert.Null(BackgroundOf("bg-red-500"));
        Assert.Null(BackgroundOf("bg-first"));
        Assert.NotNull(BackgroundOf("bg-brand"));
        Assert.NotNull(BackgroundOf("bg-transparent"));
        Assert.Equal(new Thickness(16), With<Border>("p-4").Padding);
    }

    [Fact]
    public void Initial_Takes_The_Shades_Of_One_Color_Away()
    {
        Tw.SetTheme(_application, "--color-red-*: initial;");

        Assert.Null(BackgroundOf("bg-red-500"));
        Assert.NotNull(BackgroundOf("bg-blue-500"));
    }

    [Fact]
    public void Initial_Takes_Everything_Away()
    {
        Assert.Empty(ProblemsIn("--*: initial; --spacing: 4px; --color-lagoon: oklch(0.72 0.11 221.19);"));

        Assert.Null(BackgroundOf("bg-red-500"));
        Assert.NotNull(BackgroundOf("bg-lagoon"));
        Assert.Equal(new Thickness(16), With<Border>("p-4").Padding);
        Assert.Equal(double.NaN, With<Border>("w-md").Width);
    }

    [Fact]
    public void Elements_Follow_A_New_Theme()
    {
        var border = With<Border>("p-4 bg-brand");
        Assert.Equal(new Thickness(16), border.Padding);
        Assert.Null(border.Background);

        Tw.SetTheme(_application, "--spacing: 5px; --color-brand: #0af;");
        Assert.Equal(new Thickness(20), border.Padding);
        Assert.NotNull(border.Background);

        // A new theme replaces the one before.
        Tw.SetTheme(_application, "--color-brand: #0af;");
        Assert.Equal(new Thickness(16), border.Padding);
        Assert.NotNull(border.Background);

        Tw.SetTheme(_application, null);
        Assert.Null(border.Background);
    }

    [Fact]
    public void Children_Follow_A_New_Theme()
    {
        var child = new Border();
        var panel = new StackPanel { Children = { child } };
        Tw.SetClass(panel, "*:p-4");

        Tw.SetTheme(_application, "--spacing: 5px;");

        Assert.Equal(new Thickness(20), child.Padding);
    }

    [Fact]
    public void Value_Of_The_Application_Comes_Back_When_A_Class_Goes()
    {
        var border = new Border { Padding = new Thickness(3) };
        Tw.SetClass(border, "p-gutter");

        Tw.SetTheme(_application, "--spacing-gutter: 18px;");
        Assert.Equal(new Thickness(18), border.Padding);

        Tw.SetTheme(_application, null);
        Assert.Equal(new Thickness(3), border.Padding);
    }

    [Theory]
    [InlineData("--spacing: 5px")]
    [InlineData("\n  /* the brand: a comment; with a semicolon */\n  --spacing:5px ;;\n")]
    [InlineData("--spacing: 9px; --spacing: 5px;")]
    public void Text_Is_Written_As_In_Css(string theme)
    {
        Assert.Empty(ProblemsIn(theme));

        Assert.Equal(new Thickness(20), With<Border>("p-4").Padding);
    }

    /// <summary>
    /// As in CSS, the classes do what they do with any wrong value.
    /// </summary>
    [Theory]
    [InlineData("--my-a: 5; --spacing: var(--my-a);", "'--spacing' refers to '--my-a', and '5' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--spacing: 5pt;", "'5pt' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--spacing: 5;", "'5' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--spacing: 5.px;", "'5.px' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--spacing: ;", "'' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--color-brand: #0ag;", "'#0ag' is not a color that '--color-brand' can have.")]
    [InlineData("--color-brand: 5px;", "'5px' is not a color that '--color-brand' can have.")]
    [InlineData("--spacing: var(--color-red-500);", "'--spacing' refers to '--color-red-500', which is a color.")]
    [InlineData("--spacing: 5px --color-brand: red;", "'--spacing' has no semicolon after its value.")]
    [InlineData("--spacing: 0;", "'0' is not a length that '--spacing' can have. Use px or rem.")]
    [InlineData("--radius-lg: red;", "'red' is not a length that '--radius-lg' can have. Use px or rem.")]
    [InlineData("--radius-lg: 5vw;", "'5vw' is not a length that '--radius-lg' can have. Use px or rem.")]
    [InlineData("--blur-lg: 5%;", "'5%' is not a length that '--blur-lg' can have. Use px or rem.")]
    [InlineData("--aspect-photo: 4px;", "'4px' is not a ratio that '--aspect-photo' can have.")]
    [InlineData("--ease-fluid: 4px;", "'4px' is not an easing that '--ease-fluid' can have.")]
    [InlineData("--default-transition-duration: 4px;", "'4px' is not a time that '--default-transition-duration' can have.")]
    [InlineData("--ease-fluid: var(--spacing);", "'--ease-fluid' refers to '--spacing', which is a length.")]
    [InlineData("--radius-card: var(--my-a) 1px; --my-a: red;", "'red 1px' is not a length that '--radius-card' can have. Use px or rem.")]
    [InlineData("--radius-card: var(--my-a) 1px;", "'--radius-card' refers to '--my-a', which the theme does not have.")]
    [InlineData("--shadow-lg: 5px;", "'5px' is not a shadow that '--shadow-lg' can have.")]
    [InlineData("--shadow-lg: none;", "'none' is not a shadow that '--shadow-lg' can have.")]
    [InlineData("--shadow-lg: 0 1vw red;", "'0 1vw red' is not a shadow that '--shadow-lg' can have. Use px or rem.")]
    [InlineData("--shadow-lg: var(--color-red-500);", "'--shadow-lg' refers to '--color-red-500', which is a color.")]
    [InlineData("--drop-shadow-lg: 0 1px red, 0 2px blue;", "'0 1px red, 0 2px blue' is not a single shadow without inset and spread that '--drop-shadow-lg' can have.")]
    [InlineData("--text-shadow-lg: 0 1px 2px 3px red;", "'0 1px 2px 3px red' is not a shadow without inset and spread that '--text-shadow-lg' can have.")]
    [InlineData("--shadow-a: 0 1px 2px 3px red; --drop-shadow-a: var(--shadow-a);", "'--drop-shadow-a' refers to '--shadow-a', and '0 1px 2px 3px red' is not a single shadow without inset and spread that '--drop-shadow-a' can have.")]
    [InlineData("--default-ring-width: 0;", "'0' is not a length that '--default-ring-width' can have. Use px or rem.")]
    [InlineData("--default-ring-color: 5px;", "'5px' is not a color that '--default-ring-color' can have.")]
    [InlineData("--color-a: var(--color-b); --color-b: redd;", "'redd' is not a color that '--color-b' can have.")]
    public void Wrong_Value_Is_Logged_Once(string theme, string problem) => Assert.Equal([problem], ProblemsIn(theme));

    [Theory]
    [InlineData("spacing: 5px;", "'spacing' does not start with '--'.")]
    [InlineData("--my-*: red;", "'--my-*' only takes the value initial, not 'red'.")]
    [InlineData("--my.x: 5px;", "'--my.x' is not a valid name.")]
    [InlineData("--my-a: 5px --my-b: red;", "'--my-a' has no semicolon after its value.")]
    [InlineData("--my-a: 1px var(--my-a);", "'--my-a' refers to itself.")]
    [InlineData("--default-font-family: Inter;", "'--default-font-family' is not supported. Set the font on the window instead.")]
    [InlineData("--text-indent-*: initial;", "'--text-indent-*' is not supported yet.")]
    [InlineData("--spacing 5px;", "'--spacing 5px' has no colon between the name and the value.")]
    [InlineData("--color-*: red;", "'--color-*' only takes the value initial, not 'red'.")]
    [InlineData("--color-: red;", "'--color-' is not a valid name.")]
    [InlineData("--color-a--b: red;", "'--color-a--b' is not a valid name.")]
    [InlineData("--color-a: var(--color-b);", "'--color-a' refers to '--color-b', which the theme does not have.")]
    [InlineData("--color-a: var(--spacing);", "'--color-a' refers to '--spacing', which is a length.")]
    [InlineData("/* no end", "A comment has no end.")]
    public void Mistake_Is_Logged_And_Changes_Nothing(string theme, string problem)
    {
        Assert.Equal([problem], ProblemsIn(theme));

        Assert.Equal(new Thickness(16), With<Border>("p-4").Padding);
        Assert.Null(BackgroundOf("bg-brand"));
    }

    // Only a class shows what a name of the app is for.
    [Theory]
    [InlineData("--colour-brand: #0af;")]
    [InlineData("--my-anything: whatever, 5 (x);")]
    [InlineData("--my-size: var(--nothing);")]
    [InlineData("--my-font: \"a; b\";")]
    [InlineData("--my-*: initial;")]
    public void Own_Name_Is_Not_Checked(string theme)
    {
        Assert.Empty(ProblemsIn(theme));

        Assert.Null(BackgroundOf("bg-anything"));
    }

    [Fact]
    public void Variable_Of_Tailwind_Can_Refer_To_An_Own_One()
    {
        Assert.Empty(ProblemsIn("--my-parts: 200 50% 40%; --my-color: hsl(var(--my-parts)); --color-brand: var(--my-color);"));

        Assert.Equal(Color.Parse("#337799"), BackgroundOf("bg-brand"));
        Assert.Null(BackgroundOf("bg-my-color"));
    }

    [Fact]
    public void Variables_That_Refer_To_Each_Other_Are_Logged()
    {
        Assert.Equal(
            ["'--color-a' refers to itself.", "'--color-b' refers to itself."],
            ProblemsIn("--color-a: var(--color-b); --color-b: var(--color-a);"));
    }

    [Fact]
    public void Mistake_Does_Not_Stop_The_Other_Variables()
    {
        Assert.Single(ProblemsIn("--color-brand: #0ag; --spacing: 5px;"));

        Assert.Equal(new Thickness(20), With<Border>("p-4").Padding);
    }

    private sealed class ProblemSink : ILogSink
    {
        public List<string> Problems { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => area == "TwClass";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
            Log(level, area, source, messageTemplate, []);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
        {
            if (source is Application)
            {
                Problems.Add((string)propertyValues[0]!);
            }
        }
    }
}
