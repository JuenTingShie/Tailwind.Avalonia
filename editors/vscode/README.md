# TwClass IntelliSense

Completes Tailwind classes in `tw:Tw.Class="..."` of `.axaml` files, for projects that use [TwClass](https://github.com/JuenTingShie/TwClass).

- Lists only the classes TwClass supports, not everything in Tailwind CSS.
- Shows the Avalonia properties a class sets, such as `Padding=16` for `p-4`.
- Shows a color swatch for color classes.
- Completes variants (`hover:`, `dark:`) and the classes after them.
- Knows the theme variables in `tw:Tw.Theme`: `--color-brand: #0af;` adds `bg-brand` with its swatch, and `--breakpoint-3xl: 120rem;` adds `3xl:`.
- Completes the names and values of theme variables, and underlines mistakes in them.

It works next to the Avalonia extension, which keeps completing controls and properties.

The theme comes from the `.axaml` file closest to the open one that has `tw:Tw.Theme`, usually `App.axaml`. A theme that is set in C# is not read.

Arbitrary values such as `w-[120px]` work in TwClass but are not suggested.

An unofficial extension by JuenTingShie. Avalonia is a registered trademark of AvaloniaUI OÜ. Tailwind is a trademark of Tailwind Labs Inc. This project is not affiliated with or endorsed by either.
