# TwClass sample

The sample is a docs site with the same sections and pages as the sidebar of the
[Tailwind CSS documentation](https://tailwindcss.com/docs), in the same order. The examples of whole screens come after
them. It runs on desktop
(`TwClass.Sample.Desktop`) and is the source of the [sample site](../TwClass.Sample.Web/README.md),
which shows the same text and code as HTML and only the examples with Avalonia.

The side pane lists every page under its section heading. Type in the search box (or press
Ctrl+K / Cmd+K) to filter by page name, section name or class (`p-4`, `hover:bg-sky-700`). When nothing fits, it looks for the words in the text of the pages
(`Foreground`, `text color`). Enter opens the first match and Esc clears the
search. Each page ends with previous / next links in catalog order. The site bundles the Inter font, and
IBM Plex Mono for class names, so text looks the same as on desktop. The address of a page there is made of the section and the title:
`/flexbox-grid/flex-basis/`. After a page is renamed, its old address leads to the first page.

## Adding a page

1. Create `<Section>/<Name>.axaml` (+ a code-behind that only calls `InitializeComponent()`).
2. Add one line to `SampleCatalog.cs`: `Page<Section.Name>("Section", "title"),`
   The names are those of Tailwind's sidebar. A page below another one, such as `blur` below `filter`, also gets the
   title of that page: `Page<Filters.FilterBlur>("Filters", "blur", "filter"),`
   Keep a section's pages together; the list order is the navigation order.

A page declares data and examples; `DocsPage` builds the shared layout around them:

```xml
<docs:DocsPage
    Section="Layout"
    Title="z-index"
    Intro="One paragraph on what the family does."
    Supported="What a reader has to know to use the classes.&#10;A second point.">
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
  that the code can show the address. `docs:DocsCode.Data` does the same for the shape of a `Path`.
- **Supported** holds a few short points for people who use the classes, one per line (`&#10;`). Leave out what the table
  says already, and how the library works inside.
- **Only code.** A `DocsExample` with `Snippets` and without a preview shows only its code. Set `CodeLabel` when it is
  not AXAML, such as `C#` or `Shell`.
- **Not supported at all.** A page for a feature that Avalonia does not have says so and why in `Intro`, lists the classes
  in `Gaps`, and names what to use instead in `Supported` with `SupportedTitle="What to use instead"`.
  The sidebar of the site marks a page with `Gaps`, but without `Utilities` and live examples, as not supported.
- **Gaps** list Tailwind forms the parser rejects, separated by ` · `; short prose goes in parentheses.
  Use `Title` on a `DocsGap` to group lines.
- **Diagram helpers** in `Docs/DocsSpecimens.cs`: `DocsTile` (a box with a number or class in it, whose
  whole look is in its `tw:Tw.Class`), `DocsHatch` (stripes that stand for empty space), `DocsChip` (centered label),
  `PaddingSpecimen`, `MarginSpecimen` and `DirectionCompare` (LTR next to RTL). `DocsCaptioned` puts a class name above an element.
- **Look.** The pages follow the documentation of Tailwind CSS: the same order, headings such as "Basic example" and "Using a
  custom value", and the same kind of example for a class. That site is not open source, so write the texts, draw the pictures
  and build the examples here yourself instead of copying them.
- **Backdrops.** Give a part that only shows where something was, such as a faded copy, `IsHitTestVisible="False"`. The tests
  then know that it needs no code.

## Themes

The switch next to the title selects the light, dark or system theme for the whole application; system is the
default. The shell and `Docs/DocsStyles.axaml` carry both sets of colors with `dark:`; `AxamlHighlighting` does the same for code.
Previews sit on white in the light theme and on a dark blue-gray in the dark one, so give text on a page a color that
works on both, or none at all.

## Responsive layout

`SampleLayout` holds the breakpoints. Below 960 px wide (or 640 px high) pages get the `docs-mobile` class,
which `Docs/DocsStyles.axaml` uses for compact spacing. Example previews scroll sideways when they are wider
than the column.

## On the site

`Docs/DocsBlocks.cs` splits a page into text and examples, and `Docs/DocsStage.cs` shows one example without the page
around it. An example must not depend on another one on the same page, because the site draws each of them on its own.

## Tests

`tests/TwClass.Sample.Tests` opens every page headlessly and fails when:

- a class on a page is not understood by the parser;
- text on a page is unreadable in the light or the dark theme;
- an example has no code, or its code names a class the preview does not use;
- a snippet is not valid AXAML, or shows an `Image` without a picture;
- text on a page uses a character that the Inter font of the browser build does not have;
- a `Gaps` entry is actually supported, or a utility-table class is rejected;
- an example cannot be shown on its own, as the site does;
- a page is missing from `SampleCatalog` or registered twice;
- at 420 px wide, content overflows the column without a horizontal scroller.

```sh
dotnet test --project tests/TwClass.Sample.Tests -c Release
```
