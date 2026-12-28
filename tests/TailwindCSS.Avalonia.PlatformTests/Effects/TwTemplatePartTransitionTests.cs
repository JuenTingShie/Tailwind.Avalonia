using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.PlatformTests.Effects;

/// <summary>
/// Transitions on controls whose look is drawn by a part of the theme template, which is what the user sees.
/// </summary>
public class TwTemplatePartTransitionTests
{
    private const string Hover = ":pointerover";

    /// <summary>
    /// Far longer than a test, so that a transition is still at its start when a test looks at it.
    /// </summary>
    private const string Slow = "duration-[1000s] ease-linear";

    private static void Set(StyledElement element, string pseudoClass, bool on = true)
    {
        ((IPseudoClasses)element.Classes).Set(pseudoClass, on);
        Dispatcher.UIThread.RunJobs();
    }

    private static Color ColorOf(object? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color Named(string name)
    {
        var probe = new Border();
        Tw.SetClass(probe, "bg-" + name);
        return ColorOf(probe.Background);
    }

    private static AvaloniaProperty PropertyOf(Control control, string name) =>
        AvaloniaPropertyRegistry.Instance.FindRegistered(control, name)!;

    private static Color ColorOf(Control control, string property) => ColorOf(control.GetValue(PropertyOf(control, property)));

    private static Control PartOf(Control control) => control
        .GetVisualDescendants()
        .OfType<Control>()
        .First(part => part.Name is "PART_ContentPresenter" or "PART_BorderElement" && part.TemplatedParent == control);

    // Every distance is far below the one between the colors in these tests.
    private static void AssertNear(Color expected, Color actual)
    {
        const int tolerance = 3;
        Assert.InRange(actual.R, expected.R - tolerance, expected.R + tolerance);
        Assert.InRange(actual.G, expected.G - tolerance, expected.G + tolerance);
        Assert.InRange(actual.B, expected.B - tolerance, expected.B + tolerance);
    }

    private static void WaitForBackground(Control part, Color color)
    {
        var timer = Stopwatch.StartNew();

        while (ColorOf(part, "Background") != color && timer.Elapsed < TimeSpan.FromSeconds(10))
        {
            Thread.Sleep(10);

            // The headless clock only goes on while something asks to be drawn.
            part.InvalidateVisual();
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private static void Show(Control control, string classes, Action<Control> test, bool keepThemeFades = false)
    {
        HeadlessPlatformFixture.UseTheme();

        Tw.SetClass(control, classes);
        var window = LayoutWindow.Show(new StackPanel { Children = { control } });

        if (!keepThemeFades)
        {
            HeadlessPlatformFixture.RemoveThemeFades(window);
        }

        try
        {
            test(PartOf(control));
        }
        finally
        {
            window.Close();
        }
    }

    [Theory]
    [InlineData(typeof(Button), Hover, "hover", "bg", "Background")]
    [InlineData(typeof(Button), Hover, "hover", "text", "Foreground")]
    [InlineData(typeof(Button), Hover, "hover", "border", "BorderBrush")]
    [InlineData(typeof(Button), ":pressed", "active", "bg", "Background")]
    [InlineData(typeof(Button), ":disabled", "disabled", "bg", "Background")]
    [InlineData(typeof(RepeatButton), Hover, "hover", "bg", "Background")]
    [InlineData(typeof(ToggleButton), Hover, "hover", "bg", "Background")]
    [InlineData(typeof(ToggleButton), ":checked", "checked", "bg", "Background")]
    [InlineData(typeof(ListBoxItem), Hover, "hover", "bg", "Background")]
    [InlineData(typeof(TextBox), Hover, "hover", "bg", "Background")]
    [InlineData(typeof(TextBox), ":focus", "focus", "border", "BorderBrush")]
    public void A_Color_Fades_In_And_Out_On_The_Part(Type type, string state, string variant, string utility, string property) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var control = (Control)Activator.CreateInstance(type)!;
            Show(control, $"transition-colors {Slow} {utility}-slate-600 {variant}:{utility}-emerald-400", part =>
            {
                AssertNear(Named("slate-600"), ColorOf(part, property));

                Set(control, state);
                AssertNear(Named("slate-600"), ColorOf(part, property));

                // Without the transition the change is there at once.
                Tw.SetClass(control, $"transition-none {utility}-slate-600 {variant}:{utility}-emerald-400");
                AssertNear(Named("emerald-400"), ColorOf(part, property));

                Tw.SetClass(control, $"transition-colors {Slow} {utility}-slate-600 {variant}:{utility}-emerald-400");
                Set(control, state, false);
                AssertNear(Named("emerald-400"), ColorOf(part, property));
            });
        });

    [Fact]
    public void A_Color_Goes_Through_The_Ones_In_Between_And_Arrives() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();
        Show(button, "transition-colors duration-300 ease-linear bg-slate-600 hover:bg-emerald-400", part =>
        {
            var seen = new List<Color>();
            part.PropertyChanged += (_, e) =>
            {
                if (e.Property.Name == "Background")
                {
                    seen.Add(ColorOf(e.NewValue));
                }
            };

            Set(button, Hover);
            WaitForBackground(part, Named("emerald-400"));
            Assert.Equal(Named("emerald-400"), ColorOf(part, "Background"));
            Assert.Contains(seen, color => color.G > Named("slate-600").G && color.G < Named("emerald-400").G);
        });
    });

    [Theory]
    [InlineData(typeof(ToggleButton), ":checked", "checked")]
    [InlineData(typeof(ToggleButton), Hover, "hover")]
    [InlineData(typeof(RepeatButton), Hover, "hover")]
    public void A_Fade_Of_The_Theme_Ends_On_The_Color_Of_The_Class(Type type, string state, string variant) => HeadlessPlatformFixture.Run(() =>
    {
        var control = (Control)Activator.CreateInstance(type)!;
        Show(control, $"bg-slate-600 {variant}:bg-emerald-400", part =>
        {
            Set(control, state);
            WaitForBackground(part, Named("emerald-400"));
            Assert.Equal(Named("emerald-400"), ColorOf(part, "Background"));
        }, keepThemeFades: true);
    });

    [Fact]
    public void The_Disabled_Look_Of_The_Theme_Is_Not_Animated() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();
        Show(button, $"transition-colors {Slow} bg-slate-600", part =>
        {
            Set(button, ":disabled");
            Assert.True(button.TryFindResource("ButtonBackgroundDisabled", button.ActualThemeVariant, out var themed));
            Assert.Equal(ColorOf(themed), ColorOf(part, "Background"));
        });
    });

    [Fact]
    public void Corners_And_Border_Width_Move_On_The_Part() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();
        Show(button, $"transition-[border-radius,border-width] {Slow} border rounded-none hover:border-8 hover:rounded-3xl", part =>
        {
            Set(button, Hover);
            Assert.InRange(((Thickness)part.GetValue(PropertyOf(part, "BorderThickness"))!).Left, 1, 1.1);
            Assert.InRange(((CornerRadius)part.GetValue(PropertyOf(part, "CornerRadius"))!).TopLeft, 0, 0.1);
        });
    });

    [Fact]
    public void An_Important_Class_Fades_On_The_Part() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button();
        Show(button, $"transition-colors {Slow} bg-slate-600!", part =>
        {
            Tw.SetClass(button, $"transition-colors {Slow} bg-emerald-400!");
            Dispatcher.UIThread.RunJobs();
            AssertNear(Named("slate-600"), ColorOf(part, "Background"));
        });
    });

    [Fact]
    public void A_Value_Set_On_The_Control_Wins_On_The_Part() => HeadlessPlatformFixture.Run(() =>
    {
        var button = new Button { Background = Brushes.Red };
        Show(button, "hover:bg-emerald-400", part =>
        {
            Set(button, Hover);
            Assert.Equal(Brushes.Red.Color, ColorOf(button, "Background"));
            Assert.Equal(Brushes.Red.Color, ColorOf(part, "Background"));
        });
    });
}
