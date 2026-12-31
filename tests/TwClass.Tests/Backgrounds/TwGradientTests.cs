using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using AvaloniaColors = Avalonia.Media.Colors;

namespace TwClass.Tests.Backgrounds;

public class TwGradientTests
{
    private static LinearGradientBrush GradientOf(Border border) =>
        Assert.IsType<LinearGradientBrush>(border.Background);

    [Fact]
    public void SetClass_Builds_Two_Stop_Gradient()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-r/srgb from-red-500 to-blue-500");

        var brush = GradientOf(border);
        Assert.Equal(2, brush.GradientStops.Count);
        Assert.Equal(Color.Parse("#fb2c36"), brush.GradientStops[0].Color);
        Assert.Equal(0, brush.GradientStops[0].Offset);
        Assert.Equal(1, brush.GradientStops[1].Offset);
    }

    [Fact]
    public void SetClass_Via_Adds_Middle_Stop()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-b/srgb from-red-500 via-white to-blue-500");

        var brush = GradientOf(border);
        Assert.Equal(3, brush.GradientStops.Count);
        Assert.Equal(0.5, brush.GradientStops[1].Offset);
        Assert.Equal(AvaloniaColors.White, brush.GradientStops[1].Color);
    }

    [Theory]
    [InlineData("bg-linear-to-r", 0, 0.5, 1, 0.5)]
    [InlineData("bg-linear-to-l", 1, 0.5, 0, 0.5)]
    [InlineData("bg-linear-to-t", 0.5, 1, 0.5, 0)]
    [InlineData("bg-linear-to-b", 0.5, 0, 0.5, 1)]
    [InlineData("bg-linear-to-tr", 0, 1, 1, 0)]
    [InlineData("bg-linear-to-br", 0, 0, 1, 1)]
    [InlineData("bg-linear-to-bl", 1, 0, 0, 1)]
    [InlineData("bg-linear-to-tl", 1, 1, 0, 0)]
    public void SetClass_Applies_Direction(string direction, double x1, double y1, double x2, double y2)
    {
        var border = new Border();

        Tw.SetClass(border, $"{direction} from-white to-black");

        var brush = GradientOf(border);
        Assert.Equal(new RelativePoint(x1, y1, RelativeUnit.Relative), brush.StartPoint);
        Assert.Equal(new RelativePoint(x2, y2, RelativeUnit.Relative), brush.EndPoint);
    }

    [Fact]
    public void SetClass_Missing_Stop_Is_The_Other_Color_At_Zero_Alpha()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-r from-red-500");

        var brush = GradientOf(border);
        Assert.Equal(Color.Parse("#00fb2c36"), brush.GradientStops[1].Color);
    }

    [Fact]
    public void SetClass_Supports_Opacity_And_Arbitrary_Colors()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-r from-[#ff0000] to-blue-500/50");

        var brush = GradientOf(border);
        Assert.Equal(Color.Parse("#ff0000"), brush.GradientStops[0].Color);
        Assert.Equal(128, brush.GradientStops[^1].Color.A);
    }

    [Fact]
    public void SetClass_Gradient_Replaces_Background_Color()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-red-500 bg-linear-to-r from-white to-black");

        Assert.IsType<LinearGradientBrush>(border.Background);
    }

    // A Run is not a Visual and has no size.
    [Theory]
    [InlineData("bg-linear-45 from-white to-black")]
    [InlineData("bg-linear-to-r from-white to-black bg-origin-padding bg-size-[10px]")]
    public void SetClass_Works_On_A_Run(string classes)
    {
        var run = new Run("text");

        Tw.SetClass(run, classes);

        Assert.NotNull(run.Background);
    }

    [Fact]
    public void SetClass_Stops_Without_Direction_Do_Not_Set_Background()
    {
        var border = new Border();

        Tw.SetClass(border, "from-red-500 to-blue-500");

        Assert.Null(border.Background);
    }

    [Fact]
    public void SetClass_Direction_Without_Stops_Does_Not_Set_Background()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-r");

        Assert.Null(border.Background);
    }

    [Fact]
    public void SetClass_Clears_Gradient_When_Classes_Removed()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-r from-red-500 to-blue-500");
        Tw.SetClass(border, null);

        Assert.Null(border.Background);
    }

    [Fact]
    public void SetClass_Ignores_Invalid_Stop_Colors()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-r from-notacolor to-blue-500");

        var brush = GradientOf(border);
        Assert.Equal(0, brush.GradientStops[0].Color.A);
    }

    private static Border Arranged(string classes, double width, double height)
    {
        var border = new Border { Width = width, Height = height };
        Tw.SetClass(border, classes);
        border.Measure(new Size(width, height));
        border.Arrange(new Rect(0, 0, width, height));
        return border;
    }

    private static void AssertPoint(double x, double y, RelativePoint actual)
    {
        Assert.Equal(RelativeUnit.Relative, actual.Unit);
        Assert.Equal(x, actual.Point.X, 4);
        Assert.Equal(y, actual.Point.Y, 4);
    }

    // The CSS gradient line has the length |width * sin| + |height * cos| and runs through the center.
    [Theory]
    [InlineData("bg-linear-0", 0.5, 1, 0.5, 0)]
    [InlineData("bg-linear-90", 0, 0.5, 1, 0.5)]
    [InlineData("bg-linear-180", 0.5, 0, 0.5, 1)]
    [InlineData("-bg-linear-90", 1, 0.5, 0, 0.5)]
    [InlineData("bg-linear-45", 0.125, 1.25, 0.875, -0.25)]
    [InlineData("bg-linear-[45deg]", 0.125, 1.25, 0.875, -0.25)]
    [InlineData("bg-linear-[0.125turn]", 0.125, 1.25, 0.875, -0.25)]
    [InlineData("-bg-linear-[315deg]", 0.125, 1.25, 0.875, -0.25)]
    public void SetClass_Applies_Linear_Angle(string angle, double x1, double y1, double x2, double y2)
    {
        var brush = GradientOf(Arranged($"{angle} from-white to-black", 200, 100));

        AssertPoint(x1, y1, brush.StartPoint);
        AssertPoint(x2, y2, brush.EndPoint);
    }

    [Fact]
    public void Linear_Angle_Follows_The_Size_Of_The_Element()
    {
        var border = Arranged("bg-linear-45 from-white to-black", 200, 100);
        border.Width = 100;
        border.Measure(new Size(100, 100));
        border.Arrange(new Rect(0, 0, 100, 100));

        AssertPoint(0, 1, GradientOf(border).StartPoint);
        AssertPoint(1, 0, GradientOf(border).EndPoint);
    }

    [Fact]
    public void Direction_After_Angle_Wins_And_Ignores_The_Size()
    {
        var border = Arranged("bg-linear-45 from-white to-black", 200, 100);
        Tw.SetClass(border, "bg-linear-45 bg-linear-to-r from-white to-black");
        border.Width = 100;
        border.Measure(new Size(100, 100));
        border.Arrange(new Rect(0, 0, 100, 100));

        AssertPoint(0, 0.5, GradientOf(border).StartPoint);
        AssertPoint(1, 0.5, GradientOf(border).EndPoint);
    }

    // The CSS default is an ellipse to the farthest corner: sqrt(2) times the distance to the farthest side.
    [Theory]
    [InlineData("bg-radial", 0.5, 0.5, 0.7071, 0.7071)]
    [InlineData("bg-radial-[at_50%_75%]", 0.5, 0.75, 0.7071, 1.0607)]
    [InlineData("bg-radial-[at_25%_25%]", 0.25, 0.25, 1.0607, 1.0607)]
    [InlineData("bg-radial-[at_top_left]", 0, 0, 1.4142, 1.4142)]
    public void SetClass_Builds_Radial_Gradient(string shape, double x, double y, double radiusX, double radiusY)
    {
        var border = new Border();

        Tw.SetClass(border, $"{shape} from-white to-black");

        var brush = Assert.IsType<RadialGradientBrush>(border.Background);
        AssertPoint(x, y, brush.Center);
        AssertPoint(x, y, brush.GradientOrigin);
        Assert.Equal(RelativeUnit.Relative, brush.RadiusX.Unit);
        Assert.Equal(radiusX, brush.RadiusX.Scalar, 4);
        Assert.Equal(RelativeUnit.Relative, brush.RadiusY.Unit);
        Assert.Equal(radiusY, brush.RadiusY.Scalar, 4);
    }

    [Theory]
    [InlineData("bg-conic", 0, 0.5, 0.5)]
    [InlineData("bg-conic-180", 180, 0.5, 0.5)]
    [InlineData("-bg-conic-45", -45, 0.5, 0.5)]
    [InlineData("bg-conic-[from_90deg]", 90, 0.5, 0.5)]
    [InlineData("bg-conic-[at_25%_75%]", 0, 0.25, 0.75)]
    [InlineData("bg-conic-[from_0.25turn_at_25%_75%]", 90, 0.25, 0.75)]
    public void SetClass_Builds_Conic_Gradient(string shape, double angle, double x, double y)
    {
        var border = new Border();

        Tw.SetClass(border, $"{shape} from-white to-black");

        var brush = Assert.IsType<ConicGradientBrush>(border.Background);
        Assert.Equal(angle, brush.Angle, 4);
        AssertPoint(x, y, brush.Center);
    }

    [Theory]
    [InlineData("-bg-linear-to-r")]
    [InlineData("bg-linear-4.5")]
    [InlineData("bg-linear-[45]")]
    [InlineData("bg-linear-[nonsense]")]
    [InlineData("-bg-radial")]
    [InlineData("bg-radial-45")]
    [InlineData("bg-radial-[50%]")]
    [InlineData("-bg-conic")]
    [InlineData("bg-conic-[from_45]")]
    [InlineData("bg-conic-[at_25%_25%_from_45deg]")]
    public void SetClass_Ignores_Invalid_Shapes(string shape)
    {
        var border = new Border();

        Tw.SetClass(border, $"{shape} from-white to-black");

        Assert.Null(border.Background);
    }

    [Theory]
    [InlineData("from-10% via-30% to-90%", 0.1, 0.3, 0.9)]
    [InlineData("via-[12.5%]", 0, 0.125, 1)]
    [InlineData("from-10%", 0.1, 0.5, 1)]
    // As in CSS, a stop cannot come before the one in front of it.
    [InlineData("from-60% to-40%", 0.6, 0.6, 0.6)]
    [InlineData("via-10% via-20%", 0, 0.2, 1)]
    public void SetClass_Applies_Stop_Positions(string positions, double from, double via, double to)
    {
        var border = new Border();

        Tw.SetClass(border, $"bg-linear-to-r/srgb from-red-500 via-white to-blue-500 {positions}");

        Assert.Equal([from, via, to], GradientOf(border).GradientStops.Select(stop => Math.Round(stop.Offset, 6)));
    }

    [Fact]
    public void SetClass_Via_None_Takes_The_Middle_Color_Away()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-r/srgb from-red-500 via-white via-30% to-blue-500 enabled:via-none");

        Assert.Equal([0d, 1d], GradientOf(border).GradientStops.Select(static stop => stop.Offset));
    }

    // Avalonia keeps offsets between 0 and 1, so the visible part of a longer gradient is cut out.
    [Theory]
    [InlineData("to-200%", "#ff000000", "#ff808080")]
    [InlineData("from-[-100%]", "#ff808080", "#ffffffff")]
    [InlineData("from-150% to-200%", "#ff000000", "#ff000000")]
    [InlineData("from-[-100%] to-[-50%]", "#ffffffff", "#ffffffff")]
    public void SetClass_Cuts_Stops_Outside_The_Gradient_Line(string positions, string first, string last)
    {
        var border = new Border();

        Tw.SetClass(border, $"bg-linear-to-r/srgb from-black to-white {positions}");

        var stops = GradientOf(border).GradientStops;
        Assert.Equal((0d, Color.Parse(first)), (stops[0].Offset, stops[0].Color));
        Assert.Equal((1d, Color.Parse(last)), (stops[^1].Offset, stops[^1].Color));
    }

    [Theory]
    [InlineData("from-10.5%")]
    [InlineData("from--10%")]
    [InlineData("from-%")]
    [InlineData("from-[20px]")]
    public void SetClass_Ignores_Invalid_Stop_Positions(string position)
    {
        var border = new Border();

        Tw.SetClass(border, $"bg-linear-to-r from-red-500 to-blue-500 {position}");

        Assert.Equal(0, GradientOf(border).GradientStops[0].Offset);
    }

    [Fact]
    public void SetClass_Positions_Without_Colors_Do_Not_Set_Background()
    {
        var border = new Border();

        Tw.SetClass(border, "bg-linear-to-r from-10% to-90%");

        Assert.Null(border.Background);
    }
}
