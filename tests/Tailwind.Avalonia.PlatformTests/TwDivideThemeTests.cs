using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Themes.Fluent;

namespace Tailwind.Avalonia.PlatformTests;

public class TwDivideThemeTests
{
    private static readonly Thickness Line = new(0, 0, 0, 2);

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

    private static Thickness[] Widths(ItemsControl list) => Enumerable.Range(0, list.ItemCount)
        .Select(index => ((ListBoxItem)list.ContainerFromIndex(index)!).BorderThickness)
        .ToArray();

    [Fact]
    public void Divides_The_Items_Of_A_List_And_Follows_Its_Source() => HeadlessPlatformFixture.Run(() =>
    {
        var items = new ObservableCollection<string> { "a", "b", "c" };
        var list = new ListBox { ItemsSource = items };
        Tw.SetClass(list, "divide-y-2 divide-red-500");
        var window = Show(list);
        Assert.Equal([Line, Line, default], Widths(list));

        items.Add("d");
        window.UpdateLayout();
        Assert.Equal([Line, Line, Line, default], Widths(list));

        items.RemoveAt(3);
        items.Move(0, 2);
        window.UpdateLayout();
        Assert.Equal([Line, Line, default], Widths(list));
        window.Close();
    });

    [Fact]
    public void Follows_The_Containers_Of_A_Virtualizing_List() => HeadlessPlatformFixture.Run(() =>
    {
        var list = new ListBox { ItemsSource = Enumerable.Range(0, 200).ToArray(), Height = 200 };
        Tw.SetClass(list, "divide-y-2");
        var window = Show(list);

        list.ScrollIntoView(199);
        window.UpdateLayout();

        Assert.Equal(default, ((ListBoxItem)list.ContainerFromIndex(199)!).BorderThickness);
        Assert.Equal(Line, ((ListBoxItem)list.ContainerFromIndex(198)!).BorderThickness);

        list.ScrollIntoView(0);
        window.UpdateLayout();

        foreach (var container in list.GetRealizedContainers())
        {
            Assert.Equal(list.IndexFromContainer(container) == 199 ? default : Line, ((ListBoxItem)container).BorderThickness);
        }

        window.Close();
    });

    [Fact]
    public void Wins_Over_The_Border_Of_The_Theme() => HeadlessPlatformFixture.Run(() =>
    {
        var buttons = new StackPanel { Children = { new Button { Content = "a" }, new Button { Content = "b" } } };
        Tw.SetClass(buttons, "divide-y-2 divide-[#ff0000]");
        var window = Show(buttons);
        var button = (Button)buttons.Children[0];

        Assert.Equal(Line, button.BorderThickness);
        Assert.Equal(global::Avalonia.Media.Colors.Red, ((ISolidColorBrush)button.BorderBrush!).Color);
        window.Close();
    });
}
