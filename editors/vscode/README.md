# TwClass IntelliSense

Completes Tailwind classes in `tw:Tw.Class="..."` of `.axaml` files, for projects that use [TwClass](https://github.com/JuenTingShie/TwClass).

- Lists only the classes TwClass supports, not everything in Tailwind CSS.
- Shows the Avalonia properties a class sets, such as `Padding=16` for `p-4`.
- Shows a color swatch for color classes, in the list and before the class in the file. That includes `bg-red-500/50`, `bg-[#0af]`, `bg-(--color-brand)` and the colors in `tw:Tw.Theme`.
- Opens the color picker of VS Code from a swatch, and writes the new color.
- Completes variants (`hover:`, `dark:`) and the classes after them.
- Knows the theme variables in `tw:Tw.Theme`: `--color-brand: #0af;` adds `bg-brand` with its swatch, and `--breakpoint-3xl: 120rem;` adds `3xl:`.
- Completes the names and values of theme variables, and underlines mistakes in them.
- Completes the variable in a class: after `bg-(` the list shows the colors of the theme, and after `p-(` the lengths.
- Sorts classes, in the order of Tailwind's Prettier plugin.
- Underlines classes that have no effect, and classes that cannot use their theme variable.

It works next to the Avalonia extension, which keeps completing controls and properties.

The theme comes from the `.axaml` file closest to the open one that has `tw:Tw.Theme`, usually `App.axaml`. A theme that is set in C# is not read.

## Sorting classes

Run "TwClass: Sort Tailwind Classes" from the Command Palette. It sorts the selected part of the file, or all of it when nothing is selected. To sort when you save, add this to your settings:

```json
"editor.codeActionsOnSave": {
  "source.sortTwClasses": "explicit"
}
```

When the classes have more than 100 characters together, those of each variant go on a line of their own:

```xml
<Border tw:Tw.Class="
    flex w-64 items-center gap-2 rounded-lg border border-gray-200 bg-white p-4 text-sm font-medium text-gray-900
    hover:bg-gray-100
    dark:bg-gray-800 dark:text-white" />
```

`twclass.sort.maxLength` sets another number of characters, and `0` always keeps them on one line.

- Unknown classes and marks such as `group` come first, and duplicates are taken out.
- Bindings and the `Setter` of a `Style` are left alone.
- Sort only with a TwClass newer than 12.0.0-preview.7. Up to that version the last class wins, so another order can change how the app looks.

## Classes without effect

A class gets a line when others with the same variants set all of its properties. In `p-4 p-2` that is `p-2`, and in `size-4 h-6 w-6` it is `size-4`. The message says which classes win. In `p-4 pt-2` both count, so there is no line.

As in Tailwind, the written order does not matter. This also needs a TwClass newer than 12.0.0-preview.7.

## Classes with a theme variable

The list of variables opens after `bg-(`, `text-(length:`, `bg-[var(` and `bg-red-500/(`, and also in a longer value such as `shadow-[0_0_4px_var(`. Choosing one also writes the closing bracket.

Variables that are not in Tailwind's default theme come first. Tailwind's own follow, but only those that the class can use. A name such as `--my-size` does not say what it is for, so it is always in the list: when the class cannot use it, it is at the end, with the reason. Nothing is suggested where a class takes no variable, as in `animate-(`.

A class such as `bg-(--color-brand)` gets a line when the theme does not have the variable, or when its value is of another type: `text-(--text-lg)` is a color, and the message says to write `text-(length:--text-lg)` for the font size. The build reports the same as `TWCLASS002`.

When no `.axaml` file has a `tw:Tw.Theme`, the theme can be in C#. Then only the types of Tailwind's own variables are checked.

## Color swatches

The swatches in the file are those of VS Code, so the setting `editor.colorDecorators` turns them off. Classes such as `bg-current`, whose color depends on the control, have none.

Click a swatch to pick another color. A color with a name becomes a fixed one, which no longer follows the theme:

| Before                                | After                    |
| ------------------------------------- | ------------------------ |
| `bg-red-500`, `bg-(--color-brand)`    | `bg-[#12ab34]`           |
| `hover:bg-red-500/50`                 | `hover:bg-[#12ab3480]`   |
| `--color-other: var(--color-brand);`  | `--color-other: #12ab34;` |

To change a color everywhere, pick it at its variable in `tw:Tw.Theme`.

### Where the alpha goes

Eight digits mean different things in Tailwind and in Avalonia. This is a red with half its opacity:

| Place                                     | Order       | Example                  |
| ----------------------------------------- | ----------- | ------------------------ |
| `tw:Tw.Class`, `tw:Tw.Theme`              | `#rrggbbaa` | `bg-[#ff000080]`         |
| Other attributes and tags, as in Avalonia | `#aarrggbb` | `Background="#80ff0000"` |

The same goes for four digits: `#f008` in a class is `#8f00` in an attribute. Without this extension, VS Code reads all of them with the alpha last, and shows `#80ff0000` as another color. The swatches and the picker use the order of each place.

## Limits

Arbitrary values such as `w-[120px]` work in TwClass but are not suggested.

An unofficial extension by JuenTingShie. Avalonia is a registered trademark of AvaloniaUI OÜ. Tailwind is a trademark of Tailwind Labs Inc. This project is not affiliated with or endorsed by either.
