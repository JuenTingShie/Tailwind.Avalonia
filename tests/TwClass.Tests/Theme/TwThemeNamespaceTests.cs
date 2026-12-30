using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Media;

namespace TwClass.Tests.Theme;

/// <summary>
/// The classes of the variables in a theme. The expected values are what Chrome shows for the style sheet of Tailwind.
/// </summary>
public sealed class TwThemeNamespaceTests : IDisposable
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

    private static Transition<double> OpacityTransition(string classes) =>
        With<Border>(classes).Transitions!.OfType<Transition<double>>().Single(static transition => transition.Property == Visual.OpacityProperty);

    [Theory]
    [InlineData("--radius-card: 12px;", "rounded-card", "12")]
    [InlineData("--radius-card: 12px;", "rounded-t-card", "12,12,0,0")]
    [InlineData("--radius-card: 12px;", "rounded-tl-card", "12,0,0,0")]
    [InlineData("--radius-card: 12px;", "rounded-xs hover:rounded-xl rounded-card!", "12")]
    [InlineData("--radius-lg: 9px;", "rounded-lg", "9")]
    [InlineData("--radius-lg: 9px;", "rounded-xl", "12")]
    [InlineData("--radius-none: 3px;", "rounded-none", "3")]
    [InlineData("--radius-1_5: 0.375rem;", "rounded-1.5", "6")]
    [InlineData("--radius-t-card: 12px;", "rounded-t-card", "12")]
    [InlineData("--radius-card: var(--radius-xl);", "rounded-card", "12")]
    [InlineData("--radius-card: var(--my-radius); --my-radius: 5px;", "rounded-card", "5")]
    [InlineData("--radius-lg: initial;", "rounded-lg", "0")]
    [InlineData("--radius-*: initial;", "rounded-xl", "0")]
    [InlineData("--radius-*: initial;", "rounded-full", "9999")]
    [InlineData("--radius-*: initial; --radius-card: 5px;", "rounded-card", "5")]
    [InlineData("--radius-bad: red;", "rounded-2xl rounded-bad", "0")]
    [InlineData("--radius-bad: -4px;", "rounded-2xl rounded-bad", "0")]
    public void Radius(string theme, string classes, string expected)
    {
        Tw.SetTheme(_application, theme);

        Assert.Equal(CornerRadius.Parse(expected), With<Border>(classes).CornerRadius);
    }

    [Theory]
    [InlineData("--blur-soft: 2px;", "blur-soft", "blur-[2px]")]
    [InlineData("--blur-lg: 1.5rem;", "blur-lg", "blur-[24px]")]
    [InlineData("--blur-none: 3px;", "blur-none", "blur-[3px]")]
    [InlineData("--blur-soft: 0;", "blur-soft", "blur-none")]
    [InlineData("--blur-*: initial;", "blur-lg", "")]
    [InlineData("--blur-*: initial;", "blur-none", "blur-none")]
    [InlineData("--blur-x: red;", "blur-lg blur-x", "")]
    public void Blur(string theme, string classes, string same)
    {
        Tw.SetTheme(_application, theme);

        Assert.Equal(RadiusOf(With<Border>(same).Effect), RadiusOf(With<Border>(classes).Effect));
        Assert.Equal(RadiusOf(With<Border>(Backdrop(same)).BackdropEffect), RadiusOf(With<Border>(Backdrop(classes)).BackdropEffect));

        static double? RadiusOf(IEffect? effect) => (effect as IBlurEffect)?.Radius is > 0 and var radius ? radius : null;
        static string Backdrop(string names) => names.Replace("blur-", "backdrop-blur-", StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("--ease-fluid: cubic-bezier(0.3, 0, 0, 1);", "ease-fluid", "ease-[cubic-bezier(0.3,0,0,1)]")]
    [InlineData("--ease-in: linear;", "ease-in", "ease-linear")]
    [InlineData("--ease-steps: steps(4, start);", "ease-steps", "ease-[steps(4,start)]")]
    [InlineData("--ease-in: initial;", "ease-in", "")]
    [InlineData("--ease-*: initial;", "ease-linear", "ease-linear")]
    [InlineData("--ease-x: 5px;", "ease-in ease-x", "ease-[ease]")]
    public void Ease(string theme, string classes, string same)
    {
        Tw.SetTheme(_application, theme);

        Assert.Equal(OpacityTransition("transition " + same).Easing.Ease(0.3), OpacityTransition("transition " + classes).Easing.Ease(0.3), 1e-9);
    }

    [Theory]
    [InlineData("--default-transition-duration: 300ms;", "", 300, "cubic-bezier(0.4,0,0.2,1)")]
    [InlineData("--default-transition-duration: 0.5s;", "duration-initial", 500, "cubic-bezier(0.4,0,0.2,1)")]
    [InlineData("--default-transition-duration: 300ms;", "duration-75", 75, "cubic-bezier(0.4,0,0.2,1)")]
    [InlineData("--default-transition-timing-function: linear;", "ease-initial", 150, "linear")]
    [InlineData("--default-transition-timing-function: var(--ease-out);", "", 150, "cubic-bezier(0,0,0.2,1)")]
    [InlineData("--default-transition-timing-function: linear;", "ease-in", 150, "cubic-bezier(0.4,0,1,1)")]
    [InlineData("--default-transition-duration: 5px; --default-transition-timing-function: red;", "", 0, "ease")]
    [InlineData("--default-*: initial;", "", 0, "ease")]
    [InlineData("--default-transition-duration: initial;", "", 0, "cubic-bezier(0.4,0,0.2,1)")]
    [InlineData("--*: initial;", "", 0, "ease")]
    public void Transition(string theme, string classes, double milliseconds, string easing)
    {
        var expected = OpacityTransition($"transition ease-[{easing}]").Easing;

        Tw.SetTheme(_application, theme);

        var transition = OpacityTransition("transition " + classes);
        Assert.Equal(milliseconds, transition.Duration.TotalMilliseconds);
        Assert.Equal(expected.Ease(0.3), transition.Easing.Ease(0.3), 1e-9);
    }

    [Fact]
    public void Transitions_Follow_A_New_Theme()
    {
        var border = With<Border>("transition");

        Tw.SetTheme(_application, "--default-transition-duration: 300ms;");
        Assert.All(border.Transitions!.OfType<TransitionBase>(), static transition => Assert.Equal(300, transition.Duration.TotalMilliseconds));

        Tw.SetTheme(_application, null);
        Assert.All(border.Transitions!.OfType<TransitionBase>(), static transition => Assert.Equal(150, transition.Duration.TotalMilliseconds));
    }

    /// <summary>
    /// Every class is the same as another one without the theme.
    /// </summary>
    [Theory]
    [InlineData("--spacing: 1em;", "p-4 -m-2 w-10 pt-px", "p-[80px] -m-[40px] w-[200px] pt-px")]
    [InlineData("--spacing: 1em;", "p-1 pl-1.5", "p-[20px] pl-[30px]")]
    [InlineData("--spacing: 10%;", "w-4 h-2 leading-6", "w-[40%] h-[20%] leading-[60%]")]
    [InlineData("--spacing: -5px;", "p-4 m-4 w-4", "p-0 m-[-20px] w-0")]
    [InlineData("--spacing: -5px;", "-m-4 translate-x-4", "m-[20px] translate-x-[-20px]")]
    [InlineData("--spacing: red;", "p-4 m-4 w-4 max-w-4 leading-6 border-2 p-px", "m-0 p-px border-2")]
    [InlineData("--spacing: red;", "w-0 h-1/2 gap-0", "w-0 h-1/2 gap-0")]
    [InlineData("--spacing: 0;", "w-0 h-4", "w-0")]
    [InlineData("--spacing-g: 2em;", "p-g mt-g", "p-[40px] mt-[40px]")]
    [InlineData("--spacing-n: -5px;", "p-2 p-n m-n", "m-[-5px]")]
    [InlineData("--spacing-n: -5px;", "-m-n", "m-[5px]")]
    [InlineData("--spacing-x: red;", "p-2 p-x w-x", "p-0")]
    [InlineData("--spacing-md: red;", "w-md h-lg", "")]
    [InlineData("--container-md: red;", "w-md max-w-lg min-w-md", "max-w-lg")]
    [InlineData("--container-e: 10em;", "w-e max-w-e", "w-[200px] max-w-[200px]")]
    [InlineData("--color-red-500: #12;", "bg-blue-500 bg-red-500/50 border border-red-500", "border bg-transparent border-current")]
    [InlineData("--color-c: currentcolor;", "bg-c border border-c", "border bg-current border-current")]
    [InlineData("--color-c: currentcolor;", "bg-c/50", "bg-current/50")]
    [InlineData("--spacing-c: red; --color-c: var(--spacing-c);", "bg-c", "bg-[red]")]
    public void Classes_Do_What_Css_Does(string theme, string classes, string same)
    {
        var expected = Describe(same);

        Tw.SetTheme(_application, theme);

        Assert.Equal(expected, Describe(classes));

        static string Describe(string classes)
        {
            var text = new TextBlock { FontSize = 20 };
            var border = new Border();
            Avalonia.Controls.Documents.TextElement.SetFontSize(border, 20);
            Avalonia.Controls.Documents.TextElement.SetForeground(border, Brushes.Navy);
            border.Child = text;
            Tw.SetClass(border, classes);
            Tw.SetClass(text, classes);
            return string.Join(
                "; ", border.Padding, border.Margin, border.Width, border.Height, border.MinWidth, border.MaxWidth, border.BorderThickness,
                (border.Background as ISolidColorBrush)?.Color, (border.BorderBrush as ISolidColorBrush)?.Color, border.RenderTransform?.Value, text.LineHeight, text.Padding, text.Margin);
        }
    }

    [Fact]
    public void Line_Height_After_A_Slash_Follows_The_Unit()
    {
        Tw.SetTheme(_application, "--spacing: 1em;");
        Assert.Equal(84, With<TextBlock>("text-sm/6").LineHeight);

        Tw.SetTheme(_application, "--spacing: red;");
        Assert.Equal(double.NaN, With<TextBlock>("text-sm/6").LineHeight);
    }
}
