using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// The group-* and peer-* variants in real windows: input, templates, popups and elements that move.
/// </summary>
public class TwGroupAndPeerPlatformTests
{
    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static void Hover(StyledElement element, bool on = true) => ((IPseudoClasses)element.Classes).Set(":pointerover", on);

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
    public void Pointer_Over_The_Group_Changes_Its_Content() => ShowNew(() =>
    {
        // Built from the inside out, as code often does.
        var text = With<TextBlock>("text-black group-hover:text-white group-hover:underline");
        var group = With<Border>("group w-40 h-10 bg-slate-100");
        group.Child = new StackPanel { Children = { text } };
        return (new Canvas { Children = { group } }, window =>
        {
            window.MouseMove(new Point(150, 30));
            Assert.Equal(global::Avalonia.Media.Colors.White, ((ISolidColorBrush)text.Foreground!).Color);
            window.MouseMove(new Point(300, 200));
            Assert.Equal(global::Avalonia.Media.Colors.Black, ((ISolidColorBrush)text.Foreground!).Color);
        }
        );
    });

    [Fact]
    public void Peer_Follows_A_Real_CheckBox() => ShowNew(() =>
    {
        var box = With<CheckBox>("peer");
        var details = With<Border>("hidden peer-checked:block");
        return (new StackPanel { Children = { box, details } }, _ =>
        {
            Assert.False(details.IsVisible);
            box.IsChecked = true;
            Assert.True(details.IsVisible);
            box.IsChecked = false;
            Assert.False(details.IsVisible);
        }
        );
    });

    [Fact]
    public void Items_From_A_Template_Have_Their_Own_Group() => ShowNew(() =>
    {
        var list = new ItemsControl
        {
            ItemsSource = new[] { "a", "b" },
            ItemTemplate = new FuncDataTemplate<string>((_, _) =>
            {
                var group = With<Border>("group");
                group.Child = With<Border>("w-1 group-hover:w-2");
                return group;
            }),
        };
        return (list, _ =>
        {
            var groups = list.GetVisualDescendants().OfType<Border>().Where(border => Tw.GetClass(border) == "group").ToArray();
            Assert.Equal(2, groups.Length);
            Hover(groups[1]);
            Assert.Equal(4, groups[0].Child!.Width);
            Assert.Equal(8, groups[1].Child!.Width);
        }
        );
    });

    [Fact]
    public void Content_Of_A_Control_And_Its_Flyout_Belong_To_Its_Group() => ShowNew(() =>
    {
        var content = With<Border>("w-1 group-hover:w-2");
        var flyoutContent = With<Border>("w-1 group-hover:w-2");
        var button = With<Button>("group");
        button.Content = content;
        button.Flyout = new Flyout { Content = flyoutContent };
        return (button, _ =>
        {
            button.Flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            Hover(button);
            Assert.Equal(8, content.Width);
            Assert.Equal(8, flyoutContent.Width);
        }
        );
    });

    [Fact]
    public void Group_State_Reaches_The_Template_Parts() => ShowNew(() =>
    {
        var button = With<Button>("bg-white group-hover:bg-red-500");
        var group = With<Border>("group");
        group.Child = button;
        return (group, _ =>
        {
            Hover(group);
            Hover(button);
            var part = button.GetVisualDescendants().OfType<ContentPresenter>().First(presenter => presenter.TemplatedParent == button);
            Assert.Same(button.Background, part.Background);
        }
        );
    });

    [Fact]
    public void Moved_Subtree_Follows_Its_New_Group() => ShowNew(() =>
    {
        var child = With<Border>("w-1 group-hover:w-2");
        var subtree = new Border { Child = child };
        var first = With<Border>("group");
        var second = With<Border>("group");
        first.Child = subtree;
        return (new StackPanel { Children = { first, second } }, _ =>
        {
            Hover(first);
            Assert.Equal(8, child.Width);
            first.Child = null;
            Assert.Equal(4, child.Width);
            second.Child = subtree;
            Assert.Equal(4, child.Width);
            Hover(second);
            Assert.Equal(8, child.Width);
            Hover(second, false);
            Assert.Equal(4, child.Width);
        }
        );
    });

    [Theory]
    [InlineData("Remove")]
    [InlineData("RemoveAt")]
    [InlineData("Clear")]
    public void Peer_Can_Be_Removed_And_Added_Back(string how) => ShowNew(() =>
    {
        var box = With<CheckBox>("peer");
        var details = With<Border>("w-1 peer-checked:w-2");
        var panel = new StackPanel { Children = { box, details } };
        return (panel, _ =>
        {
            box.IsChecked = true;
            Assert.Equal(8, details.Width);

            switch (how)
            {
                case "Remove":
                    panel.Children.Remove(details);
                    break;
                case "RemoveAt":
                    panel.Children.RemoveAt(1);
                    break;
                default:
                    panel.Children.Clear();
                    panel.Children.Add(box);
                    break;
            }

            Assert.Equal(4, details.Width);
            panel.Children.Add(details);
            Assert.Equal(8, details.Width);
            box.IsChecked = false;
            Assert.Equal(4, details.Width);
        }
        );
    });

    [Theory]
    [InlineData("", "w-1 group-hover:h-2 last-of-type:w-2")]
    [InlineData("group", "w-1 group-last-of-type:w-2")]
    public void Element_With_A_Place_In_Its_Type_Can_Be_Removed(string classes, string childClasses) => ShowNew(() =>
    {
        // The second case looks at the place of the parent, which is the one that is removed.
        var target = With<Border>(childClasses);
        var removed = classes.Length == 0 ? target : With<Border>(classes);

        if (removed != target)
        {
            removed.Child = target;
        }

        var panel = new StackPanel { Children = { new Border(), removed } };
        return (panel, _ =>
        {
            Assert.Equal(8, target.Width);
            panel.Children.Remove(removed);
            Assert.Equal(4, target.Width);
            panel.Children.Add(removed);
            Assert.Equal(8, target.Width);
        }
        );
    });
}
