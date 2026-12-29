using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Adornments;
using Microsoft.VisualStudio.Text.Tagging;
using TwClass.Theme;

namespace TwClass.VisualStudio;

/// <summary>
/// Underlines the mistakes in tw:Tw.Theme, which the build reports too.
/// </summary>
internal sealed class ThemeErrorTagger : ITagger<IErrorTag>
{
    private readonly ITextBuffer _buffer;
    private (ITextSnapshot Snapshot, TagSpan<IErrorTag>[] Tags)? _last;

    public ThemeErrorTagger(ITextBuffer buffer)
    {
        _buffer = buffer;
        buffer.Changed += HandleChanged;
    }

    public event EventHandler<SnapshotSpanEventArgs>? TagsChanged;

    public IEnumerable<ITagSpan<IErrorTag>> GetTags(NormalizedSnapshotSpanCollection spans)
    {
        if (spans.Count == 0)
        {
            return [];
        }

        var snapshot = spans[0].Snapshot;

        if (_last is not { } last || last.Snapshot != snapshot)
        {
            last = (snapshot, FindMistakes(snapshot));
            _last = last;
        }

        return last.Tags.Where(tag => spans.IntersectsWith(tag.Span));
    }

    private static TagSpan<IErrorTag>[] FindMistakes(ITextSnapshot snapshot)
    {
        var tags = new List<TagSpan<IErrorTag>>();

        foreach (var theme in ThemeText.FindAll(snapshot.GetText()))
        {
            ThemeVariables.Parse(theme.Text, (message, start, length) =>
            {
                // Nothing is there, as after the colon of "--spacing:;", so the character before gets the line.
                var first = theme.Start + (length == 0 ? Math.Max(start - 1, 0) : start);
                var span = new SnapshotSpan(snapshot, first, Math.Min(Math.Max(length, 1), snapshot.Length - first));
                tags.Add(new TagSpan<IErrorTag>(span, new ErrorTag(PredefinedErrorTypeNames.Warning, message)));
            });
        }

        return [.. tags];
    }

    private void HandleChanged(object sender, TextContentChangedEventArgs args)
    {
        // A variable can depend on every other one, so all marks may change.
        if (_last?.Tags.Length > 0 || args.After.GetText().Contains("Tw.Theme"))
        {
            TagsChanged?.Invoke(this, new SnapshotSpanEventArgs(new SnapshotSpan(_buffer.CurrentSnapshot, 0, _buffer.CurrentSnapshot.Length)));
        }
    }
}
