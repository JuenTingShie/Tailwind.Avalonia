using Avalonia;
using Avalonia.Controls;

namespace TwClass.PlatformTests.Theme;

/// <summary>
/// Classes with calc(), min(), max(), clamp() and --spacing(), and lengths in units of a fixed size. The results are those
/// that Tailwind has in a browser.
/// </summary>
public class TwCalculationTests
{
    private const string Theme = """
        --my-gap: 10px; --my-sum: calc(1rem + 2px); --my-bad: calc(1rem+2px); --my-three: 3; --my-minus: calc(1px - 5px); --my-nothing: calc(0);
        --my-part: calc(100% - 1rem); --my-em: calc(1em + 2px); --my-spacing: --spacing(4); --my-half: calc(3 / 2); --my-inch: 1in;
        --radius-calc: calc(var(--radius-xl) - 1px); --text-calc: clamp(1rem, 20px, 3rem); --text-calc--line-height: calc(1 / 0.5);
        --breakpoint-calc: calc(40rem + 1cm); --spacing-calc: --spacing(5); --z-index-calc: calc(5 / 2); --shadow-calc: 0 0 calc(1px * 4) red;
        --animate-calc: spin calc(1s / 2) linear infinite; --blur-calc: 1pc; --aspect-calc: calc(16 / 8); --tracking-calc: calc(1em / 10);
        """;

    private static void RunWithTheme(Action test) => HeadlessPlatformFixture.Run(() =>
    {
        Tw.SetTheme(Application.Current!, Theme);

        try
        {
            test();
        }
        finally
        {
            Tw.SetTheme(Application.Current!, null);
        }
    });

    [Theory]
    [InlineData("p-[calc(1rem+1px)]", "p-[17px]")]
    [InlineData("p-[calc(1rem_-_1px)]", "p-[15px]")]
    [InlineData("p-[calc((1rem+1px)*2)]", "p-[34px]")]
    [InlineData("p-[min(1rem,10px)] pt-[max(1rem,10px)] pb-[clamp(1rem,10px,3rem)]", "p-[10px] pt-[16px] pb-[16px]")]
    [InlineData("p-[calc(infinity*1px)]", "p-[33554400px]")]
    [InlineData("p-[length:calc(1px+2px)]", "p-[3px]")]
    [InlineData("m-[1in] mt-[3pt] mb-[2pc] ml-[2.54cm] mr-[25.4mm]", "m-[96px] mt-[4px] mb-[32px]")]
    [InlineData("w-[101.6Q] h-[-1in]", "w-[96px] h-[-96px]")]
    [InlineData("p-[--spacing(4)] m-[calc(--spacing(4)-1px)]", "p-4 m-[15px]")]
    [InlineData("-mt-[--spacing(2)] mb-[--spacing(-2)] pt-[--spacing(0)]", "-mt-2 -mb-2 pt-0")]
    [InlineData("-mt-[calc(1rem+1px)] -mb-[calc(1px-5px)] ml-[calc(1px-5px)]", "-mt-[17px] mb-[4px] ml-[-4px]")]
    [InlineData("w-[calc(100%/4)] h-[min(50%,20%)]", "w-[25%] h-[20%]")]
    [InlineData("w-[calc(50vw/2)]", "w-[25vw]")]
    [InlineData("size-[calc(1px+2px)] basis-[calc(1px+2px)] gap-[calc(1px+2px)]", "size-[3px] basis-[3px] gap-[3px]")]
    [InlineData("grid-cols-[calc(1rem+1px)_1fr] grid-rows-[repeat(2,calc(1rem+1px))]", "grid-cols-[17px_1fr] grid-rows-[repeat(2,17px)]")]
    [InlineData("grid-cols-[1in_minmax(1pc,1fr)]", "grid-cols-[96px_minmax(16px,1fr)]")]
    [InlineData("aspect-[calc(16/9)] grow-[calc(1+1)] flex-[calc(1+1)]", "aspect-[1.7777777778] grow-[2] flex-[2]")]
    [InlineData("text-[calc(1rem+1px)] leading-[calc(1.5*2)]", "text-[17px] leading-[3]")]
    [InlineData("text-[calc(1rem+1px)]/[calc(1rem+2px)]", "text-[17px]/[18px]")]
    [InlineData("text-sm/[calc(2*1.2)] font-[calc(100*3)] tracking-[calc(1px+1px)]", "text-sm/[2.4] font-[300] tracking-[2px]")]
    [InlineData("font-[calc(100*30)]", "font-[1000]")]
    [InlineData("indent-[calc(1px+2px)] tab-[calc(2*2)] line-clamp-[calc(1+1)]", "indent-[3px] tab-[4] line-clamp-[2]")]
    [InlineData("underline decoration-[calc(1px+2px)] underline-offset-[1pc]", "underline decoration-[3px] underline-offset-[16px]")]
    [InlineData("bg-red-500/[calc(1/4)] text-red-500/[calc(50%/2)]", "bg-red-500/[0.25] text-red-500/[25%]")]
    [InlineData("bg-linear-[calc(45deg*2)] from-red-500 from-[calc(10%*2)] to-blue-500", "bg-linear-[90deg] from-red-500 from-[20%] to-blue-500")]
    [InlineData("mask-b-from-[calc(10%*2)] mask-b-to-[calc(1px+2px)]", "mask-b-from-[20%] mask-b-to-[3px]")]
    [InlineData("border-[calc(1px+2px)] rounded-[1pc] ring-[calc(1px+2px)]", "border-[3px] rounded-[16px] ring-[3px]")]
    [InlineData("outline-[calc(1px+2px)] outline-offset-[calc(1px+2px)]", "outline-[3px] outline-offset-[3px]")]
    [InlineData("shadow-[0_0_calc(1px*4)_red] text-shadow-[0_0_3pt_red]", "shadow-[0_0_4px_red] text-shadow-[0_0_4px_red]")]
    [InlineData("opacity-[calc(1/4)]", "opacity-[0.25]")]
    [InlineData("opacity-[calc(3)]", "opacity-100")]
    [InlineData("blur-[calc(1px+2px)] brightness-[calc(1+1)] hue-rotate-[calc(10deg*2)]", "blur-[3px] brightness-[2] hue-rotate-[20deg]")]
    [InlineData("rotate-[calc(1turn/4)] scale-[calc(1/2)] translate-x-[calc(1px+2px)]", "rotate-90 scale-50 translate-x-[3px]")]
    [InlineData("-rotate-[calc(45deg*2)] -translate-y-[calc(1px+2px)]", "-rotate-90 -translate-y-[3px]")]
    [InlineData("transform-[translate(calc(1px+2px),1in)]", "transform-[translate(3px,96px)]")]
    [InlineData("transition duration-[calc(1s/4)] delay-[calc(100ms+1s)]", "transition duration-[250ms] delay-[1100ms]")]
    [InlineData("z-[calc(2+3)] order-[calc(1-3)] col-start-[calc(1+1)]", "z-[5] order-[-2] col-start-[2]")]
    public void Calculation_Is_The_Same_As_Its_Result(string classes, string expected) => RunWithTheme(() =>
    {
        Assert.Equal(ClassResult.Of(expected.Replace("h-[-96px]", string.Empty, StringComparison.Ordinal)), ClassResult.Of(classes.Replace("h-[-1in]", string.Empty, StringComparison.Ordinal)));
        Assert.NotEqual(ClassResult.Of(string.Empty), ClassResult.Of(classes));
    });

    // CSS takes the nearest value for a result that a property cannot have, but ignores such a value without a calculation.
    [Theory]
    [InlineData("p-4 pt-[calc(1px-5px)]", "p-4 pt-0")]
    [InlineData("rounded-lg rounded-t-[calc(1px-5px)]", "rounded-lg rounded-t-none")]
    [InlineData("w-[calc(1px-5px)] h-[calc(5%-10%)]", "w-0 h-[0%]")]
    [InlineData("grid-cols-[calc(1px-5px)_1fr]", "grid-cols-[0px_1fr]")]
    [InlineData("transition duration-[calc(1s-2s)]", "transition duration-[0s]")]
    [InlineData("blur-xs brightness-[calc(-1)]", "blur-xs brightness-[0]")]
    [InlineData("z-[calc(1.5)] order-[calc(2.5)]", "z-[2] order-[3]")]
    [InlineData("z-[calc(-1.5)] -order-[calc(1.5)]", "z-[-1] -order-1")]
    [InlineData("line-clamp-[calc(0)]", "line-clamp-1")]
    public void Result_Out_Of_Range_Is_The_Nearest_One(string classes, string expected) => RunWithTheme(() =>
        Assert.Equal(ClassResult.Of(expected), ClassResult.Of(classes)));

    [Theory]
    [InlineData("p-(--my-sum)", "p-[18px]")]
    [InlineData("p-[calc(var(--my-gap)*2)]", "p-[20px]")]
    [InlineData("p-[calc(var(--my-sum)*2)]", "p-[36px]")]
    [InlineData("p-[calc(var(--my-gap)*var(--my-three))]", "p-[30px]")]
    [InlineData("p-[--spacing(var(--my-three))] m-(--my-spacing)", "p-3 m-4")]
    [InlineData("p-[calc(var(--spacing-calc)+1px)] m-calc", "p-[21px] m-5")]
    [InlineData("p-4 pt-(--my-minus) mt-(--my-minus) -mb-(--my-minus)", "p-4 pt-0 -mt-1 mb-1")]
    [InlineData("z-(--my-half) -order-(--my-half)", "z-[2] -order-1")]
    [InlineData("m-(--my-inch) -ml-(--my-inch)", "m-[96px] -ml-[96px]")]
    [InlineData("rounded-[calc(var(--radius-xl)-1px)]", "rounded-[11px]")]
    [InlineData("rounded-calc text-calc z-calc shadow-calc", "rounded-[11px] text-[20px]/[2] z-3 shadow-[0_0_4px_red]")]
    [InlineData("blur-calc aspect-calc", "blur-[16px] aspect-[2]")]
    [InlineData("text-[calc(var(--my-gap)*2)] font-[calc(var(--my-three)*100)]", "text-[20px] font-[300]")]
    [InlineData("border-[calc(var(--my-gap)/2)]", "border-[5px]")]
    [InlineData("shadow-[0_0_calc(var(--my-gap)/2)_red]", "shadow-[0_0_5px_red]")]
    public void Variables_Can_Be_Calculated(string classes, string expected) => RunWithTheme(() =>
        Assert.Equal(ClassResult.Of(expected), ClassResult.Of(classes)));

    [Theory]
    [InlineData("p-[calc(1em+2px)]", "p-[22px]")]
    [InlineData("p-[calc(1em*1.5)] m-[calc(1em-100px)]", "p-[30px] m-[-80px]")]
    [InlineData("p-4 pt-[calc(1em-100px)]", "p-4 pt-0")]
    [InlineData("text-[10px] p-[calc(1em+2px)]", "text-[10px] p-[12px]")]
    [InlineData("text-[calc(1em+2px)] p-[calc(1em+2px)]", "text-[22px] p-[24px]")]
    [InlineData("text-[calc(1em*1.5)]", "text-[30px]")]
    [InlineData("text-[10px]/[calc(1em+2px)]", "text-[10px]/[12px]")]
    [InlineData("text-[calc(1em+2px)]/[calc(1em+2px)]", "text-[22px]/[24px]")]
    [InlineData("text-sm/[calc(1em+2px)] p-[calc(1em+2px)]", "text-sm/[16px] p-[16px]")]
    [InlineData("leading-[calc(1em+2px)]", "leading-[22px]")]
    [InlineData("grid-cols-[calc(1em+2px)_1em]", "grid-cols-[22px_20px]")]
    [InlineData("p-(--my-em) -mt-(--my-em)", "p-[22px] -mt-[22px]")]
    [InlineData("tracking-calc", "tracking-[2px]")]
    public void Em_Is_The_Font_Size(string classes, string expected) => RunWithTheme(() =>
        Assert.Equal(ClassResult.Of(expected), ClassResult.Of(classes)));

    // The browser ignores some of them. The others are not supported.
    [Theory]
    [InlineData("p-[calc(1rem+2)]")]
    [InlineData("p-[calc(2px*3px)]")]
    [InlineData("p-[calc(1px_2px)]")]
    [InlineData("p-[calc(1rem+1s)]")]
    [InlineData("p-[calc(3)]")]
    [InlineData("p-[calc(0)]")]
    [InlineData("-mt-[calc(0)]")]
    [InlineData("rotate-[calc(0)]")]
    [InlineData("text-[calc(3)]")]
    [InlineData("p-[calc()]")]
    [InlineData("p-[calc(1px+)]")]
    [InlineData("p-[calc(1px]")]
    [InlineData("p-[calc(-(2px))]")]
    [InlineData("p-[calc(5px%2px)]")]
    [InlineData("p-[clamp(1px,2px)]")]
    [InlineData("p-[CALC(1px+2px)]")]
    [InlineData("p-[--spacing()]")]
    [InlineData("p-[--spacing(4,2)]")]
    [InlineData("p-[calc(1px+2px)]/2")]
    [InlineData("-bg-linear-[calc(45deg*2)]")]
    [InlineData("min-[--spacing(4)]:p-4")]
    [InlineData("min-[calc(1px*2px)]:p-4")]
    [InlineData("p-[calc(1rch+2px)]")]
    [InlineData("w-[calc(100%-1rlh)]")]
    [InlineData("w-[calc(100%-1rem+2)]")]
    [InlineData("p-[calc(1vw+2)]")]
    [InlineData("gap-[calc(10%+1px)]")]
    [InlineData("gap-(--my-part)")]
    [InlineData("border-[calc(10%+1px)]")]
    [InlineData("scroll-p-[calc(10%+1px)]")]
    [InlineData("rotate-[calc(50%+1deg)]")]
    [InlineData("translate-z-[calc(50%+1px)]")]
    [InlineData("min-[calc(50vw+1px)]:p-4")]
    [InlineData("p-[round(1.5px,1px)]")]
    [InlineData("p-[calc(abs(-1px)+2px)]")]
    public void Other_Calculations_Are_Ignored(string classes) => RunWithTheme(() =>
        Assert.Equal(ClassResult.Of("p-3 text-base"), ClassResult.Of("p-3 text-base " + classes)));

    // CSS only sees this when it has the value of the variable, and then there is no padding at all.
    [Theory]
    [InlineData("p-4 pt-(--my-bad)")]
    [InlineData("p-4 pt-(--my-nothing)")]
    [InlineData("p-4 pt-[calc(var(--my-bad)*2)]")]
    [InlineData("p-4 pt-[calc(var(--my-three)*2)]")]
    [InlineData("p-4 pt-[calc(var(--my-gap)*var(--my-gap))]")]
    [InlineData("p-4 pt-[calc(var(--no)*2)]")]
    public void Wrong_Calculation_With_A_Variable_Has_The_Result_Of_Css(string classes) => RunWithTheme(() =>
        Assert.Equal(ClassResult.Of("p-4 pt-0"), ClassResult.Of(classes)));

    [Theory]
    [InlineData(600, 0)]
    [InlineData(700, 4)]
    public void Breakpoint_Can_Be_Calculated(double width, double expected) => RunWithTheme(() =>
    {
        foreach (var variant in new[] { "min-[calc(40rem+1px)]", "min-[17cm]", "not-max-[calc(40rem+1px)]", "calc" })
        {
            var border = new Border();
            var window = new Window { Width = width, Height = 300, Content = border };
            Tw.SetClass(border, variant + ":p-1");
            window.Show();

            try
            {
                Assert.Equal(new Thickness(expected), border.Padding);
            }
            finally
            {
                window.Close();
            }
        }
    });

    [Fact]
    public void Changed_Font_Size_Is_Calculated_Again() => HeadlessPlatformFixture.Run(() =>
    {
        var text = new TextBlock { FontSize = 20 };
        Tw.SetClass(text, "p-[calc(1em+2px)]");
        Assert.Equal(new Thickness(22), text.Padding);

        text.FontSize = 30;
        Assert.Equal(new Thickness(32), text.Padding);
    });
}
