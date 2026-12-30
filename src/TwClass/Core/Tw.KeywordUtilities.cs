using System.Collections.Concurrent;
using System.Globalization;
using Avalonia;
using Avalonia.Logging;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;

namespace TwClass;

public partial class Tw
{
    // Keyword utilities map a fixed token (e.g. "font-bold") to one or more Avalonia property values. Unlike the
    // numeric utilities above they need no parsing, so they are described by a table and applied generically.
    // A Value that is a Func<object> is created when the utility is applied, for values that need a platform
    // service (such as cursors) and so cannot be built up front.
    private readonly record struct KeywordAssignment(string PropertyName, object Value);

    /// <summary>
    /// Stands for the theme that the user prefers, which is looked up when the class is applied and followed from then on.
    /// </summary>
    private static readonly object PreferredTheme = new();

    private static readonly ConcurrentDictionary<PropertyLookupKey, AvaloniaProperty?> KeywordPropertyCache = new();

    private static readonly Dictionary<string, KeywordAssignment[]> KeywordUtilities = CreateKeywordUtilities();

    private static Dictionary<string, KeywordAssignment[]> CreateKeywordUtilities()
    {
        var table = new Dictionary<string, KeywordAssignment[]>(StringComparer.Ordinal);

        void Add(string token, string propertyName, object value) =>
            table[token] = [new KeywordAssignment(propertyName, value)];

        Add("font-sans", "FontFamily", new FontFamily(SansFonts));
        Add("font-serif", "FontFamily", new FontFamily(SerifFonts));
        Add("font-mono", "FontFamily", new FontFamily(MonoFonts));
        Add("font-thin", "FontWeight", FontWeight.Thin);
        Add("font-extralight", "FontWeight", FontWeight.ExtraLight);
        Add("font-light", "FontWeight", FontWeight.Light);
        Add("font-normal", "FontWeight", FontWeight.Normal);
        Add("font-medium", "FontWeight", FontWeight.Medium);
        Add("font-semibold", "FontWeight", FontWeight.SemiBold);
        Add("font-bold", "FontWeight", FontWeight.Bold);
        Add("font-extrabold", "FontWeight", FontWeight.ExtraBold);
        Add("font-black", "FontWeight", FontWeight.Black);

        Add("italic", "FontStyle", FontStyle.Italic);
        Add("not-italic", "FontStyle", FontStyle.Normal);

        Add("text-ellipsis", "TextTrimming", TextTrimming.CharacterEllipsis);
        Add("text-clip", "TextTrimming", TextTrimming.None);
        Add("text-wrap", "TextWrapping", TextWrapping.Wrap);
        Add("text-nowrap", "TextWrapping", TextWrapping.NoWrap);
        Add("hidden", "IsVisible", false);
        Add("block", "IsVisible", true);
        // object-fit maps to Image.Stretch (elements without Stretch ignore the token with a warning).
        Add("object-contain", "Stretch", Stretch.Uniform);
        Add("object-cover", "Stretch", Stretch.UniformToFill);
        Add("object-fill", "Stretch", Stretch.Fill);
        Add("object-none", "Stretch", Stretch.None);
        table["object-scale-down"] =
            [new KeywordAssignment("Stretch", Stretch.Uniform), new KeywordAssignment("StretchDirection", StretchDirection.DownOnly)];

        // Per-axis overflow maps to ScrollViewer scroll bar visibility.
        Add("overflow-x-auto", "ScrollViewer.HorizontalScrollBarVisibility", ScrollBarVisibility.Auto);
        Add("overflow-x-scroll", "ScrollViewer.HorizontalScrollBarVisibility", ScrollBarVisibility.Visible);
        Add("overflow-x-hidden", "ScrollViewer.HorizontalScrollBarVisibility", ScrollBarVisibility.Hidden);
        Add("overflow-x-clip", "ScrollViewer.HorizontalScrollBarVisibility", ScrollBarVisibility.Disabled);
        Add("overflow-y-auto", "ScrollViewer.VerticalScrollBarVisibility", ScrollBarVisibility.Auto);
        Add("overflow-y-scroll", "ScrollViewer.VerticalScrollBarVisibility", ScrollBarVisibility.Visible);
        Add("overflow-y-hidden", "ScrollViewer.VerticalScrollBarVisibility", ScrollBarVisibility.Hidden);
        Add("overflow-y-clip", "ScrollViewer.VerticalScrollBarVisibility", ScrollBarVisibility.Disabled);

        // overflow-auto and overflow-scroll set both axes. Only a control with a ScrollViewer can scroll its content.
        void AddOverflow(string token, ScrollBarVisibility visibility) =>
            table[token] =
            [
                new KeywordAssignment("ScrollViewer.HorizontalScrollBarVisibility", visibility),
                new KeywordAssignment("ScrollViewer.VerticalScrollBarVisibility", visibility),
            ];

        AddOverflow("overflow-auto", ScrollBarVisibility.Auto);
        AddOverflow("overflow-scroll", ScrollBarVisibility.Visible);

        Add("uppercase", TextCaseName, TextCase.Upper);
        Add("lowercase", TextCaseName, TextCase.Lower);
        Add("capitalize", TextCaseName, TextCase.Capitalized);
        Add("normal-case", TextCaseName, TextCase.Normal);

        Add("accent-auto", AccentBrushName, AutoAccent.Brush);
        Add("scrollbar-auto", HidesScrollBars, false);
        Add("scrollbar-none", HidesScrollBars, true);

        // SVG-style shape paint: fill-none / stroke-none clear the paint, stroke-<n> sets the outline thickness.
        Add("fill-none", "Fill", Brushes.Transparent);
        Add("stroke-none", "Stroke", Brushes.Transparent);
        // font-stretch-* maps to FontStretch; the rendered width depends on the font providing that face.
        table["font-stretch-ultra-condensed"] = FontWidthAssignments(50);
        table["font-stretch-extra-condensed"] = FontWidthAssignments(62.5);
        table["font-stretch-condensed"] = FontWidthAssignments(75);
        table["font-stretch-semi-condensed"] = FontWidthAssignments(87.5);
        table["font-stretch-normal"] = FontWidthAssignments(100);
        table["font-stretch-semi-expanded"] = FontWidthAssignments(112.5);
        table["font-stretch-expanded"] = FontWidthAssignments(125);
        table["font-stretch-extra-expanded"] = FontWidthAssignments(150);
        table["font-stretch-ultra-expanded"] = FontWidthAssignments(200);
        // overscroll-behavior maps to scroll chaining; contain and none both stop chaining to the parent.
        Add("overscroll-auto", "ScrollViewer.IsScrollChainingEnabled", true);
        Add("overscroll-contain", "ScrollViewer.IsScrollChainingEnabled", false);
        Add("overscroll-none", "ScrollViewer.IsScrollChainingEnabled", false);

        // color-scheme (Tailwind v4 scheme-*) selects the theme variant for the element and its subtree.
        Add("scheme-light", "RequestedThemeVariant", ThemeVariant.Light);
        Add("scheme-dark", "RequestedThemeVariant", ThemeVariant.Dark);
        Add("scheme-normal", "RequestedThemeVariant", ThemeVariant.Default);
        Add("scheme-light-dark", "RequestedThemeVariant", PreferredTheme);

        // "only" keeps a browser from darkening a light page by itself, which Avalonia never does.
        Add("scheme-only-light", "RequestedThemeVariant", ThemeVariant.Light);
        Add("scheme-only-dark", "RequestedThemeVariant", ThemeVariant.Dark);

        // scroll-snap-type maps to ScrollViewer snap points. In Tailwind snap-x / snap-y / snap-both have
        // proximity strictness on their own; here they are mandatory unless snap-proximity says otherwise. snap-start / center
        // / end work on a child, and on the scroller for all children.
        table["snap-x"] = [new KeywordAssignment("ScrollViewer.HorizontalSnapPointsType", SnapPointsType.Mandatory)];
        table["snap-y"] = [new KeywordAssignment("ScrollViewer.VerticalSnapPointsType", SnapPointsType.Mandatory)];
        table["snap-both"] =
        [
            new KeywordAssignment("ScrollViewer.HorizontalSnapPointsType", SnapPointsType.Mandatory),
            new KeywordAssignment("ScrollViewer.VerticalSnapPointsType", SnapPointsType.Mandatory),
        ];
        table["snap-none"] =
        [
            new KeywordAssignment("ScrollViewer.HorizontalSnapPointsType", SnapPointsType.None),
            new KeywordAssignment("ScrollViewer.VerticalSnapPointsType", SnapPointsType.None),
        ];

        // As in CSS, these do not turn snapping on by themselves.
        Add("snap-mandatory", SnapsWhenClose, false);
        Add("snap-proximity", SnapsWhenClose, true);

        void AddSnapAlignment(string token, SnapPointsAlignment alignment) =>
            table[token] =
            [
                new KeywordAssignment("ScrollViewer.HorizontalSnapPointsAlignment", alignment),
                new KeywordAssignment("ScrollViewer.VerticalSnapPointsAlignment", alignment),
                new KeywordAssignment(SnapsNowhere, false),
            ];

        AddSnapAlignment("snap-start", SnapPointsAlignment.Near);
        AddSnapAlignment("snap-center", SnapPointsAlignment.Center);
        AddSnapAlignment("snap-end", SnapPointsAlignment.Far);

        Add("snap-align-none", SnapsNowhere, true);

        Add("snap-normal", StopsAtEverySnapPoint, false);
        Add("snap-always", StopsAtEverySnapPoint, true);

        Add("whitespace-nowrap", "TextWrapping", TextWrapping.NoWrap);
        Add("whitespace-normal", "TextWrapping", TextWrapping.Wrap);
        // Avalonia never collapses spaces or newlines, so the pre classes only choose whether the text wraps.
        Add("whitespace-pre", "TextWrapping", TextWrapping.NoWrap);
        Add("whitespace-pre-wrap", "TextWrapping", TextWrapping.Wrap);
        table["whitespace-pre-line"] =
            [new KeywordAssignment("TextWrapping", TextWrapping.Wrap), new KeywordAssignment(CollapsesSpacesName, true)];

        Add("break-all", WordBreakName, WordBreak.All);
        Add("break-keep", WordBreakName, WordBreak.Keep);

        // vertical-align maps to Inline.BaselineAlignment, so it works on inlines such as Run and not on controls.
        // Avalonia draws Superscript at the top of the line, but Top and TextTop lower down, below where Baseline text of
        // the same size starts. The top classes therefore use Superscript.
        Add("align-baseline", "BaselineAlignment", BaselineAlignment.Baseline);
        Add("align-top", "BaselineAlignment", BaselineAlignment.Superscript);
        Add("align-text-top", "BaselineAlignment", BaselineAlignment.Superscript);
        Add("align-middle", "BaselineAlignment", BaselineAlignment.Center);
        Add("align-bottom", "BaselineAlignment", BaselineAlignment.Bottom);
        Add("align-text-bottom", "BaselineAlignment", BaselineAlignment.TextBottom);
        Add("align-sub", "BaselineAlignment", BaselineAlignment.Subscript);
        Add("align-super", "BaselineAlignment", BaselineAlignment.Superscript);

        Add("overflow-hidden", "ClipToBounds", true);
        Add("overflow-clip", "ClipToBounds", true);
        Add("overflow-visible", "ClipToBounds", false);
        Add("z-auto", "ZIndex", 0);

        // Filters map to Visual.Effect. Effects are animatable objects that belong to the UI thread, so each element
        // gets its own instance created when the utility is applied. An element has a single Effect, so a blur and a
        // drop shadow on the same element replace each other: the one that is later in Tailwind's style sheet wins.
        // backdrop-blur-* uses the same radii on Visual.BackdropEffect, which is separate, so it combines with both.
        void AddBlur(string suffix, double radius)
        {
            table["blur-" + suffix] = [CreateBlur("Effect", radius)];
            table["backdrop-blur-" + suffix] = [CreateBlur("BackdropEffect", radius)];
        }

        AddBlur("none", 0);
        AddBlur("xs", 4);
        AddBlur("sm", 8);
        AddBlur("md", 12);
        AddBlur("lg", 16);
        AddBlur("xl", 24);
        AddBlur("2xl", 40);
        AddBlur("3xl", 64);

        table["drop-shadow-none"] =
        [
            new KeywordAssignment(
                "Effect",
                (Func<object>)(() => new DropShadowEffect { BlurRadius = 0, OffsetX = 0, OffsetY = 0, Opacity = 0 })),
        ];

        Add("mix-blend-normal", "BlendMode", BitmapBlendingMode.SourceOver);
        Add("mix-blend-multiply", "BlendMode", BitmapBlendingMode.Multiply);
        Add("mix-blend-screen", "BlendMode", BitmapBlendingMode.Screen);
        Add("mix-blend-overlay", "BlendMode", BitmapBlendingMode.Overlay);
        Add("mix-blend-darken", "BlendMode", BitmapBlendingMode.Darken);
        Add("mix-blend-lighten", "BlendMode", BitmapBlendingMode.Lighten);
        Add("mix-blend-color-dodge", "BlendMode", BitmapBlendingMode.ColorDodge);
        Add("mix-blend-color-burn", "BlendMode", BitmapBlendingMode.ColorBurn);
        Add("mix-blend-hard-light", "BlendMode", BitmapBlendingMode.HardLight);
        Add("mix-blend-soft-light", "BlendMode", BitmapBlendingMode.SoftLight);
        Add("mix-blend-difference", "BlendMode", BitmapBlendingMode.Difference);
        Add("mix-blend-exclusion", "BlendMode", BitmapBlendingMode.Exclusion);
        Add("mix-blend-hue", "BlendMode", BitmapBlendingMode.Hue);
        Add("mix-blend-saturation", "BlendMode", BitmapBlendingMode.Saturation);
        Add("mix-blend-color", "BlendMode", BitmapBlendingMode.Color);
        Add("mix-blend-luminosity", "BlendMode", BitmapBlendingMode.Luminosity);
        Add("mix-blend-plus-lighter", "BlendMode", BitmapBlendingMode.Plus);

        // Self-alignment follows CSS grid semantics: align-self is the block (vertical) axis, justify-self the inline
        // (horizontal) axis and place-self sets both. Avalonia aligns an element inside its parent with these properties.
        void AddSelfAlignment(string suffix, VerticalAlignment vertical, HorizontalAlignment horizontal)
        {
            table["self-" + suffix] = [new KeywordAssignment("VerticalAlignment", vertical)];
            table["justify-self-" + suffix] = [new KeywordAssignment("HorizontalAlignment", horizontal)];
            table["place-self-" + suffix] =
            [
                new KeywordAssignment("VerticalAlignment", vertical),
                new KeywordAssignment("HorizontalAlignment", horizontal),
            ];
        }

        // FlexPanel container utilities. Other panels have no matching property and log the usual warning.
        Add("flex-nowrap", "Wrap", FlexWrap.NoWrap);
        Add("flex-wrap", "Wrap", FlexWrap.Wrap);
        Add("flex-wrap-reverse", "Wrap", FlexWrap.WrapReverse);

        Add("items-start", "AlignItems", FlexAlignItems.FlexStart);
        Add("items-end", "AlignItems", FlexAlignItems.FlexEnd);
        Add("items-center", "AlignItems", FlexAlignItems.Center);
        Add("items-stretch", "AlignItems", FlexAlignItems.Stretch);

        // The other half of place-items-*, justify-items, has no effect in a flex container.
        Add("place-items-start", "AlignItems", FlexAlignItems.FlexStart);
        Add("place-items-end", "AlignItems", FlexAlignItems.FlexEnd);
        Add("place-items-center", "AlignItems", FlexAlignItems.Center);
        Add("place-items-stretch", "AlignItems", FlexAlignItems.Stretch);

        // place-content-* sets align-content and justify-content together.
        void AddContentAlignment(string suffix, FlexJustifyContent justify, FlexAlignContent align)
        {
            Add("justify-" + suffix, "JustifyContent", justify);
            Add("content-" + suffix, "AlignContent", align);
            table["place-content-" + suffix] =
            [
                new KeywordAssignment("JustifyContent", justify),
                new KeywordAssignment("AlignContent", align),
            ];
        }

        AddContentAlignment("start", FlexJustifyContent.FlexStart, FlexAlignContent.FlexStart);
        AddContentAlignment("end", FlexJustifyContent.FlexEnd, FlexAlignContent.FlexEnd);
        AddContentAlignment("center", FlexJustifyContent.Center, FlexAlignContent.Center);
        AddContentAlignment("between", FlexJustifyContent.SpaceBetween, FlexAlignContent.SpaceBetween);
        AddContentAlignment("around", FlexJustifyContent.SpaceAround, FlexAlignContent.SpaceAround);
        AddContentAlignment("evenly", FlexJustifyContent.SpaceEvenly, FlexAlignContent.SpaceEvenly);

        // In a flex container CSS treats justify-content: stretch and normal as flex-start, and align-content: normal
        // as stretch.
        AddContentAlignment("stretch", FlexJustifyContent.FlexStart, FlexAlignContent.Stretch);
        Add("justify-normal", "JustifyContent", FlexJustifyContent.FlexStart);
        Add("content-normal", "AlignContent", FlexAlignContent.Stretch);

        AddSelfAlignment("start", VerticalAlignment.Top, HorizontalAlignment.Left);
        AddSelfAlignment("center", VerticalAlignment.Center, HorizontalAlignment.Center);
        AddSelfAlignment("end", VerticalAlignment.Bottom, HorizontalAlignment.Right);
        AddSelfAlignment("stretch", VerticalAlignment.Stretch, HorizontalAlignment.Stretch);

        Add("pointer-events-none", "IsHitTestVisible", false);
        Add("pointer-events-auto", "IsHitTestVisible", true);

        void AddCursor(string token, StandardCursorType type) =>
            Add(token, CursorName, (Func<object>)(() => new Cursor(type)));

        AddCursor("cursor-auto", StandardCursorType.Arrow);
        AddCursor("cursor-default", StandardCursorType.Arrow);
        AddCursor("cursor-pointer", StandardCursorType.Hand);
        AddCursor("cursor-text", StandardCursorType.Ibeam);
        AddCursor("cursor-wait", StandardCursorType.Wait);
        AddCursor("cursor-progress", StandardCursorType.AppStarting);
        AddCursor("cursor-crosshair", StandardCursorType.Cross);
        AddCursor("cursor-move", StandardCursorType.SizeAll);
        AddCursor("cursor-help", StandardCursorType.Help);
        AddCursor("cursor-not-allowed", StandardCursorType.No);
        AddCursor("cursor-none", StandardCursorType.None);
        AddCursor("cursor-ew-resize", StandardCursorType.SizeWestEast);
        AddCursor("cursor-ns-resize", StandardCursorType.SizeNorthSouth);
        AddCursor("cursor-alias", StandardCursorType.DragLink);
        AddCursor("cursor-copy", StandardCursorType.DragCopy);
        AddCursor("cursor-no-drop", StandardCursorType.No);
        AddCursor("cursor-all-scroll", StandardCursorType.SizeAll);
        AddCursor("cursor-col-resize", StandardCursorType.SizeWestEast);
        AddCursor("cursor-row-resize", StandardCursorType.SizeNorthSouth);
        AddCursor("cursor-n-resize", StandardCursorType.TopSide);
        AddCursor("cursor-e-resize", StandardCursorType.RightSide);
        AddCursor("cursor-s-resize", StandardCursorType.BottomSide);
        AddCursor("cursor-w-resize", StandardCursorType.LeftSide);
        AddCursor("cursor-ne-resize", StandardCursorType.TopRightCorner);
        AddCursor("cursor-nw-resize", StandardCursorType.TopLeftCorner);
        AddCursor("cursor-se-resize", StandardCursorType.BottomRightCorner);
        AddCursor("cursor-sw-resize", StandardCursorType.BottomLeftCorner);

        // Avalonia has no diagonal cursor with two arrows. On Windows its corner cursors look like one.
        AddCursor("cursor-nesw-resize", StandardCursorType.TopRightCorner);
        AddCursor("cursor-nwse-resize", StandardCursorType.TopLeftCorner);

        // Avalonia has no standard cursor for these.
        Add("cursor-grab", CursorName, new DrawnCursor(CursorShape.OpenHand));
        Add("cursor-grabbing", CursorName, new DrawnCursor(CursorShape.ClosedHand));
        Add("cursor-zoom-in", CursorName, new DrawnCursor(CursorShape.ZoomIn));
        Add("cursor-zoom-out", CursorName, new DrawnCursor(CursorShape.ZoomOut));
        Add("cursor-context-menu", CursorName, new DrawnCursor(CursorShape.ContextMenu));
        Add("cursor-cell", CursorName, new DrawnCursor(CursorShape.Cell));
        Add("cursor-vertical-text", CursorName, new DrawnCursor(CursorShape.VerticalText));
        table["truncate"] =
        [
            new KeywordAssignment("TextTrimming", TextTrimming.CharacterEllipsis),
            new KeywordAssignment("TextWrapping", TextWrapping.NoWrap),
        ];

        return table;
    }

    private static KeywordAssignment CreateBlur(string propertyName, double cssRadius) =>
        new(propertyName, new DeferredValue((propertyName, cssRadius), () => new BlurEffect { Radius = ToAvaloniaBlurRadius(cssRadius) }));

    /// <summary>
    /// Converts the radius of a CSS blur() or drop-shadow() to the Avalonia radius that looks the same. CSS uses the
    /// radius as the standard deviation of the blur, while Avalonia's Skia renderer uses 0.288675 * radius + 0.5
    /// (SkBlurRadiusToSigma).
    /// </summary>
    private static double ToAvaloniaBlurRadius(double cssRadius) => Math.Max(0, (cssRadius - 0.5) / 0.288675);

    /// <summary>
    /// Whether a utility changes the theme variant of the element it is on (scheme-*).
    /// </summary>
    private static bool SetsTheme(string utility) =>
        KeywordUtilities.TryGetValue(utility, out var assignments) &&
        Array.Exists(assignments, static assignment => assignment.PropertyName == "RequestedThemeVariant");

    private static bool TryParseKeywordUtility(string token, out KeywordAssignment[] assignments)
    {
        if (KeywordUtilities.TryGetValue(token, out assignments!))
        {
            return true;
        }

        // blur-[<px>] and backdrop-blur-[<px>] take an arbitrary radius.
        var isBackdropBlur = token.StartsWith("backdrop-blur-[", StringComparison.Ordinal);

        if ((isBackdropBlur || token.StartsWith("blur-[", StringComparison.Ordinal)) &&
            TryParseArbitraryDouble(token[token.IndexOf('[')..], out var blurRadius) &&
            blurRadius >= 0)
        {
            assignments = [CreateBlur(isBackdropBlur ? "BackdropEffect" : "Effect", blurRadius)];
            return true;
        }

        // stroke-<number> sets the stroke width in pixels.
        if (token.StartsWith("stroke-", StringComparison.Ordinal) &&
            int.TryParse(token["stroke-".Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var strokeWidth))
        {
            assignments = [new KeywordAssignment("StrokeThickness", (double)strokeWidth)];
            return true;
        }

        // Unlike other widths, stroke-[2] needs no unit.
        if (TryStripPrefix(token, "stroke-", out var stroke) && TryUnwrapArbitrary(stroke, out var width) &&
            (TryParseFactor(width, out var strokeThickness) || TryParseArbitraryDouble(stroke, out strokeThickness)) &&
            strokeThickness >= 0)
        {
            assignments = [new KeywordAssignment("StrokeThickness", strokeThickness)];
            return true;
        }

        // zoom-<number> is a percentage, and zoom-[<value>] a number or a percentage. As in browsers, 0 is not zoomed.
        if (TryStripPrefix(token, "zoom-", out var zoom) && TryParseAmount(zoom, out var factor))
        {
            factor = factor == 0 ? 1 : factor;
            assignments = [new KeywordAssignment("LayoutTransform", new DeferredValue(("zoom", factor), () => new ScaleTransform(factor, factor)))];
            return true;
        }

        if (TryParseGridUtility(token, out var grid))
        {
            assignments = grid;
            return true;
        }

        if (TryParsePositionUtility(token, out var position))
        {
            assignments = position;
            return true;
        }

        if (TryParseTextFlowUtility(token, out var textFlow))
        {
            assignments = [textFlow];
            return true;
        }

        // z-<integer> and z-[<integer>] are open-ended, so they are parsed rather than listed in the table.
        if (token.StartsWith("z-", StringComparison.Ordinal) && TryParseZIndex(token["z-".Length..], out var zIndex))
        {
            assignments = [new KeywordAssignment("ZIndex", zIndex)];
            return true;
        }

        // A leading dash negates a scale value (-z-10); arbitrary values carry their own sign (z-[-3]).
        if (token.StartsWith("-z-", StringComparison.Ordinal) && !token.Contains('[') &&
            TryParseZIndex(token["-z-".Length..], out var negativeZIndex) && negativeZIndex > 0)
        {
            assignments = [new KeywordAssignment("ZIndex", -negativeZIndex)];
            return true;
        }

        if (TryStripPrefix(token, "font-", out var font) && TryParseFontUtility(font, out assignments))
        {
            return true;
        }

        if (TryParseContainerUtility(token, out assignments))
        {
            return true;
        }

        // line-clamp-<n> limits the visible lines and ends the last one with an ellipsis; line-clamp-none removes the limit.
        // Text wraps in CSS unless a class says otherwise, so both let it wrap.
        if (token.StartsWith("line-clamp-", StringComparison.Ordinal))
        {
            var value = token["line-clamp-".Length..];

            if (TryUnwrapArbitrary(value, out var content))
            {
                value = content;
            }

            if (value == "none")
            {
                assignments =
                [
                    new KeywordAssignment("MaxLines", 0),
                    new KeywordAssignment("TextTrimming", TextTrimming.None),
                    new KeywordAssignment("TextWrapping", TextWrapping.Wrap),
                ];
                return true;
            }

            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var lines) && lines > 0)
            {
                assignments =
                [
                    new KeywordAssignment("MaxLines", lines),
                    new KeywordAssignment("TextTrimming", TextTrimming.CharacterEllipsis),
                    new KeywordAssignment("TextWrapping", TextWrapping.Wrap),
                ];
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Takes out what an earlier class set for the same CSS property through another Avalonia property. overflow and
    /// scroll-snap-type are one property each in CSS: with overflow-scroll overflow-visible, nothing scrolls.
    /// </summary>
    private static void RemoveReplacedValues(string token, Dictionary<string, object> values)
    {
        const string horizontalBar = "ScrollViewer.HorizontalScrollBarVisibility";
        const string verticalBar = "ScrollViewer.VerticalScrollBarVisibility";

        switch (token)
        {
            case "overflow-auto" or "overflow-scroll" or "overflow-hidden" or "overflow-clip" or "overflow-visible":
                values.Remove("ClipToBounds");
                values.Remove(horizontalBar);
                values.Remove(verticalBar);
                break;

            // Only both axes together replace overflow-hidden.
            case var _ when (token.StartsWith("overflow-x-", StringComparison.Ordinal) && values.ContainsKey(verticalBar)) ||
                (token.StartsWith("overflow-y-", StringComparison.Ordinal) && values.ContainsKey(horizontalBar)):
                values.Remove("ClipToBounds");
                break;

            case "snap-x":
                values.Remove("ScrollViewer.VerticalSnapPointsType");
                break;

            case "snap-y":
                values.Remove("ScrollViewer.HorizontalSnapPointsType");
                break;
        }
    }

    private static bool TryParseZIndex(string value, out int zIndex)
    {
        if (TryUnwrapArbitrary(value, out var content))
        {
            value = content;
        }
        else if (value.StartsWith('[') || value.EndsWith(']'))
        {
            zIndex = default;
            return false;
        }

        return int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out zIndex);
    }

    internal static bool TryResolveKeywordValue(AvaloniaObject element, string propertyName, object rawValue, out object value)
    {
        if (rawValue is not Func<object> factory)
        {
            value = rawValue;
            return true;
        }

        try
        {
            value = factory();
            return true;
        }
        catch (InvalidOperationException exception)
        {
            // Platform services (for example the cursor factory) are missing on this target or in this host.
            Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                element,
                "Tw.Class could not create the '{PropertyName}' value on this platform ({Reason}); the utility was ignored.",
                propertyName,
                exception.Message);
            value = null!;
            return false;
        }
    }

    private static AvaloniaProperty? FindKeywordProperty(Type type, string propertyName)
    {
        // Canvas position utilities set Canvas' attached properties, which are not declared on the element's own type.
        return propertyName switch
        {
            "Canvas.Left" => Canvas.LeftProperty,
            "Canvas.Top" => Canvas.TopProperty,
            "Canvas.Right" => Canvas.RightProperty,
            "Canvas.Bottom" => Canvas.BottomProperty,
            "Flex.Grow" => Flex.GrowProperty,
            "Flex.Shrink" => Flex.ShrinkProperty,
            "Flex.Basis" => Flex.BasisProperty,
            "Flex.Order" => Flex.OrderProperty,
            FlexAlignSelf => Flex.AlignSelfProperty,
            ContainerSizingName => Container.SizingProperty,
            ContainerNameName => Container.NameProperty,
            GridColumn => Grid.ColumnProperty,
            GridRow => Grid.RowProperty,
            GridColumnSpan => Grid.ColumnSpanProperty,
            GridRowSpan => Grid.RowSpanProperty,
            "ScrollViewer.HorizontalSnapPointsType" => ScrollViewer.HorizontalSnapPointsTypeProperty,
            "ScrollViewer.VerticalSnapPointsType" => ScrollViewer.VerticalSnapPointsTypeProperty,
            "ScrollViewer.HorizontalSnapPointsAlignment" => ScrollViewer.HorizontalSnapPointsAlignmentProperty,
            "ScrollViewer.VerticalSnapPointsAlignment" => ScrollViewer.VerticalSnapPointsAlignmentProperty,
            "ScrollViewer.IsScrollChainingEnabled" => ScrollViewer.IsScrollChainingEnabledProperty,
            "ScrollViewer.HorizontalScrollBarVisibility" => ScrollViewer.HorizontalScrollBarVisibilityProperty,
            "ScrollViewer.VerticalScrollBarVisibility" => ScrollViewer.VerticalScrollBarVisibilityProperty,
            TextCaseName => TextCaseProperty,
            CollapsesSpacesName when type.IsAssignableTo(typeof(TextBlock)) => CollapsesSpacesProperty,
            TextIndentName when type.IsAssignableTo(typeof(Control)) => TextIndentProperty,
            TabWidthName when type.IsAssignableTo(typeof(Control)) => TabWidthProperty,
            SnapsNowhere when type.IsAssignableTo(typeof(Control)) => SnapsNowhereProperty,
            AccentBrushName when type.IsAssignableTo(typeof(Control)) => AccentBrushProperty,
            ScrollBarThumbBrushName when type.IsAssignableTo(typeof(Control)) => ScrollBarThumbBrushProperty,
            ScrollBarTrackBrushName when type.IsAssignableTo(typeof(Control)) => ScrollBarTrackBrushProperty,
            WordBreakName when type.IsAssignableTo(typeof(Control)) => WordBreakProperty,
            FontWidthName when FindKeywordProperty(type, "FontStretch") is not null => FontWidthProperty,
            ScrollMarginName when type.IsAssignableTo(typeof(Control)) => ScrollMarginProperty,
            ScrollPaddingName when type.IsAssignableTo(typeof(ScrollViewer)) || type.IsAssignableTo(typeof(ItemsControl)) => ScrollPaddingProperty,
            HidesScrollBars => HidesScrollBarsProperty,
            SnapsWhenClose => SnapsWhenCloseProperty,
            StopsAtEverySnapPoint => StopsAtEverySnapPointProperty,
            BoxShadowName when HasShadowOnPart(type) => Border.BoxShadowProperty,
            _ => KeywordPropertyCache.GetOrAdd(new PropertyLookupKey(type, propertyName), FindRegisteredProperty),
        };
    }
}
