using System.Globalization;
using Avalonia.Controls;
using Avalonia.Layout;
using TwClass.Core;

namespace TwClass;

public partial class Tw
{
    private const string GridColumnDefinitions = "Grid.ColumnDefinitions";
    private const string GridRowDefinitions = "Grid.RowDefinitions";

    /// <summary>
    /// The most tracks a grid class may create, and the highest line number or span it may name.
    /// </summary>
    private const int MaxGridTracks = 1000;

    /// <summary>
    /// The weight of a track that can grow up to a length. CSS lets it grow before an fr track gets any space, so it has
    /// to outweigh every practical number of fr.
    /// </summary>
    private const double GrowsFirst = 1_000_000;

    /// <summary>
    /// One column or row: its size and the sizes it never goes below and above. <paramref name="Parts"/> has the ones that
    /// are a percentage.
    /// </summary>
    private readonly record struct GridTrack(
        GridLength Size,
        double Min = 0,
        double Max = double.PositiveInfinity,
        GridTrackParts Parts = default)
    {
        /// <summary>
        /// Turns percentages into pixels. While the size of the grid is unknown, they count as auto, as in CSS.
        /// </summary>
        public GridTrack Resolve(Layoutable grid, double gridSize)
        {
            var isKnown = double.IsFinite(gridSize);
            var min = PixelsOf(Parts.Min, 0) ?? Min;
            return new GridTrack(
                Parts.Size is null ? Size : isKnown ? new GridLength(PixelsOf(Parts.Size, 0)!.Value) : GridLength.Auto,
                min,
                Math.Max(min, PixelsOf(Parts.Max, double.PositiveInfinity) ?? Max));

            // CSS takes 0 for the result of a calculation that is too small.
            double? PixelsOf(RelativeLength? part, double unknown) =>
                part is { } length ? isKnown ? RoundDown(grid, Math.Max(length.Of(gridSize), 0)) : unknown : null;
        }
    }

    /// <summary>
    /// The sizes of a track that are a part of the grid, or null for each that is not.
    /// </summary>
    private readonly record struct GridTrackParts(RelativeLength? Size, RelativeLength? Min, RelativeLength? Max);

    /// <summary>
    /// The tracks of one grid-cols-* or grid-rows-* class. Two lists are equal when their tracks are, so an unchanged
    /// class leaves the definitions of the grid alone.
    /// </summary>
    private sealed class GridTrackList(GridTrack[] tracks, GridTrackList? source = null) : IEquatable<GridTrackList>
    {
        public GridTrack[] Tracks { get; } = tracks;

        /// <summary>
        /// The list as it is in the class, with its percentages.
        /// </summary>
        public GridTrackList Source => source ?? this;

        public bool HasParts => Array.Exists(Tracks, static track => track.Parts != default);

        public GridTrackList Resolve(Layoutable grid, double gridSize) =>
            new(Array.ConvertAll(Tracks, track => track.Resolve(grid, gridSize)), this);

        public bool Equals(GridTrackList? other) => other is not null && Tracks.AsSpan().SequenceEqual(other.Tracks);

        public override bool Equals(object? obj) => Equals(obj as GridTrackList);

        public override int GetHashCode() => Tracks.Aggregate(Tracks.Length, HashCode.Combine);
    }

    // grid-cols-* / grid-rows-* replace the tracks of a Grid. The others say what it does with children without a place.
    private static bool TryParseGridUtility(string token, out KeywordAssignment[] assignments)
    {
        assignments = [];

        if (TryParseGridAutoUtility(token, out var assignment))
        {
            assignments = [assignment];
            return true;
        }

        if (token.StartsWith("grid-cols-", StringComparison.Ordinal) || token.StartsWith("grid-rows-", StringComparison.Ordinal))
        {
            if (!TryParseGridTracks(token["grid-cols-".Length..], out var tracks))
            {
                return false;
            }

            var tracksProperty = token.StartsWith("grid-cols-", StringComparison.Ordinal) ? GridColumnDefinitions : GridRowDefinitions;
            assignments = [new KeywordAssignment(tracksProperty, new GridTrackList(tracks))];
            return true;
        }

        return false;
    }

    // The value of grid-cols-* / grid-rows-*: a number of equal tracks, none, or a CSS track list in brackets with
    // underscores for spaces ([200px_minmax(0,1fr)]).
    private static bool TryParseGridTracks(string value, out GridTrack[] tracks)
    {
        tracks = [];

        if (ClassNumber.TryParseWhole(value, out int count))
        {
            if (count is < 1 or > MaxGridTracks)
            {
                return false;
            }

            tracks = [.. Enumerable.Repeat(new GridTrack(GridLength.Star), count)];
            return true;
        }

        if (TryUnwrapArbitrary(value, out var content))
        {
            value = content.Replace('_', ' ').Trim();

            return value == "none" || TryParseTrackList(value, allowRepeat: true, out tracks);
        }

        return value == "none";
    }

    private static bool TryParseTrackList(string text, bool allowRepeat, out GridTrack[] tracks)
    {
        tracks = [];
        var parsed = new List<GridTrack>();

        foreach (var part in SplitOutsideParentheses(text, ' '))
        {
            if (part.Length == 0)
            {
                continue;
            }

            if (allowRepeat && TryGetArguments(part, "repeat", out var arguments))
            {
                // CSS does not allow a repeat() inside another one.
                if (arguments.Length != 2 ||
                    !int.TryParse(arguments[0], NumberStyles.None, CultureInfo.InvariantCulture, out var count) ||
                    count is < 1 or > MaxGridTracks ||
                    !TryParseTrackList(arguments[1], allowRepeat: false, out var repeated) ||
                    count * repeated.Length > MaxGridTracks)
                {
                    return false;
                }

                parsed.AddRange(Enumerable.Repeat(repeated, count).SelectMany(static track => track));
            }
            else if (TryParseTrack(part, out var track))
            {
                parsed.Add(track);
            }
            else
            {
                return false;
            }

            if (parsed.Count > MaxGridTracks)
            {
                return false;
            }
        }

        tracks = [.. parsed];
        return tracks.Length > 0;
    }

    // A length or percentage, <n>fr, auto, max-content, fit-content() with a length, or minmax() with a length or auto as
    // the minimum. An Avalonia Auto track is as large as its content wants to be, which is CSS's max-content.
    private static bool TryParseTrack(string text, out GridTrack track)
    {
        track = default;

        if (TryGetArguments(text, "minmax", out var arguments))
        {
            var min = 0.0;
            RelativeLength? minPart = null;

            if (arguments.Length != 2 ||
                (arguments[0] != "auto" && !TryParseTrackLength(arguments[0], out min, out minPart)))
            {
                return false;
            }

            if (TryParseFlexibleTrack(arguments[1], out var flexible))
            {
                track = new GridTrack(flexible, min, Parts: new GridTrackParts(null, minPart, null));
                return true;
            }

            if (!TryParseTrackLength(arguments[1], out var max, out var maxPart))
            {
                return false;
            }

            // As in CSS, the minimum wins over a smaller maximum.
            track = new GridTrack(
                new GridLength(GrowsFirst, GridUnitType.Star),
                min,
                maxPart is null ? Math.Max(min, max) : double.PositiveInfinity,
                new GridTrackParts(null, minPart, maxPart));
            return true;
        }

        if (TryGetArguments(text, "fit-content", out arguments))
        {
            if (arguments.Length != 1 || !TryParseTrackLength(arguments[0], out var limit, out var limitPart))
            {
                return false;
            }

            track = new GridTrack(
                GridLength.Auto,
                Max: limitPart is null ? limit : double.PositiveInfinity,
                Parts: new GridTrackParts(null, null, limitPart));
            return true;
        }

        if (text == "max-content")
        {
            track = new GridTrack(GridLength.Auto);
            return true;
        }

        if (TryParseFlexibleTrack(text, out var size))
        {
            track = new GridTrack(size);
            return true;
        }

        if (TryParseTrackLength(text, out var pixels, out var part))
        {
            track = new GridTrack(new GridLength(pixels), Parts: new GridTrackParts(part, null, null));
            return true;
        }

        return false;
    }

    private static bool TryParseFlexibleTrack(string text, out GridLength size)
    {
        size = GridLength.Auto;

        if (text == "auto")
        {
            return true;
        }

        if (!text.EndsWith("fr", StringComparison.Ordinal) || !TryParseFactor(text[..^"fr".Length], out var factor))
        {
            return false;
        }

        size = new GridLength(factor, GridUnitType.Star);
        return true;
    }

    // A percentage gives a part of the grid and 0 pixels.
    private static bool TryParseTrackLength(string text, out double pixels, out RelativeLength? part)
    {
        part = null;

        if (TryParseArbitraryDouble($"[{text}]", out pixels))
        {
            return pixels >= 0;
        }

        if (TryParseCalculation($"[{text}]", RelativeTo.OwnSpace, out var calculation))
        {
            part = calculation;
            return true;
        }

        if (!text.EndsWith('%') || !TryParseFactor(text[..^1], out var percent))
        {
            return false;
        }

        part = new RelativeLength(percent / 100, RelativeTo.OwnSpace);
        return true;
    }

    // Reads the arguments of a CSS function: minmax(0, 1fr) gives 0 and 1fr.
    private static bool TryGetArguments(string text, string function, out string[] arguments)
    {
        var isCall = text.StartsWith(function + "(", StringComparison.Ordinal) && text.EndsWith(')');
        arguments = isCall ? [.. SplitOutsideParentheses(text[(function.Length + 1)..^1], ',')] : [];
        return isCall;
    }

    private static List<string> SplitOutsideParentheses(string text, char separator)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;

        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] == '(')
            {
                depth++;
            }
            else if (text[index] == ')')
            {
                depth--;
            }
            else if (text[index] == separator && depth == 0)
            {
                parts.Add(text[start..index].Trim());
                start = index + 1;
            }
        }

        parts.Add(text[start..].Trim());
        return parts;
    }

    /// <summary>
    /// Whether this is something of a Grid that is not an Avalonia property.
    /// </summary>
    private static bool IsGridLayout(string propertyName) =>
        propertyName is GridColumnDefinitions or GridRowDefinitions or GridAutoFlow or GridAutoColumns or GridAutoRows;

    private static ColumnDefinition ColumnOf(GridTrack track) => new(track.Size) { MinWidth = track.Min, MaxWidth = track.Max };

    private static RowDefinition RowOf(GridTrack track) => new(track.Size) { MinHeight = track.Min, MaxHeight = track.Max };

    /// <summary>
    /// The columns or rows of one class in one grid.
    /// </summary>
    private sealed class GridDefinitions(GridTrackList tracks, bool isColumn)
    {
        private GridTrack[] _sizes = tracks.Tracks;

        public DefinitionBase[] Definitions { get; } =
            Array.ConvertAll(tracks.Tracks, track => isColumn ? (DefinitionBase)ColumnOf(track) : RowOf(track));

        /// <summary>
        /// Gives them the size of the class, except for those that got another one since, such as from a GridSplitter.
        /// </summary>
        public void Resize(GridTrackList current)
        {
            for (var index = 0; index < Definitions.Length; index++)
            {
                var (before, after) = (_sizes[index], current.Tracks[index]);

                if (before == after)
                {
                    continue;
                }

                if (Definitions[index] is ColumnDefinition column && column.Width == before.Size)
                {
                    (column.Width, column.MinWidth, column.MaxWidth) = (after.Size, after.Min, after.Max);
                }
                else if (Definitions[index] is RowDefinition row && row.Height == before.Size)
                {
                    (row.Height, row.MinHeight, row.MaxHeight) = (after.Size, after.Min, after.Max);
                }
            }

            _sizes = current.Tracks;
        }
    }

    /// <summary>
    /// What a grid shows instead of its own columns or rows.
    /// </summary>
    private sealed record ReplacedDefinitions(DefinitionBase[] Own, GridDefinitions Shown);

    // A grid remembers whether each cell is in a fixed, an auto or a star track, and does not notice when other
    // definitions replace the ones it has. It does when the unit of a definition changes.
    private static void InvalidateCells(Grid grid)
    {
        var column = new ColumnDefinition();
        grid.ColumnDefinitions.Add(column);
        column.Width = GridLength.Auto;
        grid.ColumnDefinitions.Remove(column);
    }
}
