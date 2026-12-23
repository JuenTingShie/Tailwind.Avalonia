# Editor extensions

Completion for `tw:Tw.Class="..."` in `.axaml` files. Both extensions show the same class list, which is generated from the library.

| Folder          | Content                                                                                        |
| --------------- | ---------------------------------------------------------------------------------------------- |
| `class-list`    | The class list, and the test cases both extensions share for finding the class at the caret    |
| `vscode`        | Extension for Visual Studio Code (TypeScript)                                                  |
| `visual-studio` | Extension for Visual Studio 2026 (C#). Its tests are in `tests/Tailwind.Avalonia.VisualStudio.Tests` |

## Updating the class list

Run this after adding or changing a utility in the library. CI fails when the list is out of date.

```shell
dotnet run --project tools/Tailwind.Avalonia.ClassList
```

The tool sets every class of Tailwind CSS on real controls and writes the ones the library accepts to `class-list/classes.json`, with the properties they set. Nothing has to be listed by hand.

The Tailwind classes to try are in `class-list/candidates.json`. They only change with the Tailwind version: set the new version in `class-list/package.json`, then run `npm install` and `npm run candidates` in that folder.

## Visual Studio Code

```shell
cd editors/vscode
npm ci
npm test
npm run package
```

The last command writes `tailwind-avalonia-<version>.vsix`. Install it with `code --install-extension <file>`.

## Visual Studio 2026

Build on Windows from a Developer PowerShell:

```shell
msbuild editors/visual-studio/Tailwind.Avalonia.VisualStudio.csproj -restore -p:Configuration=Release
```

This writes `editors/visual-studio/bin/Release/net472/Tailwind.Avalonia.VisualStudio.vsix`. Close Visual Studio and open the file to install it.
