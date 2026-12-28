using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Tests.Borders;

public class TwOutlineTests
{
    private static Tw.Outline? OutlineOf(string classes)
    {
        var border = new Border();
        Tw.SetClass(border, classes);
        return Tw.GetOutline(border);
    }

    [Theory]
    [InlineData("outline", 1)]
    [InlineData("outline-2", 2)]
    [InlineData("outline-[3px]", 3)]
    [InlineData("outline-2 outline-4", 4)]
    [InlineData("outline-2 outline-[-3px]", 2)]
    [InlineData("outline-2 outline-", 2)]
    [InlineData("outline-2 outline-notacolor", 2)]
    [InlineData("outline-solid", 3)] // A style alone has the CSS initial width, medium.
    public void Width_Is_In_Pixels(string classes, double width) => Assert.Equal(width, OutlineOf(classes)?.Width);

    [Theory]
    [InlineData("outline outline-red-500", "#fffb2c36")]
    [InlineData("outline-red-500 outline", "#fffb2c36")]
    [InlineData("outline outline-blue-500/50", "#802b7fff")]
    [InlineData("outline outline-[#243c5a]", "#ff243c5a")]
    [InlineData("outline text-red-500", "#fffb2c36")]
    [InlineData("outline text-red-500 outline-blue-500 outline-current", "#fffb2c36")]
    [InlineData("outline text-red-500 outline-current/50", "#80fb2c36")]
    public void Color_Defaults_To_The_Text_Color(string classes, string expected) =>
        Assert.Equal(Color.Parse(expected), OutlineOf(classes)?.Color);

    [Theory]
    [InlineData("outline outline-offset-4", 4)]
    [InlineData("outline-offset-4 outline outline-offset-0", 0)]
    [InlineData("outline -outline-offset-2", -2)]
    [InlineData("outline outline-offset-[3px]", 3)]
    [InlineData("outline outline-offset-[-3px]", -3)]
    [InlineData("outline outline-offset-2 outline-offset-x", 2)]
    public void Offset_Is_In_Pixels(string classes, double offset) => Assert.Equal(offset, OutlineOf(classes)?.Offset);

    [Theory]
    [InlineData("outline", "solid")]
    [InlineData("outline-dashed outline-2", "dashed")]
    [InlineData("outline-2 outline-dotted", "dotted")]
    [InlineData("outline-4 outline-double", "double")]
    [InlineData("outline-4 outline-none outline-solid", "solid")]
    public void Style_Is_The_Last_One(string classes, string style) => Assert.Equal(style, OutlineOf(classes)?.Style);

    [Theory]
    [InlineData("outline-red-500")]
    [InlineData("outline-offset-4")]
    [InlineData("outline-0")]
    [InlineData("outline-2 outline-none")]
    [InlineData("outline-none outline-2")]
    [InlineData("outline-2 outline-hidden")]
    public void Nothing_Is_Drawn(string classes) => Assert.Null(OutlineOf(classes));

    [Fact]
    public void Removing_The_Class_Removes_The_Outline()
    {
        var border = new Border();
        Tw.SetClass(border, "outline-2");
        Tw.SetClass(border, null);

        Assert.Null(Tw.GetOutline(border));
    }

    [Fact]
    public void A_Variant_Adds_And_Removes_It()
    {
        var border = new Border();
        Tw.SetClass(border, "outline-offset-2 hover:outline-4");
        Assert.Null(Tw.GetOutline(border));

        ((IPseudoClasses)border.Classes).Set(":pointerover", true);
        Assert.Equal((4, 2), (Tw.GetOutline(border)?.Width, Tw.GetOutline(border)?.Offset));

        ((IPseudoClasses)border.Classes).Set(":pointerover", false);
        Assert.Null(Tw.GetOutline(border));
    }
}
