using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Styling;
using TailwindCSS.Avalonia.Colors;

namespace TailwindCSS.Avalonia.Tests.Interactivity;

public class TwMiscInteractivityTests
{
    [Theory]
    [InlineData("overscroll-auto", true)]
    [InlineData("overscroll-contain", false)]
    [InlineData("overscroll-none", false)]
    public void SetClass_Overscroll_Sets_Scroll_Chaining(string token, bool expected)
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, token);

        Assert.Equal(expected, viewer.IsScrollChainingEnabled);
    }

    [Fact]
    public void SetClass_Overscroll_Removal_Restores_Default()
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, "overscroll-none");
        Tw.SetClass(viewer, "");

        Assert.True(viewer.IsScrollChainingEnabled);
    }

    [Fact]
    public void SetClass_Scheme_Sets_Requested_Theme_Variant()
    {
        var border = new ThemeVariantScope();

        Tw.SetClass(border, "scheme-dark");
        Assert.Equal(ThemeVariant.Dark, border.RequestedThemeVariant);

        Tw.SetClass(border, "scheme-light");
        Assert.Equal(ThemeVariant.Light, border.RequestedThemeVariant);

        Tw.SetClass(border, "scheme-normal");
        Assert.Equal(ThemeVariant.Default, border.RequestedThemeVariant);

        Tw.SetClass(border, "scheme-only-dark");
        Assert.Equal(ThemeVariant.Dark, border.RequestedThemeVariant);

        Tw.SetClass(border, "scheme-only-light");
        Assert.Equal(ThemeVariant.Light, border.RequestedThemeVariant);
    }

    // Avalonia registers RequestedThemeVariant for every element, but only makes it public on a few.
    [Fact]
    public void SetClass_Scheme_Is_Ignored_On_Other_Elements()
    {
        var border = new Border();

        Tw.SetClass(border, "scheme-dark");

        Assert.False(border.IsSet(ThemeVariantScope.RequestedThemeVariantProperty));
    }

    [Fact]
    public void SetClass_Placeholder_Color_Sets_PlaceholderForeground()
    {
        Assert.True(TailwindColorPalette.TryGetColor("slate-400", out var slate));
        var box = new TextBox();

        Tw.SetClass(box, "placeholder:text-slate-400");

        Assert.Equal(slate, Assert.IsAssignableFrom<ISolidColorBrush>(box.PlaceholderForeground).Color);
    }

    [Fact]
    public void SetClass_TransformNone_Clears_Transform()
    {
        var border = new Border();

        Tw.SetClass(border, "transform-none");

        var transform = Assert.IsType<TransformOperations>(border.RenderTransform);
        Assert.True(transform.IsIdentity);
    }
}
