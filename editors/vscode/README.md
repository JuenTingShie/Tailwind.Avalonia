# Tw.Class IntelliSense

Completes Tailwind classes in `tw:Tw.Class="..."` of `.axaml` files, for projects that use [TailwindCSS.Avalonia](https://github.com/JuenTingShie/TailwindCSS.Avalonia).

- Lists only the classes TailwindCSS.Avalonia supports, not everything in Tailwind CSS.
- Shows the Avalonia properties a class sets, such as `Padding=16` for `p-4`.
- Shows a color swatch for color classes.
- Completes variants (`hover:`, `dark:`) and the classes after them.

It works next to the Avalonia extension, which keeps completing controls and properties.

Arbitrary values such as `w-[120px]` work in TailwindCSS.Avalonia but are not suggested.

An unofficial extension by JuenTingShie. Avalonia is a registered trademark of AvaloniaUI OÜ. Tailwind is a trademark of Tailwind Labs Inc. This project is not affiliated with or endorsed by either.
