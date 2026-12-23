using System.Collections.Concurrent;
using System.Globalization;
using Avalonia.Animation.Easings;

namespace Tailwind.Avalonia;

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
        _ => ParseCubicBezier(text) ?? ParseSteps(text),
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
            !TryParseNonNegativeInteger(countText, out var count))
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
