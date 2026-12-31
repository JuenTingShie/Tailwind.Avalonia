using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TwClass.Tests.Effects;

public class TwMaskTests
{
    private const double Precision = 1e-6;

    private static Border WithClass(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return border;
    }

    /// <summary>
    /// The gradient that a mask of only one gradient draws on the box of the element.
    /// </summary>
    private static IBrush? GradientOf(Border border) =>
        Assert.IsType<GeometryDrawing>(Assert.IsType<DrawingBrush>(border.OpacityMask).Drawing).Brush;

    private static void AssertStops(IBrush? mask, params (Color Color, double Offset)[] expected)
    {
        var stops = Assert.IsAssignableFrom<GradientBrush>(mask).GradientStops;
        Assert.Equal(expected, stops.Select(static stop => (stop.Color, Math.Round(stop.Offset, 6))));
    }

    [Theory]
    [InlineData("mask-t-from-0%", 0.5, 1, 0.5, 0)]
    [InlineData("mask-r-from-0%", 0, 0.5, 1, 0.5)]
    [InlineData("mask-b-from-0%", 0.5, 0, 0.5, 1)]
    [InlineData("mask-l-from-0%", 1, 0.5, 0, 0.5)]
    [InlineData("mask-linear-from-0%", 0.5, 1, 0.5, 0)]
    [InlineData("mask-linear-90 mask-linear-from-0%", 0, 0.5, 1, 0.5)]
    [InlineData("mask-linear-90", 0, 0.5, 1, 0.5)]
    [InlineData("-mask-linear-90", 1, 0.5, 0, 0.5)]
    [InlineData("mask-linear-[0.25turn]", 0, 0.5, 1, 0.5)]
    public void Linear_Mask_Has_The_Direction_Of_The_Class(string classes, double x1, double y1, double x2, double y2)
    {
        var brush = Assert.IsType<LinearGradientBrush>(GradientOf(WithClass(classes)));

        Assert.Equal(x1, brush.StartPoint.Point.X, Precision);
        Assert.Equal(y1, brush.StartPoint.Point.Y, Precision);
        Assert.Equal(x2, brush.EndPoint.Point.X, Precision);
        Assert.Equal(y2, brush.EndPoint.Point.Y, Precision);
    }

    [Theory]
    [InlineData("mask-b-from-20%", 0.2, 1)]
    [InlineData("mask-b-to-80%", 0, 0.8)]
    [InlineData("mask-b-from-20% mask-b-to-80%", 0.2, 0.8)]
    [InlineData("mask-b-from-[12%]", 0.12, 1)]
    [InlineData("mask-b-from-[length:12.5%]", 0.125, 1)]
    [InlineData("mask-linear-45 mask-linear-from-60% mask-linear-to-80%", 0.6, 0.8)]
    [InlineData("mask-radial-from-60% mask-radial-to-80%", 0.6, 0.8)]
    [InlineData("mask-conic-from-75% mask-conic-to-75%", 0.75, 0.75)]
    public void Stops_Run_From_Black_To_Transparent(string classes, double from, double to) =>
        AssertStops(GradientOf(WithClass(classes)), (AvaloniaColors.Black, from), (Color.FromArgb(0, 0, 0, 0), to));

    [Fact]
    public void Stop_Colors_Can_Be_Set() =>
        AssertStops(
            GradientOf(WithClass("mask-b-from-transparent mask-b-to-black/50")),
            (Color.FromArgb(0, 0, 0, 0), 0),
            (Color.FromArgb(128, 0, 0, 0), 1));

    [Theory]
    [InlineData("mask-conic-90")]
    [InlineData("mask-conic-90 mask-conic-from-0%")]
    [InlineData("mask-conic-[0.25turn]")]
    public void Conic_Mask_Starts_At_The_Angle(string classes) =>
        Assert.Equal(90, Assert.IsType<ConicGradientBrush>(GradientOf(WithClass(classes))).Angle, Precision);

    [Theory]
    [InlineData("mask-radial-at-center", 0.5, 0.5)]
    [InlineData("mask-radial-at-top-left", 0, 0)]
    [InlineData("mask-radial-at-top", 0.5, 0)]
    [InlineData("mask-radial-at-top-right", 1, 0)]
    [InlineData("mask-radial-at-left", 0, 0.5)]
    [InlineData("mask-radial-at-right", 1, 0.5)]
    [InlineData("mask-radial-at-bottom-left", 0, 1)]
    [InlineData("mask-radial-at-bottom", 0.5, 1)]
    [InlineData("mask-radial-at-bottom-right", 1, 1)]
    [InlineData("mask-radial-at-[30%_70%]", 0.3, 0.7)]
    public void Radial_Mask_Has_The_Center_Of_The_Class(string position, double x, double y)
    {
        var brush = Assert.IsType<RadialGradientBrush>(GradientOf(WithClass(position + " mask-radial-from-50%")));

        Assert.Equal(new RelativePoint(x, y, RelativeUnit.Relative), brush.Center);
        Assert.Equal(brush.Center, brush.GradientOrigin);
    }

    [Theory]
    [InlineData("mask-none")]
    [InlineData("mask-b-from-50% mask-none")]
    [InlineData("mask-circle")]
    [InlineData("mask-radial-at-top")]
    [InlineData("mask-radial-closest-side")]
    [InlineData("mask-cover mask-center mask-no-repeat")]
    [InlineData("mask-conic-from-4")]
    [InlineData("mask-b-from-px")]
    [InlineData("mask-b-from-1.5%")]
    [InlineData("mask-b-from-0.3")]
    [InlineData("-mask-b-from-50%")]
    [InlineData("mask-b")]
    [InlineData("mask-linear")]
    [InlineData("mask-linear-[45]")]
    [InlineData("mask-radial")]
    [InlineData("mask-radial-from-50% mask-radial-[40px]")]
    [InlineData("mask-circle mask-radial-from-50% mask-radial-[50%]")]
    [InlineData("mask-radial-from-50% mask-radial-[10%_auto]")]
    [InlineData("mask-circle mask-radial-from-50% mask-radial-[10px_auto]")]
    public void Does_Not_Mask(string classes) => Assert.Null(WithClass(classes).OpacityMask);

    [Fact]
    public void None_Wins_Over_A_Gradient() =>
        Assert.Null(WithClass("mask-none mask-b-from-50%").OpacityMask);

    [Theory]
    [InlineData("mask-x-from-50%")]
    [InlineData("mask-y-from-50%")]
    [InlineData("mask-r-from-80% mask-b-from-80%")]
    [InlineData("mask-b-from-50% mask-radial-from-80%")]
    [InlineData("mask-linear-45 mask-conic-90")]
    public void Several_Gradients_Become_One_Drawing(string classes) =>
        Assert.IsType<DrawingGroup>(Assert.IsType<DrawingBrush>(WithClass(classes).OpacityMask).Drawing);

    [Fact]
    public void An_Angle_Replaces_The_Edges()
    {
        Assert.IsType<LinearGradientBrush>(GradientOf(WithClass("mask-x-from-50% mask-linear-90")));
        Assert.IsType<LinearGradientBrush>(GradientOf(WithClass("mask-linear-90 mask-x-from-50%")));
    }

    [Fact]
    public void A_Variant_Changes_The_Mask_While_It_Applies()
    {
        var border = WithClass("mask-b-from-50% hover:mask-b-from-20%");

        ((IPseudoClasses)border.Classes).Set(":pointerover", true);
        AssertStops(GradientOf(border), (AvaloniaColors.Black, 0.2), (Color.FromArgb(0, 0, 0, 0), 1));

        ((IPseudoClasses)border.Classes).Set(":pointerover", false);
        AssertStops(GradientOf(border), (AvaloniaColors.Black, 0.5), (Color.FromArgb(0, 0, 0, 0), 1));

        Tw.SetClass(border, "mask-b-from-50% hover:mask-none");
        ((IPseudoClasses)border.Classes).Set(":pointerover", true);
        Assert.Null(border.OpacityMask);
    }

    [Fact]
    public void Removing_The_Class_Removes_The_Mask()
    {
        var border = WithClass("mask-b-from-50%");
        Assert.NotNull(border.OpacityMask);

        Tw.SetClass(border, "");

        Assert.Null(border.OpacityMask);
    }
}
