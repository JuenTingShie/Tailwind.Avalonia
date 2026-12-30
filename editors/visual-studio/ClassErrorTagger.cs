using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Adornments;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Threading;

namespace TwClass.VisualStudio;

/// <summary>
/// Underlines the classes in tw:Tw.Class that have no effect or cannot use their theme variable. It looks for them in the background, because the theme can be
/// in another file.
/// </summary>
internal sealed class ClassErrorTagger : ITagger<IErrorTag>
{
    private readonly ITextBuffer _buffer;
    private readonly string _path;
    private IReadOnlyList<(SnapshotSpan Span, string Message)> _marks = [];

    public ClassErrorTagger(ITextBuffer buffer, string path)
    {
        _buffer = buffer;
        _path = path;
        buffer.Changed += (_, _) => Check();
        Check();
    }

    public event EventHandler<SnapshotSpanEventArgs>? TagsChanged;

    public IEnumerable<ITagSpan<IErrorTag>> GetTags(NormalizedSnapshotSpanCollection spans)
    {
        if (spans.Count == 0)
        {
            yield break;
        }

        foreach (var (span, message) in _marks)
        {
            // The marks can be from before the last key.
            var current = span.TranslateTo(spans[0].Snapshot, SpanTrackingMode.EdgeExclusive);

            if (spans.IntersectsWith(current))
            {
                yield return new TagSpan<IErrorTag>(current, new ErrorTag(PredefinedErrorTypeNames.Warning, message));
            }
        }
    }

    /// <summary>
    /// Looks at the classes again, after a key or a change in another file.
    /// </summary>
    public void Check() => CheckAsync(_buffer.CurrentSnapshot).FileAndForget("twclass/check");

    private async Task CheckAsync(ITextSnapshot snapshot)
    {
        await TaskScheduler.Default;

        if (snapshot != _buffer.CurrentSnapshot)
        {
            return;
        }

        var axaml = snapshot.GetText();
        var (theme, list, isWritten) = ThemeFiles.Shared.Find(_path, axaml, CancellationToken.None);
        var marks = OverriddenClasses.Find(axaml, theme, list).Concat(VariableProblems.Find(axaml, theme, isWritten))
            .Select(mark => (new SnapshotSpan(snapshot, mark.Start, mark.Length), mark.Message))
            .ToArray();

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        if (snapshot == _buffer.CurrentSnapshot && (marks.Length > 0 || _marks.Count > 0))
        {
            _marks = marks;
            TagsChanged?.Invoke(this, new SnapshotSpanEventArgs(new SnapshotSpan(snapshot, 0, snapshot.Length)));
        }
    }
}
