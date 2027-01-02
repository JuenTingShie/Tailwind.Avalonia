# Changelog

All notable changes to this project are documented in this file.

## 12.0.0-preview.10 — 2027-01-02

When you upgrade from preview.9, check Breaking first: it lists what can look different without a change to your classes. When you upgrade from an older version, also follow the steps under Breaking of the versions in between.

### Breaking

- Classes and theme values with a calculation or one of the units under Added take effect, such as `w-[calc(100%-2rem)]`, `p-[2vw]` and `--radius-card: 5pt`. They were ignored with a warning in the log or from the build. To upgrade, remove the ones that you left in your classes or your theme and do not want.
- `h-lh`, `min-h-lh` and `max-h-lh` use the line height of the classes on every element, as in Tailwind: `h-lh text-lg` on a `Border` is 28px high. It was the line height of the text around it. To upgrade, remove the text classes that the height must not follow, or write the height in pixels.

### Added

- `calc()`, `min()`, `max()` and `clamp()`, as in Tailwind, for every class that takes a length, an angle, a time or a number: `w-[calc(10rem+2px)]`, `text-[clamp(1rem,20px,3rem)]`, `z-[calc(5*2)]`. They can use variables, as in `rounded-[calc(var(--radius-xl)-1px)]`, and stand in variants such as `min-[calc(40rem+1px)]:`.
- Calculations can mix percentages with other units: `w-[calc(100%-2rem)]`, `h-[min(100%,20rem)]`, `left-[calc(50%-1px)]`. This works for sizes, padding, margin, offsets, `translate-*`, `basis-*`, `flex-*`, the tracks of a `Grid`, `rounded-*`, `indent-*`, font sizes and line heights, and follows the layout when it changes. In other classes, such as `bg-position-*`, they are still ignored with a warning in the log.
- Lengths in parts of the window or of a container in every class, and not only in sizes: `p-[2vw]`, `text-[clamp(1rem,5vw,3rem)]`, `rounded-[1cqw]`.
- The units `vmin`, `vmax`, `vi` and `vb`, also with `s`, `l` or `d` in front, and `cqmin` and `cqmax`.
- Lengths in units of the font: `ch`, `ex`, `cap`, `ic` and `lh`, as in `max-w-[60ch]`, `h-[2lh]` and `w-[calc(100%-4ch)]`. They follow the font, the font size and the line height of the element.
- `--spacing(4)` in brackets is four times the variable `--spacing`: `py-[calc(--spacing(4)-1px)]`.
- Lengths in `in`, `cm`, `mm`, `Q`, `pc` and `pt`: `w-[5cm]` and `text-[12pt]`.
- `Tw.Theme` takes the same calculations and units: `--radius-card: calc(var(--radius-xl) - 1px)`, `--spacing-gutter: --spacing(6)` and `--spacing-page: calc(100% - 2rem)`.
- The extensions for Visual Studio and Visual Studio Code and the build know the calculations. The extensions also suggest variables inside them, as in `p-[calc(var(`.
- HTML to AXAML on the sample site knows that `text-[calc(1rem+2px)]`, `text-[5vw]` and `text-[2lh]` are font sizes and `font-[calc(3*100)]` is a weight, so they take the place of the size or the weight around them.

### Fixed

- `mask-radial-at-[percentage:50%]` sets the center of the mask, as in Tailwind. It was ignored.

## 12.0.0-preview.9 — 2027-01-01

When you upgrade from preview.8, check Breaking first: it lists what can look different without a change to your classes. When you upgrade from an older version, also follow the steps under Breaking of the versions in between.

### Breaking

- Names in variants take the same characters as in Tailwind. `data-*` without brackets takes the letters a to z, digits, `-` and `_`, and the names of groups, peers and containers also take `.` and `%`. `data-é:`, `group-hover/é:`, `peer-checked/a+b:`, `@md/é:` and `@container/é` are ignored with a warning in the log. To upgrade, write `data-[é]:` for a data variant, and give the group, peer or container another name.
- A variable in `Tw.Theme` with a wrong value no longer keeps its default. As in a browser, its classes then do what they do with any wrong value: with `--color-red-500: redd`, `bg-red-500` is transparent. The warning is the same as before. To upgrade, fix the values that the build or the log names.
- `leading-tight`, `leading-snug`, `leading-normal`, `leading-relaxed` and `leading-loose` work again, also as `text-sm/tight`. Tailwind has them in its default theme, and preview versions ignored them. To upgrade, remove the ones that you left in your classes and do not want.
- Variables for radii, blurs, perspectives, ratios, easings and the default transition in `Tw.Theme` take effect: `--radius-*`, `--blur-*`, `--perspective-*`, `--aspect-*`, `--ease-*`, `--default-transition-duration` and `--default-transition-timing-function` were ignored with a warning. `--*: initial` also takes those of the default theme away, so `rounded-lg` has square corners after it. To upgrade, add the ones that you use to the theme.
- Variables for text in `Tw.Theme` take effect: `--text-*`, `--font-*`, `--font-weight-*`, `--tracking-*` and `--leading-*` were ignored with a warning. `--*: initial` also takes the font sizes, fonts, weights, letter spacings and line heights of the default theme away, so `text-sm` and `font-bold` do nothing after it. To upgrade, add the ones that you use to the theme.
- Numbers without brackets are read as in Tailwind, which has no class for the others. `rotate-*`, `scale-*` and `skew-*` take whole numbers: `rotate-1.5` and `scale-102.5` are ignored with a warning in the log. `font-stretch-*` takes 50% to 200%, and `z-*` no sign after the hyphen (`z--5`). No number has a needless 0: `p-02`, `w-1.50`, `opacity-050`. To upgrade, write `rotate-[1.5deg]`, `scale-[1.025]`, `font-stretch-[40%]`, `-z-5` and `p-2`.
- `font-features-*` takes the names of the features in quotes, as in Tailwind: `font-features-[smcp,liga=0]` is ignored with a warning in the log. To upgrade, write `font-features-['smcp','liga'_0]`.
- A font name in brackets needs quotes when CSS asks for them: `font-[Source_Sans_3]` is ignored. To upgrade, write `font-['Source_Sans_3']`. The address of a font file, `font-[avares://MyApp/Assets/Fonts#Nunito]`, stays as it is.
- 0 needs a unit where Tailwind makes no length of it: after a minus sign (`-m-[0]`, `-translate-x-[0]`), and in `text-[0]`, `decoration-[0]`, `ring-[0]`, `inset-ring-[0]`, `divide-x-[0]` and `divide-y-[0]`. These are ignored. To upgrade, write `m-0`, `text-[0px]` or `ring-0`.
- `mask-radial-[50%]` and `mask-radial-[10%_auto]` give a warning in the log, because the size of an ellipse needs two lengths. To upgrade, write `mask-radial-[50%_50%]`.
- `group/x:opacity-50` is ignored with a warning in the log. The name of a group belongs to a variant: `group-hover/x:opacity-50`.
- The place of a color in a mask takes only whole percentages in brackets: `mask-b-from-[33.3%]` and `mask-b-from-[-20%]` are ignored. To upgrade, add the type: `mask-b-from-[length:33.3%]`.
- Variables for shadows in `Tw.Theme` take effect: `--shadow-*`, `--inset-shadow-*`, `--drop-shadow-*`, `--text-shadow-*`, `--default-ring-width` and `--default-ring-color` were ignored with a warning. `--*: initial` also takes the shadows of the default theme away, so `shadow-lg` does nothing after it. To upgrade, add the ones that you use to the theme.
- `duration-*`, `delay-*` and `ease-*` no longer change `animate-*`. As in Tailwind, they are only for transitions. To upgrade, write the timing in the animation: `animate-[spin_3s_linear_infinite]` for `animate-spin duration-3000`, or `--animate-spin: spin 3s linear infinite` in the theme for all of them.
- `animate-ping`, `animate-pulse` and `animate-bounce` move at the same speed as in a browser: the easing counts for each step and not for the whole round, and `animate-bounce` falls and rises like a ball. `animate-ping` and `animate-pulse` start from the opacity of the element, so `opacity-50 animate-ping` starts at 50%.
- `--*: initial` also takes the animations of the default theme away, so `animate-spin` does nothing after it. To upgrade, add the ones that you use to the theme.
- `opacity-150`, `opacity-[1.5]` and `opacity-[-0.2]` count as the nearest value from 0 to 1, as in a browser. They were ignored. To upgrade, remove the ones that you left in your classes and do not want.
- The other variables that Tailwind makes classes from take effect in `Tw.Theme`, such as `--padding-*`, `--border-width-*` and `--opacity-*`. Names like `--text-indent-*` were ignored with a warning, and others only counted where a class read them, so `--opacity-50: 20%` now changes `opacity-50`. To upgrade, give a variable of your own another name, such as `--my-opacity`, when it must not change classes.

### Added

- `Tw.Theme` takes all variables that Tailwind makes classes from, also the 73 kinds that its documentation does not list: `--padding-card` makes `p-card`, `--background-color-panel` only `bg-panel`, `--border-width-thick` makes `border-thick`, `--z-index-modal` `z-modal`, `--grid-template-columns-app` `grid-cols-app`, and `--opacity-half` both `opacity-half` and `bg-red-500/half`. `--default-border-width` and `--default-outline-width` are for `border`, `divide-x` and `outline` without a width. The build and the editors know them.
- `cursor-(--my-cursor)` takes the name of a cursor from a variable.
- `--animate-*` and `@keyframes` in `Tw.Theme`, as in Tailwind: `--animate-wiggle: wiggle 1s ease-in-out infinite` with `@keyframes wiggle { ... }` makes `animate-wiggle`. The steps can set `opacity`, `transform` and `animation-timing-function`. `animate-[wiggle_1s_infinite]` and `animate-(--my-animation)` work too, with a duration, delay, easing, number of rounds, direction and fill mode, and several animations with commas in between. The build and the editors know them.
- `rotate-*`, `scale-*` and `translate-*` work together with an animation that moves the element: `rotate-45 animate-bounce`.
- Classes can take the value of a theme variable, as in Tailwind: `bg-(--color-brand)`, `bg-[var(--color-brand)]`, `text-(length:--text-lg)`, `-mt-(--spacing-gutter)`, `text-sm/(--leading-loose)` and `shadow-[0_0_4px_var(--color-brand)]`. All default variables of Tailwind can be read, such as `--text-lg` and `--shadow-md`. A type in front, as in `text-(length:...)`, also works in brackets: `text-[length:20px]`. When the variable does not exist or has the wrong type, the class does what it does in a browser, and a warning in the log says why.
- `auto-cols-<number>` and `auto-rows-<number>` set the size of added columns and rows in steps of 4px, as in `auto-rows-20`.
- `filter-none` takes the blur, the drop shadow and the color filters of an element away, and `backdrop-filter-none` the blur behind it.
- `aspect-8.5/11`: the numbers of a ratio can have quarters.
- `via-none` takes the middle color of a gradient away, for example in a variant: `via-white md:via-none`.
- Opacities in quarter steps: `opacity-2.5`, `bg-red-500/2.5` and `shadow-lg/12.5`.
- `-z-[5]`, `-z-0` and `-order-[2]`: a minus sign also works in front of brackets and 0. `hue-rotate-[0]` needs no unit.
- `Tw.Theme` takes more variables, as `@theme` does in Tailwind: `--radius-card` makes `rounded-card`, `--blur-soft` makes `blur-soft` and `backdrop-blur-soft`, and `--perspective-*`, `--aspect-*` and `--ease-*` work in the same way. `--default-transition-duration` and `--default-transition-timing-function` are for `transition` without `duration-*` or `ease-*`. `--text-huge` makes `text-huge`, with `--text-huge--line-height`, `--text-huge--letter-spacing` and `--text-huge--font-weight` for the rest, and `--font-display`, `--font-weight-book`, `--tracking-tightest` and `--leading-airy` make classes with those names. A font can have `--font-display--font-feature-settings` and `--font-display--font-variation-settings`. `--shadow-card`, `--inset-shadow-well`, `--drop-shadow-card` and `--text-shadow-glow` make classes with those names, whose colors change with `shadow-card/50` and `shadow-card shadow-red-500`. `--default-ring-width` is the width of `ring`, and `--default-ring-color` the color of every ring without a color class. The build check, both editor extensions and HTML to AXAML know them too.
- Lengths in `Tw.Theme` can be in `em` and `%` and be negative where the class takes them, such as `--spacing: 0.25em`, a color can be `currentcolor`, and `var()` can be a part of a value: `--ease-fluid: cubic-bezier(var(--my-x), 0, 0, 1)`.
- `leading-[150%]` and `text-sm/[150%]` are a part of the font size.
- The theme takes variables with names of your own, such as `--my-color: #0af` and `--my-glow: 0 0 16px var(--my-color)`. Classes read them as `bg-(--my-color)` and `shadow-(--my-glow)`. The value is checked where a class uses it, so a misspelled name in the theme, such as `--colour-brand`, gives no warning any more: `bg-(--color-brand)` then says that the variable is missing.
- The build warns when a class in an AXAML file cannot use its variable, with the file and the line (`TWCLASS002`): the variable is missing, has another type or is not a value that the class can have. It uses the themes in the AXAML files of the project. Without one, the theme can be in C#, so only the types of Tailwind's own variables are checked, and nothing is reported as missing. `<NoWarn>$(NoWarn);TWCLASS002</NoWarn>` in the project turns the warning off.
- The extensions for Visual Studio and Visual Studio Code underline the same mistakes. Sorting, the lines under classes without effect and the color swatches know classes with a variable: `bg-(--color-brand)` has a swatch, and `text-(length:--text-lg)` is sorted as a font size. In Visual Studio the lines follow a theme in another file after it is saved.
- They also suggest the variables: colors after `bg-(`, lengths after `p-(` and `text-(length:`, and the same in `[var(` and after the slash of a modifier. Those of your own theme come first, and colors have a swatch.
- HTML to AXAML on the sample site keeps classes with a variable and knows what they set: `text-(length:--big)` is a font size and `text-(--ink)` a color. The list below the result says which variables to add to `Tw.Theme`. The older `bg-[--brand]` becomes `bg-(--brand)`.

### Fixed

- The name in `@container/[main]` is `main`, as in Tailwind, so `@md/main:` finds it. It was `[main]`, which no variant could find.
- The line height of a named text size follows the font size, as in Tailwind: `text-sm text-[18px]` has lines of 25.7px, and `text-lg hover:text-[20px]` of 31.1px under the pointer. Before, a size in brackets had the line height of the font without a variant and kept the one of the named size with a variant.
- `drop-shadow-none` only takes a drop shadow away, and `blur-none` only a blur, as in Tailwind: `blur-xs drop-shadow-none` is blurred, `drop-shadow-md hover:blur-none` keeps its shadow, and neither class takes the `text-shadow-*` of a TextBlock away. An element still shows only one of the three.
- HTML to AXAML converts variables in a `style` attribute: `style="color: var(--ink); padding: var(--gap)"` gives `text-(--ink)` and `p-(--gap)`. The color became black, and the padding was four empty lines in the list. A color that it cannot read, such as `var(--ink, red)`, is now in the list instead of black.
- In HTML to AXAML a `style` attribute wins over the classes of the same element again: next to `bg-red-500` it gives `bg-[#0000ff]!`.
- The extensions for Visual Studio and Visual Studio Code suggest nothing after a variant with a name that Tailwind does not take, such as `group-hover/é:` and `@md/a+b:`. Names can have the letters a to z, digits, `-`, `_`, `.` and `%`.

## 12.0.0-preview.8 — 2026-12-30

When you upgrade from preview.7, check Breaking first: it lists what can look different without a change to your classes. When you upgrade from an older version, also follow the steps under Breaking of the versions in between.

### Breaking

- A length in brackets needs a unit, as in Tailwind: `w-[120]`, `p-[4]`, `rounded-[6]`, `text-[18]` and `shadow-[0_4_6_red]` are ignored with a warning in the log. They were taken as pixels. To upgrade, write `w-[120px]` or `w-30`. 0 needs no unit, and neither do classes that take a number, such as `leading-[1.5]`, `z-[5]`, `opacity-[0.5]` and `stroke-[2]`.
- An angle or a time in brackets needs a unit too: `rotate-[45]`, `skew-x-[5]`, `duration-[150]` and `delay-[150]` are ignored with a warning in the log. To upgrade, write `rotate-45` or `rotate-[45deg]`, and `duration-150` or `duration-[150ms]`. `rotate-[0]`, `duration-[0]` and `delay-[0]` need one as well.
- `tab-[2.5]` makes a tab as wide as two and a half spaces, as in CSS. It was 2.5 pixels.
- The order in which classes are written no longer counts. When two classes set the same thing, the one that comes later in the style sheet of Tailwind wins, as on the web; before, it was the last one in the list. `pt-2 p-4` now has 8 at the top, like `p-4 pt-2`. Of two classes of the same kind, the later one by number and name wins: `p-4 p-2` is now 16 instead of 8, and `bg-red-500 bg-green-600` is red instead of green. Look for places where a class is added to override another one: take the other one out, or write `p-2!`.

### Added

- Theme variables, like `@theme` in Tailwind: `tw:Tw.Theme` on the `Application` sets your own colors, spacing, breakpoints and container sizes (`--color-brand: #0af; --spacing: 5px; --breakpoint-3xl: 120rem;`), and `initial` takes those of the default theme away. `Tw.SetTheme` changes them while the app runs. The other namespaces are not there yet.
- The build warns about a mistake in `tw:Tw.Theme` with the file and the line (`TWCLASS001`), such as a color that does not exist. The package brings the check along; there is nothing to set up.
- The extensions for Visual Studio and Visual Studio Code know the theme of the app: `--color-brand: #0af;` in `tw:Tw.Theme` adds `bg-brand` with its color to the list, and `--breakpoint-3xl: 120rem;` adds `3xl:`. In `tw:Tw.Theme` itself they complete the names and values, and underline mistakes. They read AXAML files only, not a theme that is set in C#. In Visual Studio the classes follow after `App.axaml` is saved.
- The extensions for Visual Studio and Visual Studio Code sort classes in the order of Tailwind's Prettier plugin, with the command "Sort Tailwind Classes" or, when you turn it on, on save. A list of more than 100 characters gets a line for each variant.
- They also underline classes that have no effect, because others with the same variants set all of their properties: `p-2` in `p-4 p-2`, but nothing in `p-4 pt-2`. The message says which classes win.
- They show a small square in the color of each color class in `tw:Tw.Class` and of each color in `tw:Tw.Theme`, right in the text. In Visual Studio Code a click on the square opens the color picker.

### Fixed

- A class that Tailwind overrides has no effect any more, also when Avalonia has several properties for the same thing. Of `transition-colors transition-transform`, only the transform is animated, not both; write `transition` for all of them, or `transition-[color,transform]`. Nothing scrolls with `overflow-scroll overflow-visible`, and `snap-both snap-x` only snaps sideways. `line-clamp-none` lets the text wrap, like the other `line-clamp-*` classes.
- Percentages such as `w-1/2`, `w-full`, `min-w-[50%]` and, with `flex-col`, `h-1/2` are part of the `FlexPanel` around the element, also when the row grows or shrinks its items. Two times `w-1/2 mr-6` in a row stopped the app with "Infinite layout loop detected", and `w-1/2` next to `flex-1` was 0 wide.
- A `flex-1` item takes up the space that is left after a class such as `hover:w-40` changes the size of the item next to it. It kept its old length.
- `min-[0]:` and `max-[0]:` work without a unit, like every other length of 0.

## 12.0.0-preview.7 — 2026-12-29

Only names change in this version: the library, its package and its namespace are now all called TwClass. The classes and `tw:Tw.Class` stay the same. When you upgrade from preview.5 or earlier, also follow the steps under Breaking of preview.6.

### Breaking

- The package is now called `TwClass`, like its namespace; it was `Tw.Class` in preview.6. nuget.org does not accept the name with the dot. Remove the package `Tw.Class` from your project and add `TwClass`, also in the source mapping of a `nuget.config`.
- The log area is now `TwClass`; it was `Tw.Class` in preview.6. If the app filters its log by area, change it there. Nothing warns you when this is missed.

### Changed

- The library is now called TwClass, and the extensions for Visual Studio and Visual Studio Code are called TwClass IntelliSense. Their identifiers stay the same, so a new build replaces the one of preview.6.

## 12.0.0-preview.6 — 2026-12-29

The library has a new name in this version. When you upgrade from preview.5, follow the steps under Breaking: the app does not build before that. The classes stay the same.

### Breaking

- The library is now called Tw.Class; it was Tailwind.Avalonia. The classes, `Tw.Class` and the `tw:` prefix are the same. To upgrade:
  1. Replace the package `Tailwind.Avalonia` with `Tw.Class`, also in the source mapping of a `nuget.config`. From preview.7 on, the package is called `TwClass`. The package `Tailwind.Avalonia` on nuget.org is a different, unrelated project.
  2. Replace `using:Tailwind.Avalonia` with `using:TwClass` in every `.axaml` file, and `using Tailwind.Avalonia;` with `using TwClass;` in C#. The namespace has no dot.
  3. If the app filters its log by area, change the area `Tailwind.Avalonia` to `Tw.Class`. From preview.7 on, the area is called `TwClass`. Nothing warns you when this is missed.
  4. If a trimming setting such as `TrimmerRootAssembly` names `Tailwind.Avalonia`, change it to `TwClass`.
- The extensions for Visual Studio and Visual Studio Code are now called Tw.Class IntelliSense and have new identifiers. Uninstall the old one before you install the new one.

### Changed

- An element with a `mask-*` class no longer shows its shadow, or content that sticks out of it, as in CSS. To keep a shadow, put it on an element around the masked one.

### Fixed

- Taking out or changing a class such as `col-span-full`, `row-span-full`, `col-span-5` or `row-start-2` while the app runs moves the children of a `Grid` to the same cells as if the class had never been there, also at a breakpoint as in `col-span-full md:col-span-1`. The cells could stay as they were before the change.
- `grayscale`, `invert` and the other color filters follow a `WriteableBitmap` or `RenderTargetBitmap` that the app draws into again, such as the picture of a camera. They kept showing the first content. As without a filter, call `InvalidateVisual()` on the `Image` after drawing.
- A class that is taken out while its transition or `animate-pulse` runs leaves nothing behind. A background could stay red, or an element half transparent, for good. The transition now goes back from where it is, also when `hover:` ends halfway; it first ran to its end before.
- `mix-blend-*` can be taken out or changed by a breakpoint on an `Image` with a color filter. The blend mode stayed.
- A `ScrollViewer` with `snap-y snap-start` snaps when it has a `sticky` child. The child was a stop at every offset; now it is one only where it would be without `sticky`.
- `line-clamp-1` with `indent-*` or `tab-*` shows as much of the line as fits. A `TextBlock` without a width was too narrow by the size of the indent or tab, and cut the line off after a few letters.
- Several `Image` elements that show one bitmap with different color filters no longer filter it again each time one of them is drawn.
- The children of a `Grid` with `grid-cols-*` or `grid-rows-*` move when the app adds, removes or replaces columns or rows while it runs. They stayed where they were until something else changed.
- A `Grid` with many children that have a class such as `md:col-span-2` or `@md:col-span-2` no longer holds up the window at the breakpoint or when the container changes. With 2000 children this took several seconds.
- `accent-*`, `scrollbar-thumb-*` and `scrollbar-track-*` keep their colors when the app gives the control another `Resources` dictionary.
- `animate-spin`, `animate-ping` and `animate-bounce` start when a class such as `rotate-45` is taken out of the element. They stood still.
- A mask with `mask-clip-content` or `mask-origin-content` appears when an element gets room for its content, such as after the class is taken out and put back before the first layout. The element stayed without a mask.
- A `mask-*` class stays on the box of an element that also has a shadow or content that sticks out of it. The mask was moved and stretched, with `shadow-lg` by 22 px to the left.
- Sides of a border without a color class, as with `border-l-red-500` or `border-dashed`, have the color of the theme or style on a `TextBox`, `Button` or `CheckBox` too, also after a switch between light and dark. They had the color of the text.
- A `mask-*` class that replaces one with `mask-clip-content` or `mask-origin-content` shows when the padding goes at the same time. The old mask stayed.
- `decoration-wavy` moves the line when the font changes, and has it in the right place next to a class such as `font-mono`.
- A value or binding that the app set on the element itself is there again when a class for the same property is taken out, such as `Background="Lime"` after `bg-red-500`. The property was empty before, and a `TwoWay` binding wrote that to its source. A value that the app sets while the class is there stays too.
- `uppercase`, `indent-*`, `break-all`, `whitespace-*` and similar classes on a `TextBlock` with runs still work after it left the window and came back, as when tabs change.
- `uppercase`, `lowercase`, `capitalize` and `indent-*` on a `Button`, `TextBox` or `ComboBox` no longer use a little more memory each time they take effect, as with `hover:uppercase`. It was only freed together with the control.
- A value that the app or a control set with `SetCurrentValue` is there again when a class for the same property is taken out or its state ends, as with `hover:w-40`. The property went back to its style or default. The value comes back at once, also with `transition-*`.

## 12.0.0-preview.5 — 2026-12-26

When you upgrade from preview.4, check Breaking and Changed first: they list what can look or behave differently without a change to your classes. A class under Added that was ignored before, such as `absolute`, `sticky`, `order-2` in a `Grid` or `grayscale`, now has an effect where your app already uses it.

### Breaking

- In a `Grid` with `grid-cols-*` or `grid-rows-*`, children without a column or row go into the next free cell, as in CSS, and rows are added when they run out. They were all in the first cell before.
  - Children that should lie on top of each other need the same cell, such as `col-1 row-1`, or `absolute`.
  - A child with only a column, such as `col-2` or `Grid.Column="1"`, goes to the next row that is free there. Its row was the first one before. Set the row as well to keep it. The same goes for a child with only a row.
  - A `Grid` without these classes, and children with both a column and a row, stay as they are.

### Changed

- `col-start-*`, `row-start-*` and spans past the last track of such a `Grid` add the missing tracks. They ended at the last one before.
- `col-span-full` and `row-span-full` set the number of tracks of the `Grid` instead of 1000.
- `animate-spin`, `animate-ping` and `animate-bounce` add to the `Transform` of an element instead of replacing a part of it. `animate-ping` on an element with a `ScaleTransform` of 0.5 goes from 0.5 to 1; it went from 1 to 2 before. Remove the `Transform` for the old look.
- A ScrollViewer with snap points that the app sets no longer settles on a child after the mouse wheel when it has a class such as `bg-white` or `snap-center`. Add `snap-x`, `snap-y` or `snap-both` to get that back.
- A column or row of `grid-cols-*` or `grid-rows-*` that was resized, such as with a `GridSplitter`, keeps that size when the `Grid` gets another size or a breakpoint changes. It went back to the size in the class before.
- The package is marked as trimmable. An application that trims only marked assemblies (`TrimMode` `partial`) now trims this one too.

### Added

- `absolute` in a Panel or Grid, with `top-*`, `right-*`, `bottom-*`, `left-*` and `inset-*`. `static` undoes it.
- `accent-*`: the color of a CheckBox, RadioButton, ToggleSwitch, Slider and ProgressBar in FluentTheme and Fluent2Theme, also when a parent has the class.
- `auto-cols-*` and `auto-rows-*`: the size of the columns and rows that a `Grid` adds for its children.
- `backface-hidden` and `backface-visible`: whether an element is shown while a 3D rotation turns its back to the viewer.
- `bg-blend-*`: how the images and gradients of a background mix with each other and with its color.
- `break-all`, `break-keep` and `break-normal`: break a line after every letter, or only at spaces in Chinese, Japanese and Korean.
- `col-auto`, `col-start-auto`, `row-auto` and `row-start-auto`: the next free cell.
- `cursor-grab`, `cursor-grabbing`, `cursor-zoom-in`, `cursor-zoom-out`, `cursor-context-menu`, `cursor-cell` and `cursor-vertical-text`. Avalonia has no standard cursor for these, so Tailwind.Avalonia draws them: they do not match the look of the system and do not follow the cursor theme of the user.
- `grayscale`, `brightness-*`, `contrast-*`, `hue-rotate-*`, `invert`, `saturate-*` and `sepia` on an `Image` that shows a bitmap.
- `grid-flow-row`, `grid-flow-col`, `grid-flow-dense`, `grid-flow-row-dense` and `grid-flow-col-dense`: the order in which the cells of a `Grid` are filled.
- `indent-*` and `-indent-*`: start the first line of a text further in or out.
- `mask-subtract` and `mask-exclude`: cut one mask out of another, or hide where they overlap.
- `order-*` on a child of a `Grid`: when it is placed.
- `scrollbar-thumb-*` and `scrollbar-track-*`: the colors of scroll bars in FluentTheme and Fluent2Theme.
- `snap-start`, `snap-center`, `snap-end` and the new `snap-align-none` on a child of the scrolling panel, where they decide for that child. On a ScrollViewer they still count for every child.
- `snap-proximity`: only snaps when a stop is close. `snap-x`, `snap-y` and `snap-both` stay mandatory without it.
- `sticky` in a ScrollViewer, with `top-*`, `right-*`, `bottom-*`, `left-*` and `inset-*`: the element stays in sight while its parent does. `static` undoes it.
- `tab-*`: the width of a tab.
- `whitespace-pre-line`: shows several spaces as one and keeps the line breaks. `Text` stays as it is.
- `zoom-*` on a `LayoutTransformControl`: shows the content larger or smaller, together with the space it takes.

### Fixed

- `animate-spin`, `animate-ping` and `animate-bounce` keep a `RenderTransform` that the app sets while the animation runs, and no longer move other elements with the same transform.
- `antialiased`, `subpixel-antialiased` and `placeholder:text-*` keep a text rendering mode or placeholder opacity that the app sets while the class is there.
- Classes work in an application published with NativeAOT. Most of them, such as `bg-*`, `p-*` and `w-*`, were ignored there.
- `grid-cols-*` and `grid-rows-*` keep the columns and rows that the app adds while the class is there.

## 12.0.0-preview.4 — 2026-12-25

When you upgrade from preview.3, check Breaking and Changed first: they list what can look or behave differently without a change to your classes. A class under Added or Fixed that was ignored before, such as `uppercase` or `items-center` on a StackPanel, now has an effect where your app already uses it.

### Breaking

- `em` in brackets is the font size of the element, as in CSS, and follows it when it changes. It was always 16px before, so such a class can give another size now.
  - `text-5xl tracking-[-0.02em]` sets -0.96. It set -0.32 before.
  - Without a font size on the element or around it, `1em` is 12px, the default of Avalonia. Use `rem` or `px` for a size that does not depend on the font: `p-[1rem]` is always 16.
  - In `text-[1.5em]` it is the font size of the parent.
  - In `min-[40em]:` and the other breakpoints and container queries it stays 16px, as in CSS.
- The opacity after a color multiplies the alpha the color already has, as in Tailwind: `bg-transparent/50` stays transparent, and `bg-[#ff000080]/50` is a quarter opaque. It replaced the alpha before, so half-transparent colors with an opacity are more transparent now.

### Changed

- `gap-x-*`, `gap-y-*`, `space-x-*` and `space-y-*` on a StackPanel or WrapPanel follow its `Orientation`, also when that is written after the class or changes later. `gap-x-4` next to `Orientation="Horizontal"` could have no effect.
- `tracking-wide`, `leading-[1.5]` and the other classes that are relative to the font size follow a `FontSize` that is written after the class, set on a parent or changed later. They kept the size from when the class was applied.
- `shadow-*`, `ring-*`, `inset-shadow-*` and `inset-ring-*` show on a `Button`, `TextBox`, `ListBoxItem` and other controls that the theme draws with a `PART_ContentPresenter` or `PART_BorderElement`. They were ignored there, so a control that already has such a class now gets its shadow. The control no longer clips to its bounds then, unless `overflow-hidden` is there too.
- A `bg-<color>` shows through the transparent parts of a gradient or background image on the same element, as in CSS. It was not drawn before, so an element with both can look different.
- `font-sans` uses the Inter font that `WithInterFont()` adds to the application. It only looked for an installed Inter before, so text can change from a font such as Segoe UI to Inter.
- `mask-size-*`, `mask-repeat-*` and `mask-position-*` also apply to gradient classes such as `mask-b-from-50%`.

### Added

- `aspect-square`, `aspect-video`, `aspect-3/2`, `aspect-[4/3]` and `aspect-auto`: the height follows the width of the element, or the width a height that is set.
- Colors for single sides of a border, such as `border-t-red-500`, `border-x-transparent` and `border-s-current`.
- `border-dashed`, `border-dotted`, `border-double`, `border-solid`, `border-none` and `border-hidden`, and `divide-dashed` and its relatives.
- `items-*` on a Grid, StackPanel and WrapPanel, `justify-items-*` on a Grid, and `place-items-*` on all of these and FlexPanel. They align every child that does not align itself.
- `scroll-m-*` and `scroll-p-*` with all their sides. They keep space free around an element that is scrolled into view or snapped to.
- `decoration-wavy`.
- Every percentage for `font-stretch-*`, such as `font-stretch-90%`. A variable font shows exactly that width.
- `repeating-linear-gradient()`, `repeating-radial-gradient()` and `repeating-conic-gradient()` in `bg-[...]` and `mask-[...]`.
- `bg-clip-content`, `mask-clip-border`, `mask-clip-padding`, `mask-clip-content`, `mask-origin-border`, `mask-origin-padding` and `mask-origin-content`.
- `[&_Button]:` and `[&>Button]:` set a class on the matching elements inside or on the matching children.
- `uppercase`, `lowercase`, `capitalize` and `normal-case`, on a TextBlock, a `Run` or an element around it. They change what is shown and leave `Text` as it is.

### Fixed

- Adding or removing children stays fast in a panel with a `*:`, `**:` or `has-*` class. Each one made the class look at all the others again, so 2000 children took one to two seconds.
- An element with a `peer-*` class can be removed from its panel. It threw a `NullReferenceException`, also with `Children.Clear()`. The same happened with `first-of-type:`, `last-of-type:` and the other forms that end in `of-type` next to a `group-*` class.
- An element with an `outline` no longer stays in memory after it is removed from its parent.
- Underscores in an arbitrary color stand for spaces, as in Tailwind: `bg-[oklch(0.6_0.2_30)]`, `text-[rgb(255_0_0/50%)]`. Such a class was ignored.
- `translate-[-10px]`, `translate-x-[-10px]`, `translate-y-[-10px]` and `translate-z-[-10px]` move the element. They were ignored.
- `font-[/Assets/Fonts#Nunito]` and other relative addresses of a font are ignored with a warning. They threw an exception when the text was measured. Write the full `avares://` address.
- An element with `starting:hidden` is shown. It stayed hidden for good, and `hidden starting:block` could freeze the app. Neither `starting:hidden` nor `starting:block` has an effect now, as in CSS.

## 12.0.0-preview.3 — 2026-12-24

When you upgrade from preview.2, check Breaking and Changed first: they list what can look or behave differently without a change to your classes.

### Breaking

- A class without a variant stays while a control is hovered, pressed or focused, as in Tailwind. `bg-sky-600 text-white` on a `Button` stays blue with white text; FluentTheme's hover colors were shown on top before, and a focused `TextBox` turned white.
  - Such a button no longer changes color on hover by itself. Add `hover:bg-sky-700`.
  - The same goes for a class that only has a window or theme variant, such as `dark:bg-black` or `md:bg-sky-600`.
  - The class also wins over your own styles for those parts, such as `Button:pointerover /template/ ContentPresenter`. Use `hover:` classes for the same properties.
  - A control that is disabled, checked, selected or invalid still has the look of the theme.
- When several variants set the same thing, the same one now wins as in Tailwind's CSS:
  - A state wins over `dark:`. `hover:bg-red-500 dark:bg-black` is now red on hover in dark mode; it stayed black before. Add `dark:hover:bg-black` to keep it black.
  - Stacked states win over a single one. With `checked:hover:bg-red-500 active:bg-black`, a checked button that is pressed is now red; it was black before.
- The classes for the left and right side stay on that side of the screen in right-to-left layouts, as in CSS: `pl-*`, `pr-*`, `ml-*`, `mr-*`, `border-l-*`, `border-r-*`, `rounded-l-*`, `rounded-r-*`, `rounded-tl-*` and the other corners, and `left-*` and `right-*` in a `Canvas`. They were on the opposite side, because Avalonia draws right-to-left elements mirrored. Use `ps-*`, `ms-*`, `border-s-*`, `rounded-s-*` and `inset-s-*` for a side that follows the direction. Code that swapped left and right to work around this must swap them back.
- Classes that move, turn or paint something look the same in right-to-left layouts, as in CSS: `translate-x-*`, `rotate-*`, `skew-*`, `origin-*`, `transform-[...]`, `perspective-origin-*`, `animate-spin`, gradients, `bg-[url(...)]`, `bg-left` and the other positions, `mask-*`, `drop-shadow-[...]` and `object-left`. They were mirrored. Code that reversed them to work around this must change them back; use `rtl:` for a look that depends on the direction (`rtl:-translate-x-4`).

### Changed

- Gradients mix their colors in Oklab, as in Tailwind. The colors between the stops look different, usually brighter. Add `/srgb` for the old look (`bg-linear-to-r/srgb`). The brush also has more `GradientStops` than before.
- A gradient and a background image replace each other, so the last class wins. The image always won before.
- `bg-contain` repeats the image unless `bg-no-repeat` is there too, and `bg-center` and the other positions also apply to a repeated image, both as in CSS.
- `drop-shadow-*` on a `TextBlock` is no longer cut off at its bounds, unless `overflow-hidden` is there too.
- `underline`, `overline` and `line-through` are no longer cut off at the bounds of a `TextBlock` either. Lines with `underline-offset-4` were often not visible at all.
- `underline-offset-*` is the distance from the baseline of the text, as in CSS, so most lines move up a little. It was added to the place that the font recommends. It no longer moves an `overline` or `line-through`.
- A value set on a `Button`, `TextBox` or another control that the theme draws with a part of its template (`Background="Red"`) stays visible when a variant sets the same property, as on every other element. The variant won before.
- Code that reads what a class sets can find something else:
  - `Background` is a `DrawingBrush` for `bg-[url(...)]` at its natural size. It was an `ImageBrush`, which it still is with `bg-cover`.
  - In right-to-left layouts, `pl-4` sets the right side of `Padding`, and `translate-x-4` moves by -16, because Avalonia mirrors both.

### Added

- Breakpoints on every utility: `sm:`, `md:`, `lg:`, `xl:`, `2xl:`, `max-md:`, `min-[600px]:` and `max-[600px]:`. They follow the width of the window.
- `focus-within:` and `enabled:` on every utility.
- `group-*` and `peer-*` on every utility, for every state the element itself can use: `group-hover:text-white`, `peer-checked:block`. Mark the other element with `group` or `peer`, or with a name: `group/item` and `group-hover/item:underline`.
- Container queries on every utility: `@container` on an element, and `@md:`, `@max-md:`, `@[475px]:` and the others on anything inside. `@container/main` with `@md/main:` picks a container by its name. `w-[50cqw]` is half the width of the container.
- The other Tailwind variants on every utility:
  - `not-*`, `in-*` and `has-*`: `not-last:border-b`, `in-data-active:font-bold`, `has-checked:bg-sky-100`. They also work inside `group-*` and `peer-*` (`group-has-checked:underline`).
  - `*:` and `**:` set a class on the children or on everything inside: `*:p-4`.
  - `only:`, `empty:`, `nth-3:`, `nth-[2n+1]:`, `nth-last-*` and the forms that end in `of-type`.
  - `required:`, `optional:`, `valid:`, `invalid:`, `in-range:`, `out-of-range:`, `placeholder-shown:`, `indeterminate:`, `default:`, `read-only:`, `open:` and `visited:`.
  - `data-active:` and `data-[size=large]:`, which look for the style classes `data-active` and `data-size=large`, and `aria-selected:`, `aria-expanded:` and the other states.
  - `portrait:`, `landscape:`, `ltr:`, `rtl:` and `contrast-more:`.
  - `starting:` with `transition` animates how an element appears.
  - Your own selector: `[&.is-dragging]:opacity-50`.
- The important modifier: `p-4!` wins over every class without it, also over variants. `bg-sky-600!` on a button also hides the hover look of the theme.
- Percentages for padding and margin: `p-[10%]`, `mt-[5%]`, `-mx-[10%]`. As in CSS, they are part of the width in the parent, also for the top and bottom.
- Fractions, `full` and percentages for offsets in a `Canvas`: `left-1/2`, `top-full`, `inset-x-[10%]`, `-left-1/4`.
- Fractions, `full` and percentages of the element's own size for translations: `translate-x-1/2`, `-translate-y-full`, `translate-[10%]`. `left-1/2 top-1/2 -translate-1/2` centers an element in a `Canvas`.
- Auto margins: `mx-auto`, `ml-auto`, `mt-auto`, `m-auto` and the logical sides. They set the alignment; see Auto margins in the README.
- `w-fit`, `h-fit`, `h-min`, `h-max`, `size-fit` make an element as large as its content, and `min-w-auto` and `min-h-auto` remove a minimum. The `inline-*` and `block-*` names work too.
- `container` fills the parent up to the largest breakpoint that fits in the window.
- `h-lh`, `min-h-lh` and `max-h-lh`: the height of a line of text.
- Grid lines: `col-<n>`, `col-end-<n>`, negative lines (`-col-end-1`) and arbitrary values (`col-[1/3]`, `col-start-[2]`, `col-[span_2/-1]`), and the same for rows.
- Percentages, `fit-content()` and `minmax()` with a length as the maximum in `grid-cols-[...]` and `grid-rows-[...]`.
- `auto` and the logical sides `inset-s-*`, `inset-e-*`, `inset-bs-*` and `inset-be-*` for offsets in a `Canvas`.
- Negative `-space-x-*` and `-space-y-*`, which make the children overlap.
- `justify-start`, `justify-center`, `justify-end` and `justify-between` on a `WrapPanel`.
- `self-auto`, `justify-self-auto` and `place-self-auto` take back what an earlier class set.
- `object-[10px_20px]` places the picture of an `Image` at a distance from the left and top.
- `collapse`, which does the same as `invisible` because Avalonia has no table rows or columns.
- The text color as a color for more utilities: `bg-current`, `text-current`, `border-current`, `decoration-current`, `caret-current`, `fill-current` and `stroke-current`, also with an opacity (`bg-current/20`) and after `placeholder:` and `selection:`. An icon with `fill-current` follows the hover color of its button.
- The color of the parent: `bg-inherit`, `text-inherit`, `border-inherit`, `decoration-inherit`, `outline-inherit`, `divide-inherit`, `shadow-inherit`, `inset-shadow-inherit`, `ring-inherit`, `inset-ring-inherit` and `text-shadow-inherit`.
- Any font: `font-[Open_Sans]`, with fallbacks (`font-[Open_Sans,serif]`) or from the application (`font-[avares://MyApp/Assets/Fonts#Nunito]`).
- Font sizes as a percentage of the font size of the parent: `text-[120%]`, `text-[120%]/6`.
- Percentages for the named font widths: `font-stretch-75%`, `font-stretch-[62.5%]`.
- Negative letter spacing and underline offsets: `-tracking-[2px]`, `-tracking-wide`, `-underline-offset-2`, `underline-offset-[-3px]`.
- Logical corners: `rounded-s-lg`, `rounded-e-lg`, `rounded-ss-lg`, `rounded-se-lg`, `rounded-es-lg` and `rounded-ee-lg`. They follow the flow direction.
- Percentages for the border radius: `rounded-[25%]`, a part of the shorter side of the element.
- Interpolation modes for gradients: `/srgb`, `/hsl`, `/oklab`, `/oklch`, `/longer`, `/shorter`, `/increasing`, `/decreasing` and `/[in_hsl_longer_hue]`.
- Gradients written out as in CSS: `bg-linear-[25deg,red_5%,teal]`, `bg-radial-[circle_at_center]`, `bg-conic-[from_45deg,red,teal]` and `bg-[linear-gradient(...)]`, also several at once.
- `from-current` and `from-inherit`, and the same for `via-*` and `to-*`.
- `bg-none` takes a gradient or image away and keeps the color.
- `bg-size-[...]`, `bg-position-[...]`, `bg-repeat-x`, `bg-repeat-y`, `bg-repeat-round`, `bg-repeat-space` and `bg-origin-*`, for images and gradients.
- Shadows written out as in CSS: `shadow-[0_35px_35px_rgba(0,0,0,0.25)]`, `inset-shadow-[...]`, `text-shadow-[...]` and `drop-shadow-[...]`.
- Colors and opacity for drop shadows: `drop-shadow-indigo-500`, `drop-shadow-current`, `drop-shadow-inherit`, `drop-shadow-xl/50`.
- `mix-blend-*` on an `Image`.
- Masks: gradients in brackets (`mask-linear-[70deg,black,transparent]`, `mask-[linear-gradient(...)]`), several images at once, `mask-add`, `mask-intersect`, `mask-repeat-round` and `mask-repeat-space`.
- `object-[right_10px_bottom_5px]` places the picture of an `Image` at a distance from the named sides.
- `transition-[...]` animates the properties you name, by their CSS names: `transition-[width,height]`, `transition-[border-radius]`, `transition-[padding]`.
- `duration-initial` and `ease-initial` go back to the default timing, for example in a variant.
- Transforms written out as in CSS: `transform-[translateX(-50%)_rotate(12deg)]`, `transform-[perspective(300px)_rotateY(45deg)]`, `transform-[matrix(1,0.2,-0.2,1,0,0)]`.
- `scale-none` and `translate-none`.
- Percentages for scales, and a factor for each axis: `scale-[80%]`, `scale-[1.2_80%]`.
- `scheme-light-dark` follows the theme of the application, also inside an element with another scheme. `scheme-only-light` and `scheme-only-dark` do the same as `scheme-light` and `scheme-dark`.
- `snap-mandatory`. Snapping was already mandatory, so it changes nothing.

### Fixed

- `transform-none` takes back an earlier `skew-*`, `rotate-x-*`, `rotate-y-*` or `rotate-z-*`, also in a variant (`skew-x-12 hover:transform-none`). It had no effect next to them.
- A `Grid` measures its children again when a class changes the kind of a track, such as `grid-cols-[auto_1fr] hover:grid-cols-[40px_1fr]`. The column kept the width of its content.
- Shadows, rings, outlines and text shadows in the text color (`ring-2`, `shadow-current`) follow that color when a parent changes it. They kept the color from when the class was applied.
- `transition-*` animates what a variant changes on a control that the theme draws with a part of its template, such as a `Button`, `ToggleButton`, `ListBoxItem` or `TextBox`: `transition-colors bg-slate-600 hover:bg-emerald-600`. The new color was there at once, and only the way back was animated.
- `bg-[url(...)]` has its natural size on phones and other high-density screens. The image was drawn two or three times smaller there, with gaps between the tiles.
- `bg-repeat`, `bg-repeat-round`, `bg-size-[...]` and `mask-*` images have no thin lines between their tiles when a tile is not a whole number of device pixels, for example on a screen at 125% or 150%.
- `placeholder:text-<color>` shows the color as it is. FluentTheme drew it at half strength.

## 12.0.0-preview.2 — 2026-12-23

When you upgrade from preview.1, check Breaking and Changed first: they list what can look or behave differently without a change to your classes.

### Breaking

- Variants now apply in Tailwind v4.3's order: first, last, odd, even, checked, hover, focus, focus-visible, active, disabled. When both states hold, `active:` now wins over `focus:` and `focus-visible:`, and `hover:` wins over `checked:`.
- `border-s-*`, `border-e-*`, `ps-*`, `pe-*`, `ms-*` and `me-*` are on the correct side of the screen in right-to-left layouts. They were on the opposite side, because Avalonia draws right-to-left elements mirrored. Code that swapped the classes to work around this must swap them back.

### Changed

- Variants no longer add Avalonia Styles to the element.
- Removing `grid-cols-*` / `grid-rows-*` restores the definitions the `Grid` had before instead of leaving it empty.
- Numeric classes of the same kind replace each other (`tabular-nums proportional-nums`), as in Tailwind; the last one wins.
- `blur-*` and `backdrop-blur-*` are now as strong as in Tailwind. They were about a third of that, because Avalonia measures the blur radius differently from CSS, so existing blurs look stronger.
- `drop-shadow-*` is now as soft and wide as in Tailwind, for the same reason. Existing drop shadows spread about three times further from `drop-shadow-xl` up, and less than that for the smaller sizes.
- `shadow-*` and `inset-shadow-*` are now as soft as in Tailwind, for the same reason. The larger shadows look softer and wider.
- `ring-*` is drawn in front of `shadow-*`, as in Tailwind. The shadow used to darken the ring. The ring is therefore no longer the first entry in `BoxShadow`.
- `transition-transform` changes each transform class from its old to its new value, as in CSS, also when the two states have different kinds of transforms. Avalonia's own transition mixed the matrices then. Code that looks for a `TransformOperationsTransition` in `Transitions` no longer finds one.

### Added

- Every utility accepts the state and structural variants, not only colors and opacity: `hover:shadow-lg`, `hover:underline`, `focus:ring-2`, `hover:scale-105`, `disabled:hidden`, `hover:grid-cols-3`, `hover:animate-spin`. See Variants in the README for the limits.
- A variant adds to the base classes (`p-4 hover:pt-8`, `shadow-md hover:ring-2`, `rotate-45 hover:scale-105`), and variants whose states hold together all apply.
- Stacked variants: `hover:focus:bg-sky-500`, `checked:hover:font-bold`, `hover:placeholder:text-red-500`.
- `dark:` on every utility, also stacked (`dark:hover:bg-slate-700`). It follows the element's actual theme variant: the application, window or `ThemeVariantScope`, or the system theme.
- `focus:border-<number>`, `focus:rounded-*` and similar reach the template parts that FluentTheme styles itself, such as the border of a focused `TextBox`.
- The `mauve`, `olive`, `mist` and `taupe` color families that Tailwind added in v4.2, in every shade from 50 to 950 (`bg-mauve-500`, `text-taupe-200`).
- Named widths from Tailwind's container scale, `3xs` (256px) to `7xl` (1280px): `w-md`, `min-w-xs`, `max-w-2xl`, and the same for `inline-*`, `min-inline-*` and `max-inline-*`. Tailwind has none for heights or `size-*`.
- Fractions, percentages and viewport sizes: `w-1/2`, `h-[50%]`, `min-w-full`, `w-screen`, `max-h-dvh`, `size-1/2`, `w-[50vw]`, and the same for the other sizing utilities. They follow the parent or the window when it changes.
- Shadow colors: `shadow-<color>`, `inset-shadow-<color>` and an opacity on the size (`shadow-lg/50`, `inset-shadow-sm/20`).
- `inset-ring`, `inset-ring-<number>`, `inset-ring-[<px>]` and `inset-ring-<color>` draw a ring inside the element.
- `shadow-current`, `inset-shadow-current`, `ring-current` and `inset-ring-current` use the text color.
- Text shadows on `TextBlock`: `text-shadow-2xs` to `text-shadow-lg`, `text-shadow-none`, `text-shadow-<color>`, `text-shadow-current` and an opacity on the size (`text-shadow-lg/20`). They share the `Effect` property with `blur-*` and `drop-shadow-*`, so the last class wins. The `TextBlock` no longer clips to its bounds, so that the shadow is not cut off; `overflow-hidden` brings the clipping back.
- `bg-clip-border`, `bg-clip-padding` and `bg-clip-text`. The last one paints `text-transparent` text with the background (`bg-linear-to-r from-pink-500 to-violet-500 bg-clip-text text-transparent`).
- Gradient masks: `mask-t-*`, `mask-r-*`, `mask-b-*`, `mask-l-*`, `mask-x-*`, `mask-y-*`, `mask-linear-*`, `mask-radial-*` and `mask-conic-*`, each with `from-*` and `to-*` stops (`mask-b-from-50%`, `mask-r-to-[80px]`). Masks on one element combine as in Tailwind. `mask-none` removes them.
- Image masks: `mask-[url(avares://...)]` with `mask-auto`, `mask-cover`, `mask-contain`, `mask-size-[<value>]`, `mask-repeat`, `mask-repeat-x`, `mask-repeat-y`, `mask-no-repeat`, `mask-center` and the other positions, and `mask-position-[<value>]`.
- `decoration-double`. As with text shadows, the `TextBlock` no longer clips to its bounds.
- `antialiased` and `subpixel-antialiased`.
- Track lists for `Grid`: `grid-cols-[200px_1fr]`, `grid-rows-[auto_minmax(100px,1fr)]`, `grid-cols-[repeat(2,100px)_1fr]`. A track is a length, `<n>fr`, `auto`, `max-content` or a `minmax()` whose maximum is `<n>fr` or `auto`. Unlike CSS, an `fr` track can become smaller than its content, and an `auto` track does not grow to fill space that is left over.
- `grid-cols-none` and `grid-rows-none`.
- Gradient angles: `bg-linear-45`, `-bg-linear-45`, `bg-linear-[25deg]`.
- Radial and conic gradients: `bg-radial`, `bg-radial-[at_25%_25%]`, `bg-conic`, `bg-conic-180`, `-bg-conic-45`, `bg-conic-[from_45deg_at_25%_25%]`.
- Gradient stop positions: `from-10%`, `via-30%`, `to-90%`, `from-[12.5%]`.
- 3D rotation: `rotate-x-*` and `rotate-y-*`, and `rotate-z-*` in the plane. As in CSS, they are drawn flat unless the parent has a perspective: `perspective-near`, `perspective-[750px]`, `perspective-origin-top`, `perspective-origin-[25%_75%]`. `transition-transform` turns the element through the angles in between.
- Depth for children of a parent with a perspective: `translate-z-*`, `scale-z-*` and `scale-3d`. An element at or behind the viewer is not drawn.
- Rotation around any axis: `rotate-[x_45deg]`, `rotate-[1_1_0_45deg]`.
- `rotate-none`.
- Transform origins in brackets: `origin-[33%_75%]`, `origin-[10px_20px]`.
- Easings in brackets: `ease-[cubic-bezier(0.95,0.05,0.795,0.035)]`, `ease-[linear(0,0.25_75%,1)]`, `ease-[steps(4)]` and the CSS keywords.
- Outlines: `outline`, `outline-<number>`, `outline-[<px>]`, `outline-<color>`, `outline-offset-<number>` and the styles `outline-solid`, `outline-dashed`, `outline-dotted`, `outline-double`, `outline-none` and `outline-hidden`. An outline width or style also replaces the focus adorner of the theme.
- Dividers between the children of a panel or the items of an `ItemsControl`: `divide-x`, `divide-y`, `divide-x-<number>`, `divide-x-[<px>]`, `divide-x-reverse`, `divide-y-reverse`, `divide-<color>` and `divide-current`. They set the border of every child but the last, so a child needs a border: put a `TextBlock` or a panel in a `Border`.
- `sr-only` hides an element but keeps it available to screen readers. `not-sr-only` undoes it, also in a variant (`focus:not-sr-only`).
- `whitespace-pre` and `whitespace-pre-wrap`.
- `wrap-break-word`, `wrap-anywhere` and `wrap-normal`.
- `align-baseline`, `align-top`, `align-middle`, `align-bottom`, `align-text-top`, `align-text-bottom`, `align-sub` and `align-super`, for inlines such as `Run`.
- `overflow-auto` and `overflow-scroll` set the scroll bars of both axes of a `ScrollViewer`.
- `scrollbar-none` hides the scroll bars of a `ScrollViewer` and keeps it scrollable. `scrollbar-auto` undoes it.
- `snap-always` keeps a touch fling from skipping snap points, for the whole `ScrollViewer`. `snap-normal` undoes it.
- More cursors: `cursor-alias`, `cursor-copy`, `cursor-no-drop`, `cursor-all-scroll`, `cursor-col-resize`, `cursor-row-resize` and the edge and corner cursors, such as `cursor-n-resize`, `cursor-se-resize` and `cursor-nwse-resize`.
- Editor completion for `tw:Tw.Class` in Visual Studio 2026 and Visual Studio Code, as extensions that are built and installed separately. See [editors](https://github.com/JuenTingShie/Tailwind.Avalonia/tree/main/editors).

### Fixed

- Gradients that fade to transparent (a missing `from-*` / `to-*`, or `from-transparent`, `via-transparent`, `to-transparent`) keep their color instead of turning whitish on the way.
- `shadow-*` and `inset-shadow-*` are no longer almost invisible on phones and other high-density screens. Avalonia does not scale the shadow offset with the pixel density, so Tw now does. The offset in `BoxShadow` is therefore larger than the CSS number on such a screen.
- `leading-0`, `text-sm/0`, `text-[0px]` and other zero line heights and font sizes no longer throw. Avalonia accepts neither as 0, so they become 0.001px.
- A value that the element's property does not accept is ignored with a warning instead of throwing.
- `inset-shadow-*` starts at the inner edge of a `border-<number>` instead of halfway under it.
- Positions in brackets accept `0` without a unit: `object-[0_50%]`.

## 12.0.0-preview.1 — 2026-12-23

The first public release. From this version on, the major version follows Avalonia: 12.x supports Avalonia 12. The versions listed below it were never published.

The project is now under the MIT license, which also covers every earlier commit and version.

### Breaking — aligned with Tailwind CSS v4.3

Classes that are not part of Tailwind v4.3 are no longer recognized (they log the usual unrecognized-token warning):

- `pressed:` → use `active:` (still maps to Avalonia's `:pressed`).
- `selection-<color>` → `selection:bg-<color>` (and new `selection:text-<color>` for SelectionForegroundBrush).
- `placeholder-<color>` → `placeholder:text-<color>`.
- `bg-gradient-to-*` → `bg-linear-to-*`.
- `leading-tight` / `snug` / `normal` / `relaxed` / `loose` → `leading-<n>`, `leading-[<value>]` or `text-<size>/<n>` (`leading-none` stays).
- Bare `rounded`, `blur`, `drop-shadow` → `rounded-sm`, `blur-sm`, `drop-shadow-sm` (v4 renamed them).
- `shadow-inner` → `inset-shadow-sm`.
- `psv-*`, `pev-*`, `msv-*`, `mev-*` (never Tailwind classes) → use `ps-*`/`pe-*`/`ms-*`/`me-*` or physical sides.

Values now follow the v4 theme:

- Named text sizes set their line height too (`text-sm` → 14px on a 20px line). `leading-*` or `text-<size>/<n>` overrides it in any order; `text-[<value>]` leaves it alone.
- A ring without a color uses currentColor (the text color) instead of blue-500.
- Spacing utilities accept any multiple of 0.25 (`p-13`, `w-17`), not only the v3 table.
- `ring-<number>`, `decoration-<number>`, `underline-offset-<number>` and `stroke-<number>` accept any number.
- Added `drop-shadow-none`.

### Changed

- The package now requires Avalonia 12.2.2 or later.
- Inside a `FlexPanel`, `self-*` and `place-self-*` set `Flex.AlignSelf` instead of `VerticalAlignment` / `HorizontalAlignment`, and `justify-self-*` has no effect, as in a CSS flex container.

### Added

- Flexbox utilities for Avalonia's `FlexPanel`:
  - Container: `flex-wrap`, `flex-nowrap`, `flex-wrap-reverse`, `flex-row-reverse`, `flex-col-reverse`, `justify-*`, `items-*`, `content-*` and `place-content-*`. `flex-row`, `flex-col`, `gap-*` and `space-*` work on `FlexPanel` too. The `baseline` and `-safe` values are not supported, and other panels ignore the new classes with a warning.
  - Children: `flex-<number>`, `flex-<fraction>`, `flex-auto`, `flex-initial`, `flex-none`, `flex-[<value>]`, `grow`, `grow-*`, `shrink`, `shrink-*`, `basis-*` and `order-*`. `grow`, `shrink` and `basis-*` win over `flex-*` in any class order.
  - Limits of Avalonia 12.2.2's `FlexPanel`: a line that is exactly full also wraps, so two `basis-1/2` children in a `flex-wrap` panel do not share a line. When the main axis is unbounded, `flex-<number>` children collapse to zero and a percentage basis throws during measure.
- `object-position` utilities for `Image`: `object-top-left`, `object-top`, `object-top-right`, `object-left`, `object-center`, `object-right`, `object-bottom-left`, `object-bottom`, `object-bottom-right` and `object-[<x>_<y>]` with keywords and percentages (`object-[25%_75%]`, `object-[left_bottom]`). Avalonia's `Image` always centers its bitmap, so the position is applied per axis. Where the bitmap overflows the box (`object-cover`, `object-none` on a small box) the cropped window moves, and any percentage is exact. Where the bitmap is smaller than the box the `Image` control is placed with `HorizontalAlignment` / `VerticalAlignment`, so a percentage snaps to the nearest of 0%, 50% and 100%. Lengths (`object-[10px_20px]`) and `object-(<custom-property>)` are not supported, and a non-`Image` element ignores the utility with a warning. While a position other than `object-center` is active, `Image.Source` holds a thin wrapper around the original image (bindings keep working, and removing the class restores the original).
- `backdrop-blur-xs` to `backdrop-blur-3xl`, `backdrop-blur-none` and `backdrop-blur-[<value>]` — set a `BlurEffect` on `Visual.BackdropEffect` (Avalonia 12.2), independent of `blur-*` and `drop-shadow-*`. Avalonia blurs the element's whole rectangle, so add `overflow-hidden` to a `Border` with `rounded-*` to clip the blur to its corners.

## 2.1.0 — 2026-08-27

### Added

- `rounded-*` utility (border-radius) — bare `rounded` (0.25rem/4px, Tailwind's `--radius` default), named scale (`rounded-xs` through `rounded-4xl`, `rounded-none`, `rounded-full`), arbitrary values (`rounded-[6px]`), physical sides (`rounded-t-*`/`r-*`/`b-*`/`l-*`), and physical corners (`rounded-tl-*`/`tr-*`/`br-*`/`bl-*`). No logical corner variants (`rounded-s-*`, `rounded-ss-*`, ...) and no hover/pressed/focus variant support.
- `border-*` utility (border-width) — bare `border`/`border-t`/etc. (1px, Tailwind's `--default-border-width`), non-negative integer values (`border-2`), arbitrary values (`border-[3px]`), physical sides, axis (`border-x-*`/`y-*`), and logical inline/block edges (`border-s-*`/`e-*`/`bs-*`/`be-*`), sharing RTL-aware logical-edge behavior with the existing margin/padding utilities. No hover/pressed/focus variant support.

## 2.0.0 — 2026-08-20

### Added

- `opacity-*` utility (e.g. `opacity-50`) — sets the element's `Opacity` property from a `0`-`100` percent value, same syntax as the existing color-utility alpha modifier (`bg-black/50`).
- `hover:`, `pressed:`, and `focus:` variants for color utilities (`bg-`, `text-`, `border-`) and `opacity-*`, backed by Avalonia's `:pointerover`/`:pressed`/`:focus` selectors (e.g. `bg-blue-500 hover:bg-blue-700`). Not supported for spacing, sizing, or font-size utilities in this release.
- When multiple variant pseudo-classes are active at once (e.g. hovering while pressed), the variant declared later — order is `hover` < `pressed` < `focus` — wins.

### Breaking

- `bg-*`, `text-*`, `border-*` (and the new `opacity-*`) utilities now resolve through per-element Avalonia `Style` objects instead of `SetValue`, so hover/pressed/focus variants can out-rank the base value (Avalonia always ranks a local value set via `SetValue` above any style trigger, regardless of selector, so this was structurally required). **Consequence:** these properties only reflect their resolved value once Avalonia's style engine has run for that element (e.g. `element.ApplyStyling()`, or a normal layout pass once attached to a visual tree), not immediately after `Tw.Class` changes. Any code that reads `Background`/`Foreground`/`BorderBrush`/`Opacity` right after setting `Tw.Class`, before styles have been applied, will now see the previous (or default) value instead of the new one. Elements attached to a running visual tree are unaffected — layout always runs before paint.
- Spacing, sizing, and font-size utilities are unaffected — they still resolve synchronously via `SetValue`.

## 1.0.0 — 2026-08-19

### Breaking

- Removed `ColorResourceDictionary`, `SpacingResourceDictionary`, and `FontSizeResourceDictionary`, and the `Themes/Tailwind.axaml` resource dictionary that merged them. These generated hundreds of named `{StaticResource ...}` keys (`Margin8`, `Width24`, `FontSizeLg`, `BrushSky500`, etc.) as an alternative to `tw:Tw.Class`.
- **Migration:** replace `Margin="{StaticResource Margin8}"` with `tw:Tw.Class="m-8"` (and the equivalent for padding, width, height, font-size, and color resources — see the README/sample docs for the full utility token reference). Remove any `<ResourceInclude Source="avares://Tailwind.Avalonia/Themes/Tailwind.axaml" />` from your app's resources; it no longer exists.
- This is the first version this package has explicitly declared.
