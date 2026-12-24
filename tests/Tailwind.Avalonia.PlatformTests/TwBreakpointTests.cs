using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// Breakpoints and the parts that important classes reach, in real windows.
/// </summary>
public class TwBreakpointTests
{
    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    // Popups need the overlay layer of a themed window.
    private static void RunThemed(Action test) => HeadlessPlatformFixture.Run(() =>
    {
        if (!Application.Current!.Styles.OfType<FluentTheme>().Any())
        {
            Application.Current.Styles.Add(new FluentTheme());
        }

        test();
    });

    private static void Resize(Window window, double width)
    {
        window.Width = width;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(width, window.ClientSize.Width);
    }

    private static void ShowBorder(double width, string classes, Action<Window, Border> test) => RunThemed(() =>
    {
        var border = With<Border>(classes);
        var window = new Window { Width = width, Height = 300, Content = border };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            test(window, border);
        }
        finally
        {
            window.Close();
        }
    });

    [Theory]
    [InlineData("sm", 640)]
    [InlineData("md", 768)]
    [InlineData("lg", 1024)]
    [InlineData("xl", 1280)]
    [InlineData("2xl", 1536)]
    [InlineData("min-md", 768)]
    [InlineData("min-[600px]", 600)]
    [InlineData("min-[50rem]", 800)]
    public void Applies_From_Its_Width_Up(string variant, double width) =>
        ShowBorder(width - 1, $"p-1 {variant}:p-4", (window, border) =>
        {
            Assert.Equal(new Thickness(4), border.Padding);
            Resize(window, width);
            Assert.Equal(new Thickness(16), border.Padding);
            Resize(window, width - 1);
            Assert.Equal(new Thickness(4), border.Padding);
        });

    [Theory]
    [InlineData("max-md", 768)]
    [InlineData("max-[600px]", 600)]
    public void Max_Applies_Below_Its_Width(string variant, double width) =>
        ShowBorder(width, $"p-1 {variant}:p-4", (window, border) =>
        {
            Assert.Equal(new Thickness(4), border.Padding);
            Resize(window, width - 1);
            Assert.Equal(new Thickness(16), border.Padding);
        });

    [Theory]
    [InlineData("lg:p-4 md:p-2", 16)]
    [InlineData("max-lg:p-2 max-2xl:p-1 p-4", 4)]
    [InlineData("md:max-2xl:p-4 md:p-2", 16)]
    [InlineData("md:max-lg:p-4 md:p-2", 8)]
    [InlineData("hover:p-4 md:p-2", 16)]
    [InlineData("md:hover:p-4 hover:p-2", 16)]
    [InlineData("md:p-4! hover:p-2", 16)]
    public void Overlapping_Variants_Apply_In_Order(string classes, double expected) =>
        ShowBorder(1100, classes, (_, border) =>
        {
            ((IPseudoClasses)border.Classes).Set(":pointerover", true);
            Assert.Equal(new Thickness(expected), border.Padding);
        });

    [Theory]
    [InlineData("min-[600]:p-4")]
    [InlineData("min-[50%]:p-4")]
    [InlineData("min-3xl:p-4")]
    [InlineData("[600px]:p-4")]
    public void Unknown_Breakpoints_Are_Ignored(string classes) =>
        ShowBorder(1100, classes, static (_, border) => Assert.Equal(default, border.Padding));

    [Fact]
    public void Nothing_Applies_Outside_A_Window() => RunThemed(() =>
        Assert.Equal(new Thickness(4), With<Border>("p-1 md:p-4 max-md:p-8").Padding));

    [Fact]
    public void Element_Follows_The_Window_It_Moves_To() => RunThemed(() =>
    {
        var border = With<Border>("p-1 md:p-4");
        var wide = new Window { Width = 1000, Height = 300, Content = border };
        var narrow = new Window { Width = 500, Height = 300 };
        wide.Show();
        narrow.Show();
        Assert.Equal(new Thickness(16), border.Padding);
        wide.Content = null;
        narrow.Content = border;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new Thickness(4), border.Padding);
        wide.Close();
        narrow.Close();
    });

    [Fact]
    public void Popup_Content_Follows_The_Window() => RunThemed(() =>
    {
        var content = With<Border>("p-1 md:p-4");
        var popup = new Popup { Child = content };
        var owner = new Panel { Children = { popup } };
        popup.PlacementTarget = owner;
        var window = new Window { Width = 1000, Height = 300, Content = owner };
        window.Show();
        popup.IsOpen = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(popup.IsOpen);
        Assert.Equal(new Thickness(16), content.Padding);
        popup.IsOpen = false;
        window.Close();
    });

    // The headless platform shows popups inside the window, but its windows can act as one.
    [Fact]
    public void Popup_Window_Is_Not_The_Viewport() => RunThemed(() =>
    {
        var content = With<Border>("p-1 md:p-4");
        var window = new Window { Width = 1000, Height = 300 };
        window.Show();
        var popup = new PopupRoot(window, Assert.IsAssignableFrom<IPopupImpl>(new Window { Width = 300 }.PlatformImpl))
        {
            Content = content,
        };
        popup.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new Thickness(16), content.Padding);
        popup.Dispose();
        window.Close();
    });

    [Fact]
    public void Flyout_And_ToolTip_Content_Follow_The_Window() => RunThemed(() =>
    {
        var flyoutContent = With<Border>("p-1 md:p-4");
        var tipContent = With<Border>("p-1 md:p-4");
        var button = new Button { Flyout = new Flyout { Content = flyoutContent } };
        ToolTip.SetTip(button, tipContent);
        var window = new Window { Width = 1000, Height = 300, Content = button };
        window.Show();
        button.Flyout.ShowAt(button);
        ToolTip.SetIsOpen(button, true);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new Thickness(16), flyoutContent.Padding);
        Assert.Equal(new Thickness(16), tipContent.Padding);
        window.Close();
    });

    [Fact]
    public void Opening_In_A_Wide_Window_Does_Not_Animate() =>
        ShowBorder(1000, "transition-opacity duration-10000 opacity-100 md:opacity-0", (window, border) =>
        {
            Assert.Equal(0, border.Opacity);
            Resize(window, 500);
            Assert.InRange(border.Opacity, 0, 0.5);
            Assert.Equal(1, border.GetBaseValue(Visual.OpacityProperty).Value);
        });

    [Fact]
    public void Window_Can_Use_Breakpoints_Itself() => RunThemed(() =>
    {
        var window = With<Window>("p-1 md:p-4");
        window.Width = 1000;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new Thickness(16), window.Padding);
        window.Close();
    });

    // A subscription would also keep the element alive as long as the window.
    [Fact]
    public void Removed_Element_Stops_Watching_The_Window() => RunThemed(() =>
    {
        var border = With<Border>("p-1 md:p-4");
        var window = new Window { Width = 1000, Height = 300, Content = border };
        window.Show();
        window.Content = null;
        Resize(window, 500);
        Assert.Equal(new Thickness(16), border.Padding);
        window.Close();
    });

    [Fact]
    public void Window_That_Changes_Its_Own_Breakpoint_Does_Not_Hang() => RunThemed(() =>
    {
        var window = With<Window>("w-[1000px] md:w-[500px]");
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.Close();
    });

    [Theory]
    [InlineData("bg-red-500!", true)]
    [InlineData("bg-white hover:bg-white bg-red-500!", true)]
    [InlineData("md:bg-red-500!", true)]
    [InlineData("md:bg-red-500", false)]
    [InlineData("bg-red-500", false)]
    public void Important_Class_Hides_The_Disabled_Look_Of_The_Theme(string classes, bool isHidden) => RunThemed(() =>
    {
        var button = With<Button>(classes);
        var window = new Window { Width = 1000, Height = 300, Content = button };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        ((IPseudoClasses)button.Classes).Set(":disabled", true);
        var part = button.GetVisualDescendants().OfType<ContentPresenter>().First(presenter => presenter.TemplatedParent == button);
        var red = Assert.IsAssignableFrom<ISolidColorBrush>(With<Border>("bg-red-500").Background).Color;
        Assert.Equal(isHidden, (part.Background as ISolidColorBrush)?.Color == red);

        Tw.SetClass(button, null);
        Assert.NotEqual(red, (part.Background as ISolidColorBrush)?.Color);
        window.Close();
    });
}
