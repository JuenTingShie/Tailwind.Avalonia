using Avalonia.Controls;
using Avalonia.Layout;

namespace TailwindCSS.Avalonia.Tests.Layout;

public class TwSelfAlignmentTests
{
    [Theory]
    [InlineData("self-start", VerticalAlignment.Top)]
    [InlineData("self-center", VerticalAlignment.Center)]
    [InlineData("self-end", VerticalAlignment.Bottom)]
    [InlineData("self-stretch", VerticalAlignment.Stretch)]
    public void SetClass_Self_Aligns_Vertically(string className, VerticalAlignment expected)
    {
        var border = new Border { HorizontalAlignment = HorizontalAlignment.Right };

        Tw.SetClass(border, className);

        Assert.Equal(expected, border.VerticalAlignment);
        Assert.Equal(HorizontalAlignment.Right, border.HorizontalAlignment);
    }

    [Theory]
    [InlineData("justify-self-start", HorizontalAlignment.Left)]
    [InlineData("justify-self-center", HorizontalAlignment.Center)]
    [InlineData("justify-self-end", HorizontalAlignment.Right)]
    [InlineData("justify-self-stretch", HorizontalAlignment.Stretch)]
    public void SetClass_JustifySelf_Aligns_Horizontally(string className, HorizontalAlignment expected)
    {
        var border = new Border { VerticalAlignment = VerticalAlignment.Bottom };

        Tw.SetClass(border, className);

        Assert.Equal(expected, border.HorizontalAlignment);
        Assert.Equal(VerticalAlignment.Bottom, border.VerticalAlignment);
    }

    [Theory]
    [InlineData("place-self-end self-auto", HorizontalAlignment.Right, VerticalAlignment.Stretch)]
    [InlineData("place-self-end justify-self-auto", HorizontalAlignment.Stretch, VerticalAlignment.Bottom)]
    [InlineData("place-self-end place-self-auto", HorizontalAlignment.Stretch, VerticalAlignment.Stretch)]
    [InlineData("self-auto self-end", HorizontalAlignment.Stretch, VerticalAlignment.Bottom)]
    public void Auto_Takes_The_Alignment_Back(string classes, HorizontalAlignment horizontal, VerticalAlignment vertical)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Equal((horizontal, vertical), (border.HorizontalAlignment, border.VerticalAlignment));
    }

    [Fact]
    public void Auto_Leaves_The_Alignment_Of_A_Flex_Item_To_The_Panel()
    {
        var item = new Border();
        _ = new FlexPanel { Children = { item } };

        Tw.SetClass(item, "self-center self-auto");
        Assert.Null(Flex.GetAlignSelf(item));

        Tw.SetClass(item, "place-self-center justify-self-auto");
        Assert.Equal(FlexAlignItems.Center, Flex.GetAlignSelf(item));
    }

    [Fact]
    public void SetClass_PlaceSelf_Aligns_Both_Axes()
    {
        var border = new Border();

        Tw.SetClass(border, "place-self-end");

        Assert.Equal(VerticalAlignment.Bottom, border.VerticalAlignment);
        Assert.Equal(HorizontalAlignment.Right, border.HorizontalAlignment);
    }

    [Fact]
    public void SetClass_Later_Class_Overrides_Place_Self_On_One_Axis()
    {
        var border = new Border();

        Tw.SetClass(border, "place-self-end self-center");

        Assert.Equal(VerticalAlignment.Center, border.VerticalAlignment);
        Assert.Equal(HorizontalAlignment.Right, border.HorizontalAlignment);
    }

    [Fact]
    public void SetClass_Clears_Alignment_When_Class_Removed()
    {
        var border = new Border();
        var vertical = border.VerticalAlignment;
        var horizontal = border.HorizontalAlignment;

        Tw.SetClass(border, "place-self-center");
        Tw.SetClass(border, null);

        Assert.Equal(vertical, border.VerticalAlignment);
        Assert.Equal(horizontal, border.HorizontalAlignment);
    }
}
