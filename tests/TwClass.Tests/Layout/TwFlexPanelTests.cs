using Avalonia.Controls;

namespace TwClass.Tests.Layout;

public class TwFlexPanelTests
{
    [Theory]
    [InlineData("flex-row", FlexDirection.Row)]
    [InlineData("flex-row-reverse", FlexDirection.RowReverse)]
    [InlineData("flex-col", FlexDirection.Column)]
    [InlineData("flex-col-reverse", FlexDirection.ColumnReverse)]
    [InlineData("flex-row-reverse flex-col", FlexDirection.RowReverse)]
    public void Direction(string classes, FlexDirection expected)
    {
        var panel = new FlexPanel();

        Tw.SetClass(panel, classes);

        Assert.Equal(expected, panel.Direction);
    }

    [Fact]
    public void Reverse_Direction_Leaves_A_StackPanel_Alone()
    {
        var panel = new StackPanel();

        Tw.SetClass(panel, "flex-row-reverse");

        Assert.False(panel.IsSet(StackPanel.OrientationProperty));
    }

    [Theory]
    [InlineData("gap-2", 8, 8)]
    [InlineData("flex-col gap-x-2 gap-y-4", 8, 16)]
    public void Gap_Maps_Columns_And_Rows_In_Any_Direction(string classes, double column, double row)
    {
        var panel = new FlexPanel();

        Tw.SetClass(panel, classes);

        Assert.Equal((column, row), (panel.ColumnSpacing, panel.RowSpacing));
    }

    [Theory]
    [InlineData("flex-nowrap", FlexWrap.NoWrap)]
    [InlineData("flex-wrap", FlexWrap.Wrap)]
    [InlineData("flex-wrap-reverse", FlexWrap.WrapReverse)]
    public void Wrap(string token, FlexWrap expected)
    {
        var panel = new FlexPanel();

        Tw.SetClass(panel, token);

        Assert.Equal(expected, panel.Wrap);
        Assert.True(panel.IsSet(FlexPanel.WrapProperty));
    }

    [Theory]
    [InlineData("start", FlexJustifyContent.FlexStart, FlexAlignContent.FlexStart)]
    [InlineData("end", FlexJustifyContent.FlexEnd, FlexAlignContent.FlexEnd)]
    [InlineData("center", FlexJustifyContent.Center, FlexAlignContent.Center)]
    [InlineData("between", FlexJustifyContent.SpaceBetween, FlexAlignContent.SpaceBetween)]
    [InlineData("around", FlexJustifyContent.SpaceAround, FlexAlignContent.SpaceAround)]
    [InlineData("evenly", FlexJustifyContent.SpaceEvenly, FlexAlignContent.SpaceEvenly)]
    [InlineData("stretch", FlexJustifyContent.FlexStart, FlexAlignContent.Stretch)]
    public void Content_Alignment(string suffix, FlexJustifyContent justify, FlexAlignContent align)
    {
        var separate = new FlexPanel();
        var combined = new FlexPanel();

        Tw.SetClass(separate, $"justify-{suffix} content-{suffix}");
        Tw.SetClass(combined, $"place-content-{suffix}");

        Assert.Equal((justify, align), (separate.JustifyContent, separate.AlignContent));
        Assert.Equal((justify, align), (combined.JustifyContent, combined.AlignContent));
    }

    [Theory]
    [InlineData("items-start", FlexAlignItems.FlexStart)]
    [InlineData("items-end", FlexAlignItems.FlexEnd)]
    [InlineData("items-center", FlexAlignItems.Center)]
    [InlineData("items-center items-stretch", FlexAlignItems.Stretch)]
    public void Items(string classes, FlexAlignItems expected)
    {
        var panel = new FlexPanel();

        Tw.SetClass(panel, classes);

        Assert.Equal(expected, panel.AlignItems);
    }

    [Theory]
    [InlineData("flex-1", 1, 1, "0")]
    [InlineData("flex-3", 3, 1, "0")]
    [InlineData("flex-1/2", 1, 1, "50%")]
    [InlineData("flex-auto", 1, 1, "auto")]
    [InlineData("flex-initial", 0, 1, "auto")]
    [InlineData("flex-none", 0, 0, "auto")]
    [InlineData("flex-[2]", 2, 1, "0")]
    [InlineData("flex-[3_1_auto]", 3, 1, "auto")]
    [InlineData("flex-[2_0]", 2, 0, "0")]
    [InlineData("flex-[2_25%]", 2, 1, "25%")]
    [InlineData("flex-[1_1_0]", 1, 1, "0")]
    [InlineData("flex-[10rem]", 1, 1, "160")]
    [InlineData("grow", 1, 1, "auto")]
    [InlineData("grow-3", 3, 1, "auto")]
    [InlineData("grow-[0.5]", 0.5, 1, "auto")]
    [InlineData("shrink-0", 0, 0, "auto")]
    [InlineData("shrink-0 shrink", 0, 0, "auto")]
    [InlineData("shrink-[2.5]", 0, 2.5, "auto")]
    [InlineData("flex-1 basis-4 grow-0 shrink-0", 0, 0, "16")]
    [InlineData("basis-4 grow-0 shrink-0 flex-1", 0, 0, "16")]
    public void Flex_Grow_Shrink(string classes, double grow, double shrink, string basis)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Equal((grow, shrink, FlexBasis.Parse(basis)), (Flex.GetGrow(border), Flex.GetShrink(border), Flex.GetBasis(border)));
    }

    [Theory]
    [InlineData("basis-0", "0")]
    [InlineData("basis-64", "256")]
    [InlineData("basis-px", "1")]
    [InlineData("basis-full", "100%")]
    [InlineData("basis-1/4", "25%")]
    [InlineData("basis-3xs", "256")]
    [InlineData("basis-2xs", "288")]
    [InlineData("basis-xs", "320")]
    [InlineData("basis-sm", "384")]
    [InlineData("basis-md", "448")]
    [InlineData("basis-lg", "512")]
    [InlineData("basis-xl", "576")]
    [InlineData("basis-2xl", "672")]
    [InlineData("basis-3xl", "768")]
    [InlineData("basis-4xl", "896")]
    [InlineData("basis-5xl", "1024")]
    [InlineData("basis-6xl", "1152")]
    [InlineData("basis-7xl", "1280")]
    [InlineData("basis-[30%]", "30%")]
    [InlineData("basis-[120px]", "120")]
    [InlineData("basis-64 basis-auto", "auto")]
    public void Basis(string classes, string expected)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Equal(FlexBasis.Parse(expected), Flex.GetBasis(border));
        Assert.True(border.IsSet(Flex.BasisProperty));
    }

    [Theory]
    [InlineData("order-3", 3)]
    [InlineData("-order-2", -2)]
    [InlineData("order-first", -9999)]
    [InlineData("order-last", 9999)]
    [InlineData("order-[-5]", -5)]
    [InlineData("-order-[2]", -2)]
    [InlineData("-order-[-5]", 5)]
    public void Order(string token, int expected)
    {
        var border = new Border();

        Tw.SetClass(border, token);

        Assert.Equal(expected, Flex.GetOrder(border));
    }

    [Fact]
    public void Removing_The_Classes_Restores_The_Defaults()
    {
        var panel = new FlexPanel();
        var child = new Border();
        Tw.SetClass(panel, "flex-col flex-wrap justify-center items-center content-center gap-2");
        Tw.SetClass(child, "flex-1 order-2");

        Tw.SetClass(panel, null);
        Tw.SetClass(child, null);

        Assert.All(
            [
                FlexPanel.DirectionProperty,
                FlexPanel.WrapProperty,
                FlexPanel.JustifyContentProperty,
                FlexPanel.AlignItemsProperty,
                FlexPanel.AlignContentProperty,
                FlexPanel.ColumnSpacingProperty,
                FlexPanel.RowSpacingProperty
            ],
            (global::Avalonia.AvaloniaProperty property) => Assert.False(panel.IsSet(property)));
        Assert.All(
            [Flex.GrowProperty, Flex.ShrinkProperty, Flex.BasisProperty, Flex.OrderProperty],
            (global::Avalonia.AvaloniaProperty property) => Assert.False(child.IsSet(property)));
    }

    [Theory]
    [InlineData("flex--1")]
    [InlineData("flex-1.5")]
    [InlineData("flex-1/0")]
    [InlineData("flex-[]")]
    [InlineData("flex-[1_1_20]")]
    [InlineData("flex-[1_1_auto_1]")]
    [InlineData("flex-(--my-flex,1)")]
    [InlineData("grow-")]
    [InlineData("grow-[-1]")]
    [InlineData("shrink-foo")]
    [InlineData("basis-[-10px]")]
    [InlineData("basis-[-10%]")]
    [InlineData("basis-8xl")]
    [InlineData("order-[1.5]")]
    [InlineData("-order-first")]
    [InlineData("-order-[]")]
    public void Invalid_Tokens_Set_Nothing(string token)
    {
        var border = new Border();

        Tw.SetClass(border, token);

        Assert.All(
            [Flex.GrowProperty, Flex.ShrinkProperty, Flex.BasisProperty, Flex.OrderProperty],
            (global::Avalonia.AvaloniaProperty property) => Assert.False(border.IsSet(property)));
    }
}
