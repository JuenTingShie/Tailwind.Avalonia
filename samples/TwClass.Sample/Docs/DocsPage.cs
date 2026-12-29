using System.Linq;

using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Metadata;

namespace TwClass.Sample.Docs;

/// <summary>
/// Scaffolds a docs page: scrolling ground, constrained column, the section / title / lede header, then the
/// examples and the reference every page shares (the utility table, notes, what is not
/// available). A page only declares data and its <see cref="DocsSection"/> children; the layout lives here.
/// </summary>
public partial class DocsPage : TemplatedControl
{
    public const string DefaultSupportedTitle = "Good to know";
    public const string DefaultGapsTitle = "Not available";
    public const string DefaultGapsBody = "Tailwind has these too, but they do not work here.";

    private ScrollViewer? _scroller;
    private Vector _startOffset;

    /// <summary>
    /// Shown after the examples; the shell puts the previous / next links here.
    /// </summary>
    [GeneratedStyledProperty]
    public partial Control? Footer { get; set; }

    /// <summary>
    /// Scrolls the page back to its title.
    /// </summary>
    public void ScrollToTop()
    {
        _startOffset = default;
        _scroller?.ScrollToHome();
    }

    /// <summary>
    /// How far the page is scrolled. Set before the page is shown, it takes effect once there is a layout.
    /// </summary>
    internal Vector ScrollOffset
    {
        get => _scroller?.Offset ?? _startOffset;
        set => _startOffset = value;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        if (_scroller is not null && _startOffset != default)
        {
            _scroller.Offset = _startOffset;
            _startOffset = default;
        }
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _scroller = e.NameScope.Find<ScrollViewer>("PART_Scroller");
    }

    /// <summary>
    /// Category label shown above the page title.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Section { get; set; }

    /// <summary>
    /// Display title for the page.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Title { get; set; }

    /// <summary>
    /// Opening paragraph that explains what the utility family does.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Intro { get; set; }

    /// <summary>
    /// What this library implements for the family, shown as the green note.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Supported { get; set; }

    [GeneratedStyledProperty(DefaultValue = DefaultSupportedTitle)]
    public partial string SupportedTitle { get; set; }

    /// <summary>
    /// Utility table rows shown before the reader expands the table.
    /// </summary>
    [GeneratedStyledProperty(DefaultValue = 6)]
    public partial int CollapsedRowCount { get; set; }

    [GeneratedStyledProperty(DefaultValue = DefaultGapsTitle)]
    public partial string GapsTitle { get; set; }

    [GeneratedStyledProperty(DefaultValue = DefaultGapsBody)]
    public partial string? GapsBody { get; set; }

    /// <summary>
    /// Class-to-AXAML reference rows.
    /// </summary>
    public AvaloniaList<UtilityReferenceRow> Utilities { get; } = [];

    /// <summary>
    /// Tailwind forms the parser does not accept; tests check each concrete class really is rejected.
    /// </summary>
    public AvaloniaList<DocsGap> Gaps { get; } = [];

    /// <summary>
    /// The example sections, in order.
    /// </summary>
    [Content]
    public AvaloniaList<Control> Examples { get; } = [];

    /// <summary>
    /// The generated page body the template presents.
    /// </summary>
    [GeneratedDirectProperty]
    public partial Control? Body { get; private set; }

    protected override void OnInitialized()
    {
        base.OnInitialized();

        if (Body is not null)
        {
            return;
        }

        var root = Build();
        LogicalChildren.Add(root);
        Body = root;
    }

    private Control Build()
    {
        var reference = new StackPanel { Classes = { "docs-referenceStack" } };
        var notes = new StackPanel { Classes = { "docs-referenceStack" } };

        if (!string.IsNullOrEmpty(Supported))
        {
            notes.Children.Add(new DocsNote { Classes = { "supported" }, Title = SupportedTitle, Body = Supported });
        }

        if (Utilities.Count > 0)
        {
            var table = new DocsUtilityTable { CollapsedRowCount = CollapsedRowCount };
            table.Rows.AddRange(Utilities);
            reference.Children.Add(table);
        }

        if (Gaps.Count > 0)
        {
            notes.Children.Add(new DocsNote { Classes = { "gap" }, Title = GapsTitle, Body = GapsBody, Content = BuildGaps() });
        }

        var examples = new StackPanel { Classes = { "docs-exampleStack" } };
        examples.Children.AddRange(Examples);

        var root = new StackPanel { Spacing = 52 };

        AddPart(root, "Quick reference", reference);
        // Pages that only explain have headings of their own.
        AddPart(root, DocsBlocks.Live(this).Count > 0 ? "Examples" : null, examples);
        AddPart(root, "Notes", notes);
        return root;
    }

    private static void AddPart(Panel root, string? label, Panel content)
    {
        if (content.Children.Count == 0)
        {
            return;
        }

        var part = new StackPanel { Spacing = 22 };

        if (label is not null)
        {
            part.Children.Add(new TextBlock { Classes = { "docs-eyebrow" }, Text = label });
        }

        part.Children.Add(content);
        root.Children.Add(part);
    }

    private Control BuildGaps()
    {
        var grouped = Gaps.Any(gap => !string.IsNullOrEmpty(gap.Title));
        var panel = new StackPanel { Spacing = grouped ? 14 : 6 };

        foreach (var gap in Gaps)
        {
            var line = new TextBlock { Classes = { "docs-tableClass" }, Text = gap.Text };

            if (string.IsNullOrEmpty(gap.Title))
            {
                panel.Children.Add(line);
                continue;
            }

            panel.Children.Add(new StackPanel
            {
                Spacing = 5,
                Children = { new TextBlock { Classes = { "docs-miniTitle" }, Text = gap.Title }, line },
            });
        }

        return panel;
    }
}

/// <summary>
/// One line of a page's "not available" note, optionally under a small group title.
/// </summary>
public sealed class DocsGap
{
    public string? Title { get; set; }

    /// <summary>
    /// Classes separated by " · "; parentheses hold short prose.
    /// </summary>
    public string Text { get; set; } = string.Empty;
}
