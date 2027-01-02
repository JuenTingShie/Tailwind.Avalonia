# TwClass

by JuenTingShie

[![NuGet version](https://img.shields.io/nuget/vpre/TwClass)](https://www.nuget.org/packages/TwClass)

An unofficial library of Tailwind CSS utility classes for Avalonia®, applied via `tw:Tw.Class="..."` on any `AvaloniaObject`.

[Live sample](https://tw-class.sating.cc/) · [Changelog](https://github.com/JuenTingShie/TwClass/blob/main/CHANGELOG.md)

## Versions

The major version follows Avalonia.

| TwClass  | Avalonia        | Tailwind CSS | .NET |
| -------- | --------------- | ------------ | ---- |
| 12.0.x   | 12.2.2 or later | v4.3         | 10   |

## Installation

TwClass is on [nuget.org](https://www.nuget.org/packages/TwClass):

```shell
dotnet add package TwClass --version 12.0.0-preview.10
```

The package has the same name as the namespace, `TwClass` without a dot. If you cannot use nuget.org, download the `.nupkg` file from the [GitHub release](https://github.com/JuenTingShie/TwClass/releases) and install it from a [local folder](https://learn.microsoft.com/nuget/hosting-packages/local-feeds).

Up to 12.0.0-preview.5 the library was called Tailwind.Avalonia. The [changelog](https://github.com/JuenTingShie/TwClass/blob/main/CHANGELOG.md) lists what to change when you upgrade. The `Tailwind.Avalonia` package on nuget.org is a different, unrelated project.

The package works in applications published with trimming or NativeAOT, without extra settings.

## Usage

Add the namespace `TwClass` and set `tw:Tw.Class` on any control:

```xml
<Window
    xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:tw="using:TwClass"
    x:Class="MyApp.MainWindow">
    <Border tw:Tw.Class="m-4 p-6 rounded-lg bg-slate-800 shadow-md">
        <StackPanel tw:Tw.Class="flex-col gap-3">
            <TextBlock tw:Tw.Class="text-xl font-bold text-white" Text="Hello" />
            <Button tw:Tw.Class="bg-sky-600 hover:bg-sky-500 text-white" Content="Click me" />
        </StackPanel>
    </Border>
</Window>
```

The order in which you write the classes does not count. When two of them set the same thing, the one that comes later in the style sheet of Tailwind wins, as on the web:

- A class for one side wins over one for several: `pt-2 p-4` and `p-4 pt-2` both have 8 at the top and 16 on the other sides. In the same way, `w-4` wins over `size-6`.
- Classes of the same kind are sorted by number and then by name: `p-4` wins over `p-2`, and `bg-red-500` over `bg-green-600`. Do not use two of them. To override a class, take it out or write `p-2!`.

Classes that are not recognized, or that the control has no matching property for, are ignored and logged as a warning under the `TwClass` log area.

## Theme variables

`tw:Tw.Theme` on the `Application` changes what the classes mean, like [`@theme`](https://tailwindcss.com/docs/theme) in Tailwind and with the same names:

```xml
<Application
    xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:tw="using:TwClass"
    x:Class="MyApp.App">
    <tw:Tw.Theme>
        --breakpoint-3xl: 120rem;
        --spacing: 5px;
        --color-brand: #0af;
    </tw:Tw.Theme>
</Application>
```

| Variable | Classes |
| -------- | ------- |
| `--color-*` | `bg-brand`, `text-brand` and every other class with a color |
| `--breakpoint-*` | `3xl:`, `max-3xl:` and `container` |
| `--container-*` | `@tile:`, `@max-tile:`, `w-tile`, `max-w-tile`, `basis-tile` |
| `--spacing` | every number: `p-4` is 4 times this value, and also `w-10`, `gap-2` and `leading-6` |
| `--spacing-*` | `p-gutter`, `gap-gutter`, `w-gutter` |
| `--radius-*` | `rounded-card`, `rounded-t-card` |
| `--blur-*` | `blur-soft`, `backdrop-blur-soft` |
| `--perspective-*` | `perspective-far` |
| `--aspect-*` | `aspect-photo` |
| `--ease-*` | `ease-fluid` |
| `--text-*` | `text-huge`; with `--text-huge--line-height`, `--text-huge--letter-spacing` and `--text-huge--font-weight` for the rest |
| `--font-*` | `font-display`; with `--font-display--font-feature-settings` and `--font-display--font-variation-settings` |
| `--font-weight-*` | `font-book` |
| `--tracking-*` | `tracking-tightest`, `-tracking-tightest` |
| `--leading-*` | `leading-airy`, `text-sm/airy` |
| `--shadow-*` | `shadow-card` |
| `--inset-shadow-*` | `inset-shadow-well` |
| `--drop-shadow-*` | `drop-shadow-card` |
| `--text-shadow-*` | `text-shadow-glow` |
| `--animate-*` | `animate-wiggle`, with its `@keyframes` in the theme too |
| `--default-ring-width`, `--default-ring-color` | `ring`, and every `ring-*` without a color class |
| `--default-transition-duration`, `--default-transition-timing-function` | `transition` and `transition-*` without `duration-*` or `ease-*` |
| `--default-border-width`, `--default-outline-width` | `border`, `border-t`, `divide-x` and the like, and `outline` |

Tailwind also makes classes from these. Its documentation does not list them:

| Variable | Classes |
| -------- | ------- |
| `--padding-*`, `--margin-*`, `--gap-*`, `--space-*`, `--inset-*`, `--translate-*`, `--scroll-margin-*`, `--scroll-padding-*`, `--text-indent-*` | `p-card`, `mt-card`, `gap-x-card`, `space-y-card`, `top-card`, `translate-x-card`, `scroll-m-card`, `scroll-p-card`, `indent-card` |
| `--width-*`, `--min-width-*`, `--max-width-*`, `--height-*`, `--min-height-*`, `--max-height-*`, `--size-*`, `--flex-basis-*` | `w-side`, `min-w-side`, `max-w-side`, `h-side`, `min-h-side`, `max-h-side`, `size-side`, `basis-side` |
| `--background-color-*`, `--text-color-*`, `--border-color-*`, `--divide-color-*`, `--outline-color-*`, `--ring-color-*`, `--text-decoration-color-*`, `--accent-color-*`, `--caret-color-*`, `--fill-*`, `--stroke-*`, `--box-shadow-color-*`, `--drop-shadow-color-*`, `--text-shadow-color-*` | a color for one kind of class: `--background-color-panel` makes `bg-panel` and no `text-panel` |
| `--border-width-*`, `--divide-width-*`, `--outline-width-*`, `--outline-offset-*`, `--ring-width-*`, `--stroke-width-*`, `--text-decoration-thickness-*`, `--text-underline-offset-*` | `border-thick`, `divide-x-thick`, `outline-thick`, `outline-offset-thick`, `ring-thick`, `stroke-thick`, `decoration-thick`, `underline-offset-thick` |
| `--background-image-*`, `--gradient-color-stop-positions-*` | `bg-fade`, `from-late` |
| `--opacity-*`, `--z-index-*`, `--order-*`, `--line-clamp-*`, `--scale-*`, `--rotate-*`, `--skew-*` | `opacity-half` and `bg-red-500/half`, `z-modal`, `order-late`, `line-clamp-few`, `scale-big`, `rotate-tilt`, `skew-x-tilt` |
| `--brightness-*`, `--contrast-*`, `--grayscale-*`, `--hue-rotate-*`, `--invert-*`, `--saturate-*`, `--sepia-*`, `--backdrop-blur-*` | `brightness-dim` and the like, `backdrop-blur-glass` |
| `--grid-template-columns-*`, `--grid-template-rows-*`, `--grid-auto-columns-*`, `--grid-auto-rows-*`, `--grid-column-*`, `--grid-row-*`, also with `-start` and `-end` | `grid-cols-app`, `grid-rows-app`, `auto-cols-app`, `auto-rows-app`, `col-main`, `row-main`, `col-start-main`, `row-end-main` |
| `--object-position-*`, `--transform-origin-*`, `--perspective-origin-*`, `--cursor-*`, `--transition-property-*`, `--transition-duration-*`, `--transition-delay-*` | `object-face`, `origin-hinge`, `perspective-origin-side`, `cursor-link`, `transition-size`, `duration-slow`, `delay-slow` |

- The variables add to the default theme of Tailwind. `--color-red-500: initial` takes one away, `--color-*: initial` a whole namespace and `--*: initial` everything. The last one with a name counts.
- Lengths are in `px` or `rem`, where 1rem is 16px. `em`, `%`, and units of the window or a container such as `vw` and `cqw` are possible where the class takes them, but `--container-*` in them only makes sizes such as `w-tile` and no `@tile:`, and `--breakpoint-*` does not take them. A radius is one length: `--radius-leaf: 4px 12px` is a mistake here, and so is `--padding-card: 4px 12px`. Colors take what `bg-[...]` takes, and `currentcolor`. `var(--color-brand)` is the value of another variable.
- The letter spacing, weight and line height of a font size only count without a class for them: `text-huge font-normal` has the normal weight in any order. With a line height after a slash, `text-huge/6`, only the size and that line height are set, as in Tailwind.
- A shadow is written as in CSS: `--shadow-card: 0 1px 2px rgb(0 0 0 / 10%), 0 4px 8px red`. `shadow-card/50` and `shadow-card shadow-red-500` change its colors, except those of a layer that is a whole `var(...)`. `--inset-shadow-*` needs the word `inset` in its value, as in Tailwind; without it the shadow is outside. `--drop-shadow-*` takes one shadow, and neither it nor `--text-shadow-*` takes `inset` or a spread. `shadow-none` always removes the shadow, also with `--shadow-none`.
- An animation is written as in CSS: `--animate-wiggle: wiggle 1s ease-in-out infinite;`, and its steps next to it: `@keyframes wiggle { 0%, 100% { transform: rotate(-3deg); } 50% { transform: rotate(3deg); } }`. The steps can set `opacity`, `transform` and `animation-timing-function`; other properties give a warning and are left out. Lengths are in `px`, `rem` or `%` of the element. `spin`, `ping`, `pulse` and `bounce` are always there as names, unless the theme has its own `@keyframes` with the same name.
- A font of the app needs its address: `--font-display: avares://MyApp/Assets/Fonts#Oswald, sans-serif`. Avalonia has no `@font-face`. `font-sans`, `font-serif` and `font-mono` keep the lists of TwClass until the theme changes them. `--default-font-family` is not supported: set `FontFamily` on the `Window`.
- When a color and a font size have the same name, the class is the color, and with a color and a shadow it is the shadow, as in Tailwind. A class with its own meaning, such as `text-center`, keeps it, also with `--text-center`.
- A variable for one kind of class comes before a shared one: with `--padding-card` and `--spacing-card`, `p-card` has the first and `m-card` the second. It also comes before a number of the default classes, so `--opacity-50: 20%` changes `opacity-50`.
- A color from any of these variables takes an opacity, as in `bg-panel/50`. A width, an image or a number does not: `border-thick/50` is ignored, as in Tailwind.
- A name that Tailwind does not know, such as `--my-color`, makes no classes. A class can read it as `bg-(--my-color)`, and so can another variable. Its value can be anything and is only checked where a class uses it.
- Write a comment as `/* ... */` between the variables.
- A mistake gives a warning under the `TwClass` log area. The classes of a variable with a wrong value do what they do in a browser: with `--radius-card: red`, `rounded-card` has no radius. The build [warns](#build-warnings) too.
- `Tw.SetTheme(Application.Current!, "--spacing: 5px;")` replaces the whole theme while the app runs, and `null` goes back to the default theme. Elements that are shown follow at once, others when they are shown again. Call it on the UI thread.
- To share a theme between apps, keep the text in a `const string` of a library: `tw:Tw.Theme="{x:Static brand:BrandTheme.Variables}"`.
- Breakpoints are in the order of their width. Tailwind sorts by the unit first when `px` and `rem` are mixed.

A class can take the value of a variable too, [as in Tailwind](https://tailwindcss.com/docs/adding-custom-styles#using-arbitrary-values):

- `bg-(--color-brand)` is short for `bg-[var(--color-brand)]`. The value can be for something else than its namespace, such as `rounded-(--spacing-gutter)`, and a part of a longer one: `shadow-[0_0_4px_var(--color-brand)]`.
- A variable with a name of your own is for any class that takes its value: `--my-alpha: 71%` for `bg-red-500/(--my-alpha)`, `--my-tilt: 12deg` for `rotate-(--my-tilt)` and `--my-glow: 0 0 16px var(--color-brand)` for `shadow-(--my-glow)`. As in CSS, a length needs a unit, and the opacity of a color is a percentage.
- Where a class has more than one meaning, a type in front decides: `text-(--color-brand)` is the color and `text-(length:--text-lg)` the font size. Without one it is what Tailwind takes: the color for `bg-`, `text-`, `border-`, `outline-`, `ring-`, `decoration-` and `stroke-`, the weight for `font-`, and the whole shadow for `shadow-`.
- All default variables of Tailwind can be read, also `--default-font-family`, which the theme cannot change.
- When the variable does not exist or has the wrong type, the class does what it does in a browser: it still replaces the other classes for the same property, which then has its initial value or, for text, the one of the parent. `bg-(--no)` is transparent and `p-(--no)` is 0. The warning in the log names the class and the reason.

[Calculations](#calculations) can use variables: `rounded-[calc(var(--radius-xl)-1px)]`.

**Not yet:** a value to fall back on (`bg-(--color-brand,red)`).

### Build warnings

The build checks the AXAML files of the project. Each warning has a number, the file and the line:

| Number | Warns about |
| ------ | ----------- |
| `TWCLASS001` | A mistake in `tw:Tw.Theme`, such as a color that does not exist. |
| `TWCLASS002` | A class that cannot use its variable, such as `bg-(--color-brand)` when the theme does not have this variable or its value is of another type. |

- The output of `dotnet build` shows them, and so does the Error List of Visual Studio after a build.
- A theme that is set in C# or comes from `{x:Static}` is only checked while the app runs. When no AXAML file has a theme, the build only checks the types of Tailwind's own variables and does not say that one is missing.
- `<WarningsAsErrors>$(WarningsAsErrors);TWCLASS001;TWCLASS002</WarningsAsErrors>` in the project stops the build instead.

## Editor completion

Extensions for Visual Studio 2026 and Visual Studio Code complete the supported classes in `tw:Tw.Class`, with the Avalonia properties they set and color previews. They also complete the variables in `tw:Tw.Theme` and in classes such as `bg-(--color-brand)`, underline mistakes there and in the variables of classes, and offer the classes that the theme adds, such as `bg-brand`. A theme that is set in C# is not read. They also sort classes in the order of Tailwind, and underline those that have no effect, such as `p-2` in `p-4 p-2`. They work next to the Avalonia extensions. See [editors](https://github.com/JuenTingShie/TwClass/tree/main/editors) to build and install them.

## Utility coverage

Tracks the [Tailwind CSS v4.3](https://tailwindcss.com/docs) documentation's utility sections. ✅ = implemented, ➖ = only a small part is implemented, blank = not implemented. Every implemented utility is built on core Avalonia properties, so desktop, Browser and mobile targets are all supported. The Notes column says how a utility maps to Avalonia and what is missing:

- **Not yet:** Avalonia can do this, at least in part, but the library does not implement it. These can be added later.
- **No equivalent:** Avalonia has nothing that matches, so a class has nothing to map to.
- Not applicable: it belongs to web-only layout.

Lengths, angles and times in brackets need a unit, as in CSS: `w-[120px]`, not `w-[120]`. A length can be 0 without one. Classes that take a number need none, such as `leading-[1.5]`, `z-[5]` and `stroke-[2]`. A class with a wrong value is ignored with a warning in the log.

Lengths in brackets are in `px`, `rem`, `em`, `%`, `in`, `cm`, `mm`, `Q`, `pc` or `pt`, where `1in` is 96px, in [units of the window or a container](#fractions-and-viewport-sizes), such as `vw` and `cqw`, or in [units of the font](#units-of-the-font), such as `ch` and `lh`. They can also be [calculations](#calculations). **Not yet:** `color-mix()`, `currentcolor`, `inherit` and `initial`, and several values for the sides or corners, as in `p-[10px_20px]`.

Tailwind still accepts some names from before v4 so that older pages keep working, such as `shadow`, `rounded`, `blur`, `shadow-inner`, `bg-gradient-to-r`, `flex-grow-0` and `ring-offset-2`. Its documentation lists the new names only, and so does this library: write `shadow-sm`, `rounded-sm`, `blur-sm`, `inset-shadow-sm`, `bg-linear-to-r` and `grow-0`.

The custom-property form (`bg-(--color-brand)`) works for the [theme variables](#theme-variables) with every value that the class takes in brackets. **Not yet:** a variable with only the angle or position of a gradient (`bg-linear-(--my-angle)`) or with a list of colors for one part of a mask (`mask-conic-from-(--my-colors)`), and `from-(length:--spacing)`. **No equivalent:** `origin-(--spacing)` and `perspective-origin-(--spacing)`, which are a length with a percentage.

### Units of the font

These units follow the font of the element, its size and its line height, and change with them:

| Unit  | Size                                                                                                    |
| ----- | ------------------------------------------------------------------------------------------------------- |
| `em`  | The font size                                                                                           |
| `ch`  | The width of a 0, or half the font size in a font without one                                           |
| `ex`  | The height of small letters, or half the font size when the font does not tell                          |
| `cap` | The height of capital letters, or the part of a line above the baseline when the font does not tell     |
| `ic`  | The width of 水, or the font size in a font without it                                                  |
| `lh`  | The line height. Without one, it is the height that the font asks for, which a browser can round to whole pixels |

As in CSS, a font size in these units follows the font of the parent (`text-[2ch]`), and so does a line height in `lh` (`leading-[2lh]`).

**Not yet:** breakpoints in units of the font other than `em` and `rem`, such as `min-[40ch]:`. **No equivalent:** `rch`, `rex`, `rcap`, `ric` and `rlh`, which follow the root of a web page.

### Calculations

`calc()`, `min()`, `max()` and `clamp()` work wherever a class takes a length, an angle, a time or a number, as in `w-[calc(10rem+2px)]`, `text-[clamp(1rem,20px,3rem)]` and `rotate-[calc(1turn/8)]`, and in the values of `Tw.Theme`:

- In a class, the spaces around `+`, `-`, `*` and `/` can be missing, as in Tailwind. In `Tw.Theme`, `+` and `-` need them, as in CSS: `calc(1rem + 2px)`.
- `--spacing(4)` is four times the variable `--spacing`: `py-[calc(--spacing(4)-1px)]`.
- As in a browser, a result that is out of range counts as the nearest value: `p-[calc(1px-5px)]` is 0. Where only whole numbers fit, the result is rounded: `z-[calc(5/2)]` is 3.
- A calculation that is wrong in CSS, such as `w-[calc(1rem+2)]`, is ignored with a warning in the log.

A calculation can mix a percentage with other units: `w-[calc(100%-2rem)]`, `w-[min(100%,20rem)]`, `left-[calc(50%-1px)]`. It is done again when the layout changes, and the percentage is a part of [the same size as without a calculation](#fractions-and-viewport-sizes). This works for sizes, padding, margin, offsets, `translate-*`, `basis-*` and `flex-*`, the tracks of a `Grid`, `rounded-*`, `indent-*`, font sizes and line heights.

**Not yet:** a percentage with other units in any other class, such as `bg-position-[calc(50%+4px)]`, `origin-[calc(50%+4px)]` and `transform-[translate(calc(50%+4px))]`, and other functions, such as `round()`, `abs()`, `mod()` and `sin()`.

### Layout

| Utility                     | Implemented | Notes                                                                                                                                                                                                                                                                                               |
| --------------------------- | :---------: | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| aspect-ratio                |     ✅      | `aspect-square`, `aspect-video`, `aspect-auto`, `aspect-3/2`, `aspect-8.5/11`, `aspect-[4/3]` and `aspect-[1.5]`. The height follows the width, or the width follows a height that is set. Content that is too high does not make the element higher, unlike in CSS                                                  |
| columns                     |             | **No equivalent:** no CSS multi-column layout                                                                                                                                                                                                                                                       |
| break-after                 |             | **No equivalent:** no fragmentation                                                                                                                                                                                                                                                                 |
| break-before                |             | **No equivalent:** no fragmentation                                                                                                                                                                                                                                                                 |
| break-inside                |             | **No equivalent:** no fragmentation                                                                                                                                                                                                                                                                 |
| box-decoration-break        |             | **No equivalent:** no fragmentation                                                                                                                                                                                                                                                                 |
| box-sizing                  |             | Not applicable: Avalonia's layout model has no box-sizing switch                                                                                                                                                                                                                                    |
| display                     |     ✅      | `block` and `hidden` only (IsVisible). **No equivalent:** `flex`, `grid`, `inline` and other layout modes; choose a panel instead                                                                                                                                                                   |
| float                       |             | **No equivalent**                                                                                                                                                                                                                                                                                   |
| clear                       |             | **No equivalent**                                                                                                                                                                                                                                                                                   |
| isolation                   |             | Not applicable: no stacking contexts beyond ZIndex                                                                                                                                                                                                                                                  |
| object-fit                  |     ✅      | Image.Stretch                                                                                                                                                                                                                                                                                       |
| object-position             |     ✅      | Image only; the crop window moves, a fitted bitmap uses H/V alignment (% snaps to 0/50/100%). A length (`object-[10px_20px]`) counts from the left and top, or from the sides it names (`object-[right_10px_top_20px]`)                                                                             |
| overflow                    |     ✅      | ClipToBounds and ScrollViewer scroll bars (`overflow-auto`, `overflow-x-auto`); `overflow-hidden` only clips. **No equivalent:** `overflow-x-visible`, `overflow-y-visible`                                                                                                                         |
| overscroll-behavior         |     ✅      | ScrollViewer.IsScrollChainingEnabled. **No equivalent:** a single axis (`overscroll-x-*`, `overscroll-y-*`)                                                                                                                                                                                         |
| position                    |     ➖      | `absolute` in a Canvas, Panel or Grid; `static` undoes it. The parent does not need `relative`, but `absolute` always belongs to the direct parent. In a Grid it covers all cells, or the ones the element is placed in. In a Panel or Grid the element still counts for the size of the parent. `absolute` has no effect in a StackPanel, FlexPanel or other panel. `sticky` with `top-*`, `right-*`, `bottom-*` or `left-*` [stays in sight in a ScrollViewer](#sticky). **No equivalent:** `relative`, `fixed` |
| top / right / bottom / left |     ✅      | Children of a Canvas, and of a Panel or Grid with `absolute`, and elements with `sticky`; also `inset-*`, `inset-x-*`, `inset-y-*`, `auto`, and the logical sides `inset-s-*`, `inset-e-*`, `inset-bs-*`, `inset-be-*`, which follow FlowDirection. Fractions, `full` and percentages (`left-1/2`, `top-[10%]`) are [part of the parent](#fractions-and-viewport-sizes). In a Panel or Grid the offset is added to the `Margin`, and two opposite sides stretch the element |
| visibility                  |     ✅      | `invisible` = Opacity 0 + IsHitTestVisible false (keeps layout); `visible` undoes it. `collapse` does the same as `invisible`, as CSS does for everything but table rows and columns                                                                                                                |
| z-index                     |     ✅      | `z-<n>`, `-z-<n>`, `z-[<n>]`, `-z-[<n>]`, `z-auto`                                                                                                                                                                                                                                                  |

### Flexbox & Grid

| Utility               | Implemented | Notes                                                                                                                                                                                                                                                     |
| --------------------- | :---------: | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| flex-basis            |     ✅      | FlexPanel children (Flex.Basis); a percentage needs a bounded main axis                                                                                                                                                                                   |
| flex-direction        |     ✅      | StackPanel / WrapPanel orientation; FlexPanel also supports the -reverse forms                                                                                                                                                                            |
| flex-wrap             |     ✅      | FlexPanel only (WrapPanel always wraps); an exactly full line also wraps                                                                                                                                                                                  |
| flex                  |     ✅      | FlexPanel children; `flex-<n>` needs a bounded main axis                                                                                                                                                                                                  |
| flex-grow             |     ✅      | FlexPanel children (Flex.Grow)                                                                                                                                                                                                                            |
| flex-shrink           |     ✅      | FlexPanel children (Flex.Shrink)                                                                                                                                                                                                                          |
| order                 |     ✅      | FlexPanel children (Flex.Order); in a Grid the order in which [children without a cell](#children-without-a-cell) are placed                                                                                                                              |
| grid-template-columns |     ✅      | `grid-cols-<n>`, `grid-cols-none`, `grid-cols-[200px_1fr]` with lengths, percentages, `fr`, `auto`, `max-content`, `fit-content()`, `minmax()` and `repeat()`. See [below](#grid-tracks-and-lines). **No equivalent:** `min-content`, `grid-cols-subgrid` |
| grid-column           |     ✅      | `col-span-<n>`, `col-span-full`, `col-<n>`, `col-auto`, `col-start-<n>`, `col-end-<n>`, `col-start-auto`, `col-end-auto`, negative lines (`-col-end-1`) and arbitrary values (`col-[1/3]`, `col-[span_2/-1]`). See [below](#grid-tracks-and-lines)        |
| grid-template-rows    |     ✅      | Same values as grid-template-columns. **No equivalent:** `min-content`, `grid-rows-subgrid`                                                                                                                                                               |
| grid-row              |     ✅      | Same values as grid-column                                                                                                                                                                                                                                |
| grid-auto-flow        |     ✅      | `grid-flow-row`, `grid-flow-col`, `grid-flow-dense`, `grid-flow-row-dense`, `grid-flow-col-dense`. See [below](#children-without-a-cell)                                                                                                                  |
| grid-auto-columns     |     ✅      | `auto-cols-auto`, `auto-cols-max`, `auto-cols-fr`, `auto-cols-<number>` and `auto-cols-[...]` with the values of grid-template-columns but `repeat()`. **No equivalent:** `auto-cols-min`                                                                 |
| grid-auto-rows        |     ✅      | `auto-rows-auto`, `auto-rows-min`, `auto-rows-max`, `auto-rows-fr`, `auto-rows-<number>` and `auto-rows-[...]`, as for the columns                                                                                                                        |
| gap                   |     ✅      | StackPanel, WrapPanel, Grid and FlexPanel spacing                                                                                                                                                                                                         |
| justify-content       |     ➖      | FlexPanel; WrapPanel (ItemsAlignment) with `justify-start` / `center` / `end` / `between`. **No equivalent:** `justify-around` and `justify-evenly` on WrapPanel, `justify-baseline`, `-safe` values                                                      |
| justify-items         |     ✅      | Grid: the HorizontalAlignment of every child that sets none itself. **No equivalent:** `-safe` values                                                                                                                                                     |
| justify-self          |     ✅      | HorizontalAlignment; no effect inside a FlexPanel, as in CSS. `justify-self-auto` takes an earlier class back. **No equivalent:** `-safe` values                                                                                                          |
| align-content         |     ➖      | FlexPanel only. **No equivalent:** `content-baseline`                                                                                                                                                                                                     |
| align-items           |     ✅      | FlexPanel; on a Grid, StackPanel and WrapPanel the alignment of every child that sets none itself. **No equivalent:** `items-baseline`, `items-baseline-last`, `-safe` values                                                                             |
| align-self            |     ✅      | VerticalAlignment; Flex.AlignSelf inside a FlexPanel. `self-auto` takes an earlier class back. **No equivalent:** `self-baseline`, `self-baseline-last`, `-safe` values                                                                                   |
| place-content         |     ➖      | FlexPanel only. **No equivalent:** `place-content-baseline`, `-safe` values                                                                                                                                                                               |
| place-items           |     ✅      | Both axes on a Grid; on a StackPanel, WrapPanel and FlexPanel the same as `items-*`, as in a CSS flex container. **No equivalent:** `place-items-baseline`, `-safe` values                                                                                |
| place-self            |     ✅      | Both alignment properties; Flex.AlignSelf inside a FlexPanel. `place-self-auto` takes an earlier class back. **No equivalent:** `-safe` values                                                                                                            |

#### Grid tracks and lines

- Lines count as in CSS: `col-start-1` is the left edge of the first column and `-col-end-1` the right edge of the last. A line before the first one counts as the first.
- `col-start-*` and `col-end-*` win over `col-<n>` and `col-span-*` in any order, as in Tailwind.
- A class without a start line, such as `col-span-2`, leaves a `Grid.Column` that you set alone.
- A percentage is part of the space the grid can take up. While that is unlimited, the track is as large as its content.
- An `fr` track can become smaller than its content; `minmax(80px,1fr)` prevents that. An `auto` track does not grow into space that is left over.
- A `minmax(100px,300px)` track grows before any `fr` track gets space, as in CSS. Several of them with different minimums share the space differently, and in a grid that is not stretched they are only as large as their content.

#### Children without a cell

In a `Grid` with one of the classes `grid-cols-*`, `grid-rows-*`, `grid-flow-*`, `auto-cols-*` or `auto-rows-*`, children go into the next free cell, as in CSS. Rows, or columns with `grid-flow-col`, are added when they run out:

```xml
<Grid tw:Tw.Class="grid-cols-3 gap-4">
    <Button Content="1" />
    <Button Content="2" />
    <Button Content="3" />
    <Button Content="4" /> <!-- first column of the second row -->
</Grid>
```

- `Grid.Column` and `Grid.Row` that you set, bind or style always win, one by one: with only `Grid.Column="1"` the row is still found automatically. So do `col-*` and `row-*`.
- To put children on top of each other, give each of them the same column and row (`col-1 row-1`), or use `absolute`.
- Children that are not visible, `absolute` or `sr-only` take no cell.
- Added tracks are as large as their content, and do not grow into space that is left over. A single row or column fills the `Grid`, as without classes; `auto-rows-max` prevents that.
- A `col-start-*` or `col-span-*` past the last column adds columns, as in CSS. A `Grid.ColumnSpan` that you set still ends at the last one.
- The added tracks are in `RowDefinitions` and `ColumnDefinitions` while they are needed. Your own definitions stay in front of them.
- Every child that is added to a `Grid` on the screen places all of them again. That takes about half a second for 1000 children one by one.

#### Sticky

`sticky` keeps an element in sight while the `ScrollViewer` around it scrolls, as in CSS:

```xml
<ScrollViewer>
    <StackPanel>
        <StackPanel>
            <TextBlock Text="A" tw:Tw.Class="sticky top-0 bg-white" />
            <TextBlock Text="Ada" />
            <TextBlock Text="Amir" />
        </StackPanel>
        <!-- The next group pushes the first heading out. -->
    </StackPanel>
</ScrollViewer>
```

- It needs an offset for the side where it stops: `top-*`, `right-*`, `bottom-*` or `left-*`.
- It never leaves its direct parent. In a `Grid` it never leaves its cell, so a `sticky` element that is as high as its row does not move.
- The visible area of the `ScrollViewer` does not include its `Padding`.
- It gets `ZIndex` 1, so that the elements after it do not cover it. A `z-*` class or a `ZIndex` that you set wins.
- It has no effect in a `Canvas`, or when it is the `Content` of the `ScrollViewer` itself.

### Spacing

| Utility       | Implemented | Notes                                                                                                                                                                                                     |
| ------------- | :---------: | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| padding       |     ✅      | Any multiple of 0.25 on the 4px spacing scale and arbitrary lengths; percentages (`p-[10%]`) are [part of the width in the parent](#fractions-and-viewport-sizes), also for the top and bottom, as in CSS |
| margin        |     ✅      | Same values as padding, also negative, and `auto` (`mx-auto`, `ml-auto`), which sets the [alignment](#auto-margins)                                                                                       |
| space-between |     ✅      | `space-x-*` / `space-y-*` set panel spacing like `gap-*`; negative values (`-space-x-2`) make the children overlap. **No equivalent:** `space-x-reverse`, `space-y-reverse`                               |

#### Auto margins

Avalonia has no automatic margins, so these classes set the alignment and a margin of 0 on that side.

- `mx-auto` centers an element that has a width, a maximum width or `w-fit`. Without one the element fills its parent, as a block does in CSS. A `Button`, a `ComboBox` and a child of a `Grid` or `FlexPanel` are centered at the size of their content.
- `ml-auto` pushes the element to the right and `mt-auto` to the bottom. `ms-auto` and `me-auto` follow FlowDirection.
- They win over `self-*`, `justify-self-*` and the alignment of the `FlexPanel`. They have no effect in a `Canvas`.

#### Right-to-left layouts

Avalonia draws an element with `FlowDirection="RightToLeft"` mirrored. The classes make up for that, so they look as in CSS:

- `pl-*`, `ml-*`, `border-l-*`, `rounded-l-*`, `rounded-tl-*`, `left-*` and their counterparts stay on the left or right of the screen. The property they set is the other one then: `pl-4` sets the right side of `Padding`.
- `ps-*`, `ms-*`, `border-s-*`, `rounded-s-*`, `inset-s-*` and their counterparts follow the direction of the element.

- Everything else looks the same in both directions: transforms (`translate-x-*`, `rotate-*`, `skew-*`, `origin-left`), `animate-spin`, gradients (`bg-linear-to-r`), background images and their position (`bg-left`), masks, shadows and `object-left`. Use `rtl:` to change one: `rtl:-translate-x-4`. The property can have another value than the class then: `translate-x-4` moves by -16 in a mirrored parent.

**Limitation:** Avalonia leaves a gap at the edge of a mirrored element when an inset shadow is moved sideways by more than its blur. `inset-shadow-[20px_0_0_red]` is not visible there at all.

### Sizing

| Utility         | Implemented | Notes                                                                                                                                                                                                                                                                                                                     |
| --------------- | :---------: | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| width           |     ✅      | Numeric scale, named sizes (`w-md`), arbitrary lengths, `auto`, `full`, fractions and percentages (`w-1/2`, `w-[50%]`), viewport sizes (`w-screen`, `w-dvw`, `w-[50vw]`), container units (`w-[50cqw]`). See [below](#fractions-and-viewport-sizes). `w-fit` is as wide as the content. **No equivalent:** `w-min`, `w-max`                              |
| min-width       |     ✅      | Same values as width, `min-w-auto` is 0. **No equivalent:** `min-w-min`, `min-w-max`, `min-w-fit`                                                                                                                                                                                                                         |
| max-width       |     ✅      | Same values as width, with `none` instead of `auto`. `container` fills the parent up to the largest breakpoint (640, 768, 1024, 1280 or 1536px) that fits in the window. **No equivalent:** `max-w-min`, `max-w-max`, `max-w-fit`                                                                                         |
| height          |     ✅      | Numeric scale, arbitrary lengths, `auto`, `full`, fractions and percentages (`h-1/2`, `h-[50%]`), viewport sizes (`h-screen`, `h-dvh`, `h-[50vh]`). See [below](#fractions-and-viewport-sizes). `h-fit`, `h-min` and `h-max` are as high as the content, `h-lh` as a line of text (LineHeight, or what the font asks for) |
| min-height      |     ✅      | Same values as height, `min-h-auto` is 0. **No equivalent:** `min-h-min`, `min-h-max`, `min-h-fit`                                                                                                                                                                                                                        |
| max-height      |     ✅      | Same values as height, with `none` instead of `auto`. **No equivalent:** `max-h-min`, `max-h-max`, `max-h-fit`                                                                                                                                                                                                            |
| size            |     ✅      | Same values as height; the viewport sizes are `size-dvw`, `size-dvh` and so on, without `size-screen` and `size-lh`. `size-fit` is as large as the content. **No equivalent:** `size-min`, `size-max`                                                                                                                     |
| inline-size     |     ✅      | Same values as width                                                                                                                                                                                                                                                                                                      |
| min-inline-size |     ✅      | Same values as min-width                                                                                                                                                                                                                                                                                                  |
| max-inline-size |     ✅      | Same values as max-width                                                                                                                                                                                                                                                                                                  |
| block-size      |     ✅      | Same values as height                                                                                                                                                                                                                                                                                                     |
| min-block-size  |     ✅      | Same values as min-height                                                                                                                                                                                                                                                                                                 |
| max-block-size  |     ✅      | Same values as max-height                                                                                                                                                                                                                                                                                                 |

#### Fractions and viewport sizes

Both follow the layout: they are looked up again after every change of the window, the parent or the element.

- A fraction is part of the space that the parent offers the element, without padding and border. In a `Grid` that is the cell, in a `DockPanel` what earlier children left over. A parent that is only as large as its content, such as one with `HorizontalAlignment="Left"`, counts with the space it could take up.
- In a `FlexPanel` it is part of the panel, along the direction of the panel before items grow or shrink. An item with such a size keeps it, as one with `w-80` does: it does not grow, and in a row that is too long it does not shrink as in CSS. A percentage inside an item that has no size of its own and shrinks can come out smaller than in CSS.
- When that space is unlimited, such as the height inside a vertical `StackPanel` in a `ScrollViewer`, or an `Auto` track of a `Grid`, the class has no effect until there is a limit, like a percentage of an automatic height in CSS.
- A percentage of a padding or margin is part of the same space. Without a limit it is 0.
- For `left-1/2` and the other offsets it is the size of the `Canvas`, of the `Panel` or `Grid` around an `absolute` element, or of the visible area of the `ScrollViewer` around a `sticky` one, for `translate-x-1/2` the size of the element. `left-1/2 top-1/2 -translate-1/2` centers an element in a `Canvas`.
- Sizes are rounded down to whole device pixels, so that three times `w-1/3` fits in a row.
- Lengths in every class can be a part of the window or of a container: `w-[50vw]`, `p-[2vw]`, `text-[clamp(1rem,5vw,3rem)]`. Such a class has no effect before the element is in a window, and a change of the window does not start a transition.
- `w-[50cqw]` is part of the width of the nearest `@container`, and `h-[50cqh]` of the height of the nearest `@container-size`. `cqi` and `cqb` are the same, and `cqmin` and `cqmax` are part of the smaller and the larger of both. Without a container they are part of the window.
- The viewport is the window, also inside a popup. `vw` and `vi` are part of its width, `vh` and `vb` of its height, `vmin` and `vmax` of the smaller and the larger of both. The large, small and dynamic viewports (`lvw`, `svw`, `dvw`) are the same in Avalonia.

### Typography

| Utility                   | Implemented | Notes                                                                                                                                                                                       |
| ------------------------- | :---------: | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| font-family               |     ✅      | `font-sans` / `font-serif` / `font-mono` fallback stacks; `font-sans` starts with Inter, also the one of `WithInterFont()`. In the browser Avalonia cannot use installed fonts, so `font-serif` finds no serif font there unless the application maps `serif` to one of its own in `FontManagerOptions.FontFamilyMappings`. `font-[<value>]` takes font names (`font-[Open_Sans,serif]`), also of a font in the application (`font-[avares://MyApp/Assets/Fonts#Nunito]`)                                                                                                     |
| font-size                 |     ✅      | Scale (with each size's v4 line height) and arbitrary lengths; `text-[120%]` is a part of the font size of the parent; `text-<size>/<line-height>` sets both. 0 becomes 0.001px                           |
| font-smoothing            |     ✅      | `antialiased` and `subpixel-antialiased`, for the element and the text inside it. Avalonia still uses grayscale where subpixels are not possible, such as inside an effect                  |
| font-style                |     ✅      | All platforms                                                                                                                                                                               |
| font-weight               |     ✅      | Named weights and `font-[<1-1000>]`                                                                                                                                                         |
| font-stretch              |     ✅      | Named widths and percentages (`font-stretch-90%`, `font-stretch-[66.66%]`). A variable font with a width axis shows the exact percentage, every other font the next width it has. `FontVariations` in AXAML win |
| font-variant-numeric      |     ✅      | All platforms; visible only if the font provides the OpenType feature                                                                                                                       |
| font-feature-settings     |     ✅      | `font-features-['smcp','liga'_0]`; visible only if the font provides the feature                                                                                                            |
| letter-spacing            |     ✅      | `tracking-<name>` and `tracking-[<value>]`, also negative (`-tracking-[2px]`)                                                                                              |
| line-clamp                |     ✅      | `line-clamp-<n>`, `line-clamp-[<n>]`, `line-clamp-none`                                                                                                                                     |
| line-height               |     ✅      | `leading-<n>` (spacing scale), `leading-none`, `leading-tight` / `snug` / `normal` / `relaxed` / `loose`, `leading-[<value>]` with a length (`[18px]`) or a multiple of the font size (`[1.5]`, `[1.2em]`, `[150%]`). 0 becomes 0.001px                          |
| list-style-image          |             | **No equivalent:** no list markers                                                                                                                                                          |
| list-style-position       |             | **No equivalent:** no list markers                                                                                                                                                          |
| list-style-type           |             | **No equivalent:** no list markers                                                                                                                                                          |
| text-align                |     ✅      | All platforms                                                                                                                                                                               |
| color                     |     ✅      | Palette and arbitrary colors with an optional `/<opacity>`. `text-inherit` and `text-current` both take the [color of the parent](#current-and-inherited-colors), as in CSS                                                                                     |
| text-decoration-line      |     ✅      | All platforms                                                                                                                                                                               |
| text-decoration-color     |     ✅      | Palette and arbitrary colors with an optional `/<opacity>`. `decoration-current`; `decoration-inherit` on a Run takes the `decoration-*` color of the text around it                                                                         |
| text-decoration-style     |     ✅      | `decoration-solid` / `double` / `dotted` / `dashed` / `wavy`. A translucent color looks stronger on a wavy line                                                                             |
| text-decoration-thickness |     ✅      | `decoration-<number>`, `decoration-[<px>]`, `decoration-auto`, `decoration-from-font`                                                                                                       |
| text-underline-offset     |     ✅      | `underline-offset-<number>`, `underline-offset-[<px>]`, `underline-offset-auto`; also negative (`-underline-offset-2`). For a Run, set `overflow-visible` on the TextBlock around it, which cuts off a line outside its bounds |
| text-transform            |     ✅      | `uppercase`, `lowercase`, `capitalize`, `normal-case`, on a TextBlock, a `Run` or an element around it. They change what is shown, not `Text`. As in a browser, a Button, TextBox or ComboBox needs a class of its own. Text typed into a TextBox stays as it is, and so does the `Text` of a SelectableTextBlock; put that into a `Run`       |
| text-overflow             |     ✅      | All platforms                                                                                                                                                                               |
| text-wrap                 |     ✅      | `text-wrap` / `text-nowrap`. **No equivalent:** `text-balance`, `text-pretty`                                                                                                               |
| text-indent               |     ✅      | `indent-<n>`, `indent-px`, `indent-[<value>]`, also negative (`-indent-4`), on a TextBlock or an element around it. As in a browser, a Button, TextBox or ComboBox needs a class of its own. A TextBlock clips its text, so a negative indent needs padding (`pl-4 -indent-4`). An underline also goes under the indent. No effect on a TextBox or SelectableTextBlock |
| tab-size                  |     ✅      | `tab-<number>` and `tab-[<value>]`, on a TextBlock or an element around it. Avalonia has no tab stops: every tab is as wide as that many spaces, and 4 spaces without a class. No effect on a TextBox or SelectableTextBlock |
| vertical-align            |     ✅      | On a Run or InlineUIContainer only. `align-super` / `sub` equal `align-top` / `bottom`; `align-middle` is the middle of the line. **No equivalent:** `align-[<value>]`, a TextBlock or Span |
| white-space               |     ✅      | `whitespace-normal` / `nowrap` / `pre` / `pre-wrap` / `pre-line`. Avalonia always keeps spaces and newlines, also for the first two; only `whitespace-pre-line` collapses spaces. It changes what is shown, not `Text`. A SelectableTextBlock needs its text in a `Run` for that. **No equivalent:** `whitespace-break-spaces` |
| word-break                |     ✅      | `break-normal`, `break-all`, `break-keep`, on a TextBlock or an element around it. On a TextBlock they also turn wrapping on. With `break-keep`, a word that is too long for the line still breaks; add `wrap-normal` to let it overflow. No effect on a TextBox or SelectableTextBlock |
| overflow-wrap             |     ✅      | `wrap-break-word`, `wrap-anywhere` (the same here), `wrap-normal`. These also turn wrapping on. With `wrap-normal`, Avalonia still breaks a too-long last word                              |
| hyphens                   |             | **No equivalent**                                                                                                                                                                           |
| content                   |             | Not applicable: no generated content                                                                                                                                                        |

#### Current and inherited colors

- `current` is the text color of the element: the `text-*` color in the class list, otherwise the `Foreground` it has or inherits. It takes an opacity (`bg-current/20`) and follows the text color when that changes, for example in a hovered button.
- `inherit` is the color of the parent and follows it too. Parents that have no such property, such as a `StackPanel` for a border color, are passed over.
- `bg-inherit` takes a plain color only. When the parent has none, or a gradient or image, the background is transparent, as in CSS.
- For shadows, rings, outlines and text decorations the parent needs a color class (`ring-red-500`). Without one the default color applies.

### Backgrounds

| Utility               | Implemented | Notes                                                                                                                                                                                                                                                                                               |
| --------------------- | :---------: | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| background-attachment |             | **No equivalent**                                                                                                                                                                                                                                                                                   |
| background-clip       |     ✅      | `bg-clip-border` and `bg-clip-padding` via BackgroundSizing; without a class Avalonia stops in the middle of the border. `bg-clip-text` needs `text-transparent` and paints the text with the background; a gradient spans each line of text, not the element. `bg-clip-content` leaves out the border and the padding |
| background-color      |     ✅      | Palette and arbitrary colors with an optional `/<opacity>`. [`bg-current`, `bg-inherit`](#current-and-inherited-colors)                                                                                                                                                                             |
| background-image      |     ✅      | Gradients: `bg-linear-*`, `bg-radial`, `bg-conic` with `from-` / `via-` / `to-` and a color, `current`, `inherit` or `10%`; [custom gradients and interpolation modes](#gradients). Images: `bg-[url(avares://...)]`, not remote URLs. A `bg-<color>` shows through the transparent parts. `via-none` takes the middle color away. `bg-none` |
| background-origin     |     ✅      | `bg-origin-border`, `bg-origin-padding`, `bg-origin-content`, for images and gradients. Without a class it is the area that has a background, which ends in the middle of the border                                                                                                                |
| background-position   |     ✅      | The nine positions and `bg-position-[<value>]` with lengths, percentages or sides (`right_10px_bottom_20px`); also for gradients with a `bg-size-*`                                                                                                                                                 |
| background-repeat     |     ✅      | `bg-repeat`, `bg-repeat-x`, `bg-repeat-y`, `bg-repeat-round`, `bg-repeat-space`, `bg-no-repeat`                                                                                                                                                                                                     |
| background-size       |     ✅      | `bg-cover` / `bg-contain` / `bg-auto` and `bg-size-[<value>]`, also for gradients. As in CSS, `bg-contain` repeats the image without `bg-no-repeat`                                                                                                                                                 |

#### Gradients

- Every shape takes an interpolation mode: `bg-linear-to-r/oklch`, `bg-radial/srgb`, `bg-conic/longer`, `bg-linear-to-r/[in_hsl_longer_hue]`. Without one the colors are mixed in Oklab, as in Tailwind. Avalonia only mixes in sRGB, so the brush gets extra stops in between.
- The brackets take what CSS allows in a gradient, with `_` for a space: `bg-linear-[25deg,red_5%,teal]`, `bg-radial-[circle_at_center]`, `bg-conic-[from_45deg,red,teal]`, `bg-[linear-gradient(90deg,red_20px,teal)]`. These are mixed in sRGB unless they say `in oklab` or have an `oklch()` color, also as in CSS.
- Several gradients or images in one pair of brackets, with commas between them, are drawn on top of each other. A `bg-<color>` is behind all of them.
- `bg-[repeating-linear-gradient(45deg,red_0_10px,teal_10px_20px)]` repeats its colors, and so do `repeating-radial-gradient()` and `repeating-conic-gradient()`.

### Borders

| Utility        | Implemented | Notes                                                                                                                                                                                                                                                                             |
| -------------- | :---------: | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| border-radius  |     ✅      | All, sides and corners, also the logical ones (`rounded-s-*`, `rounded-ss-*`), which follow the flow direction. A percentage (`rounded-[25%]`) is a part of the shorter side, because corners are always round; in CSS it is a part of the width and of the height                |
| border-width   |     ✅      | All platforms                                                                                                                                                                                                                                                                     |
| border-color   |     ✅      | Whole border, or single sides (`border-t-<color>`, `border-x-<color>`, `border-s-<color>`); [`border-current`, `border-inherit`](#current-and-inherited-colors). A side without a color class keeps the `BorderBrush` of the element, or takes the text color                     |
| border-style   |     ✅      | `border-solid`, `border-dashed`, `border-dotted`, `border-double`, `border-none`, `border-hidden`. They replace the `BorderBrush`, so one that is set after the classes takes the style away. The background shows halfway into the gaps; `bg-clip-border` makes it fill them     |
| outline-width  |     ✅      | `outline`, `outline-<number>`, `outline-[<px>]`. Drawn in the AdornerLayer of the window, so an outline is above every neighbor and is not animated by `transition-*`                                                                                                             |
| outline-color  |     ✅      | `outline-<color>`, `outline-current`, `outline-inherit`; default color currentColor                                                                                                                                                                                               |
| outline-style  |     ✅      | `outline-solid`, `outline-dashed`, `outline-dotted`, `outline-double`, `outline-none`, `outline-hidden`. An outline width or style replaces the FocusAdorner of the theme                                                                                                         |
| outline-offset |     ✅      | `outline-offset-<number>`, `-outline-offset-<number>`, `outline-offset-[<px>]`                                                                                                                                                                                                    |
| divide-width   |     ✅      | `divide-x`, `divide-y-<number>`, `divide-x-[<px>]`, `divide-x-reverse`. Sets the border of every child of a panel, or item of an `ItemsControl`, but the last. The child needs a border, so put a `TextBlock` or a panel in a `Border`. A `BorderThickness` set on the child wins |
| divide-color   |     ✅      | `divide-<color>`, `divide-current`; default color currentColor. `divide-inherit` takes the border color of the list, or of the border around the panel. A `BorderBrush` set on the child wins                                                                                     |
| divide-style   |     ✅      | `divide-solid`, `divide-dashed`, `divide-dotted`, `divide-double`, `divide-none`. A `BorderBrush` set on the child wins                                                                                                                                                           |

### Effects

| Utility               | Implemented | Notes                                                                                                                                                                                                                                                                                                                                                     |
| --------------------- | :---------: | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| box-shadow            |     ✅      | `shadow-2xs` to `shadow-2xl` and `shadow-none`, as soft and as far offset as in CSS on every screen density; `shadow-<color>`, `shadow-current`, `shadow-inherit`, `shadow-lg/<opacity>`. `shadow-[<value>]` takes shadows as in CSS (`shadow-[0_4px_6px_red]`). A `Button`, `TextBox`, `ListBoxItem` and other controls that the theme draws with a `PART_ContentPresenter` or `PART_BorderElement` show it too; `overflow-hidden` on them cuts it off. Avalonia draws no shadow on a Border whose sides have different widths (`border-t-2`) or with `bg-clip-border` or `bg-clip-padding` |
| inset-shadow          |     ✅      | `inset-shadow-2xs` to `inset-shadow-sm` and `inset-shadow-none`; `inset-shadow-<color>`, `inset-shadow-current`, `inset-shadow-inherit`, `inset-shadow-sm/<opacity>`, `inset-shadow-[<value>]`                                                                                                                                                            |
| ring                  |     ✅      | `ring-<number>`, `ring-[<px>]`, `ring-<color>`, `ring-current`, `ring-inherit`; default color currentColor (v4). On the same controls as box-shadow, and not on a Border with `border-t-2` or `bg-clip-padding` either                                                                                                                                    |
| inset-ring            |     ✅      | `inset-ring-<number>`, `inset-ring-[<px>]`, `inset-ring-<color>`, `inset-ring-current`, `inset-ring-inherit`. Not on a Border with `border-t-2` or `bg-clip-padding`, like every shadow and ring                                                                                                                                                          |
| text-shadow           |     ✅      | TextBlock only; `text-shadow-2xs` to `text-shadow-lg` and `text-shadow-none`, `text-shadow-<color>`, `text-shadow-current`, `text-shadow-inherit`, `text-shadow-lg/<opacity>`, `text-shadow-[<value>]`. A DropShadowEffect, so several layers become one shadow, a background gets the shadow too, and it replaces `blur-*` and `drop-shadow-*`. |
| opacity               |     ✅      | `opacity-<0-100>`, also in quarter steps such as `opacity-2.5`, and `opacity-[<fraction or %>]`                                                                                                                                                                                                                                                           |
| mix-blend-mode        |     ✅      | Image only, via Image.BlendMode. **No equivalent:** other controls, `mix-blend-plus-darker`                                                                                                                                                                                                                                                               |
| background-blend-mode |     ✅      | `bg-blend-normal` to `bg-blend-luminosity`: mixes the images and gradients in brackets with each other and with `bg-<color>`, but not with what is behind the element                                                                                                                                                                                     |
| mask-clip             |     ✅      | `mask-clip-border`, `mask-clip-padding`, `mask-clip-content`. **No equivalent:** `mask-no-clip`, and `mask-clip-fill`, `mask-clip-stroke` and `mask-clip-view`, which are for SVG                                                                                                                                                                         |
| mask-composite        |     ✅      | `mask-intersect`, the default for gradient classes, `mask-add`, the default for several images in brackets, `mask-subtract` and `mask-exclude`. As in Tailwind, a gradient without a class of its own is fully opaque: `mask-add` only hides something when linear or edge, radial and conic masks are all in use                                         |
| mask-image            |     ✅      | Visual.OpacityMask: edges (`mask-b-from-50%`, `mask-x-*`, `mask-y-*`), `mask-linear-<angle>`, `mask-radial-*`, `mask-conic-*`, `mask-[url(avares://...)]` and gradients in brackets (`mask-linear-[70deg,black,transparent]`, `mask-[linear-gradient(...)]`). As in CSS, it also hides the shadow of the element. Not animated by `transition-*`            |
| mask-mode             |             | **No equivalent**                                                                                                                                                                                                                                                                                                                                         |
| mask-origin           |     ✅      | `mask-origin-border`, `mask-origin-padding`, `mask-origin-content`. **No equivalent:** `mask-origin-fill`, `mask-origin-stroke` and `mask-origin-view`, which are for SVG                                                                                                                                                                                 |
| mask-position         |     ✅      | The nine positions and `mask-position-[<value>]` with lengths, percentages or sides                                                                                                                                                                                                                                                                       |
| mask-repeat           |     ✅      | `mask-repeat`, `mask-repeat-x`, `mask-repeat-y`, `mask-repeat-round`, `mask-repeat-space`, `mask-no-repeat`                                                                                                                                                                                                                                               |
| mask-size             |     ✅      | `mask-auto`, `mask-cover`, `mask-contain` and `mask-size-[<value>]`                                                                                                                                                                                                                                                                                       |
| mask-type             |             | **No equivalent**                                                                                                                                                                                                                                                                                                                                         |

### Filters

| Utility                      | Implemented | Notes                                                                                                                                                                                                                                            |
| ---------------------------- | :---------: | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| filter (blur)                |     ✅      | BlurEffect; verified in the Browser build. `filter-none` takes this and all the filters below away. **Not yet:** `filter-[...]`                                                                                                                  |
| filter (brightness)          |     ✅      | `brightness-<number>`, `brightness-[<value>]`. Image with a bitmap as Source only, which stays the same: a changed copy is drawn in its place. Not animated by `transition-*`. **No equivalent:** other controls, vector pictures                |
| filter (contrast)            |     ✅      | `contrast-<number>`, `contrast-[<value>]`. Image only, like brightness                                                                                                                                                                           |
| filter (drop-shadow)         |     ✅      | DropShadowEffect; `drop-shadow-xs` to `drop-shadow-2xl` and `drop-shadow-none`, `drop-shadow-<color>`, `drop-shadow-current`, `drop-shadow-inherit`, `drop-shadow-lg/<opacity>`, `drop-shadow-[<value>]`. Several shadows in brackets become one |
| filter (grayscale)           |     ✅      | `grayscale`, `grayscale-<number>`, `grayscale-[<value>]`. Image only, like brightness                                                                                                                                                            |
| filter (hue-rotate)          |     ✅      | `hue-rotate-<deg>`, `-hue-rotate-<deg>`, `hue-rotate-[<angle>]`. Image only, like brightness                                                                                                                                                     |
| filter (invert)              |     ✅      | `invert`, `invert-<number>`, `invert-[<value>]`. Image only, like brightness                                                                                                                                                                     |
| filter (saturate)            |     ✅      | `saturate-<number>`, `saturate-[<value>]`. Image only, like brightness                                                                                                                                                                           |
| filter (sepia)               |     ✅      | `sepia`, `sepia-<number>`, `sepia-[<value>]`. Image only, like brightness                                                                                                                                                                        |
| backdrop-filter (blur)       |     ✅      | Visual.BackdropEffect; add overflow-hidden to clip to rounded-*. `backdrop-filter-none` takes it away. **Not yet:** `backdrop-filter-[...]`                                                                                                      |
| backdrop-filter (brightness) |             | **No equivalent**                                                                                                                                                                                                                                |
| backdrop-filter (contrast)   |             | **No equivalent**                                                                                                                                                                                                                                |
| backdrop-filter (grayscale)  |             | **No equivalent**                                                                                                                                                                                                                                |
| backdrop-filter (hue-rotate) |             | **No equivalent**                                                                                                                                                                                                                                |
| backdrop-filter (invert)     |             | **No equivalent**                                                                                                                                                                                                                                |
| backdrop-filter (opacity)    |             | **No equivalent**                                                                                                                                                                                                                                |
| backdrop-filter (saturate)   |             | **No equivalent**                                                                                                                                                                                                                                |
| backdrop-filter (sepia)      |             | **No equivalent**                                                                                                                                                                                                                                |

### Tables

| Utility         | Implemented | Notes                           |
| --------------- | :---------: | ------------------------------- |
| border-collapse |             | Not applicable: no table layout |
| border-spacing  |             | Not applicable: no table layout |
| table-layout    |             | Not applicable: no table layout |
| caption-side    |             | Not applicable: no table layout |

### Transitions & Animation

| Utility                    | Implemented | Notes                                                                                                                                                                                                                                                                                       |
| -------------------------- | :---------: | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| transition-property        |     ✅      | `transition`, `transition-all` / `colors` / `opacity` / `shadow` / `transform` / `none`. `transition-[width,height]` takes CSS names: colors, sizes, spacing, borders, offsets, text metrics, filters and transforms. All sides of a margin or padding, and all transforms, animate together |
| transition-behavior        |             | Not applicable: Avalonia transitions have no discrete-behavior mode                                                                                                                                                                                                                         |
| transition-duration        |     ✅      | `duration-<ms>`, `duration-[<time>]` and `duration-initial`                                                                                                                                                                                                                                  |
| transition-timing-function |     ✅      | `ease-linear` / `in` / `out` / `in-out`, `ease-[<value>]` with `cubic-bezier()`, `linear()`, `steps()` or a keyword, and `ease-initial`                                                                                                                                                      |
| transition-delay           |     ✅      | `delay-<ms>` and `delay-[<time>]`                                                                                                                                                                                                                                                            |
| animation                  |     ✅      | `animate-spin` / `ping` / `pulse` / `bounce` / `none`, `animate-<name>` with `--animate-<name>` in the theme, `animate-[<value>]` and `animate-(<variable>)`. The `@keyframes` are in the theme and set opacity and transform. A `RenderTransform` of the app moves with the animation. **No equivalent yet:** other properties in `@keyframes` |

### Transforms

| Utility             | Implemented | Notes                                                                                                                                                                                                                                            |
| ------------------- | :---------: | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| backface-visibility |     ✅      | `backface-hidden` hides an element while a class for a 3D rotation turns its back to the viewer, also halfway through a transition; `backface-visible` undoes it. It looks at the element itself and the `perspective-*` of its parent. A turned parent does not count, as in CSS without `transform-3d`, so to flip a card, turn its front and its back |
| perspective         |     ✅      | `perspective-dramatic` / `near` / `normal` / `midrange` / `distant` / `none`, `perspective-[<px>]`. Applies to the children in AXAML that are rotated or moved in 3D                                                                              |
| perspective-origin  |     ✅      | Named positions, and two percentages, keywords or lengths in brackets                                                                                                                                                                             |
| rotate              |     ✅      | Degrees; arbitrary values accept deg, rad, grad and turn. `rotate-x-*`, `rotate-y-*` and an axis (`rotate-[x_45deg]`) are flat unless the parent has `perspective-*`, as in CSS                                                                   |
| scale               |     ✅      | `scale-*`, `scale-x-*`, `scale-y-*`, also negative, and `scale-none`. In brackets a number, a percentage, or one for each axis (`scale-[1.2_80%]`). `scale-z-*` and `scale-3d` scale the depth of a 3D rotation.                                  |
| skew                |     ✅      | Degrees; arbitrary values accept deg, rad, grad and turn                                                                                                                                                                                          |
| transform           |     ✅      | `transform-[<value>]` with any CSS transform function, and `transform-none`. As in CSS, they replace `skew-*` and `rotate-x/y/z-*`, and combine with `translate-*`, `scale-*` and `rotate-*`. **No equivalent:** `transform-gpu`, `transform-cpu` |
| transform-origin    |     ✅      | Named positions, and two percentages, keywords or lengths in brackets (`origin-[33%_75%]`). **No equivalent:** a length with a percentage or keyword (RelativePoint has one unit)                                                                 |
| transform-style     |             | **No equivalent:** elements do not share a 3D space                                                                                                                                                                                              |
| translate           |     ✅      | Spacing scale and arbitrary lengths, also negative. Fractions, `full` and percentages (`translate-x-1/2`, `translate-y-[10%]`) are part of the element itself. `translate-z-*` needs a perspective. `translate-none` undoes them                  |
| zoom                |     ✅      | LayoutTransformControl only: `zoom-<number>`, `zoom-[<number or %>]`. Not animated by `transition-*`. **No equivalent:** other controls, which have `scale-*` or a Viewbox                                                                       |

### Interactivity

| Utility           | Implemented | Notes                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| ----------------- | :---------: | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| accent-color      |     ✅      | CheckBox, RadioButton, ToggleSwitch, Slider and ProgressBar, also through a parent. Needs FluentTheme or Fluent2Theme, because it sets the theme resources of the control; a resource of your own on the control wins. The color stays the same on hover, and the check mark turns black or white                                                                                                                                                                                |
| appearance        |             | **No equivalent**                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| caret-color       |     ✅      | TextBox only; `caret-current`. **No equivalent:** `caret-inherit`, because nothing around a TextBox has a caret color                                                                                                                                                                                                                                                                                                                                                            |
| color-scheme      |     ✅      | RequestedThemeVariant; effective on ThemeVariantScope or Window. `scheme-light-dark` follows the theme of the application, and `scheme-normal` the one around the element. `scheme-only-light` and `scheme-only-dark` equal `scheme-light` and `scheme-dark`, because Avalonia never changes the colors by itself                                                                                                                                                                |
| cursor            |     ✅      | Every named cursor. TwClass draws `grab`, `grabbing`, `zoom-in`, `zoom-out`, `context-menu`, `cell` and `vertical-text`, which have no standard cursor in Avalonia. They do not match the look of the system and do not follow the cursor theme of the user. The platform picks the look of the others: `nesw-resize` and `nwse-resize` are double arrows on Windows only, and macOS shows a crosshair for every corner cursor. A variable can have one of the names: `cursor-(--my-cursor)`. **No equivalent:** `cursor-[url(...)]` |
| field-sizing      |             | **No equivalent**                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| pointer-events    |     ✅      | All platforms                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| resize            |             | **No equivalent**                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| scroll-behavior   |             | **No equivalent:** `scroll-smooth`. A transition on ScrollViewer.Offset also slows down the wheel and drops any scrolling that happens while it runs                                                                                                                                                                                                                                                                                                                            |
| scrollbar-color   |     ✅      | `scrollbar-thumb-*` and `scrollbar-track-*`, also through a parent. Needs FluentTheme or Fluent2Theme, because they set the theme resources of the ScrollBar. As in CSS, a color that is not set is transparent when the other one is. The theme only shows the track while the bar is expanded                                                                                                                                                                                  |
| scrollbar-width   |     ✅      | `scrollbar-none`, `scrollbar-auto`. **No equivalent:** `scrollbar-thin` (theme-controlled)                                                                                                                                                                                                                                                                                                                                                                                       |
| scrollbar-gutter  |             | **No equivalent:** theme-controlled                                                                                                                                                                                                                                                                                                                                                                                                                                             |
| scroll-margin     |     ✅      | `scroll-m-*`, `scroll-mt-*` and the other sides, also negative. Counts for `BringIntoView`, focus, the selected item of a list and snapping                                                                                                                                                                                                                                                                                                                                      |
| scroll-padding    |     ✅      | `scroll-p-*`, `scroll-pt-*` and the other sides, on a ScrollViewer or a list such as ListBox                                                                                                                                                                                                                                                                                                                                                                                     |
| scroll-snap-align |     ✅      | `snap-start` / `center` / `end` / `snap-align-none` on a direct child of the scrolling Panel, or on the ScrollViewer for every child without a class of its own                                                                                                                                                                                                                                                                                                                  |
| scroll-snap-stop  |     ✅      | `snap-always` and `snap-normal` apply to the whole ScrollViewer, not each child. `snap-always` only limits touch flings                                                                                                                                                                                                                                                                                                                                                          |
| scroll-snap-type  |     ✅      | `snap-x` / `snap-y` / `snap-both` / `snap-none`; also snaps after wheel/scrollbar scrolling. Mandatory unless `snap-proximity` is set, while Tailwind's default is proximity. `snap-proximity` snaps within a third of the viewport                                                                                                                                                                                                                                              |
| touch-action      |             | **No equivalent**                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| user-select       |             | **No equivalent:** selection depends on the control type                                                                                                                                                                                                                                                                                                                                                                                                                        |
| will-change       |             | Not applicable                                                                                                                                                                                                                                                                                                                                                                                                                                                                  |

### SVG

| Utility      | Implemented | Notes                                                                |
| ------------ | :---------: | -------------------------------------------------------------------- |
| fill         |     ✅      | Shape controls only; `fill-current`. **No equivalent:** `fill-inherit`, because nothing around a shape has a fill |
| stroke       |     ✅      | Shape controls only; `stroke-current`. **No equivalent:** `stroke-inherit`, because nothing around a shape has a stroke |
| stroke-width |     ✅      | `stroke-<number>` and `stroke-[<value>]`; Shape controls only        |

### Accessibility

| Utility                  | Implemented | Notes                                             |
| ------------------------ | :---------: | ------------------------------------------------- |
| forced-color-adjust      |             | Not applicable                                    |
| screen readers (sr-only) |     ✅      | `sr-only` and `not-sr-only`. The element is clipped away but stays in the automation tree. It still counts for `gap-*` and `space-*`, because Avalonia cannot take it out of the layout |

### Variants

Every utility above accepts these variants, from low to high priority:

- Other elements: `*:`, `**:`, `not-*`, `group-*`, `peer-*`
- Position: `first:`, `last:`, `only:`, `odd:`, `even:`, `first-of-type:`, `last-of-type:`, `only-of-type:`
- State: `visited:`, `open:`, `default:`, `checked:`, `indeterminate:`, `placeholder-shown:`, `optional:`, `required:`, `valid:`, `invalid:`, `in-range:`, `out-of-range:`, `read-only:`, `empty:`, `focus-within:`, `hover:`, `focus:`, `focus-visible:`, `active:`, `enabled:`, `disabled:`
- `in-*`, `has-*`, `aria-*`, `data-*`, `nth-*`, `nth-last-*`, `nth-of-type-*`, `nth-last-of-type-*`
- Window and theme: `contrast-more:`, breakpoints (`md:`), container queries (`@md:`), `portrait:`, `landscape:`, `ltr:`, `rtl:`, `dark:`, `starting:`
- Your own selector: `[&.is-dragging]:`

Variants can be stacked (`checked:hover:bg-emerald-800`), and they add to the base classes: `p-4 hover:pt-8` changes only the top edge, `shadow-md hover:ring-2` shows both shadows.

When several apply and set the same thing, the same one wins as in Tailwind, wherever it is written:

- More states win over fewer: `checked:hover:` over `active:`. The window and theme variants, `in-*`, `*:` and `**:` do not count, so `hover:` wins over `md:` and `dark:`. Add `dark:hover:bg-red-500` for a dark hover color.
- With the same number of states, the later one in the list above wins.
- The important modifier (`p-4!`) wins over all classes without it.

`placeholder:text-<color>` sets PlaceholderForeground, and `selection:bg-<color>` / `selection:text-<color>` set SelectionBrush / SelectionForegroundBrush. In a stack they come last (`hover:placeholder:text-red-500`). They do not accept other utilities.

`dark:` follows the element's `ActualThemeVariant`, so it reacts to `RequestedThemeVariant` on the application, a window or a `ThemeVariantScope`, and to the system theme when the application uses `Default`. Custom theme variants that inherit from `Dark` count as dark.

Next to a `scheme-*` class, `dark:` looks at the theme around the element, so `scheme-light dark:scheme-dark` works. Its children see the theme that `scheme-*` selects.

`sm:`, `md:`, `lg:`, `xl:` and `2xl:` apply from a window width of 640, 768, 1024, 1280 and 1536 up. `max-md:` applies below 768, and the others likewise. `min-[600px]:` and `max-[600px]:` take any width in `px`, `rem`, `em` or a unit such as `cm`, also as a calculation, where 1rem and 1em are 16px as in CSS. In every other class, 1em is the font size of the element. The content of a popup follows the window that the popup belongs to. Outside a window no breakpoint applies.

`@container` makes an element a container: `@3xs:` to `@7xl:` on anything inside then apply from a container width of 256 to 1280 up. `@max-md:` applies below 448, and `@[475px]:`, `@min-[475px]:` and `@max-[475px]:` take any width.

- The nearest container counts, or the one with the same name: `@container/main` with `@md/main:`. The padding and border of the container do not count, and no size applies outside a container.
- `@container` sets Avalonia's `Container.Sizing` to `Width`, `@container-size` to `WidthAndHeight` and `@container-normal` to `Normal`. A name goes to `Container.Name`. A container set with these properties works too.
- A container takes the width that it is offered, whatever is in it. Where that has no limit, such as in a horizontal `StackPanel`, no size applies until it has a `Width` or `MaxWidth`.

`group-hover:` applies while an element around this one that has the class `group` is hovered, and `peer-hover:` looks at an earlier sibling with the class `peer`. Both take every variant that is about an element (`group-focus-within:`, `peer-checked:`, `group-data-active:`, `group-has-checked:`). A name tells several apart: `group/item` with `group-hover/item:`. As in Tailwind, the names of groups, peers and containers can have the letters a to z, digits, `-`, `_`, `.` and `%`. The content of a popup or flyout belongs to the groups around the control that opens it.

`in-hover:` looks at every element around this one, without a `group` class. `has-checked:` looks at everything inside, and `has-[Button]:` asks for a type of control. `not-*` is the opposite of another variant: `not-last:`, `not-dark:`, `not-md:`.

`*:p-4` sets a class on every child, and `**:p-4` on everything inside. As in Tailwind, `*:p-4` wins over `p-2` on the child itself. Use a variant or `p-2!` there to override it.

`[&_Button]:p-4` does the same for every `Button` inside, and `[&>Button]:p-4` for the children that are one. The name is that of an Avalonia type. Style classes, names and pseudo-classes work on both sides: `[&_.new]:`, `[&:hover_Button]:`, `[&_Button:hover]:`.

These variants look at something else than in a browser:

| Variant | Applies when |
| ------- | ------------ |
| `data-active:`, `data-[size=large]:` | the element has the style class `data-active` or `data-size=large` (`Classes="data-active"`), because Avalonia has no data attributes. Letters such as é need brackets: `data-[é]:` |
| `aria-checked:`, `aria-pressed:`, `aria-disabled:`, `aria-expanded:`, `aria-readonly:`, `aria-selected:` | the control is in that state |
| `aria-required:`, `required:` | `AutomationProperties.IsRequiredForForm` is set |
| `aria-hidden:` | `AutomationProperties.AccessibilityView` is `Raw` |
| `invalid:`, `valid:` | data validation reports an error, or a control to fill in has none |
| `open:` | an `Expander`, a drop-down or a flyout is open |
| `starting:` | the element is not loaded yet or hidden. Use it with `transition` to animate how it appears. `starting:hidden` and `starting:block` have no effect, because whether an element is shown does not animate |
| `contrast-more:` | the system asks for high contrast |
| `[&...]:` | the element matches one selector of style classes, a control type, a name and pseudo-classes, also those of Avalonia (`[&:pointerover]:`). `group-[.active]:`, `in-[ListBox]:` and the like take one too |

**No equivalent:**

- `before:`, `after:`, `marker:`, `file:`, `backdrop:`, `first-letter:`, `first-line:` and `details-content:`, because controls have no such parts.
- `target:`, `autofill:`, `inert:`, `user-valid:`, `user-invalid:`, `aria-busy:`, other `aria-*` names and `aria-[...]:`, because Avalonia has no such state.
- `motion-safe:`, `motion-reduce:`, `contrast-less:`, `forced-colors:`, `inverted-colors:`, `pointer-*:`, `any-pointer-*:`, because Avalonia does not report these settings.
- `supports-*:`, `print:` and `noscript:`, because they are about browsers.

Not supported: selectors about siblings or several levels (`[&+Button]:`, `[&_ListBox_Button]:`), `[.a_&]:`, `nth-[2n+1_of_li]:`, comparisons such as `data-[size^=l]:`, `*:` inside `*:`, and `group-*` or `peer-*` inside `group-*`, `peer-*`, `in-*` or `has-*` (`has-group-hover:`).

Limits:

- A value or binding set on the element itself wins over a variant for the same property. `Width="100"` with `hover:w-40` stays 100; write `w-25 hover:w-40` instead. Unlike in CSS, this also goes for `hover:w-40!`.
- Themes draw some states on parts inside a control's template. Variants reach `PART_ContentPresenter` and `PART_BorderElement` (buttons, list items, text boxes), but not parts with other names, such as the box of a `CheckBox`. A class without a variant also applies there while the control is hovered, pressed or focused, as in Tailwind, so `bg-sky-600` alone has no hover color: add `hover:bg-sky-700`. The theme keeps its own look for a control that is disabled, checked, selected or invalid, unless there is a class for that state (`disabled:bg-slate-300`) or an important one (`bg-sky-600!`). `transition-*` animates what the classes change there, but not that look of the theme.
- A style added while the app is running can hide a variant's value until the element's state changes or it is attached again.
- A window that changes its own width with a breakpoint (`md:w-[500px]` on the `Window`) can keep switching back and forth.
- Do not set the same property with both a class without a variant and a value or binding, such as `Width="{Binding PanelWidth}"` with `w-40`. Which one wins depends on what was set last. A `TwoWay` binding also writes the value of the class to its source. Once the class is gone, the element has its own value again, unless the class first came while an animation or transition ran on that property.
- Do not use `transition-*` or `animate-*` on a property with a `TwoWay` binding. Avalonia writes the values in between to the source, and a transition on such a property (`transition-opacity` with a `TwoWay` `Opacity`) can crash the app with a stack overflow. Avalonia's own transitions do the same.
- While an `object-*` position such as `object-bottom` or `object-[25%_75%]` is on an `Image`, its `Source` returns a wrapper around the image and not the image itself. A `TwoWay` binding to an `IImage` property receives the wrapper too. `Source` returns the image again when the class is gone.

## License

[MIT](https://github.com/JuenTingShie/TwClass/blob/main/LICENSE). The license also applies to every earlier commit and version of this repository, including those published before the LICENSE file was added.

## Trademarks

Avalonia is a registered trademark of AvaloniaUI OÜ. Tailwind is a trademark of Tailwind Labs Inc. This project is not affiliated with or endorsed by either.
