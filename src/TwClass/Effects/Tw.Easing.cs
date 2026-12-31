using System.Collections.Concurrent;
using System.Globalization;
using Avalonia.Animation.Easings;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// Easings by the text between the brackets, null for one that is not valid. Easings compare by reference, so a new
    /// one for every update would look like a change and start animations again.
    /// </summary>
    private static readonly ConcurrentDictionary<string, Easing?> ArbitraryEasings = new(StringComparer.Ordinal);

    private static Easing? ParseArbitraryEasing(string value) => ArbitraryEasings.GetOrAdd(value, static text => text switch
    {
        "linear" => EaseLinear,
        // The CSS keywords, which are not the curves of Tailwind's ease-in, ease-out and ease-in-out.
        "ease" => new SplineEasing(0.25, 0.1, 0.25, 1),
        "ease-in" => new SplineEasing(0.42, 0, 1, 1),
        "ease-out" => new SplineEasing(0, 0, 0.58, 1),
        "ease-in-out" => new SplineEasing(0.42, 0, 0.58, 1),
        "step-start" => new StepsEasing(1, "jump-start"),
        "step-end" => new StepsEasing(1, "jump-end"),
        _ => ParseCubicBezier(text) ?? ParseSteps(text) ?? ParseLinear(text),
    });

    private static Easing? ParseCubicBezier(string text)
    {
        if (FunctionArguments(text, "cubic-bezier") is not [var first, var second, var third, var fourth] ||
            !TryParseSignedNumber(first, out var x1) ||
            !TryParseSignedNumber(second, out var y1) ||
            !TryParseSignedNumber(third, out var x2) ||
            !TryParseSignedNumber(fourth, out var y2))
        {
            return null;
        }

        // Time cannot run backwards. SplineEasing throws for these values.
        return x1 is >= 0 and <= 1 && x2 is >= 0 and <= 1 ? new SplineEasing(x1, y1, x2, y2) : null;
    }

    private static StepsEasing? ParseSteps(string text)
    {
        if (FunctionArguments(text, "steps") is not [var countText, .. var rest] ||
            rest.Length > 1 ||
            !int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out var count))
        {
            return null;
        }

        var position = rest is [var given] ? given : "jump-end";

        return position switch
        {
            "start" or "end" when count >= 1 => new StepsEasing(count, $"jump-{position}"),
            "jump-start" or "jump-end" or "jump-both" when count >= 1 => new StepsEasing(count, position),
            // Both ends are held, so there have to be two steps.
            "jump-none" when count >= 2 => new StepsEasing(count, position),
            _ => null,
        };
    }

    // Each argument is a value with up to two percentages, before or after it, that say when it is reached. As in browsers,
    // there have to be two arguments.
    private static Easing? ParseLinear(string text)
    {
        if (FunctionArguments(text, "linear") is not { Length: >= 2 } arguments)
        {
            return null;
        }

        var points = new List<(double? Input, double Output)>();

        foreach (var argument in arguments)
        {
            var parts = argument.Split('_', StringSplitOptions.RemoveEmptyEntries);
            var percentages = parts.Where(static part => part.EndsWith('%')).ToArray();

            if (percentages.Length > 2 || parts.Length != percentages.Length + 1)
            {
                return null;
            }

            // The percentages stand together, so the value is the first or the last part.
            var isValueLast = parts[0].EndsWith('%');

            if (!TryParseSignedNumber(isValueLast ? parts[^1] : parts[0], out var output))
            {
                return null;
            }

            if (percentages.Length == 0)
            {
                points.Add((null, output));
            }

            foreach (var percentage in percentages)
            {
                if (!TryParseSignedNumber(percentage[..^1], out var percent))
                {
                    return null;
                }

                points.Add((percent / 100, output));
            }
        }

        return new LinearPointsEasing(PlacePoints(points));
    }

    /// <summary>
    /// Gives every point a place that is not before an earlier one, and spreads the points without a percentage evenly.
    /// </summary>
    private static (double Input, double Output)[] PlacePoints(List<(double? Input, double Output)> points)
    {
        var placed = new (double Input, double Output)[points.Count];
        var last = points.Count - 1;
        var previous = 0;

        for (var i = 0; i <= last; i++)
        {
            if ((points[i].Input ?? (i == 0 ? 0 : i == last ? 1 : null)) is not { } input)
            {
                continue;
            }

            placed[i] = (i == 0 ? input : Math.Max(input, placed[previous].Input), points[i].Output);

            for (var between = previous + 1; between < i; between++)
            {
                var part = (double)(between - previous) / (i - previous);
                placed[between] = (
                    placed[previous].Input + ((placed[i].Input - placed[previous].Input) * part),
                    points[between].Output);
            }

            previous = i;
        }

        return placed;
    }

    // Splits name(a,b), where `_` stands for a space. Null when the text is something else.
    private static string[]? FunctionArguments(string text, string name) =>
        TryStripPrefix(text, name, out var arguments) && arguments is ['(', .., ')']
            ? arguments[1..^1].Split(',').Select(static argument => argument.Trim('_')).ToArray()
            : null;

    private static bool TryParseSignedNumber(string text, out double number) =>
        double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number) &&
        double.IsFinite(number) &&
        text[^1] != '.';

    /// <summary>
    /// CSS linear(): straight lines between points. Before the first and after the last one, the nearest line goes on.
    /// </summary>
    private sealed class LinearPointsEasing((double Input, double Output)[] points) : Easing
    {
        public override double Ease(double progress)
        {
            // Of several points at the same place, the last one counts.
            var index = Array.FindLastIndex(points, point => point.Input <= progress);

            if (index >= 0 && points[index].Input == progress)
            {
                return points[index].Output;
            }

            var (start, end) = index < 0 ? (points[0], points[1])
                : index == points.Length - 1 ? (points[^2], points[^1])
                : (points[index], points[index + 1]);

            return start.Input == end.Input
                ? (index < 0 ? start : end).Output
                : start.Output + ((end.Output - start.Output) * (progress - start.Input) / (end.Input - start.Input));
        }
    }

    /// <summary>
    /// CSS steps(): the value jumps instead of moving. The position says whether it also jumps at the start, at the end, at
    /// both or at neither.
    /// </summary>
    private sealed class StepsEasing(int count, string position) : Easing
    {
        public override double Ease(double progress)
        {
            var jumps = position switch
            {
                "jump-none" => count - 1,
                "jump-both" => count + 1,
                _ => count,
            };
            var step = Math.Floor(progress * count) + (position is "jump-start" or "jump-both" ? 1 : 0);
            return Math.Clamp(step, 0, jumps) / jumps;
        }
    }
}
