# Editor extensions

Completion for `tw:Tw.Class="..."` and `tw:Tw.Theme` in `.axaml` files. Both extensions show the same class list, which is generated from the library. They also show a swatch before each color, sort classes, and underline those without effect or with a theme variable that they cannot use.

| Folder          | Content                                                                                        |
| --------------- | ---------------------------------------------------------------------------------------------- |
| `class-list`    | The class list, and the test cases both extensions share                                       |
| `vscode`        | Extension for Visual Studio Code (TypeScript)                                                  |
| `visual-studio` | Extension for Visual Studio 2026 (C#). Its tests are in `tests/TwClass.VisualStudio.Tests` |

## Differences

|                                          | Visual Studio Code                       | Visual Studio                                        |
| ---------------------------------------- | ---------------------------------------- | ---------------------------------------------------- |
| Swatches in `Tw.Class` and `Tw.Theme`    | Yes                                      | Yes                                                  |
| Swatches in others, `Background="#0af"`  | Yes                                      | No                                                   |
| Color picker                             | Yes, click a swatch                      | No, it has none that an extension can use            |
| Turning the swatches off                 | `editor.colorDecorators`                 | Tools > Options > TwClass > Color swatches           |
| Theme that changed in another file       | Shows at once                            | Shows after saving it and coming back to the editor  |

## Releases

Each release has the `.vsix` files of both extensions, from 12.0.0-preview.9 on. The workflow that makes the draft release builds, tests and attaches them, with their version in the file name. They are not in the marketplaces.

The extensions have a version of their own. Raise it in `vscode/package.json` and `visual-studio/source.extension.vsixmanifest` before a release in which they changed: Visual Studio does not install a file with the version that is already there.

## Updating the class list

Run this after adding or changing a utility in the library. CI fails when the list is out of date.

```shell
dotnet run --project tools/TwClass.ClassList
```

The tool sets every class of Tailwind CSS on real controls and writes the ones the library accepts to `class-list/classes.json`, with the properties they set. Nothing has to be listed by hand.

It also applies each theme of `class-list/theme-cases.json` and writes to `class-list/theme-results.json` which mistakes the library finds and how the class list changes. The extensions apply a theme with code of their own, and their tests compare it with that file.

The list also says which values each class takes from a theme variable. The Visual Studio extension and the build check use the C# code of the library for that, and the one for Visual Studio Code has the same in `variableClass.ts`. The tool runs the cases of `class-list/problem-cases.json` in the library and writes its answers to `class-list/problem-results.json`, which the tests of all three use.

What the extensions suggest, and in which order, is in three files that the tests of both use. They are written by hand:

| File                        | Suggestions for                                  |
| --------------------------- | ------------------------------------------------ |
| `class-suggestions.json`    | Classes and variants in `Tw.Class`               |
| `variable-suggestions.json` | Theme variables in a class, as in `bg-(--brand)` |
| `theme-suggestions.json`    | Names and values in `Tw.Theme`                   |

A case has the `theme` of the app and the text `before` the caret, or a list of texts that all have to give the same. The other parts say what the list has: `first` and `last` are its start and end, `with` has entries in between in their order, `without` has texts that are missing, and `all` is the whole list. An entry is the text, its description and its color. To add a case, only these files have to change.

The Tailwind classes to try are in `class-list/candidates.json`. They only change with the Tailwind version: set the new version in `class-list/package.json`, then run `npm install` and `npm run candidates` in that folder. That also writes the order in which the library applies the classes, `src/TwClass/Core/class-order.txt`, and the order of the variants, `class-list/variant-order.json`. Sorting uses both. The marks for classes without effect also use `class-list/class-properties.json`, which has the CSS properties of each kind of class. `class-list/order-cases.json` and `class-list/variable-cases.json` are classes in the right order, for the tests.

## Visual Studio Code

```shell
cd editors/vscode
npm ci
npm test
npm run package
```

The last command writes `tw-class-intellisense-<version>.vsix`. Install it with `code --install-extension <file>`.

## Visual Studio 2026

Build on Windows from a Developer PowerShell:

```shell
msbuild editors/visual-studio/TwClass.VisualStudio.csproj -restore -p:Configuration=Release
```

This writes `editors/visual-studio/bin/Release/net472/TwClass.VisualStudio.vsix`. Close Visual Studio and open the file to install it.

"Sort Tailwind Classes" is in the context menu of the editor and in Edit > Advanced. It sorts the selected classes, or the whole file when nothing is selected. Sorting on save and the longest line are in Tools > Options > TwClass > Sorting, and the page Color swatches next to it turns the swatches in the text off. Both extensions sort and underline in the same way; see the [README of the one for Visual Studio Code](vscode/README.md) for the details.
