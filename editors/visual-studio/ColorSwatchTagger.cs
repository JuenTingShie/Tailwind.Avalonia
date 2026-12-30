using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Editor;
using Microsoft.VisualStudio.Text.Tagging;
using Microsoft.VisualStudio.Threading;

namespace TwClass.VisualStudio;

/// <summary>
/// Draws a square before each color class in tw:Tw.Class and each color in tw:Tw.Theme. It looks for them in the background,
/// because the theme can be in another file.
/// </summary>
internal sealed class ColorSwatchTagger : ITagger<IntraTextAdornmentTag>
{
    private readonly IWpfTextView _view;
    private readonly ITextBuffer _buffer;
    private readonly string _path;
    private IReadOnlyList<(SnapshotSpan Span, string Color)> _marks = [];

    /// <summary>
    /// The number of the last check. An earlier one can take longer, and its result is out of date then.
    /// </summary>
    private int _lastCheck;

    public ColorSwatchTagger(IWpfTextView view, ITextBuffer buffer, string path)
    {
        _view = view;
        _buffer = buffer;
        _path = path;
        buffer.Changed += HandleChanged;

        // The theme can have changed in the file that the user comes back from.
        view.GotAggregateFocus += HandleOutsideChange;
        view.Closed += HandleClosed;
        SwatchOptions.Changed += HandleOutsideChange;
        Check();
    }

    public event EventHandler<SnapshotSpanEventArgs>? TagsChanged;

    public IEnumerable<ITagSpan<IntraTextAdornmentTag>> GetTags(NormalizedSnapshotSpanCollection spans)
    {
        if (spans.Count == 0)
        {
            yield break;
        }

        foreach (var (span, color) in _marks)
        {
            // The marks can be from before the last key.
            var current = span.TranslateTo(spans[0].Snapshot, SpanTrackingMode.EdgeExclusive);
            var place = new SnapshotSpan(current.Start, 0);

            if (!current.IsEmpty && spans.IntersectsWith(place))
            {
                yield return new TagSpan<IntraTextAdornmentTag>(place, new IntraTextAdornmentTag(CreateSwatch(color), null, PositionAffinity.Successor));
            }
        }
    }

    private Border CreateSwatch(string color)
    {
        var size = Math.Round(_view.FormattedLineSource?.TextHeightAboveBaseline * 0.7 ?? 10);
        return new Border
        {
            Width = size,
            Height = size,
            Margin = new Thickness(1, 0, 3, 0),
            BorderThickness = new Thickness(1),
            BorderBrush = Brushes.Gray,
            Background = new SolidColorBrush(ColorSwatches.ParseColor(color)),
            SnapsToDevicePixels = true,
        };
    }

    private void HandleChanged(object sender, TextContentChangedEventArgs args) => Check();

    private void HandleOutsideChange(object sender, EventArgs args) => Check();

    private void HandleClosed(object sender, EventArgs args)
    {
        _buffer.Changed -= HandleChanged;
        _view.GotAggregateFocus -= HandleOutsideChange;
        _view.Closed -= HandleClosed;
        SwatchOptions.Changed -= HandleOutsideChange;
    }

    private (SnapshotSpan Span, string Color)[] FindMarks(ITextSnapshot snapshot)
    {
        var axaml = snapshot.GetText();
        var (theme, list, _) = ThemeFiles.Shared.Find(_path, axaml, CancellationToken.None);
        return ColorFinder.Find(axaml, theme, list)
            .Select(mark => (new SnapshotSpan(snapshot, mark.Start, mark.Length), mark.Color))
            .ToArray();
    }

    private void Check() => CheckAsync(_buffer.CurrentSnapshot, ++_lastCheck).FileAndForget("twclass/colors");

    private async Task CheckAsync(ITextSnapshot snapshot, int check)
    {
        await TaskScheduler.Default;

        if (check != _lastCheck)
        {
            return;
        }

        var marks = SwatchOptions.AreShown ? FindMarks(snapshot) : [];

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();

        if (check != _lastCheck)
        {
            return;
        }

        // Only the lines with a change are drawn again, because this runs for each key.
        var old = _marks.Select(mark => (Span: mark.Span.TranslateTo(snapshot, SpanTrackingMode.EdgeExclusive), mark.Color)).ToArray();
        var changes = old.Except(marks).Concat(marks.Except(old)).Select(static mark => mark.Span).ToArray();
        _marks = marks;

        foreach (var span in changes)
        {
            TagsChanged?.Invoke(this, new SnapshotSpanEventArgs(span));
        }
    }
}
