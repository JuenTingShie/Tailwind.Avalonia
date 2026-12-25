# Tailwind.Avalonia.Sample.Web

The [sample site](http://tailwind-avalonia.sating.cc/). Its text, code and navigation are plain HTML, made with
[Astro](https://astro.build), TypeScript and Tailwind CSS. Only the example boxes are Avalonia with `tw:Tw.Class`.

The text on the pages is not written here. The installation steps on the first page come from the README of the repository.
The AXAML pages in [`Tailwind.Avalonia.Sample`](../Tailwind.Avalonia.Sample/README.md)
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

Run `npm run avalonia` again after a change to the library or to a sample page. It takes about a minute and does two things:

- it publishes `Tailwind.Avalonia.Sample.Browser`, which draws the examples, into `public/`;
- it runs `tools/Tailwind.Avalonia.SampleExport`, which writes the text, the code and the height of every example to
  `src/data/pages.json`.

Both results are left out of git.

## Build and test

```sh
npm run build
npm test
```

`npm run build` checks the types and writes the site to `dist/`. `npm test` opens that build in Chrome with Playwright, as a
desktop window and as a phone that is 390 px wide with 3 pixels per point. It shows every example of every page in both.

## How the examples work

- .NET starts once. Moving to another page replaces only the HTML, while the app keeps running.
- An example gets one of a few Avalonia views while it is near the visible part of the page, and gives it back afterwards.
- The page keeps the space of each example free from the start, so nothing moves when Avalonia is ready.
- The wheel and a swipe over an example scroll the page, unless something in the example can scroll.
- A tap on an example leaves the mouse there, so that `hover:` can be seen on a phone.
- An example with a class that looks at the window, such as `md:` or `h-[20vh]`, gets a view as large as the window.

A popup, such as the context menu of a `TextBox`, cannot leave its example box.

## GitHub Pages

`.github/workflows/sample-browser-pages.yml` builds and publishes the site on every push to `main` that changes it. Links to
the earlier site, such as `/#layout/flex-items`, lead to the matching page.
