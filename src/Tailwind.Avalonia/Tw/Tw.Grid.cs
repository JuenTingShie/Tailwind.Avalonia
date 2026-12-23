using System.Globalization;
using Avalonia.Controls;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private const string GridColumnDefinitions = "Grid.ColumnDefinitions";
    private const string GridRowDefinitions = "Grid.RowDefinitions";

    /// <summary>
    /// The most tracks a grid class may create, and the highest line number or span it may name.
    /// </summary>
    private const int MaxGridTracks = 1000;

    /// <summary>
    /// One column or row: its size and the size it never goes below.
    /// </summary>
    private readonly record struct GridTrack(GridLength Size, double Min = 0);

    /// <summary>
    /// The tracks of one grid-cols-* or grid-rows-* class. Two lists are equal when their tracks are, so an unchanged
    /// class leaves the definitions of the grid alone.
    /// </summary>
    private sealed class GridTrackList(GridTrack[] tracks) : IEquatable<GridTrackList>
    {
        public GridTrack[] Tracks { get; } = tracks;

        public bool Equals(GridTrackList? other) => other is not null && Tracks.AsSpan().SequenceEqual(other.Tracks);

        public override bool Equals(object? obj) => Equals(obj as GridTrackList);

        public override int GetHashCode() => Tracks.Aggregate(Tracks.Length, HashCode.Combine);
    }

    // col-span-N / row-span-N / col-start-N / row-start-N set Grid's attached properties (1-based like CSS);
    // grid-cols-* / grid-rows-* replace the tracks of a Grid.
    private static bool TryParseGridUtility(string token, out KeywordAssignment[] assignments)
    {
        assignments = [];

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

        if (token.Contains(':') || token.Contains('('))
        {
            return false;
        }

        if (token == "col-span-full" || token == "row-span-full")
        {
            // Spans every track that exists on the grid; Grid clamps the span to its track count.
            var property = token.StartsWith("col", StringComparison.Ordinal) ? "Grid.ColumnSpan" : "Grid.RowSpan";
            assignments = [new KeywordAssignment(property, MaxGridTracks)];
            return true;
        }

        foreach (var (prefix, property, offset, min) in GridPrefixes)
        {
            if (!token.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var text = token[prefix.Length..];

            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ||
                number < min || number > MaxGridTracks)
            {
                return false;
            }

            assignments = [new KeywordAssignment(property, number + offset)];
            return true;
        }

        return false;
    }

    private static readonly (string Prefix, string Property, int Offset, int Min)[] GridPrefixes =
    [
        ("col-span-", "Grid.ColumnSpan", 0, 1),
        ("row-span-", "Grid.RowSpan", 0, 1),
        ("col-start-", "Grid.Column", -1, 1),
        ("row-start-", "Grid.Row", -1, 1),
    ];

    // The value of grid-cols-* / grid-rows-*: a number of equal tracks, none, or a CSS track list in brackets with
    // underscores for spaces ([200px_minmax(0,1fr)]).
    private static bool TryParseGridTracks(string value, out GridTrack[] tracks)
    {
        tracks = [];

        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var count))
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

    // A length, <n>fr, auto, max-content, or minmax() with a length or auto as the minimum and <n>fr or auto as the
    // maximum. An Avalonia Auto track is as large as its content wants to be, which is CSS's max-content. A maximum
    // length has no counterpart: CSS grows such a track before any fr track gets space, and Grid shares it out.
    private static bool TryParseTrack(string text, out GridTrack track)
    {
        track = default;

        if (TryGetArguments(text, "minmax", out var arguments))
        {
            var min = 0.0;

            if (arguments.Length != 2 ||
                (arguments[0] != "auto" && !TryParseTrackLength(arguments[0], out min)) ||
                !TryParseFlexibleTrack(arguments[1], out var max))
            {
                return false;
            }

            track = new GridTrack(max, min);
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

        if (TryParseTrackLength(text, out var pixels))
        {
            track = new GridTrack(new GridLength(pixels));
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

    private static bool TryParseTrackLength(string text, out double pixels) =>
        TryParseArbitraryDouble($"[{text}]", out pixels) && pixels >= 0;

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

    private static bool IsGridTracks(string propertyName) => propertyName is GridColumnDefinitions or GridRowDefinitions;
}
