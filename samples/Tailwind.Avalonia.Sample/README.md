# Tailwind.Avalonia sample

The sample is a docs site: one page per utility family, grouped into sections. It runs on desktop
(`Tailwind.Avalonia.Sample.Desktop`) and is the source of the [sample site](../Tailwind.Avalonia.Sample.Web/README.md),
which shows the same text and code as HTML and only the examples with Avalonia.

The side pane lists every page under its section heading. Type in the search box (or press
Ctrl+K / Cmd+K) to filter by page name, section name or class (`p-4`, `hover:bg-sky-700`); Enter opens the first match and Esc clears the
search. Each page ends with previous / next links in catalog order. The site bundles the Inter font so text looks the
same as on desktop. The address of a page there is made of the section and the title: `/layout/flex-items/`. Renaming a
page breaks its link.

## Adding a page

1. Create `<Section>/<Name>.axaml` (+ a code-behind that only calls `InitializeComponent()`).
2. Add one line to `SampleCatalog.cs`: `Page<Section.Name>("Section", "Title"),`
   Keep a section's pages together; the list order is the navigation order.

A page declares data and examples; `DocsPage` builds the shared layout around them:

```xml
<docs:DocsPage
    Section="Layout"
    Title="Z-index"
    Intro="One paragraph on what the family does."
    Supported="What this library implements, and how it maps to Avalonia.">
    <docs:DocsPage.Utilities>
        <docs:UtilityReferenceRow ClassName="z-&lt;number&gt;" AxamlStyle="ZIndex: &lt;number&gt;" />
    </docs:DocsPage.Utilities>
    <docs:DocsPage.Gaps>
        <docs:DocsGap Text="-z-10" />
    </docs:DocsPage.Gaps>

    <docs:DocsSection Heading="Stacking" Summary="What the example shows.">
        <docs:DocsExample>
            <Border docs:DocsCode.Show="True" tw:Tw.Class="z-30 bg-red-500 w-24 h-16" />
        </docs:DocsExample>
    </docs:DocsSection>
</docs:DocsPage>
```

- **Code is generated.** Mark each preview element the reader should copy with `docs:DocsCode.Show="True"`;
  its snippet is built from its real `tw:Tw.Class` (add `docs:DocsCode.Attributes="Width,FlowDirection"` to
  print other properties too, also `Classes` and attached ones such as `AutomationProperties.IsRequiredForForm`).
  Hand-written `<docs:DocsExample.Snippets>` are only for code that has no preview element, such as an RTL
  "actual usage" note.
- **Nested code.** A marked element inside another marked one is printed inside it, with the panels between them.
  Mark the parent and the children when the classes need both, such as `flex-1` in a `FlexPanel` or `divide-y`.
- **Pictures.** Give a marked `Image` its picture with `docs:DocsCode.Source="avares://..."` instead of `Source`, so
  that the code can show the address.
- **Gaps** list Tailwind forms the parser rejects, separated by ` · `; short prose goes in parentheses.
  Use `Title` on a `DocsGap` to group lines.
- **Diagram helpers** in `Docs/DocsSpecimens.cs`: `DocsChip` (centered label), `PaddingSpecimen`,
  `MarginSpecimen`, `DirectionRow` (start/end labels) and `DirectionCompare` (LTR next to RTL).

## Themes

The switch next to the title selects the light, dark or system theme for the whole application; system is the
default. The shell and `Docs/DocsStyles.axaml` carry both sets of colors with `dark:`; `AxamlHighlighting` does the same for code.
Previews sit on white in the light theme and on slate-950 in the dark one, so give text on a page a color that
works on both, or none at all.

## Responsive layout

`SampleLayout` holds the breakpoints. Below 960 px wide (or 640 px high) pages get the `docs-mobile` class,
which `Docs/DocsStyles.axaml` uses for compact spacing. Example previews scroll sideways when they are wider
than the column.

## On the site

`Docs/DocsBlocks.cs` splits a page into text and examples, and `Docs/DocsStage.cs` shows one example without the page
around it. An example must not depend on another one on the same page, because the site draws each of them on its own.

## Tests

`tests/Tailwind.Avalonia.Sample.Tests` opens every page headlessly and fails when:

- a class on a page is not understood by the parser;
- text on a page is unreadable in the light or the dark theme;
- an example has no code, or its code names a class the preview does not use;
- a snippet is not valid AXAML, or shows an `Image` without a picture;
- text on a page uses a character that the Inter font, the only one of the browser build, does not have;
- a `Gaps` entry is actually supported, or a utility-table class is rejected;
- an example cannot be shown on its own, as the site does;
- a page is missing from `SampleCatalog` or registered twice;
- at 420 px wide, content overflows the column without a horizontal scroller.

```sh
dotnet test --project tests/Tailwind.Avalonia.Sample.Tests -c Release
```
