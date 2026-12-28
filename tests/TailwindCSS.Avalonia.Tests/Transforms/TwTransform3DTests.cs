using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Transforms;

public class TwTransform3DTests
{
    private static ITransform TransformOf(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return border.RenderTransform!;
    }

    private static void AssertMatrix(Matrix matrix, double m11, double m12, double m21, double m22)
    {
        Assert.Equal(m11, matrix.M11, 6);
        Assert.Equal(m12, matrix.M12, 6);
        Assert.Equal(m21, matrix.M21, 6);
        Assert.Equal(m22, matrix.M22, 6);
    }

    // Depth is only visible in a perspective, as in CSS.
    [Theory]
    [InlineData("translate-z-10", 1)]
    [InlineData("-translate-z-px", 1)]
    [InlineData("translate-z-[30px]", 1)]
    [InlineData("scale-z-50", 1)]
    [InlineData("-scale-z-[1.5]", 1)]
    [InlineData("scale-3d", 1)]
    [InlineData("rotate-y-60 translate-z-10 scale-z-50", 0.5)]
    public void Depth_Is_Flat_Without_A_Perspective(string classes, double x)
    {
        var matrix = TransformOf(classes).Value;

        AssertMatrix(matrix, x, 0, 0, 1);
        Assert.Equal(new Point(0, 0), matrix.Transform(new Point(0, 0)));
        Assert.False(matrix.ContainsPerspective());
    }

    [Theory]
    [InlineData("rotate-[x_60deg]", 1, 0, 0, 0.5)]
    [InlineData("rotate-[y_60deg]", 0.5, 0, 0, 1)]
    [InlineData("rotate-[z_90deg]", 0, 1, -1, 0)]
    [InlineData("rotate-[60deg_x]", 1, 0, 0, 0.5)]
    [InlineData("rotate-[2_0_0_60deg]", 1, 0, 0, 0.5)]
    [InlineData("rotate-[0_0_-3_90deg]", 0, -1, 1, 0)]
    // A third of a turn around the diagonal takes x to y and y to z.
    [InlineData("rotate-[1_1_1_120deg]", 0, 1, 0, 0)]
    // Without a direction there is no axis to turn around.
    [InlineData("rotate-[0_0_0_45deg]", 1, 0, 0, 1)]
    [InlineData("rotate-[x_60deg] rotate-none", 1, 0, 0, 1)]
    [InlineData("rotate-[x_60deg] rotate-90", 0, 1, -1, 0)]
    // rotate is applied after scale and after the rotations of the transform property.
    [InlineData("rotate-[x_60deg] rotate-z-90", 0, 0.5, -1, 0)]
    [InlineData("rotate-[1_1_1_120deg] scale-x-200", 0, 2, 0, 0)]
    public void Rotates_Around_Any_Axis(string classes, double m11, double m12, double m21, double m22) =>
        AssertMatrix(TransformOf(classes).Value, m11, m12, m21, m22);

    [Theory]
    [InlineData("translate-z-")]
    [InlineData("translate-z-foo")]
    [InlineData("translate-z-full")]
    [InlineData("translate-z-1/2")]
    [InlineData("translate-3d")]
    [InlineData("scale-z-")]
    [InlineData("scale-z-foo")]
    [InlineData("-scale-3d")]
    [InlineData("rotate-[x]")]
    [InlineData("rotate-[x_45]")]
    [InlineData("rotate-[w_45deg]")]
    [InlineData("rotate-[1_0_45deg]")]
    [InlineData("rotate-[1_0_0_0_45deg]")]
    [InlineData("rotate-[1_a_0_45deg]")]
    [InlineData("rotate-[45deg_45deg]")]
    [InlineData("-rotate-[x_45deg]")]
    [InlineData("rotate-x-[x_45deg]")]
    public void Ignores_Invalid_Classes(string classes)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Null(border.RenderTransform);
    }

    [Theory]
    [InlineData("rotate-[y_0deg]", "rotate-[y_180deg]", 0.25, 0.70710678, 0, 0, 1)]
    // An end that is not turned has no axis of its own.
    [InlineData("scale-100", "rotate-[y_120deg]", 0.5, 0.5, 0, 0, 1)]
    [InlineData("rotate-[y_120deg]", "rotate-none", 0.5, 0.5, 0, 0, 1)]
    // Between two axes, the element takes the shortest way.
    [InlineData("rotate-[x_90deg]", "rotate-[y_90deg]", 0.5, 2 / 3d, 1 / 3d, 1 / 3d, 2 / 3d)]
    public void A_Transition_Turns_Around_The_Axis(
        string from, string to, double progress, double m11, double m12, double m21, double m22) =>
        AssertMatrix(Tw.InterpolateTransform(TransformOf(from), TransformOf(to), progress).Value, m11, m12, m21, m22);
}
