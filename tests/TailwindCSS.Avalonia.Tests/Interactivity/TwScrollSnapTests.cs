using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace TailwindCSS.Avalonia.Tests.Interactivity;

public class TwScrollSnapTests
{
    [Fact]
    public void SetClass_SnapX_And_SnapY_Set_Their_Axis_Only()
    {
        var x = new ScrollViewer();
        var y = new ScrollViewer();

        Tw.SetClass(x, "snap-x");
        Tw.SetClass(y, "snap-y");

        Assert.Equal(SnapPointsType.Mandatory, x.HorizontalSnapPointsType);
        Assert.Equal(SnapPointsType.None, x.VerticalSnapPointsType);
        Assert.Equal(SnapPointsType.Mandatory, y.VerticalSnapPointsType);
        Assert.Equal(SnapPointsType.None, y.HorizontalSnapPointsType);
    }

    [Fact]
    public void SetClass_SnapBoth_And_SnapNone()
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, "snap-both");
        Assert.Equal(SnapPointsType.Mandatory, viewer.HorizontalSnapPointsType);
        Assert.Equal(SnapPointsType.Mandatory, viewer.VerticalSnapPointsType);

        Tw.SetClass(viewer, "snap-none");
        Assert.Equal(SnapPointsType.None, viewer.HorizontalSnapPointsType);
        Assert.Equal(SnapPointsType.None, viewer.VerticalSnapPointsType);
    }

    // As in CSS, the strictness does nothing without an axis.
    [Theory]
    [InlineData("snap-x snap-mandatory", SnapPointsType.Mandatory)]
    [InlineData("snap-mandatory snap-x", SnapPointsType.Mandatory)]
    [InlineData("snap-mandatory", SnapPointsType.None)]
    public void SetClass_SnapMandatory_Keeps_The_Axis(string classes, SnapPointsType expected)
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, classes);

        Assert.Equal(expected, viewer.HorizontalSnapPointsType);
        Assert.Equal(SnapPointsType.None, viewer.VerticalSnapPointsType);
    }

    [Theory]
    [InlineData("snap-start", SnapPointsAlignment.Near)]
    [InlineData("snap-center", SnapPointsAlignment.Center)]
    [InlineData("snap-end", SnapPointsAlignment.Far)]
    public void SetClass_SnapAlignment_Sets_Both_Axes(string token, SnapPointsAlignment expected)
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, token);

        Assert.Equal(expected, viewer.HorizontalSnapPointsAlignment);
        Assert.Equal(expected, viewer.VerticalSnapPointsAlignment);
    }

    [Theory]
    [InlineData("snap-x snap-always")]
    [InlineData("snap-always snap-x")]
    public void SetClass_SnapAlways_Changes_The_Axis_That_Snaps(string classes)
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, classes);

        Assert.Equal(SnapPointsType.MandatorySingle, viewer.HorizontalSnapPointsType);
        Assert.Equal(SnapPointsType.None, viewer.VerticalSnapPointsType);
    }

    [Theory]
    [InlineData("snap-x snap-always snap-normal", SnapPointsType.Mandatory)]
    [InlineData("snap-x snap-always snap-none", SnapPointsType.None)]
    [InlineData("snap-always", SnapPointsType.None)]
    public void SetClass_SnapAlways_Needs_Snapping_And_Can_Be_Undone(string classes, SnapPointsType expected)
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, classes);

        Assert.Equal(expected, viewer.HorizontalSnapPointsType);
    }

    [Fact]
    public void SetClass_SnapAlways_Removal_Restores_Plain_Snapping()
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, "snap-y snap-always");
        Tw.SetClass(viewer, "snap-y");
        Assert.Equal(SnapPointsType.Mandatory, viewer.VerticalSnapPointsType);

        Tw.SetClass(viewer, "snap-y snap-always");
        Tw.SetClass(viewer, "snap-always");
        Assert.Equal(SnapPointsType.None, viewer.VerticalSnapPointsType);
    }

    [Fact]
    public void SetClass_Snap_Removal_Restores_Defaults()
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, "snap-both snap-center");
        Tw.SetClass(viewer, "");

        Assert.Equal(SnapPointsType.None, viewer.HorizontalSnapPointsType);
        Assert.Equal(SnapPointsAlignment.Near, viewer.HorizontalSnapPointsAlignment);
    }
}
