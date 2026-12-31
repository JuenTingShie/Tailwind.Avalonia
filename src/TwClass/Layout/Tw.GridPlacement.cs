using System.Globalization;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using TwClass.Core;

namespace TwClass;

public partial class Tw
{
    private const string GridColumn = "Grid.Column";
    private const string GridRow = "Grid.Row";
    private const string GridColumnSpan = "Grid.ColumnSpan";
    private const string GridRowSpan = "Grid.RowSpan";

    private enum GridLineKind
    {
        Auto,
        Line,
        Span,

        /// <summary>
        /// The first or last line of the grid, for an element that spans all tracks.
        /// </summary>
        Outer,
    }

    /// <summary>
    /// One end of a grid item: a line, counted from 1 or from -1 at the end, or a number of tracks from the other end.
    /// </summary>
    private readonly record struct GridLine(GridLineKind Kind, int Number = 0)
    {
        public static GridLine Auto { get; }
    }

    /// <summary>
    /// Where the classes put an element in the columns or in the rows of a grid. col-* and col-span-* set both ends.
    /// Tailwind emits them before col-start-* and col-end-*, so those win in any class order.
    /// </summary>
    private sealed class GridPlacement
    {
        private (GridLine Start, GridLine End)? _both;
        private GridLine? _start;
        private GridLine? _end;
        private GridLine? _inheritedStart;
        private GridLine? _inheritedEnd;

        public void SetBoth(GridLine start, GridLine end) => _both = (start, end);

        public void SetStart(GridLine line) => _start = line;

        public void SetEnd(GridLine line) => _end = line;

        /// <summary>
        /// Starts a new variant layer. A class for both ends in it also replaces the single ends set so far.
        /// </summary>
        public void BeginLayer()
        {
            if (_both is not null)
            {
                _start ??= _both.Value.Start;
                _end ??= _both.Value.End;
                _both = null;
            }

            _inheritedStart = _start ?? _inheritedStart;
            _inheritedEnd = _end ?? _inheritedEnd;
            _start = _end = null;
        }

        /// <summary>
        /// Adds the track and span that Avalonia needs. <paramref name="countTracks"/> gets the property that depends on the
        /// number of tracks, and is only called for a line that is counted from the end and for a span of all tracks.
        /// </summary>
        public void AddValues(string trackProperty, string spanProperty, Func<string, int> countTracks, Dictionary<string, object> values)
        {
            var start = _start ?? _both?.Start ?? _inheritedStart;
            var end = _end ?? _both?.End ?? _inheritedEnd;

            if (end is null && start is null or { Kind: GridLineKind.Auto })
            {
                return;
            }

            var first = start ?? GridLine.Auto;
            var last = end ?? GridLine.Auto;

            // This leaves the track alone, which can be one that the application chose.
            if (first.Kind == GridLineKind.Outer && last.Kind == GridLineKind.Outer)
            {
                values[spanProperty] = countTracks(spanProperty);
                return;
            }

            first = first.Kind == GridLineKind.Outer ? new GridLine(GridLineKind.Line, 1) : first;
            last = last.Kind == GridLineKind.Outer ? new GridLine(GridLineKind.Line, -1) : last;

            // As in CSS, the start decides when both ends are a span.
            var span = first.Kind == GridLineKind.Span ? first.Number : last.Kind == GridLineKind.Span ? last.Number : 1;

            if (first.Kind != GridLineKind.Line && last.Kind != GridLineKind.Line)
            {
                values[spanProperty] = span;
                return;
            }

            var from = first.Kind == GridLineKind.Line ? Locate(first) : Locate(last) - span;
            var to = last.Kind == GridLineKind.Line ? Locate(last) : from + span;

            if (from > to)
            {
                (from, to) = (to, from);
            }

            // CSS adds a track for a line before the first one, which Grid cannot do.
            from = Math.Max(from, 1);
            values[trackProperty] = from - 1;

            if (end is not null)
            {
                values[spanProperty] = Math.Max(to - from, 1);
            }

            // Three tracks have four lines, and line -1 is the last of them.
            int Locate(GridLine line) => line.Number > 0 ? line.Number : countTracks(trackProperty) + 2 + line.Number;
        }
    }

    // col-span-<n>, col-start-<n>, col-end-<n>, col-<n> and the same for rows.
    private static bool TryApplyGridPlacementToken(string token, GridPlacement columns, GridPlacement rows)
    {
        var isNegated = token.StartsWith('-');
        var name = isNegated ? token[1..] : token;
        var isColumn = name.StartsWith("col-", StringComparison.Ordinal);

        if (!isColumn && !name.StartsWith("row-", StringComparison.Ordinal))
        {
            return false;
        }

        var placement = isColumn ? columns : rows;
        var value = name["col-".Length..];

        if (value.StartsWith("span-", StringComparison.Ordinal))
        {
            value = value["span-".Length..];

            var span = value == "full"
                ? new GridLine(GridLineKind.Outer)
                : (TryUnwrapArbitrary(value, out var number) ? TryParseTrackNumber(number, out var count) : TryParseTrackClass(value, out count))
                    ? new GridLine(GridLineKind.Span, count)
                    : GridLine.Auto;

            if (isNegated || span.Kind == GridLineKind.Auto)
            {
                return false;
            }

            placement.SetBoth(span, span);
            return true;
        }

        if (value.StartsWith("start-", StringComparison.Ordinal))
        {
            if (!TryParseGridLine(value["start-".Length..], isNegated, out var start))
            {
                return false;
            }

            placement.SetStart(start);
            return true;
        }

        if (value.StartsWith("end-", StringComparison.Ordinal))
        {
            if (!TryParseGridLine(value["end-".Length..], isNegated, out var end))
            {
                return false;
            }

            placement.SetEnd(end);
            return true;
        }

        var ends = TryUnwrapArbitrary(value, out var content) ? content.Split('/') : [value];
        var second = GridLine.Auto;

        if (ends.Length > 2 ||
            (ends.Length == 2 && (isNegated || !TryParseCssGridLine(ends[1], out second))) ||
            !(ends.Length == 2 ? TryParseCssGridLine(ends[0], out var first) : TryParseGridLine(value, isNegated, out first)))
        {
            return false;
        }

        placement.SetBoth(first, second);
        return true;
    }

    private static bool TryParseGridLine(string value, bool isNegated, out GridLine line)
    {
        if (!TryUnwrapArbitrary(value, out var content))
        {
            line = GridLine.Auto;

            if (value == "auto")
            {
                return !isNegated;
            }

            if (!TryParseTrackClass(value, out var number))
            {
                return false;
            }

            line = new GridLine(GridLineKind.Line, isNegated ? -number : number);
            return true;
        }

        if (!TryParseCssGridLine(content, out line))
        {
            return false;
        }

        if (isNegated)
        {
            // Two minus signs would cancel each other out, which the other utilities do not accept either.
            var isPositiveLine = line is { Kind: GridLineKind.Line, Number: > 0 };
            line = line with { Number = -line.Number };
            return isPositiveLine;
        }

        return true;
    }

    // A line as CSS writes it, with underscores for spaces: 2, -1, span_2 or auto.
    private static bool TryParseCssGridLine(string text, out GridLine line)
    {
        text = text.Replace('_', ' ').Trim();
        line = GridLine.Auto;

        if (text == "auto")
        {
            return true;
        }

        var isSpan = text.StartsWith("span ", StringComparison.Ordinal);
        var isFromEnd = text.StartsWith('-');
        var digits = isSpan ? text["span ".Length..].TrimStart() : isFromEnd ? text[1..] : text;

        if (!TryParseTrackNumber(digits, out var number))
        {
            return false;
        }

        line = new GridLine(isSpan ? GridLineKind.Span : GridLineKind.Line, isFromEnd ? -number : number);
        return true;
    }

    private static bool TryParseTrackClass(string text, out int number) =>
        ClassNumber.TryParseWhole(text, out number) && number is >= 1 and <= MaxGridTracks;

    private static bool TryParseTrackNumber(string text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number is >= 1 and <= MaxGridTracks;

    // A grid without definitions has one track.
    private static int TrackCountAround(Layoutable element, bool isHorizontal) => element.GetVisualParent() is Grid grid
        ? Math.Max(1, CountOwnTracks(grid, isHorizontal))
        : 1;
}
