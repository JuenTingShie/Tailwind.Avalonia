# Tailwind.Avalonia IntelliSense

Completes Tailwind classes in `tw:Tw.Class="..."` of `.axaml` files, for projects that use [Tailwind.Avalonia](https://github.com/JuenTingShie/Tailwind.Avalonia).

- Lists only the classes Tailwind.Avalonia supports, not everything in Tailwind CSS.
- Shows the Avalonia properties a class sets, such as `Padding=16` for `p-4`.
- Shows a color swatch for color classes.
- Completes variants (`hover:`, `dark:`) and the classes after them.

It works next to the Avalonia extension, which keeps completing controls and properties.

Arbitrary values such as `w-[120px]` work in Tailwind.Avalonia but are not suggested.
