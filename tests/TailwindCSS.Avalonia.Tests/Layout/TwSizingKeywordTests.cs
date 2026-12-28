using Avalonia.Controls;
using Avalonia.Layout;

namespace TailwindCSS.Avalonia.Tests.Layout;

public class TwSizingKeywordTests
{
    [Fact]
    public void SetClass_WidthFull_Stretches_Horizontally()
    {
        var border = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 50 };

        Tw.SetClass(border, "w-full");

        Assert.Equal(HorizontalAlignment.Stretch, border.HorizontalAlignment);
        Assert.True(double.IsNaN(border.Width));
    }

    [Fact]
    public void SetClass_HeightFull_Stretches_Vertically()
    {
        var border = new Border { VerticalAlignment = VerticalAlignment.Top, Height = 50 };

        Tw.SetClass(border, "h-full");

        Assert.Equal(VerticalAlignment.Stretch, border.VerticalAlignment);
        Assert.True(double.IsNaN(border.Height));
    }

    [Fact]
    public void SetClass_Later_Fixed_Width_Overrides_Full()
    {
        var border = new Border { HorizontalAlignment = HorizontalAlignment.Left };

        Tw.SetClass(border, "w-full w-40");

        Assert.Equal(160, border.Width);
        Assert.Equal(HorizontalAlignment.Left, border.HorizontalAlignment);
    }

    [Fact]
    public void SetClass_Explicit_Alignment_Wins_Over_Full()
    {
        var border = new Border();

        Tw.SetClass(border, "justify-self-center w-full");

        Assert.Equal(HorizontalAlignment.Center, border.HorizontalAlignment);
    }

    [Fact]
    public void SetClass_Auto_Clears_Explicit_Size()
    {
        var border = new Border { Width = 80, Height = 40 };

        Tw.SetClass(border, "w-auto h-auto");

        Assert.True(double.IsNaN(border.Width));
        Assert.True(double.IsNaN(border.Height));
    }

    [Fact]
    public void SetClass_Size_Sets_Width_And_Height()
    {
        var border = new Border();

        Tw.SetClass(border, "size-10");

        Assert.Equal(40, border.Width);
        Assert.Equal(40, border.Height);
    }

    [Fact]
    public void SetClass_Size_Supports_Arbitrary_Values_And_Auto()
    {
        var border = new Border { Width = 10, Height = 10 };

        Tw.SetClass(border, "size-[24px]");
        Assert.Equal(24, border.Width);

        Tw.SetClass(border, "size-auto");
        Assert.True(double.IsNaN(border.Width));
        Assert.True(double.IsNaN(border.Height));
    }

    [Fact]
    public void SetClass_MaxWidthNone_Lifts_Maximum()
    {
        var border = new Border { MaxWidth = 100, MaxHeight = 100 };

        Tw.SetClass(border, "max-w-none max-h-none");

        Assert.True(double.IsPositiveInfinity(border.MaxWidth));
        Assert.True(double.IsPositiveInfinity(border.MaxHeight));
    }

    [Fact]
    public void SetClass_Clears_Full_Width_When_Class_Removed()
    {
        var border = new Border();
        var alignment = border.HorizontalAlignment;

        Tw.SetClass(border, "w-full");
        Tw.SetClass(border, null);

        Assert.Equal(alignment, border.HorizontalAlignment);
    }

    // Without a window there is nothing to measure against yet, so the sizes count as not set.
    [Theory]
    [InlineData("w-1/2 h-1/2 min-w-full max-h-[50%]")]
    [InlineData("w-screen h-dvh min-w-svw max-h-lvh")]
    public void SetClass_Relative_Sizes_Outside_A_Window_Leave_The_Size_Open(string classes)
    {
        var border = new Border { Width = 50, Height = 50, MinWidth = 50, MaxHeight = 50 };

        Tw.SetClass(border, classes);

        Assert.True(double.IsNaN(border.Width));
        Assert.True(double.IsNaN(border.Height));
        Assert.Equal(0, border.MinWidth);
        Assert.True(double.IsPositiveInfinity(border.MaxHeight));
    }

    [Theory]
    [InlineData("w-1/0")]
    [InlineData("w-1.5/2")]
    [InlineData("-w-1/2")]
    [InlineData("w-[-50%]")]
    [InlineData("w-[%]")]
    [InlineData("w-[-1vw]")]
    [InlineData("w-[10xvw]")]
    [InlineData("w-vw")]
    [InlineData("size-screen")]
    public void SetClass_Ignores_Malformed_Relative_Sizes(string className)
    {
        var border = new Border { Width = 50 };

        Tw.SetClass(border, className);

        Assert.Equal(50, border.Width);
    }

    [Theory]
    [InlineData("min-w-auto")]
    [InlineData("max-w-auto")]
    [InlineData("w-none")]
    [InlineData("size-full")]
    [InlineData("size-")]
    public void SetClass_Ignores_Unsupported_Size_Keywords(string className)
    {
        var border = new Border();

        Tw.SetClass(border, className);

        Assert.True(double.IsNaN(border.Width));
        Assert.True(double.IsPositiveInfinity(border.MaxWidth));
        Assert.Equal(0, border.MinWidth);
    }

    [Theory]
    [InlineData("3xs", 256)]
    [InlineData("2xs", 288)]
    [InlineData("xs", 320)]
    [InlineData("sm", 384)]
    [InlineData("md", 448)]
    [InlineData("lg", 512)]
    [InlineData("xl", 576)]
    [InlineData("2xl", 672)]
    [InlineData("3xl", 768)]
    [InlineData("4xl", 896)]
    [InlineData("5xl", 1024)]
    [InlineData("6xl", 1152)]
    [InlineData("7xl", 1280)]
    public void SetClass_Named_Widths_Use_The_Container_Scale(string name, double pixels)
    {
        var physical = new Border();
        var logical = new Border();

        Tw.SetClass(physical, $"w-{name} min-w-{name} max-w-{name}");
        Tw.SetClass(logical, $"inline-{name} min-inline-{name} max-inline-{name}");

        Assert.All([physical, logical], border =>
        {
            Assert.Equal(pixels, border.Width);
            Assert.Equal(pixels, border.MinWidth);
            Assert.Equal(pixels, border.MaxWidth);
        });
    }

    [Theory]
    [InlineData("w-md w-20", 80)]
    [InlineData("w-20 w-md", 448)]
    [InlineData("w-full w-md", 448)]
    public void SetClass_Named_Width_Follows_Last_Class_Wins(string classes, double expected)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.Equal(expected, border.Width);
    }

    // Tailwind has no named sizes for heights or for size-*, and none beyond 7xl.
    [Theory]
    [InlineData("h-md min-h-md max-h-md")]
    [InlineData("block-md min-block-md max-block-md")]
    [InlineData("size-md")]
    [InlineData("w-8xl min-w-base max-w-prose")]
    [InlineData("-w-md")]
    public void SetClass_Ignores_Named_Sizes_Tailwind_Does_Not_Have(string classes)
    {
        var border = new Border();

        Tw.SetClass(border, classes);

        Assert.True(double.IsNaN(border.Width));
        Assert.True(double.IsNaN(border.Height));
        Assert.Equal(0, border.MinWidth);
        Assert.Equal(0, border.MinHeight);
        Assert.True(double.IsPositiveInfinity(border.MaxWidth));
        Assert.True(double.IsPositiveInfinity(border.MaxHeight));
    }
}
