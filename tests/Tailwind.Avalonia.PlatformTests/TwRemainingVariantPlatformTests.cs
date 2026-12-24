using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// The variants that need a window: orientation, contrast, starting, lists and real input.
/// </summary>
public class TwRemainingVariantPlatformTests
{
    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static void ShowNew(Func<(Control Content, Action<Window> Test)> create) => HeadlessPlatformFixture.Run(() =>
    {
        if (!Application.Current!.Styles.OfType<FluentTheme>().Any())
        {
            Application.Current.Styles.Add(new FluentTheme());
        }

        var (content, test) = create();
        var window = new Window { Width = 400, Height = 300, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            test(window);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void Orientation_And_Opposite_Breakpoints_Follow_The_Window() => ShowNew(() =>
    {
        var border = With<Border>("portrait:w-2 landscape:w-4 not-portrait:h-4 not-md:min-w-2 not-max-md:min-w-4");
        return (border, window =>
        {
            Assert.Equal((16, 16, 8), (border.Width, border.Height, border.MinWidth));
            (window.Width, window.Height) = (800, 900);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((8, double.NaN, 16), (border.Width, border.Height, border.MinWidth));
        }
        );
    });

    [Fact]
    public void Not_Dark_Follows_The_Theme() => ShowNew(() =>
    {
        var border = With<Border>("not-dark:w-2 dark:w-4");
        var scope = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Dark, Child = border };
        return (scope, _ =>
        {
            Assert.Equal(16, border.Width);
            scope.RequestedThemeVariant = ThemeVariant.Light;
            Assert.Equal(8, border.Width);
        }
        );
    });

    [Fact]
    public void Contrast_More_Follows_The_System() => ShowNew(() =>
    {
        var border = With<Border>("contrast-more:w-2 not-contrast-more:w-4");
        return (border, _ =>
        {
            Assert.Equal(16, border.Width);
            Assert.Equal(ColorContrastPreference.NoPreference, Application.Current!.PlatformSettings!.GetColorValues().ContrastPreference);
        }
        );
    });

    [Fact]
    public void Starting_Animates_The_First_Appearance_And_Every_Later_One() => ShowNew(() =>
    {
        var border = With<Border>("size-10 opacity-100 starting:opacity-0 transition-opacity duration-1000");
        var steady = With<Border>("size-10 opacity-100 starting:opacity-0");
        var panel = new StackPanel { Children = { border, steady } };
        return (panel, _ =>
        {
            Assert.True(border.Opacity < 0.9, $"Opacity is {border.Opacity}");
            Assert.Equal(1, steady.Opacity);

            border.IsVisible = false;
            Assert.Equal(0, border.Opacity);
            border.IsVisible = true;
            Assert.Equal(0, border.Opacity);
            steady.IsVisible = false;
            steady.IsVisible = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, steady.Opacity);
        }
        );
    });

    [Fact]
    public void Starting_Works_With_Hidden() => ShowNew(() =>
    {
        var box = With<CheckBox>("peer");
        var border = With<Border>("hidden peer-checked:block starting:opacity-0");
        return (new StackPanel { Children = { box, border } }, _ =>
        {
            box.IsChecked = true;
            Assert.True(border.IsVisible);
            Assert.Equal(0, border.Opacity);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, border.Opacity);
        }
        );
    });

    [Fact]
    public void Class_Added_Later_Does_Not_Start_Again() => ShowNew(() =>
    {
        var border = new Border();
        return (border, _ =>
        {
            Tw.SetClass(border, "starting:opacity-0");
            Assert.Equal(1, border.Opacity);
        }
        );
    });

    [Fact]
    public void Selected_Item_And_Position_In_A_List() => ShowNew(() =>
    {
        var list = new ListBox { ItemsSource = Enumerable.Range(0, 1000).ToArray(), Height = 200 };
        Tw.SetClass(list, "*:aria-selected:font-bold *:nth-3:italic *:nth-last-1:underline");
        return (list, _ =>
        {
            list.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            ListBoxItem At(int index) => (ListBoxItem)list.ContainerFromIndex(index)!;
            Assert.Equal(FontWeight.Bold, At(1).FontWeight);
            Assert.NotEqual(FontWeight.Bold, At(0).FontWeight);
            Assert.Equal([2], Enumerable.Range(0, 5).Where(index => At(index).FontStyle == FontStyle.Italic));

            list.ScrollIntoView(500);
            Dispatcher.UIThread.RunJobs();
            Assert.All(list.GetRealizedContainers(), item => Assert.NotEqual(FontWeight.Bold, item.GetValue(TextBlock.FontWeightProperty)));
            Assert.DoesNotContain(list.GetRealizedContainers(), static item => ((ListBoxItem)item).FontStyle == FontStyle.Italic);
        }
        );
    });

    [Fact]
    public void Has_Focus_Follows_Real_Input() => ShowNew(() =>
    {
        var box = new TextBox();
        var card = With<Border>("w-40 has-focus:w-48");
        card.Child = new StackPanel { Children = { box, new Button() } };
        return (card, _ =>
        {
            Assert.Equal(160, card.Width);
            box.Focus();
            Assert.Equal(192, card.Width);
        }
        );
    });

    [Fact]
    public void Star_On_A_Panel_Keeps_The_Hover_Look_Of_The_Theme() => ShowNew(() =>
    {
        var button = new Button { Content = "a" };
        var panel = With<StackPanel>("*:bg-white");
        panel.Children.Add(button);
        return (panel, _ =>
        {
            Assert.Equal(global::Avalonia.Media.Colors.White, ((ISolidColorBrush)button.Background!).Color);
            Tw.SetClass(panel, null);
            Assert.NotEqual(global::Avalonia.Media.Colors.White, (button.Background as ISolidColorBrush)?.Color);
        }
        );
    });

    [Fact]
    public void Element_That_Left_Is_Not_Kept_Alive() => HeadlessPlatformFixture.Run(() =>
    {
        var panel = With<StackPanel>("group *:p-1 has-checked:p-2");
        var weak = AddAndRemove(panel);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(weak.IsAlive);

        static WeakReference AddAndRemove(StackPanel panel)
        {
            var child = With<Border>("in-hover:p-4 group-hover:p-2 nth-2:p-3 contrast-more:p-1");
            panel.Children.Add(child);
            panel.Children.Clear();
            return new WeakReference(child);
        }
    });

    [Theory]
    [InlineData("starting:hidden", true)]
    [InlineData("starting:hidden starting:opacity-0", true)]
    [InlineData("hidden starting:block", false)]
    public void Starting_Does_Not_Decide_Whether_An_Element_Is_Shown(string classes, bool isVisible) => ShowNew(() =>
    {
        var border = With<Border>("size-10 " + classes);
        return (new StackPanel { Children = { border } }, _ =>
        {
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((isVisible, 1), (border.IsVisible, border.Opacity));

            if (isVisible)
            {
                border.IsVisible = false;
                border.ClearValue(Visual.IsVisibleProperty);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal((true, 1), (border.IsVisible, border.Opacity));
            }
        }
        );
    });
}
