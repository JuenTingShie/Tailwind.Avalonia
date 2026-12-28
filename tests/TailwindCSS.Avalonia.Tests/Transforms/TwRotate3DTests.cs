using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Transformation;

namespace TailwindCSS.Avalonia.Tests.Transforms;

public class TwRotate3DTests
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

    // Without a perspective on the parent, CSS draws a 3D rotation flat: the element only gets narrower or shorter.
    [Theory]
    [InlineData("rotate-x-60", 1, 0.5)]
    [InlineData("-rotate-x-60", 1, 0.5)]
    [InlineData("rotate-x-[180deg]", 1, -1)]
    [InlineData("rotate-y-60", 0.5, 1)]
    [InlineData("rotate-y-180", -1, 1)]
    [InlineData("rotate-y-[0.5turn]", -1, 1)]
    [InlineData("rotate-x-60 rotate-y-60", 0.5, 0.5)]
    [InlineData("rotate-x-60 rotate-x-0", 1, 1)]
    public void Rotates_Around_The_X_And_Y_Axes(string classes, double x, double y)
    {
        var matrix = TransformOf(classes).Value;

        Assert.Equal(x, matrix.M11, 6);
        Assert.Equal(y, matrix.M22, 6);
        Assert.False(matrix.ContainsPerspective());
    }

    [Theory]
    [InlineData("rotate-z-90", 90)]
    [InlineData("-rotate-z-30", -30)]
    [InlineData("rotate-z-[1rad]", 180 / Math.PI)]
    // rotate and transform are separate CSS properties, so both rotations apply.
    [InlineData("rotate-45 rotate-z-30", 75)]
    [InlineData("rotate-none rotate-z-30", 30)]
    [InlineData("rotate-45 rotate-none", 0)]
    public void Rotates_In_The_Plane(string classes, double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);

        AssertMatrix(TransformOf(classes).Value, cos, sin, -sin, cos);
    }

    [Fact]
    public void Applies_The_Axes_In_The_Order_Of_Css()
    {
        // rotateX(60deg) rotateZ(90deg): a point turns in the plane first and tips over afterwards.
        AssertMatrix(TransformOf("rotate-z-90 rotate-x-60").Value, 0, 0.5, -1, 0);
        // rotateX(90deg) rotateY(90deg): the x axis ends up pointing down.
        AssertMatrix(TransformOf("rotate-x-90 rotate-y-90").Value, 0, 1, 0, 0);
    }

    [Fact]
    public void Combines_With_The_Other_Transforms()
    {
        // scale and translate are applied after the 3D rotation, skew before it.
        var matrix = TransformOf("translate-x-4 scale-x-200 rotate-y-60 skew-x-45").Value;

        AssertMatrix(matrix, 1, 0, 1, 1);
        Assert.Equal(16, matrix.M31, 6);
        Assert.Equal(0, matrix.M32, 6);
    }

    [Theory]
    [InlineData("rotate-x-")]
    [InlineData("rotate-y-foo")]
    [InlineData("rotate-z--45")]
    [InlineData("rotate-x-[")]
    [InlineData("rotate-x-[]")]
    [InlineData("rotate-x-none")]
    [InlineData("-rotate-none")]
    public void Ignores_Invalid_Classes(string classes)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Null(border.RenderTransform);
    }

    [Theory]
    [InlineData("rotate-y-0", "rotate-y-180", 0.25, 0.70710678)]
    [InlineData("rotate-y-0", "rotate-y-180", 0.5, 0)]
    [InlineData("rotate-y-180", "scale-100", 0.75, 0.70710678)]
    public void A_Transition_Turns_Through_The_Angles_Between(string from, string to, double progress, double x)
    {
        var matrix = Tw.InterpolateTransform(TransformOf(from), TransformOf(to), progress).Value;

        AssertMatrix(matrix, x, 0, 0, 1);
    }

    [Fact]
    public void A_Transition_Can_Start_Without_A_Transform_And_Be_Interrupted()
    {
        var halfway = Tw.InterpolateTransform(null, TransformOf("rotate-y-120 translate-x-4"), 0.5);
        var back = Tw.InterpolateTransform(halfway, null, 0.5);

        Assert.Equal(0.5, halfway.Value.M11, 6);
        Assert.Equal(8, halfway.Value.M31, 6);
        Assert.Equal(Math.Cos(Math.PI / 6), back.Value.M11, 6);
        Assert.Equal(4, back.Value.M31, 6);
    }

    [Fact]
    public void A_Transition_Accepts_A_Transform_That_No_Class_Made()
    {
        var matrix = Tw.InterpolateTransform(TransformOperations.Parse("translateX(10px)"), TransformOf("translate-x-5"), 0.5).Value;

        Assert.Equal(15, matrix.M31, 6);
    }

    [Theory]
    [InlineData("origin-[33%_75%]", 0.33, 0.75)]
    [InlineData("origin-[25%]", 0.25, 0.5)]
    [InlineData("origin-[top]", 0.5, 0)]
    [InlineData("origin-[bottom_right]", 1, 1)]
    [InlineData("origin-[left_20%]", 0, 0.2)]
    [InlineData("origin-[-50%_150%]", -0.5, 1.5)]
    [InlineData("origin-[0_50%]", 0, 0.5)]
    public void Origin_Accepts_Percentages_And_Keywords(string classes, double x, double y)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Equal(new RelativePoint(x, y, RelativeUnit.Relative), border.RenderTransformOrigin);
    }

    [Theory]
    [InlineData("origin-[10px_20px]", 10, 20)]
    [InlineData("origin-[-1rem_0]", -16, 0)]
    public void Origin_Accepts_Lengths(string classes, double x, double y)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Equal(new RelativePoint(x, y, RelativeUnit.Absolute), border.RenderTransformOrigin);
    }

    // RelativePoint has one unit for both axes, and 10px alone means 10px 50%.
    [Theory]
    [InlineData("origin-[]")]
    [InlineData("origin-[10px]")]
    [InlineData("origin-[10px_50%]")]
    [InlineData("origin-[left_10px]")]
    [InlineData("origin-[left_right]")]
    [InlineData("origin-[10px_20px_30px]")]
    [InlineData("origin-[33%_75%")]
    [InlineData("-origin-[33%_75%]")]
    public void Origin_Ignores_Other_Values(string classes)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.False(border.IsSet(Visual.RenderTransformOriginProperty));
    }
}
