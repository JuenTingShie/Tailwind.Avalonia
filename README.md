# Tailwind.Avalonia

Tailwind-style utility classes for Avalonia, applied via `tw:Tw.Class="..."` on any `AvaloniaObject`.

[Live sample](http://tailwind-avalonia.sating.cc/) · [Changelog](https://github.com/JuenTingShie/Tailwind.Avalonia/blob/main/CHANGELOG.md)

## Versions

The major version follows Avalonia.

| Tailwind.Avalonia | Avalonia        | Tailwind CSS | .NET |
| ----------------- | --------------- | ------------ | ---- |
| 12.0.x            | 12.2.2 or later | v4.3         | 10   |

## Installation

The package is distributed through [GitHub Releases](https://github.com/JuenTingShie/Tailwind.Avalonia/releases), not nuget.org. The `Tailwind.Avalonia` package on nuget.org is a different, unrelated project.

1. Download the `.nupkg` file from a release into a folder of your solution, such as `packages`.
2. Add that folder as a package source in a `nuget.config` next to your solution. The source mapping makes sure `Tailwind.Avalonia` only ever comes from that folder:

   ```xml
   <?xml version="1.0" encoding="utf-8"?>
   <configuration>
     <packageSources>
       <clear />
       <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
       <add key="local" value="./packages" />
     </packageSources>
     <packageSourceMapping>
       <packageSource key="nuget.org">
         <package pattern="*" />
       </packageSource>
       <packageSource key="local">
         <package pattern="Tailwind.Avalonia" />
       </packageSource>
     </packageSourceMapping>
   </configuration>
   ```

3. Add the package to your project:

   ```shell
   dotnet add package Tailwind.Avalonia --version 12.0.0-preview.1
   ```

## Usage

Add the namespace and set `tw:Tw.Class` on any control:

```xml
<Window
    xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:tw="using:Tailwind.Avalonia"
    x:Class="MyApp.MainWindow">
    <Border tw:Tw.Class="m-4 p-6 rounded-lg bg-slate-800 shadow-md">
        <StackPanel tw:Tw.Class="flex-col gap-3">
            <TextBlock tw:Tw.Class="text-xl font-bold text-white" Text="Hello" />
            <Button tw:Tw.Class="bg-sky-600 hover:bg-sky-500 text-white" Content="Click me" />
        </StackPanel>
    </Border>
</Window>
```

Classes that are not recognized, or that the control has no matching property for, are ignored and logged as a warning under the `Tailwind.Avalonia` log area.

## Utility coverage

Tracks the [Tailwind CSS v4.3](https://tailwindcss.com/docs) documentation's utility sections. Checked = implemented in this library. The Notes column says how a utility maps to Avalonia and which platforms it works on (every implemented utility is built on core Avalonia properties, so desktop, Browser and mobile targets are all supported), or why a utility is not implemented: *No Avalonia equivalent* means the concept does not exist in Avalonia, *Not applicable* means it belongs to web-only layout, and *Feasible* / *Not implemented* mark utilities that could be added later.

### Layout

| Utility                     | Implemented | Notes                                                                                                      |
| --------------------------- | :---------: | ---------------------------------------------------------------------------------------------------------- |
| aspect-ratio                |             | No Avalonia equivalent (no intrinsic-ratio layout property)                                                |
| columns                     |             | No Avalonia equivalent (no CSS multi-column layout)                                                        |
| break-after                 |             | No Avalonia equivalent (no fragmentation)                                                                  |
| break-before                |             | No Avalonia equivalent (no fragmentation)                                                                  |
| break-inside                |             | No Avalonia equivalent (no fragmentation)                                                                  |
| box-decoration-break        |             | No Avalonia equivalent (no fragmentation)                                                                  |
| box-sizing                  |             | Not applicable: Avalonia's layout model has no box-sizing switch                                           |
| display                     |     ✅      | All platforms                                                                                              |
| float                       |             | No Avalonia equivalent                                                                                     |
| clear                       |             | No Avalonia equivalent                                                                                     |
| isolation                   |             | Not applicable: no stacking contexts beyond ZIndex                                                         |
| object-fit                  |     ✅      | Image.Stretch                                                                                              |
| object-position             |     ➖      | Partial: Image only; crop window moves, fitted bitmap uses H/V alignment (% snaps to 0/50/100%); no lengths|
| overflow                    |     ✅      | All platforms                                                                                              |
| overscroll-behavior         |     ✅      | ScrollViewer.IsScrollChainingEnabled                                                                       |
| position                    |     ➖      | Partial: top/right/bottom/left position Canvas children; relative/absolute/fixed/sticky have no equivalent |
| top / right / bottom / left |     ✅      | Canvas children only                                                                                       |
| visibility                  |     ✅      | invisible = Opacity 0 + IsHitTestVisible false (keeps layout); visible undoes it; no collapse              |
| z-index                     |     ✅      | z-<n>, -z-<n>, z-[<n>], z-auto                                                                             |

### Flexbox & Grid

| Utility               | Implemented | Notes                                                                          |
| --------------------- | :---------: | ------------------------------------------------------------------------------ |
| flex-basis            |     ✅      | FlexPanel children (Flex.Basis); a percentage needs a bounded main axis        |
| flex-direction        |     ✅      | StackPanel / WrapPanel orientation; FlexPanel also supports the -reverse forms |
| flex-wrap             |     ✅      | FlexPanel only (WrapPanel always wraps); an exactly full line also wraps       |
| flex                  |     ✅      | FlexPanel children; flex-<n> needs a bounded main axis                         |
| flex-grow             |     ✅      | FlexPanel children (Flex.Grow)                                                 |
| flex-shrink           |     ✅      | FlexPanel children (Flex.Shrink)                                               |
| order                 |     ✅      | FlexPanel children (Flex.Order)                                                |
| grid-template-columns |     ✅      | All platforms                                                                  |
| grid-column           |     ✅      | All platforms                                                                  |
| grid-template-rows    |     ✅      | All platforms                                                                  |
| grid-row              |     ✅      | All platforms                                                                  |
| grid-auto-flow        |             | No Avalonia equivalent (Grid has no implicit tracks)                           |
| grid-auto-columns     |             | No Avalonia equivalent (Grid has no implicit tracks)                           |
| grid-auto-rows        |             | No Avalonia equivalent (Grid has no implicit tracks)                           |
| gap                   |     ✅      | StackPanel, WrapPanel, Grid and FlexPanel spacing                              |
| justify-content       |     ➖      | Partial: FlexPanel only; no baseline or -safe values                           |
| justify-items         |             | No Avalonia equivalent; use justify-self-* on the children                     |
| justify-self          |     ✅      | HorizontalAlignment; no effect inside a FlexPanel, as in CSS                   |
| align-content         |     ➖      | Partial: FlexPanel only; no baseline                                           |
| align-items           |     ➖      | Partial: FlexPanel only; no baseline or -safe values                           |
| align-self            |     ✅      | VerticalAlignment; Flex.AlignSelf inside a FlexPanel                           |
| place-content         |     ➖      | Partial: FlexPanel only; no baseline or -safe values                           |
| place-items           |             | No Avalonia equivalent; use place-self-* on the children                       |
| place-self            |     ✅      | Both alignment properties; Flex.AlignSelf inside a FlexPanel                   |

### Spacing

| Utility       | Implemented | Notes                                                                                              |
| ------------- | :---------: | -------------------------------------------------------------------------------------------------- |
| padding       |     ✅      | Any multiple of 0.25 on the 4px spacing scale and arbitrary values (no p-(--var))                  |
| margin        |     ✅      | All platforms; m-auto / mx-auto are not supported (use HorizontalAlignment)                        |
| space-between |     ✅      | space-x-* / space-y-* set panel spacing like gap-*; -space-* and space-*-reverse are not supported |

### Sizing

| Utility         | Implemented | Notes                                                                                                               |
| --------------- | :---------: | ------------------------------------------------------------------------------------------------------------------- |
| width           |     ✅      | Numeric scale, arbitrary values, auto and full; no fractions, screen/min/max/fit keywords or named sizes (max-w-md) |
| min-width       |     ✅      | Numeric scale, arbitrary values, auto and full; no fractions, screen/min/max/fit keywords or named sizes (max-w-md) |
| max-width       |     ✅      | Numeric scale, arbitrary values, none and full; no fractions, screen keywords or named sizes (max-w-md)             |
| height          |     ✅      | Numeric scale, arbitrary values, auto and full; no fractions, screen/min/max/fit keywords or named sizes (max-w-md) |
| min-height      |     ✅      | Numeric scale, arbitrary values, auto and full; no fractions, screen/min/max/fit keywords or named sizes (max-w-md) |
| max-height      |     ✅      | Numeric scale, arbitrary values, none and full; no fractions, screen keywords or named sizes (max-w-md)             |
| size            |     ✅      | Numeric scale, arbitrary values, auto and full; no fractions or screen keywords                                     |
| inline-size     |     ✅      | All platforms                                                                                                       |
| min-inline-size |     ✅      | All platforms                                                                                                       |
| max-inline-size |     ✅      | All platforms                                                                                                       |
| block-size      |     ✅      | All platforms                                                                                                       |
| min-block-size  |     ✅      | All platforms                                                                                                       |
| max-block-size  |     ✅      | All platforms                                                                                                       |

### Typography

| Utility                   | Implemented | Notes                                                                                               |
| ------------------------- | :---------: | --------------------------------------------------------------------------------------------------- |
| font-family               |     ✅      | font-sans / serif / mono fallback stacks                                                            |
| font-size                 |     ✅      | Scale (with each size's v4 line height) and arbitrary values; text-<size>/<line-height> sets both   |
| font-smoothing            |             | Not implemented: the text rendering mode is not a public AvaloniaProperty in Avalonia 12            |
| font-style                |     ✅      | All platforms                                                                                       |
| font-weight               |     ✅      | Named weights and font-[1..1000]                                                                    |
| font-stretch              |     ✅      | All platforms; visible only if the font provides the width variant                                  |
| font-variant-numeric      |     ✅      | All platforms; visible only if the font provides the OpenType feature                               |
| font-feature-settings     |     ✅      | font-features-[tag,tag=0]; visible only if the font provides the feature                            |
| letter-spacing            |     ✅      | All platforms                                                                                       |
| line-clamp                |     ✅      | line-clamp-<n>, line-clamp-[<n>], line-clamp-none                                                   |
| line-height               |     ✅      | leading-<n> (spacing scale), leading-[<px                                                           |
| list-style-image          |             | No Avalonia equivalent (no list markers)                                                            |
| list-style-position       |             | No Avalonia equivalent (no list markers)                                                            |
| list-style-type           |             | No Avalonia equivalent (no list markers)                                                            |
| text-align                |     ✅      | All platforms                                                                                       |
| color                     |     ✅      | All platforms                                                                                       |
| text-decoration-line      |     ✅      | All platforms                                                                                       |
| text-decoration-color     |     ✅      | All platforms                                                                                       |
| text-decoration-style     |     ✅      | solid / dotted / dashed only; double and wavy have no Avalonia equivalent                           |
| text-decoration-thickness |     ✅      | decoration-<number>, decoration-[<px>], decoration-auto / from-font                                 |
| text-underline-offset     |     ✅      | underline-offset-<number>, underline-offset-[<px>], underline-offset-auto                           |
| text-transform            |             | No Avalonia equivalent                                                                              |
| text-overflow             |     ✅      | All platforms                                                                                       |
| text-wrap                 |     ✅      | text-wrap / text-nowrap / text-ellipsis / text-clip; text-balance and text-pretty are not supported |
| text-indent               |             | No Avalonia equivalent                                                                              |
| tab-size                  |             | No Avalonia equivalent                                                                              |
| vertical-align            |             | No Avalonia equivalent for inline text                                                              |
| white-space               |     ➖      | Partial: whitespace-nowrap / whitespace-normal only (see also text-wrap); pre-* are not supported   |
| word-break                |             | No Avalonia equivalent (only TextWrapping)                                                          |
| overflow-wrap             |             | No Avalonia equivalent (only TextWrapping)                                                          |
| hyphens                   |             | No Avalonia equivalent                                                                              |
| content                   |             | Not applicable: no generated content                                                                |

### Backgrounds

| Utility               | Implemented | Notes                                                                                          |
| --------------------- | :---------: | ---------------------------------------------------------------------------------------------- |
| background-attachment |             | No Avalonia equivalent                                                                         |
| background-clip       |             | No Avalonia equivalent                                                                         |
| background-color      |     ✅      | All platforms                                                                                  |
| background-image      |     ✅      | Gradients (bg-linear-to-*) and images (bg-[url(avares://...)]); remote URLs are not downloaded |
| background-origin     |             | No Avalonia equivalent: the Background always covers the border box                            |
| background-position   |     ✅      | bg-center / top / bottom / left / right and corners via ImageBrush alignment                   |
| background-repeat     |     ✅      | bg-repeat / bg-no-repeat only (no repeat-x / -y / -round / -space)                             |
| background-size       |     ✅      | bg-cover / bg-contain / bg-auto via ImageBrush.Stretch                                         |

### Borders

| Utility        | Implemented | Notes                                                                              |
| -------------- | :---------: | ---------------------------------------------------------------------------------- |
| border-radius  |     ✅      | All platforms                                                                      |
| border-width   |     ✅      | All platforms                                                                      |
| border-color   |     ✅      | All platforms                                                                      |
| border-style   |             | Wontfix (#58): Avalonia borders are always solid                                   |
| outline-width  |             | Not implemented: no outline primitive; ring-* covers the common use                |
| outline-color  |             | Not implemented: no outline primitive; ring-* covers the common use                |
| outline-style  |             | Not implemented: no outline primitive; ring-* covers the common use                |
| outline-offset |             | Not implemented: no outline primitive; ring-* covers the common use                |
| divide-width   |             | Not implemented: no between-children borders (add borders to the children instead) |
| divide-color   |             | Not implemented: no between-children borders (add borders to the children instead) |
| divide-style   |             | Not implemented: no between-children borders; borders are always solid             |

### Effects

| Utility               | Implemented | Notes                                                                     |
| --------------------- | :---------: | ------------------------------------------------------------------------- |
| box-shadow            |     ✅      | All platforms                                                             |
| inset-shadow          |     ✅      | All platforms                                                             |
| ring                  |     ✅      | ring-<number>, ring-[<px>], ring-<color>; default color currentColor (v4) |
| text-shadow           |             | No Avalonia equivalent                                                    |
| opacity               |     ✅      | opacity-<0-100> and opacity-[<fraction or %>]                             |
| mix-blend-mode        |             | No Avalonia equivalent                                                    |
| background-blend-mode |             | No Avalonia equivalent                                                    |
| mask-clip             |             | No Avalonia equivalent for CSS masks                                      |
| mask-composite        |             | No Avalonia equivalent for CSS masks                                      |
| mask-image            |             | No Avalonia equivalent for CSS masks                                      |
| mask-mode             |             | No Avalonia equivalent for CSS masks                                      |
| mask-origin           |             | No Avalonia equivalent for CSS masks                                      |
| mask-position         |             | No Avalonia equivalent for CSS masks                                      |
| mask-repeat           |             | No Avalonia equivalent for CSS masks                                      |
| mask-size             |             | No Avalonia equivalent for CSS masks                                      |
| mask-type             |             | No Avalonia equivalent for CSS masks                                      |

### Filters

| Utility                      | Implemented | Notes                                                            |
| ---------------------------- | :---------: | ---------------------------------------------------------------- |
| filter (blur)                |     ✅      | BlurEffect; verified in the Browser build                        |
| filter (brightness)          |             | No Avalonia equivalent (only blur and drop-shadow effects exist) |
| filter (contrast)            |             | No Avalonia equivalent (only blur and drop-shadow effects exist) |
| filter (drop-shadow)         |     ✅      | DropShadowEffect                                                 |
| filter (grayscale)           |             | No Avalonia equivalent (only blur and drop-shadow effects exist) |
| filter (hue-rotate)          |             | No Avalonia equivalent (only blur and drop-shadow effects exist) |
| filter (invert)              |             | No Avalonia equivalent (only blur and drop-shadow effects exist) |
| filter (saturate)            |             | No Avalonia equivalent (only blur and drop-shadow effects exist) |
| filter (sepia)               |             | No Avalonia equivalent (only blur and drop-shadow effects exist) |
| backdrop-filter (blur)       |     ✅      | Visual.BackdropEffect; add overflow-hidden to clip to rounded-*  |
| backdrop-filter (brightness) |             | No Avalonia equivalent                                           |
| backdrop-filter (contrast)   |             | No Avalonia equivalent                                           |
| backdrop-filter (grayscale)  |             | No Avalonia equivalent                                           |
| backdrop-filter (hue-rotate) |             | No Avalonia equivalent                                           |
| backdrop-filter (invert)     |             | No Avalonia equivalent                                           |
| backdrop-filter (opacity)    |             | No Avalonia equivalent                                           |
| backdrop-filter (saturate)   |             | No Avalonia equivalent                                           |
| backdrop-filter (sepia)      |             | No Avalonia equivalent                                           |

### Tables

| Utility         | Implemented | Notes                           |
| --------------- | :---------: | ------------------------------- |
| border-collapse |             | Not applicable: no table layout |
| border-spacing  |             | Not applicable: no table layout |
| table-layout    |             | Not applicable: no table layout |
| caption-side    |             | Not applicable: no table layout |

### Transitions & Animation

| Utility                    | Implemented | Notes                                                                                                                  |
| -------------------------- | :---------: | ---------------------------------------------------------------------------------------------------------------------- |
| transition-property        |     ✅      | All platforms                                                                                                          |
| transition-behavior        |             | Not applicable: Avalonia transitions have no discrete-behavior mode                                                    |
| transition-duration        |     ✅      | All platforms                                                                                                          |
| transition-timing-function |     ✅      | All platforms                                                                                                          |
| transition-delay           |     ✅      | All platforms                                                                                                          |
| animation                  |     ✅      | animate-spin / ping / pulse / bounce / none, tuned with duration-*, delay-*, ease-*; Avalonia Animation, all platforms |

### Transforms

| Utility             | Implemented | Notes                                                                 |
| ------------------- | :---------: | --------------------------------------------------------------------- |
| backface-visibility |             | No Avalonia equivalent (2D transforms only)                           |
| perspective         |             | No Avalonia equivalent (2D transforms only)                           |
| perspective-origin  |             | No Avalonia equivalent (2D transforms only)                           |
| rotate              |     ✅      | Degrees; arbitrary values accept deg, rad, grad and turn              |
| scale               |     ✅      | All platforms                                                         |
| skew                |     ✅      | Degrees; arbitrary values accept deg, rad, grad and turn              |
| transform           |     ✅      | transform-none only; transforms come from rotate/scale/skew/translate |
| transform-origin    |     ✅      | All platforms                                                         |
| transform-style     |             | No Avalonia equivalent (2D transforms only)                           |
| translate           |     ✅      | All platforms                                                         |
| zoom                |             | No Avalonia equivalent (use Viewbox or LayoutTransformControl)        |

### Interactivity

| Utility           | Implemented | Notes                                                                                                  |
| ----------------- | :---------: | ------------------------------------------------------------------------------------------------------ |
| accent-color      |             | No Avalonia equivalent (colors come from theme resources)                                              |
| appearance        |             | No Avalonia equivalent                                                                                 |
| caret-color       |     ✅      | TextBox and SelectableTextBlock                                                                        |
| color-scheme      |     ✅      | RequestedThemeVariant; effective on ThemeVariantScope or Window                                        |
| cursor            |     ✅      | All platforms                                                                                          |
| field-sizing      |             | No Avalonia equivalent                                                                                 |
| pointer-events    |     ✅      | All platforms                                                                                          |
| resize            |             | No Avalonia equivalent                                                                                 |
| scroll-behavior   |             | No Avalonia equivalent                                                                                 |
| scrollbar-color   |             | No Avalonia equivalent (theme-controlled)                                                              |
| scrollbar-width   |             | No Avalonia equivalent (theme-controlled)                                                              |
| scrollbar-gutter  |             | No Avalonia equivalent (theme-controlled)                                                              |
| scroll-margin     |             | No Avalonia equivalent                                                                                 |
| scroll-padding    |             | No Avalonia equivalent                                                                                 |
| scroll-snap-align |     ✅      | snap-start / center / end apply to the whole ScrollViewer, not each child                              |
| scroll-snap-stop  |             | Not implemented: Avalonia sets snap points on the ScrollViewer, not per child, so CSS semantics differ |
| scroll-snap-type  |     ✅      | snap-x / snap-y / snap-both / snap-none; always mandatory; also snaps after wheel/scrollbar scrolling  |
| touch-action      |             | No Avalonia equivalent                                                                                 |
| user-select       |             | No Avalonia equivalent (selection depends on the control type)                                         |
| will-change       |             | Not applicable                                                                                         |

### SVG

| Utility      | Implemented | Notes                                                  |
| ------------ | :---------: | ------------------------------------------------------ |
| fill         |     ✅      | Shape controls only                                    |
| stroke       |     ✅      | Shape controls only                                    |
| stroke-width |     ✅      | stroke-<number> and stroke-[<px>]; Shape controls only |

### Accessibility

| Utility                  | Implemented | Notes                                                                                   |
| ------------------------ | :---------: | --------------------------------------------------------------------------------------- |
| forced-color-adjust      |             | Not applicable                                                                          |
| screen readers (sr-only) |             | Not implemented: no Avalonia equivalent for visually hidden, screen-reader-only content |

### Variants

Every utility above accepts these variants: `first:`, `last:`, `odd:`, `even:`, `checked:`, `hover:`, `focus:`, `focus-visible:`, `active:`, `disabled:` and `dark:`. When several apply and set the same thing, the later one in this list wins, as in Tailwind. Variants can be stacked (`checked:hover:bg-emerald-800`), and they add to the base classes: `p-4 hover:pt-8` changes only the top edge, `shadow-md hover:ring-2` shows both shadows.

`placeholder:text-<color>` sets PlaceholderForeground, and `selection:bg-<color>` / `selection:text-<color>` set SelectionBrush / SelectionForegroundBrush. In a stack they come last (`hover:placeholder:text-red-500`). They do not accept other utilities.

`dark:` follows the element's `ActualThemeVariant`, so it reacts to `RequestedThemeVariant` on the application, a window or a `ThemeVariantScope`, and to the system theme when the application uses `Default`. Custom theme variants that inherit from `Dark` count as dark.

- `dark:` comes last in the order: `hover:bg-red-500 dark:bg-black` stays black on hover in dark mode. Add `dark:hover:bg-red-500` for a dark hover color.
- Next to a `scheme-*` class, `dark:` looks at the theme around the element, so `scheme-light dark:scheme-dark` works. Its children see the theme that `scheme-*` selects.

Limits:

- A value or binding set on the element itself wins over a variant for the same property. `Width="100"` with `hover:w-40` stays 100; write `w-25 hover:w-40` instead.
- Themes draw some states on parts inside a control's template. Variants reach `PART_ContentPresenter` and `PART_BorderElement` (buttons, list items, text boxes), but not parts with other names, such as the box of a `CheckBox`.
- A style added while the app is running can hide a variant's value until the element's state changes or it is attached again.

## License

[MIT](https://github.com/JuenTingShie/Tailwind.Avalonia/blob/main/LICENSE). The license also applies to every earlier commit and version of this repository, including those published before the LICENSE file was added.
