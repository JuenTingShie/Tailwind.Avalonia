using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Diagnostics;
using TwClass.Spacing;

namespace TwClass;

public partial class Tw
{
    private const string GridAutoFlow = "Grid.AutoFlow";
    private const string GridAutoColumns = "Grid.AutoColumns";
    private const string GridAutoRows = "Grid.AutoRows";

    private static readonly AttachedProperty<GridPlacer?> GridPlacerProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, GridPlacer?>("GridPlacer");

    /// <summary>
    /// The cell that the grid around an element gives it.
    /// </summary>
    private static readonly AttachedProperty<AutomaticCell?> AutomaticCellProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, AutomaticCell?>("AutomaticCell");

    /// <summary>
    /// Whether an element has the class absolute, which takes it out of the flow of a grid.
    /// </summary>
    private static readonly AttachedProperty<bool> IsAbsoluteProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, bool>("IsAbsolute");

    /// <summary>
    /// What grid-flow-* asks for.
    /// </summary>
    private sealed record GridFlow(bool IsColumn, bool IsDense);

    /// <summary>
    /// The classes that decide where the children of a grid go. No sizes for added tracks means auto.
    /// </summary>
    private sealed record GridAutoPlacement(GridFlow Flow, GridTrackList? Columns, GridTrackList? Rows);

    // grid-flow-*, auto-cols-* and auto-rows-*.
    private static bool TryParseGridAutoUtility(string token, out KeywordAssignment assignment)
    {
        assignment = default;

        var flow = token switch
        {
            "grid-flow-row" => new GridFlow(IsColumn: false, IsDense: false),
            "grid-flow-col" => new GridFlow(IsColumn: true, IsDense: false),
            "grid-flow-dense" or "grid-flow-row-dense" => new GridFlow(IsColumn: false, IsDense: true),
            "grid-flow-col-dense" => new GridFlow(IsColumn: true, IsDense: true),
            _ => null,
        };

        if (flow is not null)
        {
            assignment = new KeywordAssignment(GridAutoFlow, flow);
            return true;
        }

        var isRow = TryStripPrefix(token, "auto-rows-", out var value);

        if (!isRow && !TryStripPrefix(token, "auto-cols-", out value))
        {
            return false;
        }

        GridTrack[]? tracks = value switch
        {
            "auto" => [],
            "max" => [new GridTrack(GridLength.Auto)],
            "fr" => [new GridTrack(GridLength.Star)],

            // The smallest and the largest height of content are the same, but not its width.
            "min" when isRow => [new GridTrack(GridLength.Auto)],

            // A number is a step of --spacing. Other than gap-px, there is no auto-cols-px.
            not "px" when SpacingScale.TryGetStep(value, out var pixels) => [new GridTrack(new GridLength(pixels))],
            _ => null,
        };

        if (tracks is null &&
            (!TryUnwrapArbitrary(value, out var content) || !TryParseTrackList(content.Replace('_', ' ').Trim(), allowRepeat: false, out tracks)))
        {
            return false;
        }

        assignment = new KeywordAssignment(isRow ? GridAutoRows : GridAutoColumns, new GridTrackList(tracks));
        return true;
    }

    private static void SyncGridPlacer(AvaloniaObject element, AppliedValues values)
    {
        if (element is not Grid grid)
        {
            return;
        }

        var placer = grid.GetValue(GridPlacerProperty);

        if (!values.Names.Any(IsGridLayout))
        {
            placer?.Dispose();
            grid.ClearValue(GridPlacerProperty);
            return;
        }

        if (placer is null)
        {
            placer = new GridPlacer(grid);
            grid.SetValue(GridPlacerProperty, placer);
        }

        placer.Use(new GridAutoPlacement(
            values.ValueOf(GridAutoFlow) as GridFlow ?? new GridFlow(IsColumn: false, IsDense: false),
            values.ValueOf(GridAutoColumns) as GridTrackList,
            values.ValueOf(GridAutoRows) as GridTrackList));
    }

    /// <summary>
    /// The columns or rows of a grid without the ones that were added for its children.
    /// </summary>
    private static int CountOwnTracks(Grid grid, bool isColumn) =>
        (isColumn ? grid.ColumnDefinitions.Count : grid.RowDefinitions.Count) - (grid.GetValue(GridPlacerProperty)?.CountAdded(isColumn) ?? 0);

    /// <summary>
    /// Whether the element or the application chose the column or row of an element, and not the grid around it.
    /// </summary>
    private static bool HasOwnTrack(AvaloniaObject element, AttachedProperty<int> track) =>
        element.IsSet(track) && element.GetValue(AutomaticCellProperty)?.Decides(track) != true;

    /// <summary>
    /// Gives the children of one grid that do not choose a cell themselves the next free one, and adds the columns and
    /// rows they need.
    /// </summary>
    private sealed class GridPlacer : IDisposable
    {
        private readonly Grid _grid;
        private readonly HashSet<Control> _children = [];
        private GridAutoPlacement? _settings;
        private ColumnDefinition[] _addedColumns = [];
        private RowDefinition[] _addedRows = [];
        private GridTrackList _addedColumnSizes = new([]);
        private GridTrackList _addedRowSizes = new([]);
        private ColumnDefinitions? _columns;
        private RowDefinitions? _rows;
        private bool _isPlacing;

        /// <summary>
        /// The ones that wait until a change has reached every element.
        /// </summary>
        [ThreadStatic]
        private static HashSet<GridPlacer>? _waiting;

        public GridPlacer(Grid grid)
        {
            _grid = grid;
            grid.Children.CollectionChanged += OnChildrenChanged;
            grid.Initialized += OnInitialized;
            grid.LayoutUpdated += OnLayoutUpdated;
            WatchTracks(grid.ColumnDefinitions, grid.RowDefinitions);
        }

        /// <summary>
        /// Makes a change that can concern many children of a grid, and gives them their cells once at the end.
        /// </summary>
        public static void PlaceAfter(Action change)
        {
            if (_waiting is not null)
            {
                change();
                return;
            }

            var waiting = _waiting = [];

            try
            {
                change();
            }
            finally
            {
                _waiting = null;

                foreach (var placer in waiting)
                {
                    placer.Place();
                }
            }
        }

        public int CountAdded(bool isColumn) => isColumn ? _addedColumns.Length : _addedRows.Length;

        public void Use(GridAutoPlacement settings)
        {
            if (_settings != settings)
            {
                _settings = settings;
                Place();
            }
        }

        /// <summary>
        /// Takes the added tracks out, before the ones of the grid itself are replaced.
        /// </summary>
        public void RemoveAddedTracks()
        {
            // Nothing is placed until the next settings.
            _settings = null;
            _grid.ColumnDefinitions.RemoveAll(_addedColumns);
            _grid.RowDefinitions.RemoveAll(_addedRows);
            (_addedColumns, _addedRows) = ([], []);
            (_addedColumnSizes, _addedRowSizes) = (new([]), new([]));
        }

        public void Dispose()
        {
            _settings = null;
            _grid.Children.CollectionChanged -= OnChildrenChanged;
            _grid.Initialized -= OnInitialized;
            _grid.LayoutUpdated -= OnLayoutUpdated;
            WatchTracks(null, null);

            foreach (var child in _children.ToArray())
            {
                Forget(child);
            }

            if (_addedColumns.Length + _addedRows.Length > 0)
            {
                InvalidateCells(_grid);
                RemoveAddedTracks();
            }
        }

        private void OnInitialized(object? sender, EventArgs e) => Place();

        private void OnChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e) => Place();

        // A Grid does not tell when the application gives it another collection.
        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (_columns != _grid.ColumnDefinitions || _rows != _grid.RowDefinitions)
            {
                WatchTracks(_grid.ColumnDefinitions, _grid.RowDefinitions);
                Place();
            }
        }

        private void WatchTracks(ColumnDefinitions? columns, RowDefinitions? rows)
        {
            _columns?.CollectionChanged -= OnTracksChanged;
            _rows?.CollectionChanged -= OnTracksChanged;
            (_columns, _rows) = (columns, rows);
            columns?.CollectionChanged += OnTracksChanged;
            rows?.CollectionChanged += OnTracksChanged;
        }

        private void OnTracksChanged(object? sender, NotifyCollectionChangedEventArgs e) => Place();

        private void OnChildPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Grid.ColumnProperty || e.Property == Grid.RowProperty ||
                e.Property == Grid.ColumnSpanProperty || e.Property == Grid.RowSpanProperty ||
                e.Property == Visual.IsVisibleProperty || e.Property == IsAbsoluteProperty || e.Property == Flex.OrderProperty)
            {
                // The classes are asked for the span as well, and they are only up to date when all their values are written.
                if (((Control)sender!).GetValue(ElementStateProperty) is not { } state || !state.DelayPlacement())
                {
                    Place();
                }
            }
        }

        private void Forget(Control child)
        {
            _children.Remove(child);
            child.PropertyChanged -= OnChildPropertyChanged;
            child.GetValue(AutomaticCellProperty)?.Set(null, null);
            child.ClearValue(AutomaticCellProperty);
        }

        public void Place()
        {
            // While AXAML creates the grid, its children and their properties come one by one.
            if (_isPlacing || _settings is not { } settings || !_grid.IsInitialized)
            {
                return;
            }

            if (_waiting is not null)
            {
                _waiting.Add(this);
                return;
            }

            _isPlacing = true;

            try
            {
                foreach (var removed in _children.Except(_grid.Children).ToArray())
                {
                    Forget(removed);
                }

                foreach (var added in _grid.Children.Where(_children.Add))
                {
                    added.PropertyChanged += OnChildPropertyChanged;
                    added.SetValue(AutomaticCellProperty, new AutomaticCell(added));
                }

                Place(settings);
            }
            finally
            {
                _isPlacing = false;
            }
        }

        private void Place(GridAutoPlacement settings)
        {
            // The application can have added a track after the added ones, or taken those out.
            if (!_grid.ColumnDefinitions.TakeLast(_addedColumns.Length).SequenceEqual(_addedColumns) ||
                !_grid.RowDefinitions.TakeLast(_addedRows.Length).SequenceEqual(_addedRows))
            {
                RemoveAddedTracks();
                _settings = settings;
            }

            var columns = CountOwnTracks(_grid, isColumn: true);
            var rows = CountOwnTracks(_grid, isColumn: false);
            var isColumnFlow = settings.Flow.IsColumn;
            var items = new List<(Control Child, GridItem Item)>();

            foreach (var child in _grid.Children.OrderBy(Flex.GetOrder))
            {
                if (!child.IsVisible || child.GetValue(IsAbsoluteProperty))
                {
                    child.GetValue(AutomaticCellProperty)!.Set(null, null);
                    continue;
                }

                var column = SideOf(child, Grid.ColumnProperty, Grid.ColumnSpanProperty, GridColumnSpan, columns);
                var row = SideOf(child, Grid.RowProperty, Grid.RowSpanProperty, GridRowSpan, rows);
                items.Add((child, isColumnFlow ? new GridItem(column, row) : new GridItem(row, column)));
            }

            var (lineCount, crossCount) = PlaceItems([.. items.Select(static item => item.Item)], isColumnFlow ? rows : columns, settings.Flow.IsDense);
            AddTracks(settings, isColumnFlow ? lineCount : crossCount, isColumnFlow ? crossCount : lineCount);

            foreach (var (child, item) in items)
            {
                var (column, row) = isColumnFlow ? (item.Line, item.Cross) : (item.Cross, item.Line);
                child.GetValue(AutomaticCellProperty)!.Set(column.IsFixed ? null : column.Start, row.IsFixed ? null : row.Start);
            }
        }

        private static GridSide SideOf(Control child, AttachedProperty<int> track, AttachedProperty<int> spanProperty, string spanName, int ownTracks)
        {
            var isFixed = HasOwnTrack(child, track);
            var start = isFixed ? Math.Min(child.GetValue(track), MaxGridTracks) : 0;
            var span = child.GetValue(spanProperty);
            var state = child.GetValue(ElementStateProperty);

            if (state?.SpansAllTracks(spanName) == true)
            {
                // Between the first and the last line of the grid, as in CSS.
                return new GridSide(start, Math.Max(ownTracks - start, 1), IsFixed: true);
            }

            // An application can write a large span for all tracks, because a Grid cuts it off.
            var isCutOff = ownTracks > 0 && state?.HasApplied(spanName) != true;
            return new GridSide(start, isCutOff ? Math.Clamp(ownTracks - start, 1, span) : Math.Min(span, MaxGridTracks), isFixed);
        }

        private void AddTracks(GridAutoPlacement settings, int columnCount, int rowCount)
        {
            var columns = Added(columnCount, CountOwnTracks(_grid, isColumn: true), settings.Columns);
            var rows = Added(rowCount, CountOwnTracks(_grid, isColumn: false), settings.Rows);

            if (columns.Equals(_addedColumnSizes) && rows.Equals(_addedRowSizes))
            {
                return;
            }

            InvalidateCells(_grid);
            RemoveAddedTracks();
            _settings = settings;
            (_addedColumnSizes, _addedRowSizes) = (columns, rows);
            _addedColumns = Array.ConvertAll(columns.Tracks, ColumnOf);
            _addedRows = Array.ConvertAll(rows.Tracks, RowOf);
            _grid.ColumnDefinitions.AddRange(_addedColumns);
            _grid.RowDefinitions.AddRange(_addedRows);

            static GridTrackList Added(int needed, int own, GridTrackList? sizes)
            {
                // A Grid without definitions has one track that fills it, which is enough unless a class gives its size.
                if (sizes is not { Tracks.Length: > 0 })
                {
                    return new GridTrackList(own == 0 && needed <= 1 ? [] : [.. Enumerable.Repeat(new GridTrack(GridLength.Auto), Math.Max(needed - own, 0))]);
                }

                return new GridTrackList([.. Enumerable.Range(0, Math.Max(needed - own, 0)).Select(index => sizes.Tracks[index % sizes.Tracks.Length])]);
            }
        }
    }

    /// <summary>
    /// The first track and the number of tracks of a grid item in one direction, counted from 0.
    /// </summary>
    /// <param name="Start">The first track.</param>
    /// <param name="Span">The number of tracks.</param>
    /// <param name="IsFixed">Whether the start is given, or else still has to be found.</param>
    private readonly record struct GridSide(int Start, int Span, bool IsFixed)
    {
        public int End => Start + Span;
    }

    /// <summary>
    /// A child of a grid: its place in the direction that the grid is filled in line by line, and across it.
    /// </summary>
    private sealed class GridItem(GridSide line, GridSide cross)
    {
        public GridSide Line { get; private set; } = line;

        public GridSide Cross { get; private set; } = cross;

        public void MoveTo(int line, int cross)
        {
            Line = Line with { Start = line };
            Cross = Cross with { Start = cross };
        }
    }

    /// <summary>
    /// The grid item placement algorithm of CSS (https://www.w3.org/TR/css-grid-1/#auto-placement-algo). Returns the number
    /// of lines and the number of cells across them that the items need.
    /// </summary>
    private static (int Lines, int Cross) PlaceItems(GridItem[] items, int ownCross, bool isDense)
    {
        var taken = new HashSet<(int Line, int Cross)>();
        var crossCount = Math.Max(ownCross, 1);
        var lineCount = 0;

        foreach (var item in items.Where(static item => item.Line.IsFixed && item.Cross.IsFixed))
        {
            Take(item, item.Line.Start, item.Cross.Start);
        }

        // Where the search in each line goes on when it does not go back for gaps.
        var nextInLine = new Dictionary<int, int>();

        foreach (var item in items.Where(static item => item.Line.IsFixed && !item.Cross.IsFixed))
        {
            var cross = isDense ? 0 : nextInLine.GetValueOrDefault(item.Line.Start);

            while (!IsFree(item, item.Line.Start, cross))
            {
                cross++;
            }

            Take(item, item.Line.Start, cross);
            nextInLine[item.Line.Start] = item.Cross.End;
        }

        var others = Array.FindAll(items, static item => !item.Line.IsFixed);
        crossCount = others.Select(static item => item.Cross.End).Append(crossCount).Max();
        var (atLine, atCross) = (0, 0);

        foreach (var item in others)
        {
            if (isDense)
            {
                (atLine, atCross) = (0, 0);
            }

            if (item.Cross.IsFixed)
            {
                atLine += item.Cross.Start < atCross ? 1 : 0;
                atCross = item.Cross.Start;

                while (!IsFree(item, atLine, atCross))
                {
                    atLine++;
                }
            }
            else
            {
                while (atCross + item.Cross.Span > crossCount || !IsFree(item, atLine, atCross))
                {
                    (atLine, atCross) = atCross + item.Cross.Span >= crossCount ? (atLine + 1, 0) : (atLine, atCross + 1);
                }
            }

            Take(item, atLine, atCross);
        }

        return (lineCount, crossCount);

        bool IsFree(GridItem item, int line, int cross)
        {
            for (var l = line; l < line + item.Line.Span; l++)
            {
                for (var c = cross; c < cross + item.Cross.Span; c++)
                {
                    if (taken.Contains((l, c)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        void Take(GridItem item, int line, int cross)
        {
            item.MoveTo(line, cross);

            for (var l = line; l < item.Line.End; l++)
            {
                for (var c = cross; c < item.Cross.End; c++)
                {
                    taken.Add((l, c));
                }
            }

            lineCount = Math.Max(lineCount, item.Line.End);
            crossCount = Math.Max(crossCount, item.Cross.End);
        }
    }

    /// <summary>
    /// The column and row that a grid gives one child. They have <see cref="BindingPriority.Style"/>, the weakest there is,
    /// so whatever the application or a class sets on the child wins.
    /// </summary>
    private sealed class AutomaticCell(Control child)
    {
        private (int Value, IDisposable? Handle) _column;
        private (int Value, IDisposable? Handle) _row;

        /// <summary>
        /// Whether the value of the property comes from here.
        /// </summary>
        public bool Decides(AttachedProperty<int> track)
        {
            var (value, handle) = track == Grid.ColumnProperty ? _column : _row;
            return handle is not null && child.GetValue(track) == value && child.GetDiagnostic(track).Priority == BindingPriority.Style;
        }

        /// <summary>
        /// Moves the child, or leaves the column or row to the child for null.
        /// </summary>
        public void Set(int? column, int? row)
        {
            Set(Grid.ColumnProperty, column, ref _column);
            Set(Grid.RowProperty, row, ref _row);
        }

        // 0 is the default. Not writing it leaves less to tell apart from what the application sets.
        private void Set(AttachedProperty<int> track, int? value, ref (int Value, IDisposable? Handle) current)
        {
            var before = current.Handle;

            if (value is > 0 && before is not null && current.Value == value)
            {
                return;
            }

            current = value is > 0 ? (value.Value, child.SetValue(track, value.Value, BindingPriority.Style)) : default;
            before?.Dispose();
        }
    }
}
