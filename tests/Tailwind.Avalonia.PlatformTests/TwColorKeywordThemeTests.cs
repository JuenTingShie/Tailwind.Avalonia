using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.VisualTree;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// The colors current and inherit inside a control that has a template of the theme.
/// </summary>
public class TwColorKeywordThemeTests
{
    private static Window Show(Control content)
    {
        if (Application.Current!.Styles.OfType<FluentTheme>().FirstOrDefault() is null)
        {
            Application.Current.Styles.Add(new FluentTheme());
        }

        var window = new Window { Content = content, Width = 300, Height = 300 };
        window.Show();
        window.UpdateLayout();
        return window;
    }

    private static Color ColorOf(IBrush? brush) => Assert.IsType<ISolidColorBrush>(brush, exactMatch: false).Color;

    [Fact]
    public void An_Icon_In_A_Button_Follows_Its_Hover_Color() => HeadlessPlatformFixture.Run(() =>
    {
        var icon = new Rectangle { Width = 10, Height = 10 };
        var text = new TextBlock { Foreground = Brushes.Gray, Text = "Save" };
        Tw.SetClass(icon, "fill-current");
        Tw.SetClass(text, "text-inherit text-[50%]");
        var button = new Button { Content = new StackPanel { Children = { icon, text } } };
        Tw.SetClass(button, "text-[40px] text-[#ff0000] hover:text-[#00ff00]");
        var window = Show(button);

        Assert.Equal(Color.Parse("#ff0000"), ColorOf(icon.Fill));
        Assert.Equal(Color.Parse("#ff0000"), ColorOf(text.Foreground));
        Assert.Equal(20, text.FontSize);

        ((IPseudoClasses)button.Classes).Set(":pointerover", true);
        Assert.Equal(Color.Parse("#00ff00"), ColorOf(icon.Fill));
        Assert.Equal(Color.Parse("#00ff00"), ColorOf(text.Foreground));

        ((IPseudoClasses)button.Classes).Set(":pointerover", false);
        Assert.Equal(Color.Parse("#ff0000"), ColorOf(icon.Fill));
        window.Close();
    });

    // The theme gives the text of a hovered button a color on a part of the template only.
    [Fact]
    public void Text_Inherit_Follows_The_Part_Of_The_Template_Around_It() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { Text = "Save" };
        Tw.SetClass(text, "text-inherit");
        var window = Show(new Button { Content = text });
        var part = text.FindAncestorOfType<ContentPresenter>()!;

        part.Foreground = Brushes.Lime;

        Assert.Equal(Brushes.Lime.Color, ColorOf(text.Foreground));
        window.Close();
    });

    [Fact]
    public void An_Element_That_Left_The_Window_Lets_Go_Of_Its_Parents() => HeadlessPlatformFixture.Run(() =>
    {
        var child = new Border();
        Tw.SetClass(child, "bg-inherit fill-current ring-2");
        var parent = new Border { Child = child, Background = Brushes.Red };
        TextElement.SetForeground(parent, Brushes.Red);
        var window = Show(parent);

        parent.Child = null;
        parent.Background = Brushes.Lime;

        Assert.Equal(0, ColorOf(child.Background).A);
        window.Close();
    });
}
