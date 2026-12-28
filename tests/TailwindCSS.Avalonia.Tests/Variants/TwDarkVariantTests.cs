using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using TailwindCSS.Avalonia.Colors;

namespace TailwindCSS.Avalonia.Tests.Variants;

/// <summary>
/// The dark: variant, which follows the theme variant that the element really has.
/// </summary>
public class TwDarkVariantTests
{
    private const string Hover = ":pointerover";

    private static void Set(StyledElement element, string pseudoClass, bool on = true) =>
        ((IPseudoClasses)element.Classes).Set(pseudoClass, on);

    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    private static ThemeVariantScope Scope(ThemeVariant theme, Control child) => new() { RequestedThemeVariant = theme, Child = child };

    private static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;

    private static Color Named(string name)
    {
        Assert.True(TailwindColorPalette.TryGetColor(name, out var color));
        return color;
    }

    [Theory]
    [MemberData(nameof(TwVariantTests.Families), MemberType = typeof(TwVariantTests))]
    public void Every_Utility_Family_Follows_Dark(string utility, Type controlType, string propertyName)
    {
        var control = (Control)Activator.CreateInstance(controlType)!;
        var property = AvaloniaPropertyRegistry.Instance.FindRegistered(control, propertyName)!;
        var scope = Scope(ThemeVariant.Light, control);

        Tw.SetClass(control, "dark:" + utility);
        Assert.False(control.IsSet(property));

        scope.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.True(control.IsSet(property));

        scope.RequestedThemeVariant = ThemeVariant.Light;
        Assert.False(control.IsSet(property));
    }

    [Fact]
    public void Dark_Replaces_And_Composes_With_The_Base()
    {
        var border = With<Border>("bg-white p-4 dark:bg-slate-800 dark:pt-8");
        var scope = Scope(ThemeVariant.Light, border);
        Assert.Equal(Named("white"), ColorOf(border.Background));

        scope.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(Named("slate-800"), ColorOf(border.Background));
        Assert.Equal(new Thickness(16, 32, 16, 16), border.Padding);

        scope.RequestedThemeVariant = ThemeVariant.Light;
        Assert.Equal(Named("white"), ColorOf(border.Background));
        Assert.Equal(new Thickness(16), border.Padding);
    }

    [Fact]
    public void Dark_Applies_Once_The_Element_Joins_A_Dark_Tree()
    {
        var border = With<Border>("bg-white dark:bg-black");
        Assert.Equal(Named("white"), ColorOf(border.Background));

        var scope = Scope(ThemeVariant.Dark, border);
        Assert.Equal(Named("black"), ColorOf(border.Background));

        scope.Child = null;
        Assert.Equal(Named("white"), ColorOf(border.Background));

        Scope(ThemeVariant.Light, border);
        Assert.Equal(Named("white"), ColorOf(border.Background));
    }

    [Fact]
    public void The_Nearest_Theme_Decides()
    {
        var outer = With<Border>("dark:p-4");
        var inner = With<Border>("dark:p-4");
        outer.Child = Scope(ThemeVariant.Light, inner);
        Scope(ThemeVariant.Dark, outer);

        Assert.Equal(new Thickness(16), outer.Padding);
        Assert.Equal(default, inner.Padding);
    }

    [Fact]
    public void A_Custom_Theme_Counts_As_Dark_When_It_Inherits_From_Dark()
    {
        var dim = new ThemeVariant("Dim", ThemeVariant.Dark);
        var border = With<Border>("dark:p-4");
        var scope = Scope(new ThemeVariant("Dimmer", dim), border);
        Assert.Equal(new Thickness(16), border.Padding);

        scope.RequestedThemeVariant = new ThemeVariant("Sepia", ThemeVariant.Light);
        Assert.Equal(default, border.Padding);
    }

    [Fact]
    public void State_Wins_Over_Dark_As_Its_Selector_Is_More_Specific()
    {
        var border = With<Border>("hover:bg-red-500 dark:bg-black");
        Scope(ThemeVariant.Dark, border);
        Assert.Equal(Named("black"), ColorOf(border.Background));
        Set(border, Hover);
        Assert.Equal(Named("red-500"), ColorOf(border.Background));
    }

    [Theory]
    [InlineData("dark:hover:bg-red-500")]
    [InlineData("hover:dark:bg-red-500")]
    public void Dark_Stacks_In_Any_Order(string variant)
    {
        var border = With<Border>("bg-white dark:bg-black " + variant);
        var scope = Scope(ThemeVariant.Dark, border);
        Assert.Equal(Named("black"), ColorOf(border.Background));

        Set(border, Hover);
        Assert.Equal(Named("red-500"), ColorOf(border.Background));

        scope.RequestedThemeVariant = ThemeVariant.Light;
        Assert.Equal(Named("white"), ColorOf(border.Background));
    }

    [Fact]
    public void Removing_The_Class_Stops_Following_The_Theme()
    {
        var border = With<Border>("dark:p-4");
        var scope = Scope(ThemeVariant.Dark, border);
        Assert.Equal(new Thickness(16), border.Padding);
        Tw.SetClass(border, null);
        Assert.Equal(default, border.Padding);

        scope.RequestedThemeVariant = ThemeVariant.Light;
        scope.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(default, border.Padding);
    }

    [Fact]
    public void A_Theme_Set_On_The_Element_Itself_Counts()
    {
        var scope = With<ThemeVariantScope>("dark:opacity-50");
        scope.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(0.5, scope.Opacity);
    }

    [Fact]
    public void Scheme_Class_Leaves_Dark_On_The_Same_Element_To_The_Surrounding_Theme()
    {
        var child = With<Border>("dark:p-4");
        var scope = With<ThemeVariantScope>("scheme-dark dark:opacity-50");
        scope.Child = child;
        var outer = Scope(ThemeVariant.Light, scope);
        Assert.Equal(1, scope.Opacity);
        Assert.Equal(new Thickness(16), child.Padding);

        outer.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(0.5, scope.Opacity);
    }

    [Fact]
    public void Scheme_Can_Follow_Or_Invert_The_Surrounding_Theme()
    {
        var follows = With<ThemeVariantScope>("scheme-light dark:scheme-dark");
        var inverts = With<ThemeVariantScope>("scheme-dark dark:scheme-light");
        var flips = With<ThemeVariantScope>("dark:scheme-light");
        var outer = Scope(ThemeVariant.Light, new StackPanel { Children = { follows, inverts, flips } });
        Assert.Equal(ThemeVariant.Light, follows.ActualThemeVariant);
        Assert.Equal(ThemeVariant.Dark, inverts.ActualThemeVariant);

        outer.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(ThemeVariant.Dark, follows.ActualThemeVariant);
        Assert.Equal(ThemeVariant.Light, inverts.ActualThemeVariant);
        Assert.Equal(ThemeVariant.Light, flips.ActualThemeVariant);
    }

    [Fact]
    public void Scheme_Follows_A_New_Parent_And_Forgets_The_Old_One()
    {
        var scope = With<ThemeVariantScope>("scheme-light dark:scheme-dark");
        var old = Scope(ThemeVariant.Dark, scope);
        Assert.Equal(ThemeVariant.Dark, scope.ActualThemeVariant);

        old.Child = null;
        var current = Scope(ThemeVariant.Light, scope);
        Assert.Equal(ThemeVariant.Light, scope.ActualThemeVariant);

        old.RequestedThemeVariant = ThemeVariant.Light;
        old.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(ThemeVariant.Light, scope.ActualThemeVariant);

        current.RequestedThemeVariant = ThemeVariant.Dark;
        Assert.Equal(ThemeVariant.Dark, scope.ActualThemeVariant);
    }
}
