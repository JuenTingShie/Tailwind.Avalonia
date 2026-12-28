using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace TailwindCSS.Avalonia.Tests.Interactivity;

public class TwScrollbarTests
{
    [Theory]
    [InlineData("overflow-auto scrollbar-none")]
    [InlineData("scrollbar-none overflow-auto")]
    [InlineData("overflow-scroll scrollbar-none")]
    public void SetClass_ScrollbarNone_Hides_The_Bars_And_Keeps_Scrolling(string classes)
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, classes);

        Assert.Equal(ScrollBarVisibility.Hidden, viewer.HorizontalScrollBarVisibility);
        Assert.Equal(ScrollBarVisibility.Hidden, viewer.VerticalScrollBarVisibility);
    }

    [Fact]
    public void SetClass_ScrollbarNone_Leaves_An_Axis_That_Does_Not_Scroll()
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, "scrollbar-none overflow-x-clip overflow-y-auto");

        Assert.Equal(ScrollBarVisibility.Disabled, viewer.HorizontalScrollBarVisibility);
        Assert.Equal(ScrollBarVisibility.Hidden, viewer.VerticalScrollBarVisibility);
    }

    [Fact]
    public void SetClass_ScrollbarNone_Hides_Bars_Set_Before_Or_After_The_Class()
    {
        var before = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };
        var after = new ScrollViewer();

        Tw.SetClass(before, "scrollbar-none");
        Tw.SetClass(after, "scrollbar-none");
        after.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;

        Assert.Equal(ScrollBarVisibility.Hidden, before.HorizontalScrollBarVisibility);
        Assert.Equal(ScrollBarVisibility.Hidden, after.HorizontalScrollBarVisibility);
    }

    [Fact]
    public void SetClass_ScrollbarNone_Follows_A_Change_Of_The_Overflow_Class()
    {
        var viewer = new ScrollViewer();

        Tw.SetClass(viewer, "overflow-auto scrollbar-none");
        Tw.SetClass(viewer, "overflow-x-clip scrollbar-none");

        Assert.Equal(ScrollBarVisibility.Disabled, viewer.HorizontalScrollBarVisibility);
        Assert.Equal(ScrollBarVisibility.Hidden, viewer.VerticalScrollBarVisibility);
    }

    [Theory]
    [InlineData("scrollbar-none scrollbar-auto")]
    [InlineData("")]
    public void SetClass_Without_ScrollbarNone_Shows_The_Own_Bars_Again(string classes)
    {
        var viewer = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Visible };

        Tw.SetClass(viewer, "scrollbar-none");
        Tw.SetClass(viewer, classes);

        Assert.Equal(ScrollBarVisibility.Visible, viewer.VerticalScrollBarVisibility);
    }

    [Fact]
    public void SetClass_ScrollbarNone_Works_On_A_Control_That_Contains_A_ScrollViewer()
    {
        var list = new ListBox();
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);

        Tw.SetClass(list, "scrollbar-none");

        Assert.Equal(ScrollBarVisibility.Hidden, ScrollViewer.GetVerticalScrollBarVisibility(list));
    }

    [Fact]
    public void SetClass_ScrollbarNone_In_A_Variant_Applies_While_The_State_Holds()
    {
        var viewer = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto };

        Tw.SetClass(viewer, "disabled:scrollbar-none");
        Assert.Equal(ScrollBarVisibility.Auto, viewer.HorizontalScrollBarVisibility);

        viewer.IsEnabled = false;
        Assert.Equal(ScrollBarVisibility.Hidden, viewer.HorizontalScrollBarVisibility);

        viewer.IsEnabled = true;
        Assert.Equal(ScrollBarVisibility.Auto, viewer.HorizontalScrollBarVisibility);
    }
}
