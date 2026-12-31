using Avalonia;
using Avalonia.Controls;

namespace TwClass.PlatformTests.Theme;

/// <summary>
/// The namespaces that Tailwind has classes for, but does not list in its documentation. Every class has the same result as
/// another one in the default theme, whose CSS is the same in Tailwind 4.3.5.
/// </summary>
public class TwOtherNamespaceTests
{
    private static void Compare(string theme, string classes, string same, bool changesSomething = false) => HeadlessPlatformFixture.Run(() =>
    {
        var (expected, without) = (ClassResult.Of(same), ClassResult.Of(string.Empty));
        Tw.SetTheme(Application.Current!, theme);

        try
        {
            Assert.Equal(expected, ClassResult.Of(classes));
        }
        finally
        {
            Tw.SetTheme(Application.Current!, null);
        }

        // Otherwise the test would also pass when neither class did anything.
        var changesNothing = expected == without;
        Assert.True(!changesSomething || changesNothing == (same.Length == 0), same);
    });

    [Theory]
    [InlineData("--opacity-half: 45%;", "opacity-half", "opacity-[45%]")]
    [InlineData("--opacity-half: 0.45; --opacity-50: 20%;", "opacity-half", "opacity-[0.45]")]
    [InlineData("--opacity-half: 0.45; --opacity-50: 20%;", "opacity-50", "opacity-[20%]")]
    [InlineData("--opacity-half: 45%;", "bg-red-500/half text-black/half border border-current/half", "bg-red-500/[45%] text-black/[45%] border border-current/[45%]")]
    [InlineData("--opacity-half: 45%; --opacity-50: 20%;", "bg-[#0af]/half bg-linear-to-r from-red-500/50 to-lime-500/60", "bg-[#0af]/[45%] bg-linear-to-r from-red-500/[20%] to-lime-500/60")]
    [InlineData("--opacity-half: 45%;", "shadow-md shadow-red-500/half", "shadow-md shadow-red-500/[45%]")]
    [InlineData("--opacity-50: 20%;", "shadow-md/50 text-sm/50", "shadow-md/50 text-sm/50")]
    [InlineData("--opacity-half: 45%;", "selection:bg-red-500/half selection:text-white/half", "selection:bg-red-500/[45%] selection:text-white/[45%]")]
    [InlineData("--opacity-2: 45%;", "w-1/2 max-w-1/2", "w-1/2 max-w-1/2")]
    [InlineData("--z-index-modal: 70;", "z-modal", "z-70")]
    [InlineData("--z-index-modal: 70; --z-index-10: 3; --z-index-auto: 5;", "-z-modal", "-z-70")]
    [InlineData("--z-index-modal: 70; --z-index-10: 3; --z-index-auto: 5;", "z-10", "z-3")]
    [InlineData("--z-index-modal: 70; --z-index-10: 3; --z-index-auto: 5;", "z-auto", "z-5")]
    [InlineData("--order-last: 3; --order-a: 5;", "order-last", "order-3")]
    [InlineData("--order-last: 3; --order-a: 5;", "-order-a", "-order-5")]
    [InlineData("--line-clamp-few: 4;", "line-clamp-few", "line-clamp-4")]
    [InlineData("--scale-big: 1.4; --scale-90: 80%;", "scale-big", "scale-140")]
    [InlineData("--scale-big: 1.4; --scale-90: 80%;", "scale-x-90", "scale-x-80")]
    [InlineData("--scale-big: 1.4; --scale-90: 80%;", "-scale-y-big", "-scale-y-140")]
    [InlineData("--rotate-tilt: 7deg;", "rotate-tilt", "rotate-7")]
    [InlineData("--rotate-tilt: 7deg;", "-rotate-tilt", "-rotate-7")]
    [InlineData("--rotate-tilt: 7deg;", "rotate-x-tilt -rotate-y-tilt rotate-z-tilt", "rotate-x-7 -rotate-y-7 rotate-z-7")]
    [InlineData("--skew-lean: 5deg;", "skew-lean", "skew-5")]
    [InlineData("--skew-lean: 5deg;", "skew-x-lean -skew-y-lean", "skew-x-5 -skew-y-5")]
    [InlineData("--width-side: 240px; --height-bar: 3rem;", "w-side h-bar min-h-bar", "w-[240px] h-[48px] min-h-[48px]")]
    [InlineData("--width-side: 240px; --height-bar: 3rem;", "max-h-bar", "max-h-[48px]")]
    [InlineData("--width-side: 50%; --width-full: 90px; --width-1: 7px;", "w-side", "w-[50%]")]
    [InlineData("--width-side: 50%; --width-full: 90px; --width-1: 7px;", "w-full", "w-[90px]")]
    [InlineData("--width-side: 50%; --width-full: 90px; --width-1: 7px;", "w-1", "w-[7px]")]
    [InlineData("--min-width-a: 10px; --max-width-a: 20px; --min-height-a: 30px; --max-height-a: 40px; --height-a: 50px;", "min-w-a max-w-a min-h-a max-h-a h-a", "min-w-[10px] max-w-[20px] min-h-[30px] max-h-[40px] h-[50px]")]
    [InlineData("--size-icon: 18px;", "size-icon", "size-[18px]")]
    [InlineData("--width-side: 240px;", "h-side size-side", "")]
    [InlineData("--padding-a: 7px; --margin-a: 9px;", "p-a m-a", "p-[7px] m-[9px]")]
    [InlineData("--padding-a: 7px; --margin-a: 9px;", "px-a -mt-a", "px-[7px] -mt-[9px]")]
    [InlineData("--padding-a: 7px; --margin-a: 9px;", "pbs-a", "pbs-[7px]")]
    [InlineData("--margin-auto: 4px; --padding-px: 3px;", "p-px m-auto", "p-[3px] m-[4px]")]
    [InlineData("--padding-a: 7px; --spacing-a: 1px;", "p-a m-a", "p-[7px] m-px")]
    [InlineData("--inset-a: 7px;", "absolute top-a -left-a", "absolute top-[7px] -left-[7px]")]
    [InlineData("--gap-a: 7px;", "gap-a", "gap-[7px]")]
    [InlineData("--gap-a: 7px;", "gap-x-a", "gap-x-[7px]")]
    [InlineData("--space-a: 7px;", "space-x-a", "space-x-[7px]")]
    [InlineData("--space-a: 7px;", "space-y-a", "space-y-[7px]")]
    [InlineData("--flex-basis-a: 70px;", "basis-a", "basis-[70px]")]
    [InlineData("--translate-a: 7px;", "translate-x-a -translate-y-a", "translate-x-[7px] -translate-y-[7px]")]
    [InlineData("--translate-a: 50%;", "-translate-a", "-translate-1/2")]
    [InlineData("--scroll-margin-a: 7px; --scroll-padding-a: 9px;", "scroll-mt-a scroll-p-a", "scroll-mt-[7px] scroll-p-[9px]")]
    [InlineData("--text-indent-a: 7px;", "indent-a", "indent-[7px]")]
    [InlineData("--background-color-panel: #abcdef;", "bg-panel", "bg-[#abcdef]")]
    [InlineData("--background-color-panel: #abcdef;", "bg-panel/50", "bg-[#abcdef]/50")]
    [InlineData("--background-color-panel: #abcdef; --color-panel: red;", "bg-panel text-panel", "bg-[#abcdef] text-[red]")]
    [InlineData("--background-color-a: lime; --color-b: red;", "bg-linear-to-r from-a via-b to-a", "bg-linear-to-r from-[lime] via-[red] to-[lime]")]
    [InlineData("--background-color-a: lime;", "mask-r-from-a mask-r-to-transparent", "mask-r-from-[lime] mask-r-to-transparent")]
    [InlineData("--background-color-red-500: var(--color-blue-500);", "bg-red-500 text-red-500", "bg-[#2b7fff] text-red-500")]
    [InlineData("--background-color-a: currentcolor;", "bg-a", "bg-current")]
    [InlineData("--text-color-a: lime; --color-a: red; --text-a: 30px;", "text-a bg-a", "text-[lime] bg-[red]")]
    [InlineData("--border-color-a: lime;", "border border-a", "border border-[lime]")]
    [InlineData("--border-color-a: lime;", "border-t-a/50", "border-t-[lime]/50")]
    [InlineData("--border-color-a: lime;", "divide-x divide-a", "divide-x divide-[lime]")]
    [InlineData("--border-color-a: lime; --divide-color-a: red;", "divide-x divide-a", "divide-x divide-[red]")]
    [InlineData("--ring-color-a: lime;", "ring ring-a", "ring ring-[lime]")]
    [InlineData("--ring-color-a: lime;", "ring-a/50", "ring-[lime]/50")]
    [InlineData("--ring-color-a: lime;", "inset-ring inset-ring-a", "inset-ring inset-ring-[lime]")]
    [InlineData("--outline-color-a: lime;", "outline outline-a", "outline outline-[lime]")]
    [InlineData("--accent-color-a: lime; --caret-color-a: red;", "accent-a caret-a", "accent-[lime] caret-[red]")]
    [InlineData("--fill-a: lime; --stroke-a: red;", "fill-a stroke-a", "fill-[lime] stroke-[red]")]
    [InlineData("--text-decoration-color-a: lime;", "underline decoration-a", "underline decoration-[lime]")]
    [InlineData("--box-shadow-color-a: lime;", "shadow-md shadow-a/50", "shadow-md shadow-[lime]/50")]
    [InlineData("--box-shadow-color-a: lime;", "inset-shadow-sm inset-shadow-a", "inset-shadow-sm inset-shadow-[lime]")]
    [InlineData("--drop-shadow-color-a: lime;", "drop-shadow-md drop-shadow-a", "drop-shadow-md drop-shadow-[lime]")]
    [InlineData("--text-shadow-color-a: lime;", "text-shadow-md text-shadow-a", "text-shadow-md text-shadow-[lime]")]
    [InlineData("--border-width-thick: 6px; --border-width-2: 5px;", "border-thick", "border-[6px]")]
    [InlineData("--border-width-thick: 6px; --border-width-2: 5px;", "border-t-2", "border-t-[5px]")]
    [InlineData("--border-width-thick: 6px; --border-width-solid: 9px;", "border-thick border-solid", "border-[6px] border-solid")]
    [InlineData("--border-width-red-500: 6px;", "border border-red-500", "border border-red-500")]
    [InlineData("--border-width-a: 6px;", "divide-x-a", "divide-x-[6px]")]
    [InlineData("--border-width-a: 6px; --divide-width-a: 3px;", "divide-y-a", "divide-y-[3px]")]
    [InlineData("--outline-width-a: 6px; --outline-offset-a: 3px;", "outline-a -outline-offset-a", "outline-[6px] -outline-offset-[3px]")]
    [InlineData("--ring-width-a: 6px;", "ring-a", "ring-[6px]")]
    [InlineData("--ring-width-a: 6px;", "inset-ring-a", "inset-ring-[6px]")]
    [InlineData("--stroke-width-a: 6;", "stroke-red-500 stroke-a", "stroke-red-500 stroke-[6]")]
    [InlineData("--text-decoration-thickness-a: 6px; --text-underline-offset-a: 3px;", "underline decoration-a underline-offset-a", "underline decoration-[6px] underline-offset-[3px]")]
    [InlineData("--default-border-width: 3px;", "border", "border-[3px]")]
    [InlineData("--default-border-width: 3px;", "border-t", "border-t-[3px]")]
    [InlineData("--default-border-width: 3px;", "divide-x", "divide-x-[3px]")]
    [InlineData("--default-outline-width: 3px;", "outline outline-red-500", "outline-[3px] outline-red-500")]
    [InlineData("--default-*: initial;", "border outline", "border outline")]
    [InlineData("--brightness-a: 60%; --contrast-a: 1.2;", "brightness-a", "brightness-60")]
    [InlineData("--brightness-a: 60%; --contrast-a: 1.2;", "contrast-a", "contrast-120")]
    [InlineData("--grayscale-a: 60%; --invert-a: 0.2;", "grayscale-a", "grayscale-60")]
    [InlineData("--grayscale-a: 60%; --invert-a: 0.2;", "invert-a", "invert-20")]
    [InlineData("--saturate-a: 60%; --sepia-a: 0.2;", "saturate-a", "saturate-60")]
    [InlineData("--saturate-a: 60%; --sepia-a: 0.2;", "sepia-a", "sepia-20")]
    [InlineData("--hue-rotate-a: 40deg;", "-hue-rotate-a", "-hue-rotate-40")]
    [InlineData("--blur-a: 3px; --backdrop-blur-a: 5px;", "backdrop-blur-a", "backdrop-blur-[5px]")]
    [InlineData("--backdrop-blur-a: 5px;", "blur-a", "")]
    [InlineData("--grid-template-columns-app: 200px 1fr; --grid-template-rows-app: auto 2fr;", "grid grid-cols-app grid-rows-app", "grid grid-cols-[200px_1fr] grid-rows-[auto_2fr]")]
    [InlineData("--grid-template-columns-3: 1fr 2fr;", "grid grid-cols-3", "grid grid-cols-[1fr_2fr]")]
    [InlineData("--grid-auto-columns-a: 50px; --grid-auto-rows-a: 2fr;", "grid auto-cols-a auto-rows-a", "grid auto-cols-[50px] auto-rows-[2fr]")]
    [InlineData("--grid-column-main: 2 / 4; --grid-row-main: span 2;", "col-main row-main", "col-[2/4] row-[span_2]")]
    [InlineData("--grid-column-start-a: 2; --grid-column-end-a: 4; --grid-row-start-a: 3; --grid-row-end-a: 5;", "col-start-a col-end-a row-start-a row-end-a", "col-start-2 col-end-4 row-start-3 row-end-5")]
    [InlineData("--background-image-fade: linear-gradient(red, blue);", "bg-fade", "bg-[linear-gradient(red,blue)]")]
    [InlineData("--background-image-a: linear-gradient(red, blue); --color-a: lime;", "bg-a", "bg-[lime]")]
    [InlineData("--gradient-color-stop-positions-a: 30%;", "bg-linear-to-r from-red-500 from-a to-blue-500", "bg-linear-to-r from-red-500 from-30% to-blue-500")]
    [InlineData("--object-position-a: 10% 20%;", "object-a", "object-[10%_20%]")]
    [InlineData("--transform-origin-a: 10% 20%;", "origin-a rotate-45", "origin-[10%_20%] rotate-45")]
    [InlineData("--perspective-origin-a: 10% 20%;", "perspective-near perspective-origin-a", "perspective-near perspective-origin-[10%_20%]")]
    [InlineData("--cursor-link: pointer;", "cursor-link", "cursor-pointer")]
    [InlineData("--my-cursor: help;", "cursor-(--my-cursor)", "cursor-help")]
    [InlineData("--cursor-a: grab;", "cursor-wait", "cursor-wait")]
    [InlineData("--cursor-a: grab;", "cursor-a", "cursor-grab")]
    [InlineData("--transition-property-size: width, height;", "transition-size", "transition-[width,height]")]
    [InlineData("--transition-duration-slow: 2s; --transition-delay-late: 300ms;", "transition duration-slow delay-late", "transition duration-2000 delay-300")]
    [InlineData("--transition-duration-150: 1s;", "transition duration-150", "transition duration-1000")]
    [InlineData("--padding-a: var(--my-size); --my-size: 5px;", "p-a", "p-[5px]")]
    [InlineData("--padding-a_5: 5px; --width-1_5: 6px;", "p-a.5 w-1.5", "p-[5px] w-[6px]")]
    [InlineData("--padding-*: initial; --margin-a: 5px; --margin-*: initial;", "p-4 m-a", "p-4")]
    [InlineData("--grid-column-start-a: 2; --grid-column-*: initial;", "col-start-a", "col-start-2")]
    [InlineData("--text-color-a: lime; --text-indent-a: 5px; --text-*: initial;", "text-a indent-a", "text-[lime] indent-[5px]")]
    public void Class_Has_The_Value_Of_Its_Variable(string theme, string classes, string same) => Compare(theme, classes, same, true);

    [Theory]
    [InlineData("--opacity-a: red;", "opacity-50 opacity-a", "opacity-100")]
    [InlineData("--padding-a: red;", "p-4 p-a", "p-0")]
    [InlineData("--width-a: -5px;", "w-4 w-a", "w-auto")]
    [InlineData("--background-color-a: 5px;", "bg-a", "bg-transparent")]
    [InlineData("--border-width-a: red;", "border-a", "border-[3px]")]
    [InlineData("--default-border-width: red;", "border", "border-[3px]")]
    [InlineData("--z-index-a: 1.5;", "z-10 z-a", "z-auto")]
    [InlineData("--opacity-a: red;", "bg-red-500/a", "bg-transparent")]
    [InlineData("--cursor-a: 5px;", "cursor-(--cursor-a) cursor-a", "cursor-auto")]
    [InlineData("--grid-column-a: red blue;", "col-2 col-a", "col-auto")]
    public void Wrong_Value_Has_The_Result_Of_Css(string theme, string classes, string same) => Compare(theme, classes, same);

    /// <summary>
    /// The later one in Tailwind's style sheet counts, in whatever order they are written.
    /// </summary>
    [Theory]
    [InlineData("--border-width-a: 6px;", "border-a border-2", "border-[6px]")]
    [InlineData("--border-width-a: 6px;", "border-t-2 border-a", "border-[6px] border-t-2")]
    [InlineData("--border-color-1: lime;", "border-red-500 border border-1", "border border-red-500")]
    [InlineData("--border-color-1: lime;", "border-black border border-1", "border border-black")]
    [InlineData("--padding-a: 7px;", "pl-2 p-a", "p-[7px] pl-2")]
    [InlineData("--padding-a: 7px;", "p-a p-2", "p-[7px]")]
    [InlineData("--opacity-a: 7%;", "opacity-a opacity-50", "opacity-[7%]")]
    public void Order_Is_That_Of_Tailwind(string theme, string classes, string same) => Compare(theme, classes, same, true);

    [Fact]
    public void Theme_Change_Reaches_The_Classes() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border { Opacity = 0.9 };
        Tw.SetClass(border, "opacity-half p-a border-thick");

        try
        {
            Assert.Equal((0.9, default, default), (border.Opacity, border.Padding, border.BorderThickness));

            Tw.SetTheme(Application.Current!, "--opacity-half: 45%; --padding-a: 7px; --border-width-thick: 6px;");
            Assert.Equal((0.45, new Thickness(7), new Thickness(6)), (border.Opacity, border.Padding, border.BorderThickness));

            Tw.SetTheme(Application.Current!, "--opacity-half: 55%;");
            Assert.Equal((0.55, default, default), (border.Opacity, border.Padding, border.BorderThickness));
        }
        finally
        {
            Tw.SetTheme(Application.Current!, null);
        }

        Assert.Equal((0.9, default, default), (border.Opacity, border.Padding, border.BorderThickness));
    });
}
