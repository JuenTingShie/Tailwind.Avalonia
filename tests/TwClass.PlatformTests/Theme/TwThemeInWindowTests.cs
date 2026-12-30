using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace TwClass.PlatformTests.Theme;

/// <summary>
/// Theme variables in real windows. Other tests run at the same time and have the same theme, so these only add variables.
/// </summary>
public class TwThemeInWindowTests
{
    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static void RunWithTheme(string theme, Action test) => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        Tw.SetTheme(Application.Current!, theme);

        try
        {
            test();
        }
        finally
        {
            Tw.SetTheme(Application.Current!, null);
        }
    });

    private static void Resize(Window window, double width)
    {
        window.Width = width;
        Dispatcher.UIThread.RunJobs();
        LayoutWindow.Settle(window);
    }

    [Fact]
    public void Breakpoint_Adds_A_Variant() => RunWithTheme("--breakpoint-3xl: 120rem;", static () =>
    {
        var border = With<Border>("3xl:p-3 max-3xl:p-1 min-3xl:mt-2");
        var window = LayoutWindow.Show(border, 1919);
        Assert.Equal(new Thickness(1 * 4), border.Padding);

        Resize(window, 1920);
        Assert.Equal(new Thickness(3 * 4), border.Padding);
        Assert.Equal(8, border.Margin.Top);
        window.Close();
    });

    // Tailwind compares px and rem by their units first. Here the wider one always wins.
    [Fact]
    public void Breakpoints_Are_In_Order_Of_Their_Width() =>
        RunWithTheme("--breakpoint-wide: 1800px; --breakpoint-tablet: 50rem;", static () =>
        {
            var border = With<Border>("wide:p-9 2xl:p-8 tablet:p-5 md:p-4");
            var window = LayoutWindow.Show(border, 790);
            Assert.Equal(16, border.Padding.Left);

            Resize(window, 810);
            Assert.Equal(20, border.Padding.Left);

            Resize(window, 1600);
            Assert.Equal(32, border.Padding.Left);

            Resize(window, 1800);
            Assert.Equal(36, border.Padding.Left);
            window.Close();
        });

    [Fact]
    public void Container_Class_Follows_The_Breakpoints() => RunWithTheme("--breakpoint-3xl: 120rem;", static () =>
    {
        var border = With<Border>("container");
        var window = LayoutWindow.Show(border, 2000);

        Assert.Equal(1920, border.Bounds.Width);

        Tw.SetTheme(Application.Current!, null);
        LayoutWindow.Settle(window);
        Assert.Equal(1536, border.Bounds.Width);
        window.Close();
    });

    [Fact]
    public void Variable_In_A_Class_Works_With_Variants() => RunWithTheme("--spacing-gutter: 18px;", static () =>
    {
        var border = With<Border>("p-1 group-hover:p-(--spacing-gutter) md:mt-(--spacing-gutter) dark:mb-(--spacing-gutter)");
        var group = With<Border>("group");
        group.Child = border;
        var window = LayoutWindow.Show(group, 700);
        Assert.Equal((new Thickness(4), default), (border.Padding, border.Margin));

        ((IPseudoClasses)group.Classes).Set(":pointerover", true);
        Assert.Equal(new Thickness(18), border.Padding);

        ((IPseudoClasses)group.Classes).Set(":pointerover", false);
        Assert.Equal(new Thickness(4), border.Padding);

        Resize(window, 800);
        Assert.Equal(18, border.Margin.Top);

        window.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(18, border.Margin.Bottom);
        window.Close();
    });

    [Fact]
    public void Container_Size_Adds_A_Variant() => RunWithTheme("--container-tile: 300px;", static () =>
    {
        var inside = With<Border>("@tile:p-3");
        var container = With<Border>("@container");
        container.Child = inside;
        var window = LayoutWindow.Show(container, 299);
        Assert.Equal(default, inside.Padding);

        Resize(window, 300);
        Assert.Equal(new Thickness(12), inside.Padding);
        window.Close();
    });

    // The expected values are what Chrome shows for the style sheet of Tailwind.
    [Theory]
    [InlineData("--aspect-photo: 4 / 3;", "aspect-photo", 75)]
    [InlineData("--aspect-photo: 1.25;", "aspect-photo", 80)]
    [InlineData("--aspect-video: 2 / 1;", "aspect-video", 50)]
    [InlineData("--aspect-square: 2 / 1;", "aspect-square", 50)]
    [InlineData("--aspect-video: initial;", "aspect-video", 10)]
    [InlineData("--aspect-*: initial;", "aspect-square", 100)]
    [InlineData("--aspect-photo: 4 / 3;", "aspect-2/1", 50)]
    [InlineData("--aspect-x: 4px;", "aspect-video aspect-x", 10)]
    public void Aspect_Ratio_Is_A_Class(string theme, string classes, double height) => RunWithTheme(theme, () =>
    {
        var border = With<Border>(classes + " self-start");
        border.Child = new Border { Height = 10 };
        var window = LayoutWindow.Show(new Border { Width = 100, Child = border });

        Assert.Equal(height, border.Bounds.Height, 0.5);
        window.Close();
    });

    [Theory]
    [InlineData("--perspective-far: 2000px;", "perspective-far", 2000)]
    [InlineData("--perspective-near: 10rem;", "perspective-near", 160)]
    [InlineData("--perspective-none: 400px;", "perspective-none", 400)]
    [InlineData("--perspective-near: initial;", "perspective-near", null)]
    [InlineData("--perspective-x: red;", "perspective-near perspective-x", null)]
    public void Perspective_Is_A_Class(string theme, string classes, int? distance) => RunWithTheme(theme, () =>
    {
        Assert.Equal(TransformIn(distance is null ? string.Empty : $"perspective-[{distance}px]"), TransformIn(classes));
        Assert.NotEqual(TransformIn("perspective-[161px]"), TransformIn(classes));

        // The child of the element shows it.
        static Matrix TransformIn(string classes)
        {
            var child = With<Border>("rotate-x-45 size-20");
            var parent = With<Border>(classes);
            parent.Child = child;
            var window = LayoutWindow.Show(parent);
            var transform = child.RenderTransform!.Value;
            window.Close();
            return transform;
        }
    });

    [Fact]
    public void Named_Percentage_Is_A_Part_Of_The_Parent() => RunWithTheme("--spacing-half: 50%; --container-third: 30%;", static () =>
    {
        var (first, second) = (With<Border>("w-half"), With<Border>("w-third"));
        var window = LayoutWindow.Show(new StackPanel { Width = 200, Children = { first, second } });

        Assert.Equal((100, 60), (first.Bounds.Width, second.Bounds.Width));
        window.Close();
    });

    [Fact]
    public void Wrong_Breakpoint_Never_Matches() => RunWithTheme("--breakpoint-one: 10em; --breakpoint-two: red;", static () =>
    {
        var border = With<Border>("one:p-1 two:m-1 max-two:m-2");
        var window = LayoutWindow.Show(border, 800);

        Assert.Equal((new Thickness(4), default), (border.Padding, border.Margin));
        window.Close();
    });

    [Theory]
    [InlineData("text-brand", "p-gutter")]
    [InlineData("text-(--color-brand)", "p-(--spacing-gutter)")]
    public void Shown_Elements_Follow_A_New_Theme(string textClass, string paddingClass) => HeadlessPlatformFixture.Run(() =>
    {
        HeadlessPlatformFixture.UseTheme();
        var run = new Run("text");
        Tw.SetClass(run, textClass);
        var text = new TextBlock { Inlines = [run] };
        var inPopup = With<Border>(paddingClass);
        var popup = new Popup { Child = inPopup };
        var window = LayoutWindow.Show(new StackPanel { Children = { text, popup } });
        popup.IsOpen = true;
        LayoutWindow.Settle(window);
        var removed = With<Border>(paddingClass);
        ((StackPanel)window.Content!).Children.Add(removed);
        ((StackPanel)window.Content!).Children.Remove(removed);

        try
        {
            Tw.SetTheme(Application.Current!, "--spacing-gutter: 18px; --color-brand: #0af;");

            Assert.Equal(Color.FromRgb(0, 0xAA, 0xFF), Assert.IsAssignableFrom<ISolidColorBrush>(run.Foreground).Color);
            Assert.Equal(new Thickness(18), inPopup.Padding);

            // An element outside the window waits until it is shown again.
            Assert.Equal(default, removed.Padding);
            ((StackPanel)window.Content!).Children.Add(removed);
            Assert.Equal(new Thickness(18), removed.Padding);
        }
        finally
        {
            Tw.SetTheme(Application.Current!, null);
            popup.IsOpen = false;
            window.Close();
        }
    });

    [Fact]
    public void Element_That_Is_Gone_Is_Not_Kept()
    {
        var gone = Create();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(gone.IsAlive);

        static WeakReference Create()
        {
            WeakReference? reference = null;
            HeadlessPlatformFixture.Run(() => reference = new WeakReference(With<Border>("p-4 hover:p-5")));
            return reference!;
        }
    }
}
