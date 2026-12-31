using System.Collections;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Styling;

namespace TwClass.PlatformTests.Theme;

/// <summary>
/// Classes with a theme variable. The results are those that Tailwind has in a browser.
/// </summary>
public class TwVariableClassesTests
{
    private const string Theme = """
        --color-brand: #0af; --color-glass: #0af8; --spacing-gutter: 20px;
        --my-color: #0af; --my-current: currentColor; --my-size: 20px; --my-em: 2em; --my-minus: -10px; --my-zero: 0; --my-big: 1e2px;
        --my-half: 0.5; --my-four: 4; --my-minus-one: -1; --my-alpha: 71%; --my-third: 33.3%; --my-too-much: 150%; --my-angle: 45deg; --my-turn: -0.25turn;
        --my-time: 0.2s; --my-ease: ease-in; --my-ratio: 16 / 9; --my-shadow: 0 0 4px var(--color-brand); --my-plain-shadow: 0 0 4px;
        --my-shadows: 0 0 4px red, 0 1px 2px blue; --my-font: 'Open Sans', sans-serif; --my-other-font: My_Font; --my-tracks: 1fr 2fr;
        --my-place: top left; --my-gradient: 25deg, var(--my-color), red; --my-stops: 10%, red, blue; --my-image: linear-gradient(red, blue); --my-auto: auto; --my-none: none;
        --my-properties: opacity, transform; --my-vw: 10vw; --my-list: 10px 20px; --my-word: abc; --my-empty:; --my-alias: var(--my-size);
        --my-default: var(--color-red-500); --my-circle: var(--my-circle); --my-gap: 1px var(--nothing); --größe: 7px; --my--x: 3px;
        """;

    // The variable has the shadows in the other order than the class, which looks the same.
    private const string ShadowMd = "shadow-[0_4px_6px_-1px_rgb(0_0_0/0.1),0_2px_4px_-2px_rgb(0_0_0/0.1)]";

    private static void RunWithTheme(Action test) => HeadlessPlatformFixture.Run(() =>
    {
        // Other tests run at the same time and have the same theme, so this only adds variables.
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

    // A class with a variable is the same as the one with its value.
    [Theory]
    [InlineData("p-(--spacing-gutter)", "p-[20px]")]
    [InlineData("p-[var(--spacing-gutter)]", "p-[20px]")]
    [InlineData("px-(--spacing) pt-(--spacing-gutter)", "px-[4px] pt-[20px]")]
    [InlineData("p-(length:--spacing-gutter)", "p-[20px]")]
    [InlineData("p-(color:--spacing-gutter)", "p-[20px]")]
    [InlineData("m-(--spacing) -mt-(--spacing-gutter)", "m-1 -mt-[20px]")]
    [InlineData("-mt-(--tracking-tight)", "mt-[0.025em]")]
    [InlineData("gap-(--spacing) gap-x-(--spacing-gutter)", "gap-1 gap-x-5")]
    [InlineData("space-x-(--spacing) -space-y-(--spacing)", "space-x-1 -space-y-1")]
    [InlineData("w-(--container-md) h-(--spacing-gutter)", "w-md h-5")]
    [InlineData("w-(--breakpoint-sm) max-w-(--container-3xs) min-h-(--spacing)", "w-[640px] max-w-3xs min-h-1")]
    [InlineData("size-(--spacing-gutter) inset-(--spacing) -top-(--spacing)", "size-5 inset-1 -top-1")]
    [InlineData("scroll-mt-(--spacing) scroll-p-(--spacing-gutter)", "scroll-mt-1 scroll-p-5")]
    [InlineData("rounded-(--radius-lg) rounded-tl-(--radius-xs)", "rounded-lg rounded-tl-xs")]
    [InlineData("aspect-(--aspect-video)", "aspect-video")]
    [InlineData("aspect-(--leading-loose)", "aspect-[2]")]
    [InlineData("flex-(--leading-loose)", "flex-2")]
    [InlineData("flex-(--spacing)", "flex-[4px]")]
    [InlineData("grow-(--leading-tight) shrink-(--leading-loose) order-(--leading-loose) basis-(--container-3xs)", "grow-[1.25] shrink-2 order-2 basis-3xs")]
    [InlineData("-order-(--leading-loose) -z-(--leading-loose)", "-order-2 -z-2")]
    [InlineData("z-(--leading-loose) line-clamp-(--leading-loose)", "z-2 line-clamp-2")]
    [InlineData("grid-cols-[var(--container-3xs)_1fr] auto-rows-(--spacing)", "grid-cols-[256px_1fr] auto-rows-[4px]")]
    [InlineData("col-start-(--leading-loose) row-span-(--leading-loose)", "col-start-2 row-span-2")]
    [InlineData("bg-(--color-brand)", "bg-brand")]
    [InlineData("bg-(color:--color-brand)", "bg-brand")]
    [InlineData("bg-[var(--color-brand)]", "bg-brand")]
    [InlineData("bg-[color:var(--color-brand)]", "bg-brand")]
    [InlineData("bg-(--color-glass)", "bg-glass")]
    [InlineData("bg-(--color-brand)/50", "bg-brand/50")]
    [InlineData("bg-(--color-brand)/[12%]", "bg-brand/[12%]")]
    [InlineData("bg-(--color-red-500)", "bg-red-500")]
    [InlineData("text-(--color-brand) text-(length:--text-lg)", "text-brand text-[18px]")]
    [InlineData("text-(foo:--color-brand)", "text-brand")]
    [InlineData("text-(length:--text-lg)/7", "text-[18px]/7")]
    [InlineData("text-sm/(--text-xl)", "text-sm/[20px]")]
    [InlineData("text-sm/(--leading-loose)", "text-sm/[2]")]
    [InlineData("text-sm/[var(--leading-loose)]", "text-sm/[2]")]
    [InlineData("text-(length:--tracking-wide)", "text-[0.025em]")]
    [InlineData("text-[length:20px]", "text-[20px]")]
    [InlineData("text-[color:red]", "text-[red]")]
    [InlineData("leading-(--leading-loose) tracking-(--tracking-wide)", "leading-[2] tracking-wide")]
    [InlineData("leading-(--text-sm) -tracking-(--tracking-wide)", "leading-[14px] tracking-[-0.025em]")]
    [InlineData("indent-(--spacing) tab-(--leading-loose)", "indent-1 tab-2")]
    [InlineData("font-(--font-weight-bold) font-(family-name:--font-mono)", "font-bold font-mono")]
    [InlineData("font-(family-name:--default-font-family)", "font-sans")]
    [InlineData("underline decoration-(--color-brand) decoration-(length:--spacing) underline-offset-(--spacing)", "underline decoration-brand decoration-4 underline-offset-4")]
    [InlineData("border-(length:--spacing) border-(--color-brand)", "border-4 border-brand")]
    [InlineData("border-t-(length:--spacing) border-x-(--color-brand)", "border-t-4 border-x-brand")]
    [InlineData("divide-x-(--spacing) divide-(--color-brand)", "divide-x-4 divide-brand")]
    [InlineData("outline-(length:--spacing) outline-(--color-brand) outline-offset-(--spacing)", "outline-4 outline-brand outline-offset-4")]
    [InlineData("ring-(length:--spacing) ring-(--color-brand)", "ring-4 ring-brand")]
    [InlineData("inset-ring-(length:--spacing) inset-ring-(--color-brand)/50", "inset-ring-4 inset-ring-brand/50")]
    [InlineData("ring-(length:--tracking-tight) shadow-md", "shadow-md")]
    [InlineData("fill-(--color-brand) stroke-(--color-brand) stroke-(length:--leading-loose)", "fill-brand stroke-brand stroke-2")]
    [InlineData("caret-(--color-brand) accent-(--color-brand)", "caret-brand accent-brand")]
    [InlineData("shadow-(--shadow-md)", ShadowMd)]
    [InlineData("shadow-(--shadow-2xs) ring-2", "shadow-2xs ring-2")]
    [InlineData("shadow-(--inset-shadow-sm)", "shadow-[inset_0_2px_4px_rgb(0_0_0/0.05)]")]
    [InlineData("shadow-(--drop-shadow-md)", "shadow-[0_3px_3px_rgb(0_0_0/0.12)]")]
    [InlineData("inset-shadow-(--shadow-xs)", "inset-shadow-[0_1px_2px_0_rgb(0_0_0/0.05)]")]
    [InlineData("shadow-md shadow-(color:--color-brand)", "shadow-md shadow-brand")]
    [InlineData("shadow-md/(--leading-loose)", "shadow-md/100")]
    [InlineData("shadow-[0_0_4px_var(--color-brand)]", "shadow-[0_0_4px_#00aaff]")]
    [InlineData("shadow-[0_0_4px_var(--color-brand)] shadow-red-500", "shadow-[0_0_4px_red] shadow-red-500")]
    [InlineData("text-shadow-(--text-shadow-md)", "text-shadow-md")]
    [InlineData("text-shadow-(--shadow-2xs)", "text-shadow-[0_1px_rgb(0_0_0/0.05)]")]
    [InlineData("text-shadow-md text-shadow-(color:--color-brand)", "text-shadow-md text-shadow-brand")]
    [InlineData("drop-shadow-(--drop-shadow-md)", "drop-shadow-md")]
    [InlineData("blur-(--blur-sm)", "blur-sm")]
    [InlineData("backdrop-blur-(--blur-sm)", "backdrop-blur-sm")]
    [InlineData("opacity-(--leading-loose)", "opacity-100")]
    [InlineData("scale-(--leading-loose) translate-x-(--container-3xs)", "scale-200 translate-x-3xs")]
    [InlineData("scale-x-(--leading-tight) -translate-y-(--spacing)", "scale-x-125 -translate-y-1")]
    [InlineData("perspective-(--perspective-near) rotate-x-12", "perspective-near rotate-x-12")]
    [InlineData("object-(--spacing)", "object-[4px]")]
    [InlineData("transition duration-(--default-transition-duration) ease-(--ease-in)", "transition duration-150 ease-in")]
    [InlineData("bg-linear-to-r from-(--color-brand) to-(--color-red-500)", "bg-linear-to-r from-brand to-red-500")]
    [InlineData("bg-linear-[25deg,var(--color-brand),red]", "bg-linear-[25deg,#00aaff,red]")]
    [InlineData("mask-t-from-(--spacing-gutter)", "mask-t-from-[20px]")]
    [InlineData("mask-linear-45 mask-linear-from-(color:--color-brand)", "mask-linear-45 mask-linear-from-brand")]
    [InlineData("mask-radial-from-20% mask-radial-at-(--spacing)", "mask-radial-from-20% mask-radial-at-[4px]")]
    [InlineData("placeholder:text-(--color-brand)", "placeholder:text-brand")]
    [InlineData("selection:bg-(--color-brand)", "selection:bg-brand")]
    [InlineData("*:p-(--spacing-gutter)", "*:p-[20px]")]
    [InlineData("dark:p-(--spacing-gutter) p-2!", "dark:p-[20px] p-2!")]
    [InlineData("p-2 p-(--spacing-gutter)!", "p-2 p-[20px]!")]
    [InlineData("bg-(--my-color) text-(--my-color)", "bg-[#0af] text-[#0af]")]
    [InlineData("bg-(--my-default)", "bg-red-500")]
    [InlineData("bg-(--my-color)/(--my-alpha)", "bg-[#0af]/71")]
    [InlineData("bg-red-500/(--my-alpha) text-red-500/(--my-alpha)", "bg-red-500/71 text-red-500/71")]
    [InlineData("text-red-500 border-2 border-(--my-current) bg-(--my-current)", "text-red-500 border-2 border-current bg-current")]
    [InlineData("p-(--my-size) mt-(--my-minus) -mb-(--my-minus) m-(--my-auto)", "p-5 mt-[-10px] mb-[10px] m-auto")]
    [InlineData("p-(--my-alias) pt-(--my-zero) pb-(--my-big)", "p-5 pt-0 pb-[100px]")]
    [InlineData("p-(--größe) pt-(--my--x)", "p-[7px] pt-[3px]")]
    [InlineData("p-(--my-em) w-(--my-em)", "p-[40px] w-[40px]")]
    [InlineData("w-(--my-alpha) h-(--my-auto) max-w-(--my-none)", "w-[71%] h-auto max-w-none")]
    [InlineData("w-[var(--my-size)] shadow-[0_0_4px_var(--my-color)]", "w-5 shadow-[0_0_4px_#0af]")]
    [InlineData("opacity-(--my-half) leading-(--my-four)", "opacity-50 leading-[4]")]
    [InlineData("opacity-(--my-alpha)", "opacity-71")]
    [InlineData("opacity-(--my-minus-one)", "opacity-0")]
    [InlineData("z-(--my-minus-one) order-(--my-minus-one)", "-z-1 -order-1")]
    [InlineData("rotate-(--my-angle)", "rotate-45")]
    [InlineData("-rotate-(--my-turn)", "rotate-90")]
    [InlineData("rotate-x-(--my-angle) skew-y-(--my-angle)", "rotate-x-45 skew-y-45")]
    [InlineData("hue-rotate-(--my-angle) brightness-(--my-half) grayscale-(--my-alpha)", "hue-rotate-45 brightness-50 grayscale-[71%]")]
    [InlineData("hue-rotate-(--my-zero)", "hue-rotate-0")]
    [InlineData("scale-(--my-half)", "scale-50")]
    [InlineData("scale-x-(--my-alpha)", "scale-x-71")]
    [InlineData("transition duration-(--my-time) delay-(--my-time) ease-(--my-ease)", "transition duration-200 delay-200 ease-[ease-in]")]
    [InlineData("transition-(--my-properties)", "transition-[opacity,transform]")]
    [InlineData("aspect-(--my-ratio)", "aspect-video")]
    [InlineData("shadow-(--my-shadow)", "shadow-[0_0_4px_#0af]")]
    [InlineData("text-shadow-(--my-shadow) drop-shadow-(--my-shadow)", "text-shadow-[0_0_4px_#0af] drop-shadow-[0_0_4px_#0af]")]
    [InlineData("font-(family-name:--my-font)", "font-['Open_Sans',sans-serif]")]
    [InlineData("font-(family-name:--my-other-font)", @"font-[My\_Font]")]
    [InlineData("grid-cols-(--my-tracks)", "grid-cols-[1fr_2fr]")]
    [InlineData("object-(--my-place)", "object-top-left")]
    [InlineData("bg-linear-(--my-gradient)", "bg-linear-[25deg,#0af,red]")]
    [InlineData("bg-(image:--my-image)", "bg-[linear-gradient(red,blue)]")]
    [InlineData("bg-linear-to-r from-red-500 from-(percentage:--my-alpha) to-blue-500", "bg-linear-to-r from-red-500 from-71% to-blue-500")]
    [InlineData("mask-t-from-(--my-alpha)", "mask-t-from-71%")]
    [InlineData("mask-t-from-(--my-third)", "mask-t-from-[length:33.3%]")]
    [InlineData("mask-conic-to-(--my-third)", "mask-conic-to-[length:33.3%]")]
    [InlineData("mask-linear-from-20% mask-linear-(--my-angle)", "mask-linear-from-20% mask-linear-45")]
    public void Variable_Has_The_Same_Result_As_Its_Value(string classes, string expected) => RunWithTheme(() =>
    {
        Assert.Equal(ResultOf(expected), ResultOf(classes));
        Assert.Empty(ProblemsIn(classes));
    });

    // CSS then takes the initial value or, for text, the one of the parent. The class still replaces the lower ones.
    [Theory]
    [InlineData("p-4 pt-(--no)", "p-4 pt-0")]
    [InlineData("p-4 pt-(--color-brand)", "p-4 pt-0")]
    [InlineData("p-(--tracking-tight)", "p-0")]
    [InlineData("m-4 -mt-(--color-brand) mx-(--no)", "m-4 mt-0 mx-0")]
    [InlineData("gap-4 gap-x-(--no)", "gap-4 gap-x-0")]
    [InlineData("w-(--no) h-(--color-brand)", "w-auto h-auto")]
    [InlineData("w-[var(--no)]", "w-auto")]
    [InlineData("min-w-(--no) max-w-(--no)", "min-w-0 max-w-none")]
    [InlineData("max-w-(--max-width-prose) rounded-(--radius)", "max-w-none rounded-none")]
    [InlineData("rounded-lg rounded-t-(--no)", "rounded-lg rounded-t-none")]
    [InlineData("aspect-(--no)", "aspect-auto")]
    [InlineData("flex-(--no)", "flex-initial")]
    [InlineData("grow-(--no) shrink-(--spacing) basis-(--no) order-(--leading-tight)", "grow-0 shrink basis-auto order-0")]
    [InlineData("grid grid-cols-(--no) col-(--no) row-span-(--color-brand)", "grid grid-cols-none col-auto row-auto")]
    [InlineData("grid grid-cols-[var(--color-brand)_1fr]", "grid grid-cols-none")]
    [InlineData("z-(--leading-tight)", "z-auto")]
    [InlineData("bg-(--no)", "bg-transparent")]
    [InlineData("bg-(--spacing)", "bg-transparent")]
    [InlineData("bg-red-500/(--no)", "bg-transparent")]
    [InlineData("bg-red-500/(--leading-tight)", "bg-transparent")]
    [InlineData("bg-linear-to-r from-red-500 to-blue-500 bg-(image:--color-brand)", "bg-none from-red-500 to-blue-500")]
    [InlineData("bg-linear-to-r from-red-500 to-blue-500 bg-linear-(--no)", "bg-none from-red-500 to-blue-500")]
    [InlineData("bg-linear-[25deg,var(--no),red]", "bg-none")]
    [InlineData("bg-linear-to-r from-red-500 via-(--no) to-blue-500", "bg-linear-to-r from-red-500 via-transparent to-blue-500")]
    [InlineData("bg-linear-to-r from-red-500/(--no) to-blue-500", "bg-linear-to-r from-transparent to-blue-500")]
    [InlineData("bg-linear-to-r from-red-500 from-(percentage:--color-brand) via-green-500 via-(percentage:--no) to-blue-500", "bg-linear-to-r from-red-500 via-green-500 to-blue-500")]
    [InlineData("text-(--no)", "text-[#010203]")]
    [InlineData("text-(--text-lg)", "text-[#010203]")]
    [InlineData("text-(length:--no)", "text-[20px]")]
    [InlineData("text-(length:--no)/6", "text-[20px]/6")]
    [InlineData("text-lg leading-(--no)", "text-lg leading-[33px]")]
    [InlineData("leading-(--tracking-tight)", "leading-[33px]")]
    [InlineData("text-sm/(--no)", "text-sm/[33px]")]
    [InlineData("text-sm/(--color-brand)", "text-sm/[33px]")]
    [InlineData("tracking-(--no)", "tracking-[3px]")]
    [InlineData("tracking-(--leading-loose)", "tracking-[3px]")]
    [InlineData("font-(--no)", "font-light")]
    [InlineData("font-(--font-mono)", "font-light")]
    [InlineData("indent-(--no) tab-(--no)", "indent-[7px] tab-5")]
    [InlineData("line-clamp-(--no)", "line-clamp-none")]
    [InlineData("underline decoration-(--no) decoration-(length:--no) underline-offset-(--no)", "underline decoration-current decoration-auto underline-offset-auto")]
    [InlineData("border-2 border-t-(length:--color-brand)", "border-2 border-t-[3px]")]
    [InlineData("border border-(--no)", "border border-current")]
    [InlineData("border-x-(--no) border-red-500", "border-x-current border-red-500")]
    [InlineData("divide-x-2 divide-(--no)", "divide-x-2 divide-current")]
    [InlineData("outline-(length:--leading-loose) outline-(--no)", "outline-[3px] outline-current")]
    [InlineData("fill-(--no) stroke-(--no) stroke-(length:--no)", "fill-black stroke-none stroke-1")]
    [InlineData("caret-(--no) accent-(--no)", "caret-current accent-auto")]
    [InlineData("opacity-(--no)", "opacity-100")]
    [InlineData("zoom-(--no)", "zoom-100")]
    [InlineData("shadow-(--no) ring-2 bg-red-500", "shadow-none bg-red-500")]
    [InlineData("shadow-md/(--no) ring-2", "shadow-none")]
    [InlineData("shadow-md/(--spacing) ring-2", "shadow-none")]
    [InlineData("shadow-[0_0_4px_var(--no)] ring-2", "shadow-none")]
    [InlineData("inset-shadow-(--inset-shadow-sm) ring-2", "shadow-none")]
    [InlineData("ring-(length:--no) shadow-md", "shadow-none")]
    [InlineData("inset-ring-(length:--color-brand) shadow-md", "shadow-none")]
    [InlineData("shadow-md shadow-(color:--no)", "shadow-md")]
    [InlineData("shadow-md shadow-red-500/(--no) ring-2", "shadow-md ring-2")]
    [InlineData("shadow-md shadow-red-500/(--leading-tight) ring-2", "shadow-none")]
    [InlineData("shadow-(--shadow-md) shadow-(color:--spacing) ring-2", ShadowMd + " ring-2")]
    [InlineData("ring-2 ring-(--no) shadow-md", "ring-2 ring-current shadow-md")]
    [InlineData("ring-2 ring-red-500/(--no) shadow-md", "ring-2 ring-current shadow-md")]
    [InlineData("ring-2 ring-(--spacing) shadow-md", "shadow-none")]
    [InlineData("ring-(--spacing) shadow-md", "shadow-md")]
    [InlineData("text-shadow-md text-shadow-(color:--no)", "text-shadow-md")]
    [InlineData("text-shadow-md text-shadow-(color:--spacing)", "text-shadow-none")]
    [InlineData("text-shadow-md/(--no)", "text-shadow-none")]
    [InlineData("text-shadow-(--shadow-xs)", "text-shadow-none")]
    [InlineData("drop-shadow-(--text-shadow-md)", "blur-none")]
    [InlineData("drop-shadow-md drop-shadow-(color:--no)", "drop-shadow-md")]
    [InlineData("drop-shadow-(--no) blur-xs", "blur-xs")]
    [InlineData("drop-shadow-(--no)", "drop-shadow-none")]
    [InlineData("drop-shadow-(--color-brand) blur-xs", "blur-none")]
    [InlineData("blur-xs brightness-(--no)", "blur-xs brightness-100")]
    [InlineData("blur-xs brightness-(--color-brand)", "blur-none")]
    [InlineData("backdrop-blur-(--no)", "backdrop-blur-none")]
    [InlineData("scale-(--no) scale-y-50", "scale-none")]
    [InlineData("scale-x-(--color-brand) scale-y-50", "scale-none")]
    [InlineData("translate-x-4 translate-(--no)", "translate-none translate-x-4")]
    [InlineData("translate-y-4 translate-x-(--color-brand)", "translate-none")]
    [InlineData("rotate-45 rotate-(--no)", "rotate-none")]
    [InlineData("rotate-x-(--no) skew-x-12", "rotate-x-0 skew-x-12")]
    [InlineData("rotate-x-(--color-brand) skew-x-12", "transform-none")]
    [InlineData("skew-x-(--no) rotate-x-(--spacing)", "transform-none")]
    [InlineData("skew-(--no) rotate-z-12", "rotate-z-12")]
    [InlineData("skew-x-12 transform-(--no)", "transform-none")]
    [InlineData("object-(--no) origin-(--no) perspective-(--no)", "object-center origin-center perspective-none")]
    [InlineData("transition duration-(--spacing) delay-(--no) ease-(--no)", "transition duration-[0s] delay-[0s] ease-[ease]")]
    [InlineData("transition-(--no)", "transition-all")]
    [InlineData("mask-linear-from-(--no)", "mask-none")]
    [InlineData("mask-linear-from-20% mask-linear-(--no)", "mask-none")]
    [InlineData("mask-t-from-(--no) mask-l-from-20%", "mask-none")]
    [InlineData("mask-linear-from-20% mask-radial-from-(--no)", "mask-none")]
    [InlineData("mask-linear-from-20%/(--no) mask-linear-from-(color:--no)", "mask-none")]
    [InlineData("mask-t-from-(--my-gradient)", "mask-none")]
    [InlineData("mask-conic-from-(color:--my-gradient)", "mask-none")]
    [InlineData("mask-(--no)", "mask-none")]
    [InlineData("placeholder:text-(--no)", "placeholder:text-current")]
    [InlineData("selection:bg-(--no)", "selection:bg-transparent")]
    [InlineData("p-4 pt-(--my-word)", "p-4 pt-0")]
    [InlineData("p-4 pt-(--my-empty)", "p-4 pt-0")]
    [InlineData("p-4 pt-(--my-circle) pb-(--my-gap)", "p-4 pt-0 pb-0")]
    [InlineData("p-(--my-four)", "p-0")]
    [InlineData("p-(--my-minus)", "p-0")]
    [InlineData("w-(--my-word) max-h-(--my-color)", "w-auto max-h-none")]
    [InlineData("-mt-(--my-list) -top-(--my-zero)", "mt-0 top-auto")]
    [InlineData("bg-(--my-word)", "bg-transparent")]
    [InlineData("bg-red-500/(--my-half)", "bg-transparent")]
    [InlineData("bg-red-500/(--my-too-much)", "bg-transparent")]
    [InlineData("rotate-45 rotate-(--my-zero)", "rotate-none")]
    [InlineData("rotate-45 rotate-(--my-four)", "rotate-none")]
    [InlineData("z-(--my-half) line-clamp-(--my-zero)", "z-auto line-clamp-none")]
    [InlineData("transition duration-(--my-half)", "transition duration-[0s]")]
    [InlineData("drop-shadow-(--my-shadows)", "blur-none")]
    [InlineData("ring-(length:--my-zero) shadow-md", "shadow-none")]
    public void Invalid_Variable_Has_The_Result_Of_Css(string classes, string expected) => RunWithTheme(() =>
    {
        Assert.Equal(ResultOf(expected), ResultOf(classes));
        Assert.NotEmpty(ProblemsIn(classes));
    });

    // Tailwind keeps such parts in variables, so another class for the same part is enough.
    [Theory]
    [InlineData("hover:shadow-(--no) shadow-md ring-2")]
    [InlineData("shadow-(--no) shadow-md ring-2")]
    [InlineData("mask-linear-45 mask-linear-from-(--color-brand) mask-linear-from-50%")]
    [InlineData("translate-(--no) translate-x-4 translate-y-4")]
    [InlineData("rotate-x-(--color-brand) rotate-x-12 skew-x-12")]
    [InlineData("blur-(--color-brand) blur-xs brightness-50")]
    public void Later_Class_For_The_Same_Part_Makes_It_Valid(string classes) => RunWithTheme(() =>
    {
        var valid = string.Join(' ', classes.Split(' ').Where(static name => !name.Contains("--", StringComparison.Ordinal)));

        // Class order in a list does not count, so the later one comes from a variant here.
        var later = classes.Split(' ').SkipWhile(static name => !name.Contains("--", StringComparison.Ordinal)).ElementAt(1);
        var written = classes.Replace(" " + later, " dark:" + later, StringComparison.Ordinal);

        Assert.Equal(ResultOf(valid, isDark: true), ResultOf(written, isDark: true));
    });

    [Fact]
    public void Color_Class_Does_Not_Change_A_Shadow_From_A_Variable() => RunWithTheme(() =>
    {
        Assert.Equal(ShadowOf(ShadowMd), ShadowOf("shadow-(--shadow-md) shadow-red-500"));
        Assert.Equal(ShadowOf(ShadowMd), ShadowOf("shadow-(--shadow-md)/50"));
        Assert.Equal(ShadowOf("shadow-[0_0_4px_#0af]"), ShadowOf("shadow-(--my-shadow) shadow-red-500"));
        Assert.Equal(ShadowOf("text-shadow-md"), ShadowOf("text-shadow-(--text-shadow-md) text-shadow-red-500"));
        Assert.Equal(ShadowOf("drop-shadow-md"), ShadowOf("drop-shadow-(--drop-shadow-md) drop-shadow-red-500"));

        static string ShadowOf(string classes)
        {
            var (border, text) = (new Border(), new TextBlock());
            Tw.SetClass(border, classes);
            Tw.SetClass(text, classes);
            return $"{border.BoxShadow} {Describe(border.Effect)} {Describe(text.Effect)}";
        }
    });

    [Fact]
    public void Only_The_First_Shadow_Of_A_Variable_Is_Inset() => RunWithTheme(() =>
    {
        var border = new Border();
        Tw.SetClass(border, "inset-shadow-(--shadow-md)");

        var shadows = Enumerable.Range(0, border.BoxShadow.Count).Select(index => border.BoxShadow[index]).Where(static shadow => shadow.Color.A > 0).ToArray();
        Assert.Equal(2, shadows.Length);
        Assert.Equal((4, true), shadows.Where(static shadow => shadow.IsInset).Select(static shadow => (shadow.OffsetY, shadow.IsInset)).Single());
        Assert.Equal((2, false), shadows.Where(static shadow => !shadow.IsInset).Select(static shadow => (shadow.OffsetY, shadow.IsInset)).Single());
    });

    [Theory]
    [InlineData("divide-x-(--no)", 3, 0, 3, 0)]
    [InlineData("divide-y-2 divide-x-(--no)", 3, 0, 3, 2)]
    [InlineData("divide-x-(--color-brand) dark:divide-x-2", 3, 0, 3, 0)]
    public void Invalid_Divider_Is_On_Both_Sides(string classes, double left, double top, double right, double bottom) => RunWithTheme(() =>
    {
        var first = new Border();
        Tw.SetClass(new StackPanel { Children = { first, new Border() } }, classes);

        Assert.Equal(new Thickness(left, top, right, bottom), first.BorderThickness);
    });

    [Fact]
    public void Font_Of_The_Parent_Is_Used_For_An_Invalid_Font() => RunWithTheme(() =>
    {
        var text = new TextBlock();
        var parent = new StackPanel { Children = { text } };
        TextElement.SetFontFamily(parent, new FontFamily("Nunito"));

        Tw.SetClass(text, "font-(family-name:--spacing)");

        Assert.Equal("Nunito", text.FontFamily.Name);
    });

    // A class with a type hint goes where Tailwind puts the property, whatever the variable is.
    [Theory]
    [InlineData("bg-(--no) bg-red-500", "bg-red-500")]
    [InlineData("pt-(--spacing) p-(--spacing-gutter)", "p-5 pt-1")]
    [InlineData("indent-(--spacing) -indent-(--spacing)", "indent-1")]
    [InlineData("text-red-500 text-(length:--text-lg) text-sm", "text-sm text-[18px] text-red-500")]
    public void Order_Is_That_Of_Tailwind(string classes, string expected) => RunWithTheme(() =>
    {
        Assert.Equal(ResultOf(expected), ResultOf(classes));
        Assert.Equal(ResultOf(expected), ResultOf(string.Join(' ', classes.Split(' ').Reverse())));
    });

    // These do not exist in Tailwind, or the browser ignores them, or they are not supported yet.
    [Theory]
    [InlineData("bg-[--color-brand]")]
    [InlineData("-p-(--spacing)")]
    [InlineData("foo-(--spacing)")]
    [InlineData("foo-red/(--spacing)")]
    [InlineData("bg-(--color-brand,red)")]
    [InlineData("bg-[var(--color-brand,red)]")]
    [InlineData("w-[calc(var(--spacing)*2)]")]
    [InlineData("origin-(--spacing)")]
    [InlineData("from-(length:--spacing)")]
    [InlineData("bg-linear-(--color-brand)")]
    [InlineData("w-(--spacing")]
    [InlineData("w-()")]
    [InlineData("w-(spacing)")]
    [InlineData("w-(--)")]
    [InlineData("text-[length:red]")]
    [InlineData("text-[color:20px]")]
    [InlineData("bg-red-500/(length:--spacing)")]
    [InlineData("min-[var(--breakpoint-sm)]:p-4")]
    [InlineData("hidden/(--spacing)")]
    [InlineData("p-(--my-vw)")]
    [InlineData("p-(--my-list)")]
    [InlineData("bg-linear-(--my-angle)")]
    [InlineData("mask-conic-(--my-gradient)")]
    [InlineData("mask-conic-from-(--my-gradient)")]
    [InlineData("mask-conic-to-(--my-gradient)")]
    [InlineData("mask-conic-to-(color:--my-gradient)")]
    [InlineData("mask-t-from-(--my-stops)")]
    [InlineData("mask-linear-to-(color:--my-stops)")]
    [InlineData("mask-radial-at-(--my-stops)")]
    [InlineData("mask-radial-from-[var(--my-alpha),red]")]
    [InlineData("bg-my-color")]
    public void Other_Forms_Are_Ignored_And_Reported(string classes) => RunWithTheme(() =>
    {
        Assert.Equal(ResultOf("p-3 text-base bg-red-500"), ResultOf("p-3 text-base bg-red-500 " + classes));
        Assert.Equal([classes], ProblemsIn(classes).Select(static problem => problem.Class).Distinct());
    });

    [Theory]
    [InlineData("hover:bg-(--no)", "theme has no '--no'")]
    [InlineData("shadow-[0_0_4px_var(--no)]", "theme has no '--no'")]
    [InlineData("text-(--text-lg)", "Write text-(length:--text-lg) for the font size")]
    [InlineData("font-(--font-mono)", "Write font-(family-name:--font-mono) for the font")]
    [InlineData("border-(--spacing)", "'--spacing' is a length, which the border color cannot be. Write border-(length:--spacing) for the border width")]
    [InlineData("text-(length:--color-brand)", "Write text-(--color-brand) for the text color")]
    [InlineData("bg-red-500/(--leading-tight)", "'--leading-tight' is a number, which the opacity cannot be")]
    [InlineData("p-(--tracking-tight)", "'--tracking-tight' is a negative length")]
    [InlineData("grid-cols-[var(--color-brand)_1fr]", "'#00aaff 1fr' is not a value")]
    [InlineData("*:p-(--no)", "theme has no '--no'")]
    [InlineData("w-(--my-word)", "'--my-word' is 'abc', which the size cannot be")]
    [InlineData("w-(--my-empty)", "'--my-empty' is empty, which the size cannot be")]
    [InlineData("w-(--my-circle)", "'--my-circle' refers to itself")]
    [InlineData("w-(--my-gap)", "'--my-gap' refers to '--nothing', which the theme does not have")]
    [InlineData("text-(--my-size)", "Write text-(length:--my-size) for the font size")]
    [InlineData("bg-red-500/(--my-half)", "'--my-half' is a number, which the opacity cannot be. Use one from 0% to 100%")]
    [InlineData("w-(--my-four)", "'--my-four' is a number, which the size cannot be")]
    public void Problem_Names_The_Class_And_The_Reason(string classes, string reason) => RunWithTheme(() =>
    {
        var problem = Assert.Single(ProblemsIn(classes));

        Assert.Equal(classes, problem.Class);
        Assert.Contains(reason, problem.Reason);
    });

    [Fact]
    public void Theme_Change_Reaches_The_Classes() => RunWithTheme(() =>
    {
        var border = new Border();
        Tw.SetClass(border, "p-(--spacing-gutter) bg-(--color-new)");
        Assert.Equal(0, Assert.IsAssignableFrom<ISolidColorBrush>(border.Background).Color.A);

        Tw.SetTheme(Application.Current!, "--spacing-gutter: 7px; --color-new: #123456;");

        Assert.Equal(new Thickness(7), border.Padding);
        Assert.Equal(Color.Parse("#123456"), Assert.IsAssignableFrom<ISolidColorBrush>(border.Background).Color);

        Tw.SetTheme(Application.Current!, null);

        Assert.Equal(default, border.Padding);
    });

    [Fact]
    public void Own_Values_Come_Back() => RunWithTheme(() =>
    {
        var text = new TextBlock { FontWeight = FontWeight.Bold, Padding = new Thickness(3), LineHeight = 40, LetterSpacing = 2 };
        _ = new StackPanel { Children = { text } };
        Tw.SetClass(text, "p-1");
        Tw.SetClass(text, string.Empty);
        var before = Describe(text);

        Tw.SetClass(text, "font-(--no) p-(--no) leading-(--no) tracking-(--no) shadow-(--no) blur-(--spacing) translate-(--no)");
        Assert.Equal(default, text.Padding);
        Tw.SetClass(text, string.Empty);

        Assert.Equal(before, Describe(text));
    });

    /// <summary>
    /// Everything that the classes set on elements of several types and on their children.
    /// </summary>
    private static string ResultOf(string classes, bool isDark = false)
    {
        Control[] elements =
        [
            new Border(), new TextBlock(), new TextBox(), new Image(), new Rectangle(), new Button(), new ScrollViewer(),
            new StackPanel { Children = { new Border(), new Border() } },
            new FlexPanel { Children = { new Border(), new Border() } },
            new Grid { Children = { new Border(), new Border() } },
        ];
        var results = new List<string>();

        foreach (var element in elements)
        {
            var parent = new StackPanel { Children = { element } };
            TextElement.SetForeground(parent, new SolidColorBrush(Color.Parse("#010203")));
            TextElement.SetFontSize(parent, 20);
            TextElement.SetFontWeight(parent, FontWeight.Light);
            TextElement.SetLetterSpacing(parent, 3);
            TextBlock.SetLineHeight(parent, 33);
            Tw.SetClass(parent, "indent-[7px] tab-5");
            _ = new ThemeVariantScope { RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light, Child = parent };

            Tw.SetClass(element, classes);
            results.Add(Describe(element));

            if (element is Panel panel)
            {
                results.AddRange(panel.Children.Select(Describe));
            }
        }

        return string.Join('\n', results);
    }

    private static string Describe(object? value)
    {
        switch (value)
        {
            case null:
                return "null";
            case string or IFormattable or FontFamily or FontFeatureCollection:
                return Convert.ToString(value, CultureInfo.InvariantCulture)!;
            case IEnumerable items and not Control:
                return $"[{string.Join(", ", items.Cast<object?>().Select(Describe))}]";
            case not AvaloniaObject:
                return value.ToString()!;
        }

        var target = (AvaloniaObject)value;
        var type = target.GetType();
        var values = AvaloniaPropertyRegistry.Instance.GetRegistered(type)
            .Concat(AvaloniaPropertyRegistry.Instance.GetRegisteredAttached(type))
            .Distinct()
            .Where(property => !property.IsDirect && target.IsSet(property) && property.Name is not ("Class" or "Child" or "Content"))
            .OrderBy(static property => $"{property.OwnerType.Name}.{property.Name}", StringComparer.Ordinal)
            .Select(property => $"  {property.OwnerType.Name}.{property.Name} = {Describe(target.GetValue(property))}");
        return $"{type.Name}\n{string.Join('\n', values)}";
    }

    private static List<(string Class, string Reason)> ProblemsIn(string classes)
    {
        var element = new TextBlock();
        var sink = new ProblemSink(element);
        var original = Logger.Sink;
        Logger.Sink = sink;

        try
        {
            Tw.SetClass(element, classes);
            return sink.Problems;
        }
        finally
        {
            Logger.Sink = original;
        }
    }

    /// <summary>
    /// Collects what is wrong with the classes themselves, not with the element that has them.
    /// </summary>
    private sealed class ProblemSink(Control element) : ILogSink
    {
        public List<(string Class, string Reason)> Problems { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => area == "TwClass" && level >= LogEventLevel.Warning;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
            Log(level, area, source, messageTemplate, []);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
        {
            var isAboutTheClass = messageTemplate.Contains("variable", StringComparison.Ordinal) ||
                messageTemplate.Contains("recognize", StringComparison.Ordinal);

            if (isAboutTheClass && ReferenceEquals(source, element))
            {
                Problems.Add(((string)propertyValues[0]!, propertyValues.Length > 1 ? (string)propertyValues[1]! : string.Empty));
            }
        }
    }
}
