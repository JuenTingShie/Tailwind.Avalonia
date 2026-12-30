using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;

namespace TwClass.Sample.Docs;

/// <summary>
/// Splits a docs page into the parts that become HTML on the web site and the examples that Avalonia draws there. The
/// exporter and the browser host both number the examples with it.
/// </summary>
internal static partial class DocsBlocks
{
    public static DocsPage PageOf(Control view) => view.GetLogicalDescendants().OfType<DocsPage>().First();

    /// <summary>
    /// The blocks of a section in order: a <see cref="DocsExample"/>, a <see cref="DocsNote"/>, a <see cref="DocsTable"/>,
    /// a <see cref="TextBlock"/>, or another control that has to be shown live.
    /// </summary>
    public static IEnumerable<Control> Of(DocsSection section) => section.Content is Control content ? Split(content) : [];

    /// <summary>
    /// The blocks of a page that Avalonia draws, in page order. An example without a preview only has code.
    /// </summary>
    public static List<Control> Live(DocsPage page) =>
        [.. page.Examples.OfType<DocsSection>().SelectMany(Of)
            .Where(static block => block is not (DocsNote or DocsTable or TextBlock or DocsExample { Content: null }))];

    /// <summary>
    /// Whether a class in the block looks at the size of the window, such as <c>md:p-8</c> or <c>h-[20vh]</c>.
    /// </summary>
    public static bool UsesWindow(Control block) =>
        block.GetSelfAndLogicalDescendants().OfType<AvaloniaObject>()
            .Any(static element => Tw.GetClass(element) is { } classes && WindowClass().IsMatch(classes));

    private static IEnumerable<Control> Split(Control control) =>
        control is Panel panel && panel.GetLogicalDescendants().Any(static child => child is DocsExample or DocsNote)
            ? panel.Children.SelectMany(Split)
            : [control];

    // The variants stand at the start of a class or after another variant; @md: belongs to a container.
    [GeneratedRegex(@"(?:^|[\s:])(?:(?:max-)?(?:xs|sm|md|lg|xl|2xl|3xl):|(?:min|max)-\[[^\]\s]*\]:|portrait:|landscape:|container(?:\s|$))|-[dls]?v[wh](?:\s|$)|\d[dls]?v[wh]\b")]
    private static partial Regex WindowClass();
}
