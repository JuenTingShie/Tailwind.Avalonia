## Scope: Tailwind CSS v4.3 only

This library implements **Tailwind CSS v4.3** and nothing beyond it. The official documentation at
https://tailwindcss.com/docs (v4.3) is the single source of truth.

- **Only official classes.** Every class name, value form, variant and modifier must exist in the
  Tailwind v4.3 docs. Do not invent classes, aliases, shorthands, value forms or variants that
  Tailwind does not have, even when they would be convenient for Avalonia.
- **Same name, same meaning.** A class must keep Tailwind's semantics (units, defaults, scale values,
  and which of two classes wins: the later one in Tailwind's style sheet, in whatever order they are
  written). Where Avalonia cannot match exactly, map to the closest equivalent and document the
  difference; never repurpose a Tailwind name for something else.
- **No extra functionality.** Do not add behaviour Tailwind does not provide (extra scale steps,
  Avalonia-only utilities, custom keywords, additional variants). A feature request for something
  outside Tailwind is out of scope.
- **Verify before implementing.** Check the class on tailwindcss.com before writing code, and cite the
  doc page in the issue/PR. If it is not in the v4.3 docs, do not implement it.
- **Theme variables** in `Tw.Theme` follow what Tailwind 4.3.5 generates classes for, also where the documentation does
  not list the namespace, such as `--padding-*`. `ThemeNamespace.cs` has them all; check a change against real output.
- **Compare after a change.** `node tools/tailwind-comparison/compare.mjs` finds classes that only Tailwind or
  only this library takes. Accepted differences and their reasons are in `differences.json` next to it.
- **Old names that v4 replaced** (for example bare `shadow`, `bg-gradient-to-*` and `ring-offset-*`) are
  not added. Tailwind still accepts them so that older pages keep working, but its documentation only
  lists the new names. Treat existing support for such classes as legacy: do not extend it, and prefer
  aligning or removing it when touching that code.
- **Unsupported official classes** stay unimplemented with the reason recorded in the README Notes
  column and the sample page's "Not implemented yet" note; do not substitute a non-Tailwind class.
