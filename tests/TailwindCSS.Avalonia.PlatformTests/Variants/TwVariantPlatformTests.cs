using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia.PlatformTests.Variants;

/// <summary>
/// Variants on elements in a real window with a theme: input, template parts, transitions and application styles.
/// </summary>
public class TwVariantPlatformTests
{
    private const string Hover = ":pointerover";

    private static void Set(StyledElement element, string pseudoClass, bool on = true) =>
        ((IPseudoClasses)element.Classes).Set(pseudoClass, on);

    private static Color? ColorOf(IBrush? brush) => (brush as ISolidColorBrush)?.Color;

    private static Color Named(string name)
    {
        var probe = new Border();
        Tw.SetClass(probe, "bg-" + name);
        return ColorOf(probe.Background)!.Value;
    }

    private static T Part<T>(Control control, string name)
        where T : Control =>
        control.GetVisualDescendants().OfType<T>().First(part => part.Name == name && part.TemplatedParent == control);

    private static void Show(Control content, Action<Window> test)
    {
        HeadlessPlatformFixture.UseTheme();

        var window = new Window { Width = 400, Height = 300, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        HeadlessPlatformFixture.RemoveThemeFades(window);

        try
        {
            test(window);
        }
        finally
        {
            window.Close();
        }
    }

    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    [Fact]
    public void Real_Pointer_Input_Drives_Hover_And_Active() => HeadlessPlatformFixture.Run(() =>
    {
        var button = With<Button>("w-20 h-10 bg-sky-500 hover:bg-red-500 hover:p-4 active:bg-green-500");
        button.Content = "x";
        Show(new Canvas { Children = { button } }, window =>
        {
            window.MouseMove(new Point(10, 10));
            Assert.Equal(Named("red-500"), ColorOf(Part<ContentPresenter>(button, "PART_ContentPresenter").Background));
            Assert.Equal(new Thickness(16), button.Padding);

            window.MouseDown(new Point(10, 10), MouseButton.Left);
            Assert.Equal(Named("green-500"), ColorOf(Part<ContentPresenter>(button, "PART_ContentPresenter").Background));

            window.MouseUp(new Point(10, 10), MouseButton.Left);
            window.MouseMove(new Point(300, 200));
            Assert.Equal(Named("sky-500"), ColorOf(Part<ContentPresenter>(button, "PART_ContentPresenter").Background));
            Assert.NotEqual(new Thickness(16), button.Padding);
        });
    });

    [Fact]
    public void Focus_Border_Width_Reaches_The_TextBox_Border() => HeadlessPlatformFixture.Run(() =>
    {
        var box = With<TextBox>("border focus:border-4 focus:rounded-lg focus:border-sky-400");
        Show(box, _ =>
        {
            Set(box, ":focus");
            var border = Part<Border>(box, "PART_BorderElement");
            Assert.Equal(new Thickness(4), border.BorderThickness);
            Assert.Equal(new CornerRadius(8), border.CornerRadius);
            Assert.Equal(Named("sky-400"), ColorOf(border.BorderBrush));

            Set(box, ":focus", false);
            Assert.Equal(new Thickness(1), border.BorderThickness);
            Assert.NotEqual(Named("sky-400"), ColorOf(border.BorderBrush));
        });
    });

    [Fact]
    public void State_That_Holds_Before_The_Template_Exists_Is_Visible() => HeadlessPlatformFixture.Run(() =>
    {
        var toggle = With<ToggleButton>("bg-slate-500 checked:bg-emerald-500");
        toggle.IsChecked = true;
        var disabled = With<Button>("bg-slate-500 disabled:bg-gray-400");
        disabled.IsEnabled = false;
        Show(new StackPanel { Children = { toggle, disabled } }, _ =>
        {
            Assert.Equal(Named("emerald-500"), ColorOf(Part<ContentPresenter>(toggle, "PART_ContentPresenter").Background));
            Assert.Equal(Named("gray-400"), ColorOf(Part<ContentPresenter>(disabled, "PART_ContentPresenter").Background));

            Tw.SetClass(toggle, null);
            Assert.NotEqual(Named("emerald-500"), ColorOf(Part<ContentPresenter>(toggle, "PART_ContentPresenter").Background));
        });
    });

    [Fact]
    public void Theme_Pressed_Transform_Does_Not_Win_Over_The_Class() => HeadlessPlatformFixture.Run(() =>
    {
        var button = With<Button>("transition-none active:scale-50");
        Show(button, _ =>
        {
            Set(button, ":pressed");
            Assert.Equal(0.5, button.RenderTransform!.Value.M11, 3);
        });
    });

    [Fact]
    public void Application_Style_Applied_On_Attach_Does_Not_Win() => HeadlessPlatformFixture.Run(() =>
    {
        var style = new Style(x => x.OfType<Border>().Class("app-style-probe").Class(Hover))
        {
            Setters = { new Setter(Border.BackgroundProperty, Brushes.Red) },
        };
        Application.Current!.Styles.Add(style);

        try
        {
            var border = With<Border>("bg-sky-500 hover:p-4 focus:bg-green-500");
            border.Classes.Add("app-style-probe");
            Show(border, _ =>
            {
                Set(border, Hover);
                Assert.Equal(Named("sky-500"), ColorOf(border.Background));
            });
        }
        finally
        {
            Application.Current.Styles.Remove(style);
        }
    });

    [Fact]
    public void Class_From_A_Style_Setter_Supports_Variants() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        var panel = new StackPanel { Children = { border } };
        panel.Styles.Add(new Style(x => x.OfType<Border>())
        {
            Setters = { new Setter(Tw.ClassProperty, "w-10 bg-sky-500 hover:bg-red-500 hover:p-4") },
        });
        Show(panel, _ =>
        {
            Assert.Equal(Named("sky-500"), ColorOf(border.Background));
            Set(border, Hover);
            Assert.Equal(Named("red-500"), ColorOf(border.Background));
            Assert.Equal(new Thickness(16), border.Padding);
        });
    });

    [Fact]
    public void Binding_On_The_Same_Property_Survives() => HeadlessPlatformFixture.Run(() =>
    {
        var source = new Border { IsVisible = true };
        var border = With<Border>("disabled:hidden");
        border.Bind(Visual.IsVisibleProperty, new Binding(nameof(Border.IsVisible)) { Source = source });
        Show(border, _ =>
        {
            border.IsEnabled = false;
            Assert.True(border.IsVisible);
            border.IsEnabled = true;
            source.IsVisible = false;
            Assert.False(border.IsVisible);
        });
    });

    [Fact]
    public void Disabled_Hidden_Works_With_The_Real_State() => HeadlessPlatformFixture.Run(() =>
    {
        var button = With<Button>("disabled:hidden");
        Show(button, _ =>
        {
            button.IsEnabled = false;
            Assert.False(button.IsVisible);
            button.IsEnabled = true;
            Assert.True(button.IsVisible);
        });
    });

    [Fact]
    public void Transition_Runs_Between_States_And_Uses_The_New_State_Timing() => HeadlessPlatformFixture.Run(() =>
    {
        var border = With<Border>("transition-opacity duration-0 opacity-100 hover:duration-10000 hover:opacity-0");
        Show(border, _ =>
        {
            Set(border, Hover);
            Assert.Equal(0, border.GetBaseValue(Visual.OpacityProperty).Value);
            Assert.InRange(border.Opacity, 0.5, 1);
            Set(border, Hover, false);
            Assert.Equal(1, border.GetBaseValue(Visual.OpacityProperty).Value);
        });
    });

    [Fact]
    public void Another_State_Does_Not_Restart_A_Running_Transition() => HeadlessPlatformFixture.Run(() =>
    {
        var border = With<Border>("transition-colors duration-10000 bg-sky-500 hover:bg-red-500 active:p-4");
        Show(border, _ =>
        {
            Set(border, Hover);
            var changes = 0;
            border.PropertyChanged += (_, e) =>
                changes += e.Property == Border.BackgroundProperty || e.Property == Animatable.TransitionsProperty ? 1 : 0;
            Set(border, ":pressed");
            Assert.Equal(new Thickness(16), border.Padding);
            Assert.Equal(0, changes);
        });
    });

    [Fact]
    public void Animation_Starts_And_Stops_With_The_State() => HeadlessPlatformFixture.Run(() =>
    {
        var button = With<Button>("hover:animate-spin focus:p-4");
        Show(button, _ =>
        {
            var before = button.RenderTransform?.Value;
            Assert.Null(Tw.GetActiveAnimation(button));

            Set(button, Hover);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("spin", Tw.GetActiveAnimation(button));
            Assert.True(Tw.IsAnimationRunning(button));

            Set(button, ":focus");
            Assert.True(Tw.IsAnimationRunning(button));

            Set(button, Hover, false);
            Assert.Null(Tw.GetActiveAnimation(button));
            Assert.Null(Tw.GetAnimationError(button));
            Assert.Equal(before, button.RenderTransform?.Value);
        });
    });

    [Fact]
    public void Self_Alignment_Variant_Targets_The_Flex_Property() => HeadlessPlatformFixture.Run(() =>
    {
        var item = With<Border>("hover:self-end");
        Show(new FlexPanel { Children = { item } }, _ =>
        {
            Set(item, Hover);
            Assert.Equal(FlexAlignItems.FlexEnd, Flex.GetAlignSelf(item));
            Assert.False(item.IsSet(global::Avalonia.Layout.Layoutable.VerticalAlignmentProperty));
            Set(item, Hover, false);
            Assert.Null(Flex.GetAlignSelf(item));
        });
    });

    [Fact]
    public void Logical_Edge_Variant_Follows_Flow_Direction() => HeadlessPlatformFixture.Run(() =>
    {
        var border = With<Border>("hover:ms-4");
        Show(border, _ =>
        {
            Set(border, Hover);
            Assert.Equal(new Thickness(16, 0, 0, 0), border.Margin);
            border.FlowDirection = FlowDirection.RightToLeft;
            Assert.Equal(new Thickness(0, 0, 16, 0), border.Margin);
        });
    });

    [Fact]
    public void Structural_Variants_Work_In_A_Virtualized_List() => HeadlessPlatformFixture.Run(() =>
    {
        var list = new ListBox { ItemsSource = Enumerable.Range(0, 500).ToArray() };
        list.Styles.Add(new Style(x => x.OfType<ListBoxItem>())
        {
            Setters = { new Setter(Tw.ClassProperty, "bg-white odd:bg-red-500 first:font-bold") },
        });
        Show(list, _ =>
        {
            void Check()
            {
                foreach (var container in list.GetRealizedContainers())
                {
                    var index = list.IndexFromContainer(container);
                    Assert.Equal(index % 2 == 0 ? Named("red-500") : Named("white"), ColorOf(((ListBoxItem)container).Background));
                    Assert.Equal(index == 0, ((ListBoxItem)container).FontWeight == FontWeight.Bold);
                }
            }

            Check();
            list.ScrollIntoView(301);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(list.GetRealizedContainers(), container => list.IndexFromContainer(container) == 301);
            Check();
        });
    });

    [Fact]
    public void Removed_Child_Is_Not_Kept_Alive_By_Its_Parent() => HeadlessPlatformFixture.Run(() =>
    {
        var panel = new StackPanel();
        var reference = AddAndRemove(panel);

        for (var i = 0; i < 5 && reference.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(reference.IsAlive);
        GC.KeepAlive(panel);

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static WeakReference AddAndRemove(StackPanel panel)
        {
            var child = With<Border>("first:p-4 hover:p-2");
            panel.Children.Add(child);
            Assert.Equal(new Thickness(16), child.Padding);
            panel.Children.Remove(child);
            return new WeakReference(child);
        }
    });

    [Fact]
    public void Object_Position_And_Scroll_Snap_Follow_The_State() => HeadlessPlatformFixture.Run(() =>
    {
        var source = new DrawingImage(
            new GeometryDrawing { Brush = Brushes.Red, Geometry = new RectangleGeometry(new Rect(0, 0, 10, 40)) });
        var image = new Image { Source = source };
        Tw.SetClass(image, "object-cover hover:object-top");
        Show(image, _ =>
        {
            Assert.Same(source, image.Source);
            Set(image, Hover);
            Assert.NotSame(source, image.Source);
            Set(image, Hover, false);
            Assert.Same(source, image.Source);
        });
    });

    [Fact]
    public void Cursor_And_Background_Image_Follow_The_State() => HeadlessPlatformFixture.Run(() =>
    {
        var border = With<Border>(
            "bg-sky-500 hover:cursor-pointer hover:bg-[url(avares://TailwindCSS.Avalonia.PlatformTests/Assets/pattern.png)]");
        Show(border, _ =>
        {
            Set(border, Hover);
            Assert.NotNull(border.Cursor);
            Assert.IsType<DrawingBrush>(border.Background);
            Set(border, Hover, false);
            Assert.Null(border.Cursor);
            Assert.Equal(Named("sky-500"), ColorOf(border.Background));
        });
    });

    [Theory]
    [InlineData(typeof(Button), Hover, "bg", "Background")]
    [InlineData(typeof(Button), Hover, "text", "Foreground")]
    [InlineData(typeof(Button), Hover, "border", "BorderBrush")]
    [InlineData(typeof(Button), ":pressed", "bg", "Background")]
    [InlineData(typeof(ToggleButton), Hover, "bg", "Background")]
    [InlineData(typeof(ListBoxItem), Hover, "bg", "Background")]
    [InlineData(typeof(TextBox), Hover, "bg", "Background")]
    [InlineData(typeof(TextBox), ":focus", "bg", "Background")]
    [InlineData(typeof(TextBox), ":focus", "border", "BorderBrush")]
    public void A_Class_Without_A_Variant_Stays_While_The_Pointer_Or_The_Focus_Is_There(
        Type type, string state, string utility, string property) => HeadlessPlatformFixture.Run(() =>
    {
        foreach (var other in new[] { "", " hover:underline", " dark:p-4" })
        {
            var control = (Control)Activator.CreateInstance(type)!;
            Tw.SetClass(control, $"{utility}-sky-500{other}");
            Show(control, _ =>
            {
                Set(control, state);
                Assert.Equal(Named("sky-500"), ColorOf(PartValue(control, property) as IBrush));

                // Without the class the theme has its own look back.
                Tw.SetClass(control, other);
                Assert.NotEqual(Named("sky-500"), ColorOf(PartValue(control, property) as IBrush));
            });
        }
    });

    [Fact]
    public void A_Focused_TextBox_Keeps_The_Border_Width_And_Corners_Of_Its_Classes() => HeadlessPlatformFixture.Run(() =>
    {
        var box = With<TextBox>("border-4 rounded-lg");
        Show(box, _ =>
        {
            Set(box, ":focus");
            Assert.Equal(new Thickness(4), PartValue(box, "BorderThickness"));
            Assert.Equal(new CornerRadius(8), PartValue(box, "CornerRadius"));
        });
    });

    // Otherwise a button that cannot be used, or the selected item of a list, would look like any other.
    [Theory]
    [InlineData(typeof(Button), ":disabled", "Background")]
    [InlineData(typeof(ToggleButton), ":checked", "Background")]
    [InlineData(typeof(ToggleButton), ":indeterminate", "Background")]
    [InlineData(typeof(ListBoxItem), ":selected", "Background")]
    [InlineData(typeof(TextBox), ":error", "BorderBrush")]
    public void The_Theme_Still_Shows_What_A_Control_Is(Type type, string state, string property) => HeadlessPlatformFixture.Run(() =>
    {
        var plain = (Control)Activator.CreateInstance(type)!;
        var styled = (Control)Activator.CreateInstance(type)!;
        Tw.SetClass(styled, "bg-sky-500 border-sky-500");
        Show(new StackPanel { Children = { plain, styled } }, _ =>
        {
            foreach (var states in new[] { new[] { state }, [state, Hover] })
            {
                Array.ForEach(states, name => { Set(plain, name); Set(styled, name); });
                Assert.Equal(ColorOf(PartValue(plain, property) as IBrush), ColorOf(PartValue(styled, property) as IBrush));

                Array.ForEach(states, name => { Set(plain, name, false); Set(styled, name, false); });
                Assert.Equal(Named("sky-500"), ColorOf(PartValue(styled, property) as IBrush));
            }
        });
    });

    [Theory]
    [InlineData(typeof(TextBox))]
    [InlineData(typeof(ComboBox))]
    [InlineData(typeof(AutoCompleteBox))]
    public void Placeholder_Color_Has_Its_Full_Strength(Type type) => HeadlessPlatformFixture.Run(() =>
    {
        const string Text = "Search";
        var control = (Control)Activator.CreateInstance(type)!;
        control.SetValue(AvaloniaPropertyRegistry.Instance.FindRegistered(control, "PlaceholderText")!, Text);
        Show(control, _ =>
        {
            var placeholder = control.GetVisualDescendants().OfType<TextBlock>().First(block => block.Text == Text && block.IsVisible);
            var themed = placeholder.Opacity;
            Assert.Equal(!HeadlessPlatformFixture.UsesFluent2, themed < 1);

            Tw.SetClass(control, "placeholder:text-rose-400");
            Assert.Equal(1, placeholder.Opacity);
            Assert.Equal(Named("rose-400"), ColorOf(placeholder.Foreground));

            Tw.SetClass(control, "");
            Assert.Equal(themed, placeholder.Opacity);

            Tw.SetClass(control, "placeholder:text-rose-400");
            Assert.Equal(1, placeholder.Opacity);
        });
    });

    private static object? PartValue(Control control, string property)
    {
        var part = control.GetVisualDescendants().OfType<Control>().First(
            part => part.Name is "PART_ContentPresenter" or "PART_BorderElement" && part.TemplatedParent == control);
        return part.GetValue(AvaloniaPropertyRegistry.Instance.FindRegistered(part, property)!);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hover:p-4")]
    public void The_Theme_Shows_Its_Hover_Color_Again_Without_The_Classes(string later) => HeadlessPlatformFixture.Run(() =>
    {
        var plain = new Button();
        var button = With<Button>("bg-slate-500 border-slate-500 hover:bg-sky-500 hover:border-sky-500");
        Show(new StackPanel { Children = { plain, button } }, _ =>
        {
            Set(plain, Hover);
            Set(button, Hover);
            Assert.Equal(Named("sky-500"), ColorOf((IBrush?)PartValue(button, "Background")));

            Tw.SetClass(button, later);
            Assert.Equal(PartValue(plain, "Background"), PartValue(button, "Background"));
            Assert.Equal(PartValue(plain, "BorderBrush"), PartValue(button, "BorderBrush"));
        });
    });

    [Theory]
    [InlineData("bg-red-500 hover:bg-sky-500")]
    [InlineData("bg-red-500 disabled:bg-sky-500")]
    public void Classes_Look_The_Same_Before_And_After_The_Control_Is_Disabled(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var early = With<Button>(classes);
        var late = new Button();
        Show(new StackPanel { Children = { early, late } }, _ =>
        {
            early.IsEnabled = late.IsEnabled = false;
            Tw.SetClass(late, classes);
            Assert.Equal(ColorOf((IBrush?)PartValue(early, "Background")), ColorOf((IBrush?)PartValue(late, "Background")));
        });
    });

    [Fact]
    public void Application_Style_On_A_Template_Part_Does_Not_Win() => HeadlessPlatformFixture.Run(() =>
    {
        Style PartStyle(string state) => new(x => x
            .OfType<Button>().Class("part-style-probe").Class(state)
            .Template()
            .OfType<ContentPresenter>().Name("PART_ContentPresenter"))
        {
            Setters = { new Setter(ContentPresenter.BackgroundProperty, Brushes.Red) },
        };

        Style[] styles = [PartStyle(Hover), PartStyle(":disabled")];
        Application.Current!.Styles.AddRange(styles);

        try
        {
            var hovered = With<Button>("bg-slate-500 hover:bg-sky-500");
            var disabled = With<Button>("bg-slate-500 disabled:bg-gray-400");
            hovered.Classes.Add("part-style-probe");
            disabled.Classes.Add("part-style-probe");
            disabled.IsEnabled = false;
            Show(new StackPanel { Children = { hovered, disabled } }, _ =>
            {
                Set(hovered, Hover);
                Assert.Equal(Named("sky-500"), ColorOf(Part<ContentPresenter>(hovered, "PART_ContentPresenter").Background));
                Assert.Equal(Named("gray-400"), ColorOf(Part<ContentPresenter>(disabled, "PART_ContentPresenter").Background));
            });
        }
        finally
        {
            Application.Current.Styles.RemoveAll(styles);
        }
    });

    [Fact]
    public void Grid_Tracks_Of_The_State_Are_Used_By_Layout() => HeadlessPlatformFixture.Run(() =>
    {
        var second = new Border();
        Grid.SetColumn(second, 1);
        var grid = new Grid { Width = 300, ColumnDefinitions = new ColumnDefinitions("100,*"), Children = { new Border(), second } };
        Tw.SetClass(grid, "hover:grid-cols-2");
        Show(grid, _ =>
        {
            Assert.Equal(100, second.Bounds.X);
            Set(grid, Hover);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(150, second.Bounds.X);
            Set(grid, Hover, false);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(100, second.Bounds.X);
        });
    });

    [Fact]
    public void Transition_Classes_Follow_The_State() => HeadlessPlatformFixture.Run(() =>
    {
        var border = With<Border>("transition-colors hover:transition-opacity");
        Set(border, Hover);
        Assert.Equal(Visual.OpacityProperty, Assert.IsType<DoubleTransition>(Assert.Single(border.Transitions!)).Property);
        Tw.SetClass(border, "hover:transition-opacity");
        Set(border, Hover, false);
        Assert.False(border.IsSet(Animatable.TransitionsProperty));
    });
    [Fact]
    public void Unchanged_Values_Are_Not_Rewritten() => HeadlessPlatformFixture.Run(() =>
    {
        var border = With<Border>(
            "transition blur-sm bg-linear-to-r from-red-500 to-blue-500 bg-sky-500 " +
            "hover:scale-105 hover:transition hover:blur-sm hover:from-red-500");
        var before = (border.Transitions, border.Effect, border.Background);
        Set(border, Hover);
        Assert.NotNull(border.RenderTransform);
        Assert.Same(before.Transitions, border.Transitions);
        Assert.Same(before.Effect, border.Effect);
        Assert.Same(before.Background, border.Background);
    });
}
