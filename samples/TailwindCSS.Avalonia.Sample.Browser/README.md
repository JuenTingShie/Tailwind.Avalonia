# TailwindCSS.Avalonia.Sample.Browser

This project draws the examples of the sample site. It has no pages of its own: the site in
[`TailwindCSS.Avalonia.Sample.Web`](../TailwindCSS.Avalonia.Sample.Web/README.md) is plain HTML, starts this app once, and
tells it which example to show in which element of the page.

`Program.cs` has the functions that the site calls. `src/scripts/examples.ts` of the site is the other side.

## Requirements

- .NET 10 SDK
- The `wasm-tools` workload: `dotnet workload install wasm-tools`

`npm run avalonia` in the site publishes this project and copies the output, so there is no need to build it by hand.
