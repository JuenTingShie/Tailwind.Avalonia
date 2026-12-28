using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Transforms;

public class TwTransformFunctionTests
{
    private static ITransform? TransformOf(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return border.RenderTransform;
    }

    private static void AssertMatrix(Matrix matrix, double m11, double m12, double m21, double m22, double m31, double m32)
    {
        double[] expected = [m11, m12, m21, m22, m31, m32];
        double[] actual = [matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M31, matrix.M32];
        Assert.Equal(expected, actual, (first, second) => Math.Abs(first - second) < 1e-6);
    }

    [Theory]
    [InlineData("transform-[translate(10px,-1rem)]", 1, 0, 0, 1, 10, -16)]
    [InlineData("transform-[translate(10px)]", 1, 0, 0, 1, 10, 0)]
    [InlineData("transform-[translateX(10px)]", 1, 0, 0, 1, 10, 0)]
    [InlineData("transform-[translateY(10px)]", 1, 0, 0, 1, 0, 10)]
    [InlineData("transform-[translate3d(1px,2px,3px)]", 1, 0, 0, 1, 1, 2)]
    [InlineData("transform-[scale(1.5)]", 1.5, 0, 0, 1.5, 0, 0)]
    [InlineData("transform-[scale(1.5,_-50%)]", 1.5, 0, 0, -0.5, 0, 0)]
    [InlineData("transform-[scaleX(2)]", 2, 0, 0, 1, 0, 0)]
    [InlineData("transform-[scaleY(2)]", 1, 0, 0, 2, 0, 0)]
    [InlineData("transform-[scale3d(2,3,4)]", 2, 0, 0, 3, 0, 0)]
    [InlineData("transform-[rotate(90deg)]", 0, 1, -1, 0, 0, 0)]
    [InlineData("transform-[rotateZ(-0.25turn)]", 0, -1, 1, 0, 0, 0)]
    [InlineData("transform-[rotate(0)]", 1, 0, 0, 1, 0, 0)]
    [InlineData("transform-[rotateX(60deg)]", 1, 0, 0, 0.5, 0, 0)]
    [InlineData("transform-[rotateY(60deg)]", 0.5, 0, 0, 1, 0, 0)]
    [InlineData("transform-[rotate3d(1,1,1,120deg)]", 0, 1, 0, 0, 0, 0)]
    [InlineData("transform-[skewX(45deg)]", 1, 0, 1, 1, 0, 0)]
    [InlineData("transform-[skewY(45deg)]", 1, 1, 0, 1, 0, 0)]
    [InlineData("transform-[skew(45deg)]", 1, 0, 1, 1, 0, 0)]
    [InlineData("transform-[matrix(1,2,3,4,5,6)]", 1, 2, 3, 4, 5, 6)]
    [InlineData("transform-[matrix3d(1,2,0,0,3,4,0,0,0,0,1,0,5,6,0,1)]", 1, 2, 3, 4, 5, 6)]
    [InlineData("transform-[TRANSLATEX(10px)]", 1, 0, 0, 1, 10, 0)]
    // The first function is the outermost: the second translation runs along the turned axis.
    [InlineData("transform-[translateX(10px)_rotate(90deg)]", 0, 1, -1, 0, 10, 0)]
    [InlineData("transform-[rotate(90deg)_translateX(10px)]", 0, 1, -1, 0, 0, 10)]
    [InlineData("transform-[rotate(90deg)translateX(10px)]", 0, 1, -1, 0, 0, 10)]
    // The classes with a CSS property of their own stay, and are applied afterwards.
    [InlineData("transform-[rotate(90deg)] translate-x-1 scale-x-200", 0, 1, -2, 0, 4, 0)]
    [InlineData("translate-x-1 rotate-90 transform-[translateX(10px)]", 0, 1, -1, 0, 4, 10)]
    public void Applies_Css_Functions(string classes, double m11, double m12, double m21, double m22, double m31, double m32) =>
        AssertMatrix(TransformOf(classes)!.Value, m11, m12, m21, m22, m31, m32);

    [Fact]
    public void Perspective_Enlarges_What_Is_Closer()
    {
        var closer = TransformOf("transform-[perspective(100px)_translateZ(50px)]")!.Value;
        var turned = TransformOf("transform-[perspective(100px)_rotateY(90deg)]")!.Value;
        var behind = TransformOf("transform-[perspective(100px)_translateZ(150px)]")!.Value;

        AssertMatrix(closer, 2, 0, 0, 2, 0, 0);
        Assert.False(closer.ContainsPerspective());

        // The left side comes 50px towards the viewer, so its height doubles.
        Assert.Equal(20, turned.Transform(new Point(-50, 10)).Y, 6);
        AssertMatrix(behind, 0, 0, 0, 0, 0, 0);
    }

    // skew-* and rotate-x-* also set the transform property of CSS, so the last class counts.
    [Theory]
    [InlineData("skew-x-45 transform-[scaleX(2)]", 2, 0, 0, 1)]
    [InlineData("transform-[scaleX(2)] skew-x-45", 1, 0, 1, 1)]
    [InlineData("transform-[scaleX(2)] rotate-y-60", 0.5, 0, 0, 1)]
    [InlineData("rotate-x-60 transform-none", 1, 0, 0, 1)]
    [InlineData("rotate-x-60 transform-[none]", 1, 0, 0, 1)]
    [InlineData("transform-[scaleX(2)] transform-[scaleY(2)]", 1, 0, 0, 2)]
    // Unlike rotate-*, scale-* and translate-*, which are properties of their own.
    [InlineData("rotate-90 transform-none", 0, 1, -1, 0)]
    [InlineData("scale-50 transform-none", 0.5, 0, 0, 0.5)]
    public void Shares_The_Transform_Property(string classes, double m11, double m12, double m21, double m22) =>
        AssertMatrix(TransformOf(classes)!.Value, m11, m12, m21, m22, 0, 0);

    [Theory]
    [InlineData("transform-[]")]
    [InlineData("transform-[_]")]
    [InlineData("transform-[foo(1)]")]
    [InlineData("transform-[rotate]")]
    [InlineData("transform-[rotate()]")]
    [InlineData("transform-[rotate(45)]")]
    [InlineData("transform-[rotate(45deg]")]
    [InlineData("transform-[rotate(45deg))]")]
    [InlineData("transform-[rotate(45deg)_foo]")]
    [InlineData("transform-[)rotate(45deg)]")]
    [InlineData("transform-[translateZ(10%)]")]
    [InlineData("transform-[translate(1px,2px,3px)]")]
    [InlineData("transform-[scale()]")]
    [InlineData("transform-[scale(%)]")]
    [InlineData("transform-[scale(-)]")]
    [InlineData("transform-[matrix(1,2,3,4,5)]")]
    [InlineData("transform-[matrix(1,2,3,4,5,)]")]
    [InlineData("transform-[perspective(-1px)]")]
    [InlineData("transform-rotate(45deg)")]
    [InlineData("-transform-[rotate(45deg)]")]
    [InlineData("transform-gpu")]
    [InlineData("-scale-none")]
    [InlineData("-translate-none")]
    [InlineData("scale-[%]")]
    [InlineData("scale-[-]")]
    [InlineData("scale-[1_2_3_4]")]
    [InlineData("scale-[1_x]")]
    [InlineData("-scale-[1_2]")]
    [InlineData("scale-x-[1_2]")]
    public void Ignores_Invalid_Classes(string classes) => Assert.Null(TransformOf(classes));

    [Theory]
    [InlineData("scale-[50%]", 0.5, 0.5)]
    [InlineData("scale-[-50%]", -0.5, -0.5)]
    [InlineData("-scale-[50%]", -0.5, -0.5)]
    [InlineData("scale-x-[12.5%]", 0.125, 1)]
    [InlineData("-scale-y-[150%]", 1, -1.5)]
    [InlineData("scale-[1.2_80%]", 1.2, 0.8)]
    [InlineData("scale-[1.2_80%_2]", 1.2, 0.8)]
    [InlineData("scale-150 scale-none", 1, 1)]
    [InlineData("scale-none scale-150", 1.5, 1.5)]
    public void Scales(string classes, double x, double y) => AssertMatrix(TransformOf(classes)!.Value, x, 0, 0, y, 0, 0);

    [Fact]
    public void None_Only_Takes_Its_Own_Property_Back()
    {
        AssertMatrix(TransformOf("translate-x-4 -translate-y-1/2 translate-z-4 scale-50 translate-none")!.Value, 0.5, 0, 0, 0.5, 0, 0);
        AssertMatrix(TransformOf("translate-x-4 scale-50 scale-none")!.Value, 1, 0, 0, 1, 16, 0);
        AssertMatrix(TransformOf("translate-none")!.Value, 1, 0, 0, 1, 0, 0);
    }

    [Theory]
    // Function by function: a half turn goes through a quarter turn instead of shrinking to nothing.
    [InlineData("", "transform-[rotate(180deg)]", 0, 1, -1, 0, 0)]
    [InlineData("transform-none", "transform-[translateX(10px)_scale(3)]", 2, 0, 0, 2, 5)]
    [InlineData("transform-[translateX(10px)]", "transform-[translateX(20px)_rotate(180deg)]", 0, 1, -1, 0, 15)]
    [InlineData("transform-[translateX(10px)]", "translate-x-5", 1, 0, 0, 1, 15)]
    [InlineData("transform-[rotateX(0deg)]", "rotate-x-120", 1, 0, 0, 0.5, 0)]
    // Different functions are mixed as matrices.
    [InlineData("transform-[translateX(10px)]", "transform-[scale(3)]", 2, 0, 0, 2, 5)]
    [InlineData("transform-[matrix(1,0,0,1,10,0)]", "transform-[matrix(3,0,0,3,0,0)]", 2, 0, 0, 2, 5)]
    public void Transitions_Mix_The_Functions(string from, string to, double m11, double m12, double m21, double m22, double m31) =>
        AssertMatrix(Tw.InterpolateTransform(TransformOf(from), TransformOf(to), 0.5).Value, m11, m12, m21, m22, m31, 0);
}
