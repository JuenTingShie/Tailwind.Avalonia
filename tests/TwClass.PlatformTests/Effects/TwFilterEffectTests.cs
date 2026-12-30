using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace TwClass.PlatformTests.Effects;

// Effects are thread-affine Avalonia objects, so these tests run on the headless UI thread.
public class TwFilterEffectTests
{
    [Theory]
    [InlineData("blur-none", 0)]
    [InlineData("blur-xs", 4)]
    [InlineData("blur-sm", 8)]
    [InlineData("blur-md", 12)]
    [InlineData("blur-lg", 16)]
    [InlineData("blur-xl", 24)]
    [InlineData("blur-2xl", 40)]
    [InlineData("blur-3xl", 64)]
    [InlineData("blur-[5px]", 5)]
    [InlineData("blur-[2.5px]", 2.5)]
    public void SetClass_Applies_Blur_Radius(string className, double radius)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, className);

            BlurAssert.HasCssRadius(radius, border.Effect);
        });
    }

    [Theory]
    [InlineData("drop-shadow-xs")]
    [InlineData("drop-shadow-sm")]
    [InlineData("drop-shadow-md")]
    [InlineData("drop-shadow-lg")]
    [InlineData("drop-shadow-xl")]
    [InlineData("drop-shadow-2xl")]
    public void SetClass_Applies_Drop_Shadow(string className)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, className);

            var shadow = Assert.IsType<DropShadowEffect>(border.Effect);
            Assert.True(shadow.BlurRadius > 0);
            Assert.True(shadow.OffsetY > 0);
        });
    }

    [Fact]
    public void SetClass_Last_Effect_Wins()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "blur-md drop-shadow-lg");

            Assert.IsType<DropShadowEffect>(border.Effect);
        });
    }

    // Tailwind keeps each filter in a variable of its own, so taking one away leaves the other.
    [Theory]
    [InlineData("drop-shadow-none blur-xs")]
    [InlineData("blur-xs dark:drop-shadow-none")]
    [InlineData("blur-xs drop-shadow-md dark:drop-shadow-none")]
    [InlineData("blur-xs dark:drop-shadow-md dark:drop-shadow-transparent")]
    public void SetClass_Without_Drop_Shadow_Keeps_The_Blur(string classes) => RunDark(classes, static effect => BlurAssert.HasCssRadius(4, effect));

    [Theory]
    [InlineData("blur-none drop-shadow-md")]
    [InlineData("drop-shadow-md dark:blur-none")]
    [InlineData("drop-shadow-md dark:blur-[0px]")]
    public void SetClass_Without_Blur_Keeps_The_Drop_Shadow(string classes) =>
        RunDark(classes, static effect => Assert.Equal(3, Assert.IsType<DropShadowEffect>(effect).OffsetY));

    [Theory]
    [InlineData("filter-none blur-md drop-shadow-md")]
    [InlineData("blur-md dark:filter-none")]
    [InlineData("drop-shadow-md dark:filter-none")]
    [InlineData("filter-none")]
    public void SetClass_Without_Filters_Shows_None(string classes) => RunDark(classes, static effect => BlurAssert.HasCssRadius(0, effect));

    // As in Tailwind, the others are still there when one in a later variant turns the filters on again.
    [Fact]
    public void SetClass_Filter_In_A_Later_Variant_Brings_The_Others_Back() => RunDark(
        "drop-shadow-md filter-none dark:blur-none", static effect => Assert.Equal(3, Assert.IsType<DropShadowEffect>(effect).OffsetY));

    [Fact]
    public void SetClass_Without_Filters_Keeps_The_Text_Shadow() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock();

        Tw.SetClass(text, "text-shadow-md blur-md filter-none");

        Assert.IsType<DropShadowEffect>(text.Effect);
    });

    // A transition needs an effect of the same kind to end with.
    [Fact]
    public void SetClass_Without_Any_Filter_Has_The_Last_One_With_Nothing_To_See()
    {
        RunDark("drop-shadow-md dark:drop-shadow-none", static effect => Assert.Equal(0, Assert.IsType<DropShadowEffect>(effect).Opacity));
        RunDark("blur-md dark:blur-none", static effect => BlurAssert.HasCssRadius(0, effect));
        RunDark("drop-shadow-none dark:blur-none", static effect => BlurAssert.HasCssRadius(0, effect));
    }

    private static void RunDark(string classes, Action<IEffect?> check) => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        _ = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Dark, Child = border };

        Tw.SetClass(border, classes);

        check(border.Effect);
    });

    [Fact]
    public void SetClass_Each_Element_Gets_Its_Own_Effect_Instance()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var first = new Border();
            var second = new Border();

            Tw.SetClass(first, "blur-sm");
            Tw.SetClass(second, "blur-sm");

            Assert.NotSame(first.Effect, second.Effect);
        });
    }

    [Fact]
    public void SetClass_Clears_Effect_When_Class_Removed()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "blur-lg");
            Tw.SetClass(border, null);

            Assert.Null(border.Effect);
        });
    }

    [Theory]
    [InlineData("blur-")]
    [InlineData("blur-foo")]
    [InlineData("blur-[-4px]")]
    [InlineData("blur-[px]")]
    [InlineData("drop-shadow-foo")]
    public void SetClass_Ignores_Invalid_Filter_Tokens(string className)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, className);

            Assert.Null(border.Effect);
        });
    }

    [Fact]
    public void SetClass_Combines_Filter_With_Other_Utilities()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "blur-sm p-4 bg-red-500");

            Assert.NotNull(border.Effect);
            Assert.Equal(16, border.Padding.Left);
            Assert.NotNull(border.Background);
        });
    }
}
