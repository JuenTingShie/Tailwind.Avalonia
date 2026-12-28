using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Layout;

public class TwPositionTests
{
    [Theory]
    [InlineData("left-4", 16, double.NaN, double.NaN, double.NaN)]
    [InlineData("top-2", double.NaN, 8, double.NaN, double.NaN)]
    [InlineData("right-[10px]", double.NaN, double.NaN, 10, double.NaN)]
    [InlineData("bottom-1", double.NaN, double.NaN, double.NaN, 4)]
    [InlineData("-left-2", -8, double.NaN, double.NaN, double.NaN)]
    [InlineData("inset-0", 0, 0, 0, 0)]
    [InlineData("inset-x-2", 8, double.NaN, 8, double.NaN)]
    [InlineData("inset-y-3", double.NaN, 12, double.NaN, 12)]
    [InlineData("inset-s-4", 16, double.NaN, double.NaN, double.NaN)]
    [InlineData("-inset-e-4", double.NaN, double.NaN, -16, double.NaN)]
    [InlineData("inset-bs-[10px]", double.NaN, 10, double.NaN, double.NaN)]
    [InlineData("inset-be-px", double.NaN, double.NaN, double.NaN, 1)]
    [InlineData("inset-2 top-auto", 8, double.NaN, 8, 8)]
    [InlineData("inset-2 inset-x-auto", double.NaN, 8, double.NaN, 8)]
    [InlineData("inset-2 inset-e-auto inset-bs-auto", 8, double.NaN, double.NaN, 8)]
    [InlineData("inset-2 inset-auto", double.NaN, double.NaN, double.NaN, double.NaN)]
    [InlineData("inset-2 -top-auto", 8, 8, 8, 8)]
    public void SetClass_Positions_Element_In_Canvas(string className, double left, double top, double right, double bottom)
    {
        var border = new Border();

        Tw.SetClass(border, className);

        Assert.Equal(left, Canvas.GetLeft(border));
        Assert.Equal(top, Canvas.GetTop(border));
        Assert.Equal(right, Canvas.GetRight(border));
        Assert.Equal(bottom, Canvas.GetBottom(border));
    }

    [Fact]
    public void Logical_Sides_Follow_The_Flow_Direction_Of_The_Element()
    {
        var border = new Border { FlowDirection = FlowDirection.RightToLeft };

        Tw.SetClass(border, "inset-s-4 inset-e-2");
        Assert.Equal((8d, 16d), (Canvas.GetLeft(border), Canvas.GetRight(border)));

        border.FlowDirection = FlowDirection.LeftToRight;
        Assert.Equal((16d, 8d), (Canvas.GetLeft(border), Canvas.GetRight(border)));
    }

    // A right-to-left canvas is drawn mirrored, so its left side on the screen is Canvas.Right.
    [Theory]
    [InlineData("transition-[left] left-4", "Left", "Right")]
    [InlineData("transition-[right] right-4", "Right", "Left")]
    public void Transition_Of_A_Side_Animates_The_Property_That_The_Side_Sets(string className, string normal, string mirrored)
    {
        var border = new Border();
        var canvas = new Canvas { Children = { border } };
        Tw.SetClass(border, className);
        AssertSets(normal);

        canvas.FlowDirection = FlowDirection.RightToLeft;
        AssertSets(mirrored);

        void AssertSets(string side)
        {
            Assert.Equal(side, Assert.IsAssignableFrom<TransitionBase>(Assert.Single(border.Transitions!)).Property!.Name);
            Assert.Equal(side == "Left" ? 16 : double.NaN, border.GetBaseValue(Canvas.LeftProperty).GetValueOrDefault(double.NaN));
            Assert.Equal(side == "Right" ? 16 : double.NaN, border.GetBaseValue(Canvas.RightProperty).GetValueOrDefault(double.NaN));
        }
    }

    [Fact]
    public void SetClass_Later_Class_Overrides_Inset_On_One_Side()
    {
        var border = new Border();

        Tw.SetClass(border, "inset-2 top-6");

        Assert.Equal(24, Canvas.GetTop(border));
        Assert.Equal(8, Canvas.GetLeft(border));
    }

    [Fact]
    public void SetClass_Clears_Position_When_Classes_Removed()
    {
        var border = new Border();

        Tw.SetClass(border, "left-4 top-2");
        Tw.SetClass(border, null);

        Assert.True(double.IsNaN(Canvas.GetLeft(border)));
        Assert.True(double.IsNaN(Canvas.GetTop(border)));
    }

    [Theory]
    [InlineData("top-")]
    [InlineData("top-foo")]
    [InlineData("-top-[-2px]")]
    [InlineData("inset-x-")]
    public void SetClass_Ignores_Invalid_Position_Tokens(string className)
    {
        var border = new Border();

        Tw.SetClass(border, className);

        Assert.True(double.IsNaN(Canvas.GetTop(border)));
        Assert.True(double.IsNaN(Canvas.GetLeft(border)));
    }

    [Fact]
    public void SetClass_Places_Child_At_Offset_Inside_Canvas()
    {
        var canvas = new Canvas { Width = 200, Height = 200 };
        var child = new Border { Width = 20, Height = 20 };
        canvas.Children.Add(child);
        Tw.SetClass(child, "left-5 top-2");

        canvas.Measure(new global::Avalonia.Size(200, 200));
        canvas.Arrange(new global::Avalonia.Rect(0, 0, 200, 200));

        Assert.Equal(new global::Avalonia.Point(20, 8), child.Bounds.Position);
    }
}
