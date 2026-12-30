# TwClass.Sample.Web

The [sample site](https://tw-class.sating.cc/). Its text, code and navigation are plain HTML, made with
[Astro](https://astro.build), TypeScript and Tailwind CSS. Only the example boxes are Avalonia with `tw:Tw.Class`.

The text on the pages is not written here. The installation steps on the first page come from the README of the repository.
The AXAML pages in [`TwClass.Sample`](../TwClass.Sample/README.md)
stay the single source, for the desktop app and for this site.

## Requirements

- .NET 10 SDK with the `wasm-tools` workload: `dotnet workload install wasm-tools`
- Node.js 22.23.4 or later

## Run locally

```sh
npm ci
npm run avalonia
npm run dev
```

Run `npm run avalonia` again after a change to the library or to a sample page. It takes about two minutes and does three things:

- it publishes `TwClass.Sample.Browser`, which draws the examples, into `public/`;
- it publishes `TwClass.Sample.Playground`, the preview of the playground, into `public/_playground/`;
- it runs `tools/TwClass.SampleExport`, which writes the text, the code and the height of every example to
  `src/data/pages.json`.

The results are left out of git.

## Build and test

```sh
npm run build
npm test
```

`npm run build` checks the types and writes the site to `dist/`. `npm test` opens that build in Chrome with Playwright, as a
desktop window and as a phone that is 390 px wide with 3 pixels per point. In both it opens every page and shows every example.

The workflow "Test" builds the site once and splits its tests into groups that run at the same time. `tests/groups.ts` says
which sections belong together. To run the examples of one group, name it: `npm test -- --grep @layout`.

## How the examples work

- .NET starts once. Moving to another page replaces only the HTML, while the app keeps running.
- An example gets one of a few Avalonia views while it is near the visible part of the page, and gives it back afterwards.
- The page keeps the space of each example free from the start, so nothing moves when Avalonia is ready.
- The wheel and a swipe over an example scroll the page, unless something in the example can scroll.
- A tap on an example leaves the mouse there, so that `hover:` can be seen on a phone.
- An example with a class that looks at the window, such as `md:` or `h-[20vh]`, gets a view as large as the window.

A popup, such as the context menu of a `TextBox`, cannot leave its example box.

## How the two parts of a page work

The playground and HTML to AXAML have two parts, made with `Panes.astro` and `panes.ts`.

- The reader can put the second part above, below, left or right of the first one. Without a choice it is on the right in a wide
  window and below in a narrow one.
- The line between the parts moves with the mouse, a finger or the arrow keys, and a double click brings back equal halves.
  Parts next to each other and parts below each other have a size of their own.
- `localStorage` keeps the side and the sizes, for each of the two pages.

## How the playground works

- `/playground/` shows AXAML that the reader can change. The code and the theme are only kept in the `localStorage` of the browser.
- The preview is a page of its own in a frame, so that classes such as `md:` follow its width. It has its own .NET app, because
  loading AXAML needs all of Avalonia without trimming. Only this page downloads it.
- `Show` in `Program.cs` of [`TwClass.Sample.Playground`](../TwClass.Sample.Playground) returns the mistakes in
  the AXAML, or the classes without effect, which TwClass logs.
- The tab "Theme" has the text for `tw:Tw.Theme` of the preview. The library reads it too, so its mistakes are the same as in
  an app.
- Code without `xmlns` on its first element goes into a `StackPanel` with the usual namespaces. A whole file works too.
- `data-state` on the page is `loading` until the preview has started, `busy` while it has to answer, and `done` once it has
  answered the code and the theme as they are now. The tests wait for it.
- An error that stops the preview is shown like a mistake in the code, and the next change starts the preview again.

## How HTML to AXAML works

`/html-to-axaml/` turns HTML that the reader pastes into AXAML with classes of TwClass. The code is in `src/scripts/converter`:
`elements.ts` picks the controls, `classes.ts` and `styles.ts` find out how an element looks, and `write.ts` writes the text.

- Without CSS the page has to be made with Tailwind CSS. Its classes stay, and go to the control that can use them. Names that
  Tailwind CSS v4.3 has replaced get their new name.
- Classes with a variable, such as `bg-(--brand)`, stay too. The converter does not know the values, so the list says which
  variables to add to `Tw.Theme`. `variables.ts` finds those that are not in Tailwind's default theme.
- With CSS the classes of the page do not count. The browser lays out the page in the frame of the Original view, 1280 px wide,
  and the converter reads the styles from there. Rules for `:hover` and for other widths are lost.
- The frame allows no scripts and loads nothing. What the reader pastes is not stored and does not leave the browser.
- What cannot be converted is in the list below the result, together with the classes without effect from the preview, which is
  the one of the playground.

## GitHub Pages

`.github/workflows/sample-browser-pages.yml` builds and publishes the site on every push to `main` that changes it. An
address that does not exist, also one of the earlier site, leads to the first page (`src/pages/404.astro`).
