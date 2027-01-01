using Avalonia;
using TwClass.Spacing;

namespace TwClass;

public partial class Tw
{
    // top-*, right-*, bottom-*, left-* and inset-* position an element inside a Canvas through its attached properties,
    // which is the Avalonia equivalent of absolute positioning. Outside a Canvas the values are stored but have no effect.
    private static bool TryParsePositionUtility(string token, out KeywordAssignment[] assignments)
    {
        assignments = [];

        if (token.Contains(':') || HasOtherParentheses(token))
        {
            return false;
        }

        var negative = token.StartsWith('-');
        var name = negative ? token[1..] : token;

        string[]? properties = null;
        string? value = null;

        foreach (var (prefix, targets) in PositionPrefixes)
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal) && name.Length > prefix.Length)
            {
                properties = targets;
                value = name[prefix.Length..];
                break;
            }
        }

        if (properties is null || value is null)
        {
            return false;
        }

        if (value == "auto")
        {
            assignments = properties.Select(static property => new KeywordAssignment(property, double.NaN)).ToArray();
            return !negative;
        }

        if (TryParseCalculation(value, RelativeTo.Canvas, out var calculation))
        {
            calculation = negative ? calculation.Negate() : calculation;
            assignments = properties.Select(property => new KeywordAssignment(property, calculation)).ToArray();
            return true;
        }

        if (TryParsePart(value, out var part))
        {
            if (negative && part < 0)
            {
                return false;
            }

            var length = new RelativeLength(negative ? -part : part, RelativeTo.Canvas);
            assignments = properties.Select(property => new KeywordAssignment(property, length)).ToArray();
            return true;
        }

        if (!TryParseScaleOrArbitraryPixels(value, SpacingScale.TryGetPixels, static p => double.IsFinite(p), out var pixels))
        {
            return false;
        }

        // Reject a negative prefix on an already negative arbitrary value, like the margin utilities do.
        if (negative && pixels < 0)
        {
            return false;
        }

        var number = negative ? -pixels : pixels;
        assignments = properties.Select(property => new KeywordAssignment(property, number)).ToArray();
        return true;
    }

    // Longer prefixes first so inset-x- is not read as inset-.
    private static readonly (string Prefix, string[] Targets)[] PositionPrefixes =
    [
        ("inset-s-", [CanvasInlineStart]),
        ("inset-e-", [CanvasInlineEnd]),
        ("inset-bs-", ["Canvas.Top"]),
        ("inset-be-", ["Canvas.Bottom"]),
        ("inset-x-", ["Canvas.Left", "Canvas.Right"]),
        ("inset-y-", ["Canvas.Top", "Canvas.Bottom"]),
        ("inset-", ["Canvas.Left", "Canvas.Top", "Canvas.Right", "Canvas.Bottom"]),
        ("top-", ["Canvas.Top"]),
        ("right-", [CanvasScreenRight]),
        ("bottom-", ["Canvas.Bottom"]),
        ("left-", [CanvasScreenLeft]),
    ];

    /// <summary>
    /// The left side of a canvas as the user sees it. <see cref="OwnSideOf"/> turns it into a property.
    /// </summary>
    private const string CanvasScreenLeft = "Canvas.ScreenLeft";

    /// <summary>
    /// The right side of a canvas as the user sees it.
    /// </summary>
    private const string CanvasScreenRight = "Canvas.ScreenRight";

    /// <summary>
    /// The side of a canvas where a line of text starts.
    /// </summary>
    private const string CanvasInlineStart = "Canvas.InlineStart";

    /// <summary>
    /// The side of a canvas where a line of text ends.
    /// </summary>
    private const string CanvasInlineEnd = "Canvas.InlineEnd";

    // An offset lies in the coordinates of the canvas, like a margin.
    private static string OwnSideOf(AvaloniaObject element, string propertyName)
    {
        SpacingEdge? edge = propertyName switch
        {
            CanvasScreenLeft => SpacingEdge.Left,
            CanvasScreenRight => SpacingEdge.Right,
            CanvasInlineStart => SpacingEdge.Start,
            CanvasInlineEnd => SpacingEdge.End,
            _ => null,
        };

        return edge is not { } side ? propertyName
            : ToOwnSide(side, element, isOutside: true) == SpacingEdge.Left ? "Canvas.Left"
            : "Canvas.Right";
    }
}
