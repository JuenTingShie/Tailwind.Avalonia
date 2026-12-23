using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaColors = Avalonia.Media.Colors;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// The dark: variant in real windows, switched through the theme of the application.
/// </summary>
public class TwDarkVariantPlatformTests
{
    private const string Hover = ":pointerover";

    private static void Set(StyledElement element, string pseudoClass, bool on = true) =>
        ((IPseudoClasses)element.Classes).Set(pseudoClass, on);

    private static Color? ColorOf(IBrush? brush) => (brush as ISolidColorBrush)?.Color;

    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static void RunInLightApp(Action<Application> test) => HeadlessPlatformFixture.Run(() =>
    {
        var app = Application.Current!;

        if (!app.Styles.OfType<FluentTheme>().Any())
        {
            app.Styles.Add(new FluentTheme());
        }

        var before = app.RequestedThemeVariant;
        app.RequestedThemeVariant = ThemeVariant.Light;

        try
        {
            test(app);
        }
        finally
        {
            app.RequestedThemeVariant = before;
        }
    });

    private static void Show(Window window, Action test)
    {
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            test();
        }
        finally
        {
            window.Close();
        }
    }

    // The theme of the application, and not the one around the element, which is what scheme-normal takes.
    [Fact]
    public void Scheme_Light_Dark_Follows_The_Application() => RunInLightApp(app =>
    {
        var inner = With<ThemeVariantScope>("scheme-light-dark");
        var normal = With<ThemeVariantScope>("scheme-normal");
        var outer = With<ThemeVariantScope>("scheme-dark");
        outer.Child = new StackPanel { Children = { inner, normal } };

        Show(new Window { Content = outer }, () =>
        {
            Assert.Equal(ThemeVariant.Light, inner.ActualThemeVariant);
            Assert.Equal(ThemeVariant.Dark, normal.ActualThemeVariant);

            app.RequestedThemeVariant = ThemeVariant.Dark;
            Assert.Equal(ThemeVariant.Dark, inner.ActualThemeVariant);

            app.RequestedThemeVariant = ThemeVariant.Light;
            Assert.Equal(ThemeVariant.Light, inner.ActualThemeVariant);

            Tw.SetClass(inner, null);
            Assert.Equal(ThemeVariant.Dark, inner.ActualThemeVariant);
        });
    });

    [Fact]
    public void Scheme_Light_Dark_Does_Not_Keep_The_Element_Alive() => RunInLightApp(_ =>
    {
        var element = Create();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(element.IsAlive);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference Create() => new(With<ThemeVariantScope>("scheme-light-dark"));
    });

    [Fact]
    public void Application_Theme_Drives_Dark() => RunInLightApp(app =>
    {
        var border = With<Border>("bg-white dark:bg-black");
        Show(new Window { Content = border }, () =>
        {
            Assert.Equal(AvaloniaColors.White, ColorOf(border.Background));
            app.RequestedThemeVariant = ThemeVariant.Dark;
            Assert.Equal(AvaloniaColors.Black, ColorOf(border.Background));
            app.RequestedThemeVariant = ThemeVariant.Light;
            Assert.Equal(AvaloniaColors.White, ColorOf(border.Background));
        });
    });

    [Fact]
    public void Window_Scheme_Follows_The_Application() => RunInLightApp(app =>
    {
        var window = With<Window>("scheme-light dark:scheme-dark");
        Show(window, () =>
        {
            Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
            app.RequestedThemeVariant = ThemeVariant.Dark;
            Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);
            app.RequestedThemeVariant = ThemeVariant.Light;
            Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
        });
    });

    [Fact]
    public void Dark_Alone_Leaves_The_Theme_Hover_Visible_Like_A_Base_Class() => RunInLightApp(app =>
    {
        var plain = With<Button>("bg-black");
        var dark = With<Button>("bg-white dark:bg-black");
        var hover = With<Button>("bg-white dark:bg-black dark:hover:bg-red-500");
        Show(new Window { Content = new StackPanel { Children = { plain, dark, hover } } }, () =>
        {
            app.RequestedThemeVariant = ThemeVariant.Dark;
            Assert.Equal(AvaloniaColors.Black, ColorOf(PartBackground(dark)));

            foreach (var button in new[] { plain, dark, hover })
            {
                Set(button, Hover);
            }

            Assert.NotEqual(AvaloniaColors.Black, ColorOf(PartBackground(plain)));
            Assert.Equal(ColorOf(PartBackground(plain)), ColorOf(PartBackground(dark)));
            Assert.Equal(ColorOf(With<Border>("bg-red-500").Background), ColorOf(PartBackground(hover)));
        });
    });

    [Fact]
    public void Theme_Switch_Runs_The_Transition() => RunInLightApp(app =>
    {
        var border = With<Border>("transition-opacity duration-10000 opacity-100 dark:opacity-0");
        Show(new Window { Content = border }, () =>
        {
            app.RequestedThemeVariant = ThemeVariant.Dark;
            Assert.Equal(0, border.GetBaseValue(Visual.OpacityProperty).Value);
            Assert.InRange(border.Opacity, 0.5, 1);
        });
    });

    [Fact]
    public void Opening_In_A_Dark_Application_Does_Not_Animate() => RunInLightApp(app =>
    {
        app.RequestedThemeVariant = ThemeVariant.Dark;
        var border = With<Border>("transition-opacity duration-10000 opacity-100 dark:opacity-0");
        Show(new Window { Content = border }, () => Assert.Equal(0, border.Opacity));
    });

    [Fact]
    public void Application_Does_Not_Keep_A_Closed_Window_Alive() => RunInLightApp(_ =>
    {
        var plain = OpenAndClose(string.Empty);
        var tracked = OpenAndClose("scheme-light dark:scheme-dark");

        // The last window stays referenced as the most recent one until another takes its place.
        OpenAndClose(string.Empty);
        Dispatcher.UIThread.RunJobs();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Without the classes nothing holds on to the window, so the second check says something about the classes.
        Assert.False(plain.IsAlive);
        Assert.False(tracked.IsAlive);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference OpenAndClose(string classes)
    {
        var window = With<Window>(classes);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.Close();
        return new WeakReference(window);
    }

    private static IBrush? PartBackground(Button button) => button
        .GetVisualDescendants()
        .OfType<ContentPresenter>()
        .First(part => part.Name == "PART_ContentPresenter" && part.TemplatedParent == button)
        .Background;
}
