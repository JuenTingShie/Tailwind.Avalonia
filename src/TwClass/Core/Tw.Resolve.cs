using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.VisualTree;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// What a class list asks for: raw property values by name (see <see cref="AppliedValues"/>), plus the features
    /// that are more than a property value.
    /// </summary>
    private sealed record ResolvedUtilities(
        Dictionary<string, object> Values,
        Perspective? Perspective,
        IReadOnlyList<CssAnimation> Animations,
        MaskState Mask,
        Outline? Outline,
        TextRenderingMode? FontSmoothing,
        ImageFilter? ImageFilter,
        ObjectPosition? ObjectPosition,
        Divider? Divider,
        ItemsAlignment? ItemsAlignment,
        bool IsAbsolute,
        bool IsSticky,
        bool DependsOnScaling,
        Dictionary<string, RelativeSize> RelativeSizes,
        ClassColors Colors,
        IReadOnlySet<(AvaloniaObject Element, AvaloniaProperty Property)> Sources);

    /// <summary>
    /// The line height and font size used for 0, which Avalonia rejects. Text this small is not visible. A much smaller
    /// number would not do: Avalonia treats a line height that is nearly 0 as not set.
    /// </summary>
    private const double SmallestTextMetric = 0.001;

    /// <summary>
    /// The size of the window that stands for any other one while it is not known and does not matter.
    /// </summary>
    private const double SizeInTrial = 1000;

    /// <summary>
    /// The font size divided by this is the thickness of each decoration-double line, and of an underline with an offset,
    /// when no class sets one. Most fonts recommend about as much for a single underline.
    /// </summary>
    private const double FontSizePerLineThickness = 16;

    /// <summary>
    /// Which problems to log.
    /// </summary>
    private enum LogLevel
    {
        None,

        /// <summary>
        /// Classes that do not exist.
        /// </summary>
        Unrecognized,

        /// <summary>
        /// Also classes that the element cannot use.
        /// </summary>
        All,
    }

    /// <summary>
    /// Combines utilities into property values without changing the element. The tokens are sorted into layers: base
    /// utilities first, then one layer per variant, then the important ones (see <see cref="SortIntoLayers"/>). Within a layer the class
    /// that comes last in Tailwind's style sheet wins; a later layer also overrides what an earlier one set through a different class.
    /// </summary>
    /// <param name="element">The element with the classes.</param>
    /// <param name="tokens">The classes.</param>
    /// <param name="log">Which problems to log.</param>
    /// <param name="isTrial">
    /// Whether this only looks at what the classes set. A size that is not known yet then does not matter.
    /// </param>
    private static ResolvedUtilities Resolve(AvaloniaObject element, IEnumerable<ClassToken> tokens, LogLevel log, bool isTrial = false)
    {
        var values = new Dictionary<string, object>(StringComparer.Ordinal);
        var surroundings = new Surroundings(element);
        var hasMargin = false;
        var hasPadding = false;
        var hasBorderWidth = false;
        var hasWidth = false;
        var hasMinWidth = false;
        var hasMaxWidth = false;
        var hasHeight = false;
        var hasMinHeight = false;
        var hasMaxHeight = false;
        var hasFontSize = false;
        var hasCornerRadius = false;
        var hasOpacity = false;
        TextMetricUtility? defaultLineHeight = null;
        TextMetricUtility? pairedLineHeight = null;
        TextMetricUtility? leading = null;

        // What the variables of a font size set, unless a class for the same property does.
        TextMetricUtility? defaultLetterSpacing = null;
        FontWeight? defaultFontWeight = null;
        bool? invisible = null;
        bool? srOnly = null;
        TextWrapping? overflowWrap = null;
        string? position = null;
        var hasTextAlignment = false;
        ObjectPosition? objectPosition = null;
        object? objectPositionHorizontal = null;
        object? objectPositionVertical = null;
        TransformState? transformState = null;
        Perspective? perspective = null;
        LayoutState? layoutState = null;
        FlexItemState? flexItemState = null;
        BackgroundState? backgroundState = null;
        var clipsBackgroundToText = false;
        var mask = new MaskState();
        ShadowState? shadowState = null;
        OutlineState? outlineState = null;
        DivideState? divideState = null;
        ItemsAlignment? itemsAlignment = null;
        ShadowLayers? textShadowState = null;
        ShadowLayers? dropShadowState = null;
        object? blur = null;

        // Whether filter-none is the last filter. The filters are kept, because one in a later variant brings them all back.
        var isFilterOff = false;

        // An element has one Effect, so a blur, a drop shadow and a text shadow replace each other. These count which one
        // is the last. Tailwind keeps them apart, so the others are back when a class takes the last one away.
        var (blurPlace, dropShadowPlace, textShadowPlace, lastPlace) = (0, 0, 0, 0);
        TextRenderingMode? fontSmoothing = null;
        ImageFilter? imageFilter = null;
        TransitionState? transitionState = null;
        var widthFill = false;
        var heightFill = false;
        var widthFit = false;
        var heightFit = false;
        var aspectRatio = default(double);
        var columns = new GridPlacement();
        var rows = new GridPlacement();
        var relativeSizes = new Dictionary<string, RelativeSize>(StringComparer.Ordinal);
        var hasTextDecoration = false;
        var textDecorationLocations = new List<TextDecorationLocation>();
        double? decorationThickness = null;
        string? decorationStyle = null;
        IReadOnlyList<CssAnimation> animations = [];
        var hasNumericVariants = false;
        var numericFeatures = new List<string>();
        string? fontFeatures = null;
        double? decorationOffset = null;
        ColorUtility? decorationColor = null;
        var hasLetterSpacing = false;
        var letterSpacing = default(TextMetricUtility);
        var textAlignment = default(TextAlignment);
        var opacity = default(double);
        var margin = default(Thickness);
        var padding = default(Thickness);
        var marginParts = default(Thickness);
        var paddingParts = default(Thickness);
        var autoMargins = default(Thickness);
        var ownDivider = element.GetValue(DividerProperty);
        var borderWidth = ownDivider?.Width ?? default;
        ColorUtility? backgroundColor = null;
        ColorUtility? foregroundColor = null;
        BorderState? borderState = null;
        var width = default(double);
        var minWidth = default(double);
        var maxWidth = default(double);
        var height = default(double);
        var minHeight = default(double);
        var maxHeight = default(double);
        var fontSize = default(double);
        var cornerRadius = default(CornerRadius);
        var cornerRadiusParts = default(CornerRadius);

        var layer = ClassLayer.Base;
        var decorationLineIsInherited = false;
        InvalidParts? invalidParts = null;

        double PixelsOf(string propertyName, SizingUtility utility)
        {
            if (utility.Relative is { } length)
            {
                return Measure(propertyName, length);
            }

            relativeSizes.Remove(propertyName);
            return utility.Pixels;
        }

        double Measure(string propertyName, RelativeLength length)
        {
            var measured = MeasureRelativeSize(element, propertyName, length);
            var pixels = element.GetValue(ElementStateProperty)?.LimitRelativeSize(propertyName, measured) ?? measured;
            relativeSizes[propertyName] = new RelativeSize(length, pixels);
            return pixels;
        }

        // Every side that is a part has 0 pixels and the other way around, so the two can be added.
        Thickness AddParts(string propertyName, Thickness pixels, Thickness parts)
        {
            if (parts == default || element is not Layoutable layoutable)
            {
                return pixels;
            }

            var parentWidth = Measure(propertyName, new RelativeLength(1, RelativeTo.Parent));
            return pixels + new Thickness(Rounded(parts.Left), Rounded(parts.Top), Rounded(parts.Right), Rounded(parts.Bottom));

            double Rounded(double part) => RoundDown(layoutable, part * parentWidth);
        }

        // CSS has a horizontal and a vertical radius for every corner and takes the percentage of each side. Avalonia has
        // one radius, so it is a part of the shorter side, which is the same thing in a square.
        CornerRadius AddCornerParts(CornerRadius pixels, CornerRadius parts)
        {
            if (parts == default)
            {
                return pixels;
            }

            var side = Measure(CornerRadiusName, new RelativeLength(1, RelativeTo.ShorterSide));
            return new CornerRadius(
                pixels.TopLeft + (parts.TopLeft * side),
                pixels.TopRight + (parts.TopRight * side),
                pixels.BottomRight + (parts.BottomRight * side),
                pixels.BottomLeft + (parts.BottomLeft * side));
        }

        double PixelsOfFontSize(TextMetricUtility size) => size.IsRelative ? size.Resolve(surroundings.InheritedFontSize()) : size.Value;

        // The class for the font size can come after the one that uses it.
        double SizeOfEm()
        {
            TextMetricUtility? size = null;

            foreach (var other in tokens)
            {
                var name = other.Utility.Split(PartSeparator)[0];

                // A line height with em needs this size itself.
                name = name.StartsWith("text-", StringComparison.Ordinal) && (CssMath.IsNeeded(name) || HasFontUnit(name)) ? WithoutModifier(SizeOfText(name)) : name;
                size = TryParseFontSizeUtility(name, out var utility) ? utility.Size : size;
            }

            return size is { } known ? PixelsOfFontSize(known) : surroundings.CurrentFontSize();

            static string WithoutModifier(string name) => ClassOrder.IndexOfModifier(name) is > 0 and var slash ? name[..slash] : name;
        }

        double SizeOfFont(string unit)
        {
            if (unit == "em")
            {
                return SizeOfEm();
            }

            var height = unit == "lh" ? LineHeightOfClasses() : null;
            return height is { } known && !double.IsNaN(known)
                ? Math.Max(known, SmallestTextMetric)
                : surroundings.SizeOfFontUnit(unit, SizeOfEm(), TypefaceOfClasses(), hasLineHeight: height is not null);
        }

        // As with the font size, the classes count on every element: a Border has no font, but in CSS its ch has one.
        Typeface TypefaceOfClasses()
        {
            var typeface = surroundings.CurrentTypeface();
            var (family, style, weight, stretch) = (typeface.FontFamily, typeface.Style, typeface.Weight, typeface.Stretch);
            FontWeight? weightOfSize = null;
            var hasWeight = false;

            foreach (var other in tokens)
            {
                var parts = other.Utility.Split(PartSeparator);

                foreach (var part in parts[1..])
                {
                    weightOfSize = TryParseKeywordUtility(part, out var partAssignments) && partAssignments[0].Value is FontWeight weightOfPart ? weightOfPart : weightOfSize;
                }

                if (!TryParseKeywordUtility(parts[0], out var assignments))
                {
                    continue;
                }

                foreach (var assignment in assignments)
                {
                    switch (assignment.Value)
                    {
                        case FontFamily value: family = value; break;
                        case FontStyle value: style = value; break;
                        case FontWeight value: (weight, hasWeight) = (value, true); break;
                        case FontStretch value: stretch = value; break;
                    }
                }
            }

            return new Typeface(family, style, hasWeight ? weight : weightOfSize ?? weight, stretch);
        }

        // Null without such a class, and not a number for the line height of the font itself.
        double? LineHeightOfClasses()
        {
            TextMetricUtility? ofSize = null;
            TextMetricUtility? ofSlash = null;
            TextMetricUtility? ofLeading = null;

            foreach (var other in tokens)
            {
                var parts = other.Utility.Split(PartSeparator);

                foreach (var part in parts[1..])
                {
                    if (part.StartsWith(' ') && part.EndsWith(" LineHeight", StringComparison.Ordinal))
                    {
                        (ofSize, ofSlash) = (TextMetricUtility.Inherit, null);
                    }
                    else if (TryParseLineHeightUtility(HasFontUnit(part) || CssMath.IsNeeded(part) ? ReplaceFontUnits(part, SizeOfFontForLine) : part, out var height))
                    {
                        (ofSize, ofSlash) = (height, null);
                    }
                }

                var name = parts[0];

                if (name.StartsWith("leading-", StringComparison.Ordinal) && TryParseLineHeightUtility(ReplaceFontUnits(name, SizeOfFontForLine), out var leadingOfClass))
                {
                    (ofLeading, ofSlash) = (leadingOfClass, null);
                }
                else if (name.StartsWith("text-", StringComparison.Ordinal) && TryParseFontSizeUtility(ReplaceFontUnits(SizeOfText(name), SizeOfFontForLine), out var size) &&
                    (size.LineHeight is not null || size.DefaultLineHeight is not null))
                {
                    (ofSlash, ofSize) = (size.LineHeight, size.DefaultLineHeight ?? ofSize);
                }
                else if (name == " inherit LineHeight")
                {
                    (ofLeading, ofSlash) = (TextMetricUtility.Inherit, null);
                }
            }

            return (ofSlash ?? ofLeading ?? ofSize) is not { } found ? null
                : found == TextMetricUtility.Inherit ? (double)surroundings.InheritedTextValue("LineHeight")!
                : found.IsRelative ? found.Resolve(SizeOfEm()) : found.Value;
        }

        // A line height in lh is a part of the line height of the parent.
        double SizeOfFontForLine(string unit) => unit == "lh" ? SizeOfParentFont(unit) : SizeOfFont(unit);

        double SizeOfParentFont(string unit) => unit == "em" ? surroundings.InheritedFontSize() : surroundings.SizeOfInheritedFontUnit(unit);

        // The units of a font size are those of the parent, but the ones of the line height after it follow the new size.
        string SizeOfText(string name)
        {
            if (!CssMath.IsNeeded(name) && !HasFontUnit(name))
            {
                return name;
            }

            var slash = ClassOrder.IndexOfModifier(name);
            return slash < 0 ? ReplaceFontUnits(name, SizeOfParentFont) : ReplaceFontUnits(name[..slash], SizeOfParentFont) + name[slash..];
        }

        // While the size of the window or the container is not known, such a class is not there.
        IEnumerable<ClassToken> ReplaceUnits(IEnumerable<ClassToken> written)
        {
            foreach (var token in written)
            {
                if (!token.HasLayoutUnit)
                {
                    yield return token;
                }
                else if (ReplaceLayoutUnits(token.Utility, SizeOfUnits) is { } utility)
                {
                    yield return token with { Utility = utility };
                }
                else if (element is not Layoutable)
                {
                    ReportUnsupported(token.WrittenUtility);
                }
                else if (log != LogLevel.None)
                {
                    Resolve(element, [token], log, isTrial: true);
                }
            }

            double SizeOfUnits(string name)
            {
                var size = Measure(name, new RelativeLength(1, BasisOfUnits(name)));
                return isTrial && !double.IsFinite(size) ? SizeInTrial : size;
            }
        }

        // For a margin, a padding, a radius and the size of a flex item. The others work with a RelativeLength.
        string ReplacePercentages(string token)
        {
            if (!token.Contains('%') || !CssMath.IsNeeded(token) || FindPercentageBasis(token) is not { } basis)
            {
                return token;
            }

            var whole = Measure(basis.PropertyName, new RelativeLength(1, basis.Basis));

            if (!double.IsFinite(whole) && basis.Basis == RelativeTo.Parent)
            {
                // Like a percentage alone.
                whole = 0;
            }

            return double.IsFinite(whole) ? Calculate(token, unit => unit == "%" ? whole / 100 : null) : ReplaceByAuto(token);
        }

        if (tokens.Any(static token => token.HasLayoutUnit))
        {
            tokens = ReplaceUnits(tokens).ToArray();
        }

        foreach (var classToken in tokens)
        {
            var (rawToken, writtenToken, tokenLayer) = classToken;

            if (classToken.VariableProblem is { } problem && log >= LogLevel.Unrecognized)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                    element,
                    "Tw.Class cannot use the variable in '{Token}': {Reason}.",
                    rawToken,
                    problem);
            }

            if (writtenToken.Contains(PartSeparator))
            {
                var parts = writtenToken.Split(PartSeparator);
                writtenToken = parts[0];
                Array.ForEach(parts[1..], ApplyPart);
            }

            // h-lh is as high as h-[1lh].
            writtenToken = writtenToken is "h-lh" or "min-h-lh" or "max-h-lh" or "block-lh" or "min-block-lh" or "max-block-lh" ? writtenToken[..^2] + "[1lh]" : writtenToken;

            var isLineHeight = writtenToken.StartsWith("leading-", StringComparison.Ordinal) || writtenToken.StartsWith("text-", StringComparison.Ordinal);
            var token = !writtenToken.StartsWith("text-[", StringComparison.Ordinal) ? ReplaceFontUnits(writtenToken, isLineHeight ? SizeOfFontForLine : SizeOfFont)
                : SizeOfText(writtenToken) is var text && (CssMath.IsNeeded(text) || HasFontUnit(text)) ? ReplaceFontUnits(text, SizeOfFontForLine)
                : text;
            var hasOpenSize = classToken.HasLayoutUnit;

            if (ReplacePercentages(token) is var replaced && replaced != token)
            {
                token = replaced;
                hasOpenSize = true;
            }

            // Like a percentage alone, the result must not take more room than there is.
            double Rounded(double pixels) => hasOpenSize && element is Layoutable layoutable ? RoundDown(layoutable, pixels) : pixels;

            if (!tokenLayer.Equals(layer))
            {
                layer = tokenLayer;
                decorationLineIsInherited = true;
                flexItemState?.BeginLayer();
                columns.BeginLayer();
                rows.BeginLayer();
            }

            if (token.StartsWith(' '))
            {
                ApplyVariableResult(token.Split(' ')[1], token.Split(' ')[^1]);
                continue;
            }

            invalidParts?.Replace(token);

            // CSS only takes the start of a transition from starting:, so whether the element is shown does not depend on it.
            // Here, starting: waits until the element is shown.
            if (token is "hidden" or "block" && layer.Conditions.Any(static condition => condition.Kind == ConditionKind.Starting))
            {
                continue;
            }

            // placeholder: and selection: target pseudo-elements, which Avalonia exposes as plain brush properties:
            // placeholder:text-* -> PlaceholderForeground, selection:bg-* -> SelectionBrush and
            // selection:text-* -> SelectionForegroundBrush.
            if (TryParsePseudoElementBrush(token, out var pseudoProperty, out var pseudoColor))
            {
                values[pseudoProperty] = pseudoColor;
                continue;
            }

            if (TryParseScrollSpacingUtility(token, out var scrollSpacing))
            {
                var spacingName = scrollSpacing.Target == SpacingTarget.Margin ? ScrollMarginName : ScrollPaddingName;
                values[spacingName] = AddScrollSpacing(values.GetValueOrDefault(spacingName) as ScrollSpacing, scrollSpacing, element);
                continue;
            }

            if (TryParseSpacingUtility(token, out var spacingUtility) || TryParseBorderWidthUtility(token, out spacingUtility))
            {
                switch (spacingUtility.Target)
                {
                    case SpacingTarget.Margin:
                        if (!hasMargin)
                        {
                            margin = default;
                            hasMargin = true;
                        }

                        margin = ApplyEdge(margin, spacingUtility.Edge, Rounded(spacingUtility.Pixels), element, isOutside: true);
                        marginParts = ApplyEdge(marginParts, spacingUtility.Edge, spacingUtility.Part, element, isOutside: true);
                        autoMargins = ApplyEdge(autoMargins, spacingUtility.Edge, spacingUtility.IsAuto ? 1 : 0, element, isOutside: true);
                        break;

                    case SpacingTarget.Padding:
                        if (!hasPadding)
                        {
                            padding = default;
                            hasPadding = true;
                        }

                        padding = ApplyEdge(padding, spacingUtility.Edge, Rounded(spacingUtility.Pixels), element);
                        paddingParts = ApplyEdge(paddingParts, spacingUtility.Edge, spacingUtility.Part, element);
                        break;

                    case SpacingTarget.BorderWidth:
                        hasBorderWidth = true;
                        borderWidth = ApplyEdge(borderWidth, spacingUtility.Edge, spacingUtility.Pixels, element);
                        break;
                }

                continue;
            }

            if (token == "container")
            {
                width = Measure("Width", new RelativeLength(1, RelativeTo.Parent));
                maxWidth = Measure("MaxWidth", new RelativeLength(1, RelativeTo.Breakpoint));
                hasWidth = widthFit = hasMaxWidth = true;
                widthFill = false;
                continue;
            }

            if (TryParseSizingUtility(token, out var sizingUtility))
            {
                sizingUtility = sizingUtility with { Pixels = Rounded(sizingUtility.Pixels) };

                switch (sizingUtility.Target)
                {
                    case SizingTarget.Width:
                        width = PixelsOf("Width", sizingUtility);
                        hasWidth = true;
                        widthFill = sizingUtility.Fill;
                        widthFit = sizingUtility.Fit;
                        break;

                    case SizingTarget.Size:
                        width = PixelsOf("Width", sizingUtility);
                        height = PixelsOf("Height", sizingUtility);
                        hasWidth = true;
                        hasHeight = true;
                        widthFill = heightFill = sizingUtility.Fill;
                        widthFit = heightFit = sizingUtility.Fit;
                        break;

                    case SizingTarget.MinWidth:
                        minWidth = PixelsOf("MinWidth", sizingUtility);
                        hasMinWidth = true;
                        break;

                    case SizingTarget.MaxWidth:
                        maxWidth = PixelsOf("MaxWidth", sizingUtility);
                        hasMaxWidth = true;
                        break;

                    case SizingTarget.Height:
                        height = PixelsOf("Height", sizingUtility);
                        hasHeight = true;
                        heightFill = sizingUtility.Fill;
                        heightFit = sizingUtility.Fit;
                        break;

                    case SizingTarget.MinHeight:
                        minHeight = PixelsOf("MinHeight", sizingUtility);
                        hasMinHeight = true;
                        break;

                    case SizingTarget.MaxHeight:
                        maxHeight = PixelsOf("MaxHeight", sizingUtility);
                        hasMaxHeight = true;
                        break;
                }

                continue;
            }

            if (TryParseAspectRatio(token, out var ratio))
            {
                aspectRatio = ratio;

                if (element is not Layoutable)
                {
                    ReportUnsupported(classToken.WrittenUtility);
                }

                continue;
            }

            if (TryParseCornerRadiusUtility(token, out var cornerRadiusUtility))
            {
                if (!hasCornerRadius)
                {
                    cornerRadius = default;
                    hasCornerRadius = true;
                }

                var corners = ToOwnCorners(cornerRadiusUtility.Edge, element);
                cornerRadius = ApplyCornerRadiusEdge(cornerRadius, corners, cornerRadiusUtility.Pixels);
                cornerRadiusParts = ApplyCornerRadiusEdge(cornerRadiusParts, corners, cornerRadiusUtility.Part);
                continue;
            }

            if (TryParseFontSizeUtility(token, out var fontSizeUtility))
            {
                fontSize = PixelsOfFontSize(fontSizeUtility.Size);
                hasFontSize = true;

                // text-sm/6 sets line-height itself rather than --tw-leading, so a later text-lg replaces it. An arbitrary
                // size sets no line height, so the one of another class stays.
                if (fontSizeUtility.LineHeight is not null || fontSizeUtility.DefaultLineHeight is not null)
                {
                    pairedLineHeight = fontSizeUtility.LineHeight;
                    defaultLineHeight = fontSizeUtility.DefaultLineHeight ?? defaultLineHeight;
                }

                continue;
            }

            if (TryParseLetterSpacingUtility(token, out var letterSpacingUtility))
            {
                letterSpacing = letterSpacingUtility;
                hasLetterSpacing = true;
                continue;
            }

            if (TryParseLineHeightUtility(token, out var lineHeightUtility))
            {
                leading = lineHeightUtility;
                pairedLineHeight = null;
                continue;
            }

            if (TryParseBackgroundClipUtility(token, out var backgroundClip))
            {
                clipsBackgroundToText = backgroundClip == BackgroundClip.Text;
                (backgroundState ??= new BackgroundState()).IsClippedToContent = backgroundClip == BackgroundClip.Content;

                if (backgroundClip is BackgroundClip.Border or BackgroundClip.Padding)
                {
                    values[BackgroundSizingName] =
                        backgroundClip == BackgroundClip.Border ? BackgroundSizing.OuterBorderEdge : BackgroundSizing.InnerBorderEdge;
                }

                continue;
            }

            var dropShadowSize = dropShadowState?.Size;

            if (TryApplyDropShadowToken(token, dropShadowState ??= new ShadowLayers()))
            {
                if (dropShadowState.Size != dropShadowSize)
                {
                    dropShadowPlace = ++lastPlace;
                    isFilterOff = false;
                }

                continue;
            }

            if (TryApplyMaskToken(token, ref mask))
            {
                continue;
            }

            if (TryApplyBackgroundToken(token, backgroundState ??= new BackgroundState()))
            {
                continue;
            }

            if (TryApplyShadowToken(token, shadowState ??= new ShadowState()))
            {
                continue;
            }

            if (TryApplyOutlineToken(token, outlineState ??= new OutlineState()))
            {
                continue;
            }

            if (TryApplyDivideToken(token, divideState ??= new DivideState()))
            {
                if (element is not (Panel or ItemsControl))
                {
                    ReportUnsupported("divide-*");
                }

                continue;
            }

            var textShadowSize = textShadowState?.Size;

            if (TryApplyTextShadowToken(token, textShadowState ??= new ShadowLayers()))
            {
                textShadowPlace = textShadowState.Size == textShadowSize ? textShadowPlace : ++lastPlace;
                continue;
            }

            if (TryParseFontSmoothingUtility(token, out var renderingMode))
            {
                fontSmoothing = renderingMode;

                if (element is not Visual)
                {
                    ReportUnsupported(classToken.WrittenUtility);
                }

                continue;
            }

            if (token == "filter-none")
            {
                isFilterOff = true;
                continue;
            }

            if (TryApplyImageFilterToken(token, ref imageFilter))
            {
                isFilterOff = false;

                if (element is not Image)
                {
                    ReportUnsupported(classToken.WrittenUtility);
                }

                continue;
            }

            if (transitionState is null
                ? TryApplyTransitionToken(token, transitionState = new TransitionState())
                : TryApplyTransitionToken(token, transitionState))
            {
                continue;
            }

            if (layoutState is null ? TryApplyLayoutToken(token, layoutState = new LayoutState()) : TryApplyLayoutToken(token, layoutState))
            {
                continue;
            }

            if (TryApplyFlexItemToken(token, flexItemState ??= new FlexItemState()))
            {
                continue;
            }

            if (transformState is null
                ? TryApplyTransformToken(token, transformState = new TransformState())
                : TryApplyTransformToken(token, transformState))
            {
                continue;
            }

            if (TryApplyPerspectiveToken(token, ref perspective))
            {
                if (element is not Visual)
                {
                    ReportUnsupported(classToken.WrittenUtility);
                }

                continue;
            }

            if (TryParseAnimationUtility(token, out var found))
            {
                animations = found;

                // The theme has reported those of its own animations.
                if (log >= LogLevel.Unrecognized && token.Contains('[') && FindMissingKeyframes(found) is { } missing)
                {
                    Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                        element,
                        "Tw.Class: '{Utility}' does nothing, because the theme has no '@keyframes {Name}'.",
                        classToken.WrittenUtility,
                        missing);
                }
                continue;
            }

            if (TryParseNumericVariantUtility(token, out var numericFeature))
            {
                hasNumericVariants = true;

                if (numericFeature is null)
                {
                    numericFeatures.Clear();
                }
                else if (token.StartsWith("font-features-", StringComparison.Ordinal))
                {
                    fontFeatures = numericFeature == "normal" ? null : numericFeature;
                }
                else
                {
                    AddNumericFeature(numericFeatures, numericFeature);
                }

                continue;
            }

            if (token is "decoration-solid" or "decoration-double" or "decoration-dotted" or "decoration-dashed" or "decoration-wavy")
            {
                decorationStyle = token["decoration-".Length..];
                continue;
            }

            if (TryParseDecorationMetricUtility(token, out var isThickness, out var decorationMetric))
            {
                if (isThickness)
                {
                    decorationThickness = decorationMetric;
                }
                else
                {
                    decorationOffset = decorationMetric;
                }

                continue;
            }

            if (TryParseTextDecorationUtility(token, out var decorationLocation))
            {
                hasTextDecoration = true;

                // The line is one CSS property, so a variant replaces the lines of the base.
                if (decorationLineIsInherited)
                {
                    textDecorationLocations.Clear();
                    decorationLineIsInherited = false;
                }

                if (decorationLocation is null)
                {
                    textDecorationLocations.Clear();
                }
                else if (!textDecorationLocations.Contains(decorationLocation.Value))
                {
                    textDecorationLocations.Add(decorationLocation.Value);
                }

                continue;
            }

            // object-position is one CSS property, so the last object-<position> class wins as a whole. Its alignment
            // half goes through the keyword values, in the order of Tailwind, so it composes with self-* / justify-self-*.
            if (TryParseObjectPositionUtility(token, out var objectPositionUtility))
            {
                objectPosition = objectPositionUtility;

                if (element is Image)
                {
                    AssignObjectPositionAlignment(element, values, objectPositionUtility, ref objectPositionHorizontal, ref objectPositionVertical);
                }

                continue;
            }

            if (TryApplyGridPlacementToken(token, columns, rows) || TryApplySelfAuto(token, element, values))
            {
                continue;
            }

            if (TryApplyItemsAlignmentToken(token, element, ref itemsAlignment))
            {
                continue;
            }

            if (TryParseKeywordUtility(token, out var keywordAssignments))
            {
                if (IsSelfAlignmentToken(token) && IsFlexItem(element))
                {
                    AddFlexSelfAlignment(token, values);
                    continue;
                }

                RemoveReplacedValues(token, values);

                foreach (var keywordAssignment in keywordAssignments)
                {
                    var assignment = ForElement(element, token, keywordAssignment);

                    if (assignment.PropertyName == EffectName)
                    {
                        blur = assignment.Value;
                        blurPlace = ++lastPlace;
                        isFilterOff = false;
                    }
                    else if (assignment.Value == PreferredTheme)
                    {
                        values[assignment.PropertyName] = surroundings.ApplicationTheme();
                    }
                    else if (assignment.Value is DrawnCursor cursor)
                    {
                        values[assignment.PropertyName] = cursor.ToValue(element);
                    }
                    else if (assignment.Value is RelativeLength relative)
                    {
                        values[assignment.PropertyName] = Measure(assignment.PropertyName, relative);
                    }
                    else if (assignment.Value is GridTrackList { HasParts: true } tracks && element is Grid grid)
                    {
                        var gridSize = Measure(assignment.PropertyName, new RelativeLength(1, RelativeTo.OwnSpace));
                        values[assignment.PropertyName] = tracks.Resolve(grid, gridSize);
                    }
                    else
                    {
                        values[assignment.PropertyName] = assignment.Value;
                        relativeSizes.Remove(assignment.PropertyName);
                    }
                }

                continue;
            }

            if (TryParseTextAlignUtility(token, out var textAlignUtility))
            {
                textAlignment = textAlignUtility.Alignment;
                hasTextAlignment = true;
                continue;
            }

            // invisible hides the element but keeps its place in layout (CSS visibility: hidden); visible undoes it. CSS
            // only takes the rows and columns of a table away for collapse. Everywhere else it is the same as hidden.
            if (token is "invisible" or "collapse" or "visible")
            {
                invisible = token != "visible";
                continue;
            }

            if (token is SrOnly or NotSrOnly)
            {
                srOnly = token == SrOnly;

                if (element is not Control)
                {
                    ReportUnsupported(classToken.WrittenUtility);
                }
                else if (srOnly == false)
                {
                    margin = default;
                    padding = default;
                    marginParts = default;
                    paddingParts = default;
                    autoMargins = default;
                    width = height = double.NaN;
                    hasMargin = hasWidth = hasHeight = true;
                    hasPadding = FindKeywordProperty(element.GetType(), "Padding") is not null;
                    widthFill = heightFill = widthFit = heightFit = false;
                    relativeSizes.Remove("Width");
                    relativeSizes.Remove("Height");
                    values["ClipToBounds"] = false;

                    if (FindKeywordProperty(element.GetType(), "TextWrapping") is not null)
                    {
                        values["TextWrapping"] = TextWrapping.Wrap;
                    }
                }

                continue;
            }

            // CSS also counts the breaks of wrap-anywhere in the smallest width of the element, which Avalonia has no
            // notion of, so it equals wrap-break-word here.
            if (token is "wrap-break-word" or "wrap-anywhere" or "wrap-normal")
            {
                overflowWrap = token == "wrap-normal" ? TextWrapping.WrapWithOverflow : TextWrapping.Wrap;
                continue;
            }

            if (token is "absolute" or "sticky" or "static" && element is Layoutable)
            {
                position = token;
                continue;
            }

            // In CSS this is wrap-normal as well. An element around the text only hands the word-break part down.
            if (token == "break-normal" && element is Control)
            {
                values[WordBreakName] = WordBreak.Normal;
                overflowWrap = element is TextBlock ? TextWrapping.WrapWithOverflow : overflowWrap;
                continue;
            }

            if (token.StartsWith("whitespace-", StringComparison.Ordinal))
            {
                values.Remove(CollapsesSpacesName);
            }

            if (TryParseOpacityUtility(token, out var opacityUtility))
            {
                opacity = opacityUtility;
                hasOpacity = true;
                continue;
            }

            if (TryApplyBorderToken(token, element, borderState ??= new BorderState()))
            {
                continue;
            }

            if (!TryParseBrushUtility(token, out var brushUtility))
            {
                if (log >= LogLevel.Unrecognized)
                {
                    Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                        element,
                        "Tw.Class ignored unrecognized utility token '{Token}'.",
                        rawToken);
                }

                continue;
            }

            switch (brushUtility.Target)
            {
                case BrushTarget.Background:
                    backgroundColor = brushUtility.Color;
                    break;

                case BrushTarget.Foreground:
                    foregroundColor = brushUtility.Color;
                    break;

                // Caret and selection colors are plain brush properties on text input controls (TextBox and
                // SelectableTextBlock), applied through the keyword mechanism so removed classes are cleared.
                case BrushTarget.CaretBrush:
                    values["CaretBrush"] = brushUtility.Color;
                    break;

                case BrushTarget.PlaceholderForeground:
                    values["PlaceholderForeground"] = brushUtility.Color;
                    break;

                case BrushTarget.Fill:
                    values["Fill"] = brushUtility.Color;
                    break;

                case BrushTarget.Stroke:
                    values["Stroke"] = brushUtility.Color;
                    break;

                case BrushTarget.Accent:
                    values[AccentBrushName] = brushUtility.Color;
                    break;

                case BrushTarget.ScrollBarThumb:
                    values[ScrollBarThumbBrushName] = brushUtility.Color;
                    break;

                case BrushTarget.ScrollBarTrack:
                    values[ScrollBarTrackBrushName] = brushUtility.Color;
                    break;

                case BrushTarget.DecorationBrush:
                    decorationColor = brushUtility.Color;
                    break;

                case BrushTarget.SelectionBrush:
                    values["SelectionBrush"] = brushUtility.Color;
                    break;
            }
        }

        // The colors come after the loop, because current is the text color of the whole class list.
        var foreground = foregroundColor switch
        {
            null => null,
            { IsCurrent: true } or { IsInherit: true } => surroundings.InheritedForeground(foregroundColor.Value.Opacity),
            { } color => new SolidColorBrush(color.Fixed),
        };
        var background = BrushOf(backgroundColor, "Background");
        var borderStyle = borderState?.Style ?? ownDivider?.Style;
        var (borderBrush, borderValue) = ResolveBorder();

        if (borderStyle == "none")
        {
            borderWidth = default;
            hasBorderWidth = true;
        }

        CompleteThemeColors(values);

        foreach (var (propertyName, color) in values.Where(static entry => entry.Value is ColorUtility).ToArray())
        {
            values[propertyName] = BrushOf((ColorUtility)color, propertyName)!;
        }

        if (invalidParts is not null)
        {
            RemoveInvalidParts(invalidParts);
        }

        shadowState?.ResolveInherit(surroundings);
        textShadowState?.ResolveInherit(surroundings, static colors => colors.TextShadow, EffectName);
        dropShadowState?.ResolveInherit(surroundings, static colors => colors.DropShadow, EffectName);
        backgroundState?.Gradient.ResolveInherit(surroundings);

        if (outlineState is { Color.IsInherit: true })
        {
            outlineState.Color = surroundings.InheritedClassColor(static colors => colors.Outline, "FocusAdorner") ?? ColorUtility.Current;
        }

        // The rule of divide-inherit is about the children, so their parent is this element.
        if (divideState is { Color.IsInherit: true })
        {
            var inherited = borderBrush ?? surroundings.InheritedBrush(BorderBrushName, includesElement: true);
            divideState.Color = (PainterOf(inherited)?.Brushes.Left ?? inherited) is ISolidColorBrush divider
                ? new ColorUtility(SolidColorOf(divider), false, 1)
                : ColorUtility.Current;
        }

        if (decorationColor is { IsInherit: true })
        {
            decorationColor = surroundings.InheritedClassColor(static colors => colors.Decoration, "TextDecorations");
        }

        // Without a brush, Avalonia draws the line in the text color.
        var decorationBrush = decorationColor is { IsCurrent: true, Opacity: 1 } ? null : BrushOf(decorationColor, "TextDecorations");

        var classColors = new ClassColors(
            shadowState?.Shadow.InheritableColor,
            shadowState?.InsetShadow.InheritableColor,
            NotCurrent(shadowState?.Ring.OwnColor),
            NotCurrent(shadowState?.InsetRing.OwnColor),
            textShadowState?.InheritableColor,
            NotCurrent(outlineState?.Color),
            decorationColor,
            dropShadowState?.InheritableColor,
            backgroundState?.Gradient.From.Color,
            backgroundState?.Gradient.Via.Color,
            backgroundState?.Gradient.To.Color);

        // A named text size supplies the theme line height unless a leading-* or text-<size>/<n> class sets one
        // (Tailwind reads it through --tw-leading, so leading-* always wins).
        // Only where a LineHeight exists, so text-lg on a control without one warns about FontSize alone.
        var lineHeight = pairedLineHeight ?? leading ??
            (AvaloniaPropertyRegistry.Instance.FindRegistered(element, "LineHeight") is null ? null : defaultLineHeight);

        if (lineHeight == TextMetricUtility.Inherit)
        {
            lineHeight = new TextMetricUtility((double)surroundings.InheritedTextValue("LineHeight")!, false);
        }

        // invisible: fully transparent and ignored by the pointer, but still measured and arranged. It wins over
        // opacity-* and pointer-events-* in the same list, and over their state variants, as CSS visibility does.
        if (invisible == true)
        {
            opacity = 0;
            hasOpacity = true;
            values["IsHitTestVisible"] = false;
        }

        // Avalonia has one property for CSS white-space and overflow-wrap. Text that does not wrap has no line to break,
        // so whitespace-nowrap wins over wrap-* in any order.
        if (overflowWrap is { } wrapping && values.GetValueOrDefault("TextWrapping") is not TextWrapping.NoWrap)
        {
            values["TextWrapping"] = wrapping;
        }
        else if (element is TextBlock && values.GetValueOrDefault(WordBreakName) is WordBreak.All or WordBreak.Keep)
        {
            // Text wraps in CSS unless a class says otherwise.
            values.TryAdd("TextWrapping", TextWrapping.Wrap);
        }

        if (transitionState is { HasTransition: true } transition)
        {
            var properties = transition.Properties.Select(name => OwnSideOf(element, name)).ToArray();
            var signature = (
                string.Join(',', properties),
                transition.DurationMs,
                transition.DelayMs,
                transition.Easing);
            values["Transitions"] = new DeferredValue(signature, () => BuildTransitions(element, transition, properties));
        }

        if (shadowState is { HasValue: true } shadow)
        {
            var currentColor = shadow.UsesCurrentColor ? CurrentColor() : default;
            values[BoxShadowName] = ScaleShadowOffsets(shadow.Compose(currentColor, borderWidth), RenderScalingOf(element));

            // Unlike a Border, these clip to their bounds, where nothing of a shadow or ring would be left.
            if (HasShadowOnPart(element.GetType()))
            {
                values.TryAdd("ClipToBounds", false);
            }
        }

        if ((invalidParts is not null && IsBoxShadowInvalid(invalidParts, shadowState)) || shadowState is { Ring.HasWrongDefault: true })
        {
            values[BoxShadowName] = default(BoxShadows);
        }

        if (outlineState is { HasValue: true } && element is Control)
        {
            values["FocusAdorner"] = NoFocusAdorner;
        }

        AddEffect();

        object? backgroundValue = background;

        // The color and what is in front of it share one brush, because Avalonia has a single Background.
        if (backgroundState is not null && CreateBackgroundValue(element, backgroundState, background, CurrentColor, !clipsBackgroundToText && IsMirrored()) is { } image)
        {
            backgroundValue = image;
        }

        object? foregroundValue = foreground;

        // The background only shows inside the letters, where a text color covers it unless it is transparent.
        if (clipsBackgroundToText)
        {
            if (backgroundValue is not null && foreground is ISolidColorBrush { Color.A: 0 } or ISolidColorBrush { Opacity: 0 })
            {
                foregroundValue = backgroundValue;
            }

            backgroundValue = null;
        }

        if (CreateMaskValue(element, mask) is { } opacityMask)
        {
            values[OpacityMaskName] = opacityMask;
        }

        if (aspectRatio > 0 && element is Layoutable shaped)
        {
            var isWidthKnown = IsKnown(hasWidth, width, widthFill, "Width", Layoutable.WidthProperty);
            var isHeightKnown = IsKnown(hasHeight, height, heightFill, "Height", Layoutable.HeightProperty);

            // One side follows the other. When both are set, the ratio has no effect, as in CSS.
            if (!isHeightKnown)
            {
                height = Measure("Height", new RelativeLength(1 / aspectRatio, RelativeTo.OtherSide));
                hasHeight = true;
            }
            else if (!isWidthKnown)
            {
                width = Measure("Width", new RelativeLength(aspectRatio, RelativeTo.OtherSide));
                hasWidth = true;
            }

            bool IsKnown(bool hasClass, double pixels, bool fills, string propertyName, StyledProperty<double> property) => hasClass
                ? fills || !double.IsNaN(pixels) || relativeSizes.ContainsKey(propertyName)
                : HasOwnSize(shaped, property);
        }

        // w-full and h-full leave the size to layout and stretch the element inside its parent.
        if (hasWidth && widthFill)
        {
            values.TryAdd("HorizontalAlignment", HorizontalAlignment.Stretch);
        }

        if (hasHeight && heightFill)
        {
            values.TryAdd("VerticalAlignment", VerticalAlignment.Stretch);
        }

        AddAlignmentInParent(element, new SizeInParent(autoMargins, widthFill, heightFill, widthFit, heightFit), values, Measure);

        // The width has to be known to put a full one on one side. Alone, that side would shrink it to its content.
        if (widthFill && autoMargins.Left != autoMargins.Right)
        {
            width = Measure("Width", new RelativeLength(1, RelativeTo.Parent));
        }

        columns.AddValues(GridColumn, GridColumnSpan, CountTracks, values);
        rows.AddValues(GridRow, GridRowSpan, CountTracks, values);

        if (position == "static")
        {
            Array.ForEach(CanvasSides, side => values.Remove(side));
        }
        else if (position == "sticky")
        {
            AddStickyValues();
        }
        else if (position is not null && ((Visual)element).GetVisualParent() is { } parent and not Canvas)
        {
            if (CanPlaceAbsolutely(parent))
            {
                var placed = (Layoutable)element;
                margin += AddAbsolutePlacement(
                    placed,
                    new SizeInParent(autoMargins, widthFill, heightFill, widthFit, heightFit),
                    hasWidth ? !double.IsNaN(width) : HasOwnSize(placed, Layoutable.WidthProperty),
                    hasHeight ? !double.IsNaN(height) : HasOwnSize(placed, Layoutable.HeightProperty),
                    values,
                    relativeSizes.ContainsKey);
                hasMargin = true;
            }
            else
            {
                ReportUnsupported(position);
            }
        }

        if (layoutState is { HasValues: true } layout)
        {
            AddLayoutValues(element, layout, surroundings, values);
        }

        flexItemState?.AddValues(values);

        if (transformState is { } transform)
        {
            // The transform is applied in the coordinates of the parent.
            if (element is Visual transformed && SidesOf(transformed, isOutside: true).IsLeftOnRight)
            {
                transform = transform.Mirror() with { Origin = transform.Origin is { } own ? MirrorOrigin(own) : null };
            }

            if (transform.HidesBackface && element is not Visual)
            {
                ReportUnsupported("backface-hidden");
            }

            if (transform.HasTransform)
            {
                transform.Projection = transform.Is3D ? ProjectionOf(element, transform.Origin) : null;
                values[RenderTransformName] = BuildTransform(transform with
                {
                    Origin = null,
                    TranslateX = TranslationOf(TranslateXName, transform.TranslateX, transform.PartX),
                    TranslateY = TranslationOf(TranslateYName, transform.TranslateY, transform.PartY),
                    PartX = null,
                    PartY = null,
                    Functions = transform.Functions is { } functions
                        ? new ValueList<TransformFunction>([.. functions.Select(ResolvePercentages)])
                        : null,
                });
            }

            if (transform.Origin is { } origin)
            {
                values["RenderTransformOrigin"] = origin;
            }
        }

        if (hasNumericVariants && (fontFeatures is not null || numericFeatures.Count > 0))
        {
            var features = string.Join(", ", fontFeatures is null ? numericFeatures : numericFeatures.Prepend(fontFeatures));
            values["FontFeatures"] = new DeferredValue(features, () => FontFeatureCollection.Parse(features));
        }

        // Relative metrics (em / line-height multipliers) resolve against the class-list font size,
        // falling back to the element's current FontSize. Only read when needed, because the element then follows it.
        double EffectiveFontSize() => hasFontSize ? fontSize : surroundings.CurrentFontSize();

        double PixelsOfMetric(TextMetricUtility metric) => metric.IsRelative ? metric.Resolve(EffectiveFontSize()) : metric.Value;

        if (hasTextDecoration)
        {
            if (textDecorationLocations.Count > 0)
            {
                ShowOutsideBounds();

                if (decorationStyle is "double" or "wavy")
                {
                    // The second line and the size of the waves follow from the thickness, so it cannot be left to the font.
                    decorationThickness ??= Math.Max(1, Math.Round(EffectiveFontSize() / FontSizePerLineThickness));
                }
            }

            // In CSS the offset goes from the baseline to the top of the line, in Avalonia to its middle.
            var underlineOffset = decorationOffset is { } distance
                ? distance + ((decorationThickness ?? (EffectiveFontSize() / FontSizePerLineThickness)) / 2)
                : (double?)null;

            var waves = decorationStyle == "wavy" && textDecorationLocations.Count > 0
                ? PlaceWaves(surroundings.CurrentTypeface(), textDecorationLocations, decorationThickness!.Value, underlineOffset, EffectiveFontSize())
                : null;

            var signature = (
                string.Join(',', textDecorationLocations),
                decorationThickness,
                underlineOffset,
                decorationStyle,
                SignatureOf(decorationBrush),
                waves is null ? null : string.Join(',', waves));
            values["TextDecorations"] = new DeferredValue(
                signature,
                () => waves is not null ? BuildWaves(waves, decorationThickness!.Value, decorationBrush) : BuildTextDecorations(
                    textDecorationLocations,
                    decorationThickness,
                    underlineOffset,
                    decorationStyle,
                    decorationBrush));
        }

        // A variable that belongs to a font size or a font (see ResolveFontSize).
        void ApplyPart(string part)
        {
            if (part.StartsWith(' '))
            {
                switch (part.Split(' ')[^1])
                {
                    case "LineHeight": (defaultLineHeight, pairedLineHeight) = (TextMetricUtility.Inherit, null); break;
                    case "LetterSpacing": defaultLetterSpacing = new TextMetricUtility((double)surroundings.InheritedTextValue("LetterSpacing")!, false); break;
                    case "FontWeight": defaultFontWeight = (FontWeight)surroundings.InheritedTextValue("FontWeight")!; break;
                }

                return;
            }

            var utility = ReplaceFontUnits(part, part.StartsWith("leading-", StringComparison.Ordinal) ? SizeOfFontForLine : SizeOfFont);

            if (TryStripPrefix(part, VariationsStart, out var variations))
            {
                values[FontVariationsName] = variations;
            }
            else if (TryParseLineHeightUtility(CssMath.IsNeeded(part) || HasFontUnit(part) ? utility : part, out var height))
            {
                (defaultLineHeight, pairedLineHeight) = (height, null);
            }
            else if (TryParseLetterSpacingUtility(utility, out var spacing))
            {
                defaultLetterSpacing = spacing;
            }
            else if (TryParseNumericVariantUtility(part, out var features))
            {
                (fontFeatures, hasNumericVariants) = (features == "normal" ? null : features, true);
            }
            else if (TryParseKeywordUtility(part, out var assignments))
            {
                defaultFontWeight = assignments[0].Value as FontWeight? ?? defaultFontWeight;
            }
        }

        // What no other class does (see VariableUses).
        void ApplyVariableResult(string kind, string name)
        {
            switch (kind)
            {
                case "inherit" when name == "LineHeight":
                    leading = TextMetricUtility.Inherit;
                    pairedLineHeight = null;
                    break;

                case "inherit" when name == "LetterSpacing":
                    letterSpacing = new TextMetricUtility((double)surroundings.InheritedTextValue(name)!, false);
                    hasLetterSpacing = true;
                    break;

                case "inherit" when surroundings.InheritedTextValue(name) is { } inherited:
                    values[name] = inherited;
                    break;

                case "inherit":
                    values.Remove(name);
                    break;

                case "initial":
                    switch (name)
                    {
                        case "shadow": (shadowState ??= new ShadowState()).Shadow.Color = null; break;
                        case "inset-shadow": (shadowState ??= new ShadowState()).InsetShadow.Color = null; break;
                        case "text-shadow": textShadowState?.Color = null; break;
                        default: dropShadowState?.Color = null; break;
                    }

                    invalidParts?.Remove(name + "-color");
                    break;

                case "divide-x":
                    divideState ??= new DivideState();
                    (divideState.X, divideState.IsOnBothSides) = (InitialOutlineWidth, divideState.IsOnBothSides with { X = true });
                    break;

                case "divide-y":
                    divideState ??= new DivideState();
                    (divideState.Y, divideState.IsOnBothSides) = (InitialOutlineWidth, divideState.IsOnBothSides with { Y = true });
                    break;

                case "invalid":
                    (invalidParts ??= new InvalidParts()).Add(name);

                    if (name.StartsWith("mask-", StringComparison.Ordinal))
                    {
                        mask = UseMaskGradients(mask, name);
                    }
                    else if (name.StartsWith("rotate-", StringComparison.Ordinal) || name.StartsWith("skew", StringComparison.Ordinal))
                    {
                        // transform-[...] of an earlier variant is replaced, like by every other class of this kind.
                        transformState?.Functions = null;
                    }

                    break;
            }
        }

        void RemoveInvalidParts(InvalidParts invalid)
        {
            if (IsFilterInvalid(invalid, dropShadowState))
            {
                imageFilter = null;
                dropShadowState?.Size = null;
                (blur, blurPlace) = (NoBlur, ++lastPlace);
            }

            if (invalid.Contains("text-shadow-color") && UsesColor(textShadowState))
            {
                textShadowState.Size = [];
            }

            if (IsMaskInvalid(invalid, mask))
            {
                mask.Source = MaskSource.None;
            }

            if (invalid.ContainsAny(SharedProperty.Transform) && transformState?.Functions is null)
            {
                transformState ??= new TransformState();
                transformState.Functions = new ValueList<TransformFunction>();
                transformState.HasTransform = true;
            }

            if (invalid.ContainsAny(SharedProperty.Scale))
            {
                TryApplyTransformToken("scale-none", transformState ??= new TransformState());
            }

            if (invalid.ContainsAny(SharedProperty.Translate))
            {
                TryApplyTransformToken("translate-none", transformState ??= new TransformState());
            }
        }

        Color CurrentColor() => surroundings.CurrentColor(foreground);

        void AddEffect()
        {
            if (isFilterOff)
            {
                imageFilter = null;
                dropShadowState?.Size = null;
                (blur, blurPlace) = (NoBlur, ++lastPlace);
            }

            var shadow = MergeEffect(dropShadowState, deviationPerBlur: 1);
            var shadowPlace = dropShadowPlace;

            if (shadow is { } dropShadow && IsMirrored())
            {
                shadow = dropShadow with { OffsetX = -dropShadow.OffsetX };
            }

            if (MergeEffect(textShadowState, deviationPerBlur: 0.5) is { } textShadow)
            {
                if (element is not TextBlock)
                {
                    ReportUnsupported("text-shadow-*");
                }
                else if (shadow is null || textShadowPlace > dropShadowPlace)
                {
                    shadow = textShadow;
                    shadowPlace = textShadowPlace;
                }
            }

            var isBlurred = blur is not null && !blur.Equals(NoBlur);

            if (shadow is { } visible && (!isBlurred || shadowPlace > blurPlace))
            {
                values[EffectName] = new DeferredValue(visible, () => visible.ToEffect());
                ShowOutsideBounds();
            }
            else if (blur is not null && (isBlurred || blurPlace > dropShadowPlace))
            {
                values[EffectName] = blur;
            }
            else if (dropShadowState?.Size is { Count: 0 })
            {
                values[EffectName] = NoDropShadow;
            }
        }

        EffectShadow? MergeEffect(ShadowLayers? layers, double deviationPerBlur) => layers is null
            ? null
            : MergeShadows(layers.Resolve(layers.UsesCurrentColor ? CurrentColor() : default).ToArray(), deviationPerBlur);

        // The default of these colors, which a child has anyway when its parent hands down nothing.
        static ColorUtility? NotCurrent(ColorUtility? color) => color == ColorUtility.Current ? null : color;

        // The brush is the one of the left side, for divide-inherit. The value is what goes into the property.
        (IBrush? Brush, object? Value) ResolveBorder()
        {
            if (borderState is null)
            {
                return default;
            }

            var colors = borderState.Colors;
            var brushes = new FourSides<IBrush?>(
                SideBrushOf(colors.Left, static sides => sides.Left),
                SideBrushOf(colors.Top, static sides => sides.Top),
                SideBrushOf(colors.Right, static sides => sides.Right),
                SideBrushOf(colors.Bottom, static sides => sides.Bottom));

            if (!IsDrawnStyle(borderStyle) && brushes.Select(SignatureOf).IsUniform)
            {
                return (brushes.Left, brushes.Left);
            }

            // Without a color class a side keeps the color that the application or the theme gave the border.
            var own = surroundings.OwnBorderBrush();

            if (brushes is not { Left: not null, Top: not null, Right: not null, Bottom: not null })
            {
                var other = own ?? new SolidColorBrush(CurrentColor());
                brushes = brushes.Select<IBrush?>(brush => brush ?? other);
            }

            return (brushes.Left, new DeferredValue(
                (brushes.Select(SignatureOf), borderStyle, SignatureOf(own)),
                () => BuildBorderBrush(element, brushes, borderStyle, own)));
        }

        // border-inherit takes every side from the same side of the parent.
        IBrush? SideBrushOf(ColorUtility? utility, Func<FourSides<IBrush?>, IBrush?> pick)
        {
            var brush = BrushOf(utility, BorderBrushName);
            return PainterOf(brush) is { } painter ? pick(painter.Brushes) : brush;
        }

        IBrush? BrushOf(ColorUtility? utility, string propertyName)
        {
            if (utility is not { } color)
            {
                return null;
            }

            if (color.IsInherit)
            {
                var inherited = surroundings.InheritedBrush(propertyName);

                // A picture or gradient is not a background color, so CSS does not inherit it with one.
                if (propertyName == "Background")
                {
                    return new SolidColorBrush(inherited is ISolidColorBrush solid ? SolidColorOf(solid) : default);
                }

                if (inherited is not null)
                {
                    return inherited;
                }

                color = ColorUtility.Current;
            }

            return new SolidColorBrush(color.Resolve(color.IsCurrent ? CurrentColor() : default));
        }

        int CountTracks(string propertyName) => (int)Measure(propertyName, new RelativeLength(1, RelativeTo.TrackCount));

        double TranslationOf(string name, double pixels, RelativeLength? part) => part is { } length ? Measure(name, length) : pixels;

        // Effects and backgrounds are drawn in the coordinates of the element itself. The offset of a BoxShadow is not
        // mirrored, and neither is text.
        bool IsMirrored() => element is Visual drawn && IsDrawnMirrored(drawn);

        RelativePoint MirrorOrigin(RelativePoint origin) => origin.Unit == RelativeUnit.Relative
            ? new RelativePoint(1 - origin.Point.X, origin.Point.Y, RelativeUnit.Relative)
            : new RelativePoint(
                Measure(TranslateXName, new RelativeLength(1, RelativeTo.Element)) - origin.Point.X,
                origin.Point.Y,
                RelativeUnit.Absolute);

        void AddStickyValues()
        {
            var parent = ((Visual)element).GetVisualParent();

            // A Canvas would take the offsets for the place itself, and there is nothing to stay inside of without a parent
            // that scrolls along.
            if (parent is Canvas or ScrollContentPresenter)
            {
                ReportUnsupported("sticky");
                return;
            }

            // A percentage is a part of what the ScrollViewer shows, not of the parent.
            foreach (var side in CanvasSides)
            {
                if (relativeSizes.TryGetValue(side, out var size))
                {
                    values[side] = Measure(side, size.Length with { Basis = RelativeTo.ScrollPort });
                }
            }

            // CSS draws a sticky element above the ones after it, which would scroll over it here.
            var zIndex = values.GetValueOrDefault(ZIndexName);
            var hasOwn = element.IsSet(Visual.ZIndexProperty) && element.GetValue(ElementStateProperty)?.HasApplied(ZIndexName) != true;

            if (zIndex is 0 || (zIndex is null && !hasOwn))
            {
                values[ZIndexName] = 1;
            }
        }

        TransformFunction ResolvePercentages(TransformFunction function) => function is TranslateFunction { IsRelative: true } translation
            ? translation.Resolve(new Size(
                Measure(TranslateXName, new RelativeLength(1, RelativeTo.Element)),
                Measure(TranslateYName, new RelativeLength(1, RelativeTo.Element))))
            : function;

        void ReportUnsupported(string utility)
        {
            if (log >= LogLevel.All)
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                    element,
                    "Tw.Class cannot apply '{Utility}' to {ElementType}; the utility was ignored.",
                    utility,
                    element.GetType());
            }
        }

        // A TextBlock clips to its bounds by default, unlike CSS, which would cut off what is drawn next to the text.
        void ShowOutsideBounds()
        {
            if (element is TextBlock)
            {
                values.TryAdd("ClipToBounds", false);
            }
        }

        void Add(string propertyName, bool hasValue, object? value)
        {
            if (hasValue && value is not null)
            {
                values[propertyName] = value;
            }
        }

        Add("Margin", hasMargin, AddParts("Margin", margin, marginParts));
        Add("Padding", hasPadding, AddParts("Padding", padding, paddingParts));
        Add("BorderThickness", hasBorderWidth, borderWidth);
        Add("Width", hasWidth, width);
        Add("MinWidth", hasMinWidth, minWidth);
        Add("MaxWidth", hasMaxWidth, maxWidth);
        Add("Height", hasHeight, height);
        Add("MinHeight", hasMinHeight, minHeight);
        Add("MaxHeight", hasMaxHeight, maxHeight);
        Add("FontSize", hasFontSize, Math.Max(fontSize, SmallestTextMetric));
        Add("Background", true, backgroundValue);
        Add("Foreground", true, foregroundValue);
        Add(BorderBrushName, true, borderValue);
        Add("Opacity", hasOpacity, opacity);
        Add("TextAlignment", hasTextAlignment, textAlignment);

        if (!hasLetterSpacing && defaultLetterSpacing is { } spacingOfSize && AvaloniaPropertyRegistry.Instance.FindRegistered(element, "LetterSpacing") is not null)
        {
            (letterSpacing, hasLetterSpacing) = (spacingOfSize, true);
        }

        if (defaultFontWeight is { } weightOfSize && AvaloniaPropertyRegistry.Instance.FindRegistered(element, "FontWeight") is not null)
        {
            values.TryAdd("FontWeight", weightOfSize);
        }

        Add("LetterSpacing", hasLetterSpacing, PixelsOfMetric(letterSpacing));
        Add("LineHeight", lineHeight is not null, Math.Max(PixelsOfMetric(lineHeight ?? default), SmallestTextMetric));
        Add(CornerRadiusName, hasCornerRadius, AddCornerParts(cornerRadius, cornerRadiusParts));

        if (srOnly == true && element is Control control)
        {
            AddSrOnlyValues(control, values);
        }

        return new ResolvedUtilities(
            values,
            perspective,
            animations,
            mask,
            srOnly == true ? null : outlineState?.Resolve(CurrentColor),
            fontSmoothing,
            imageFilter,
            objectPosition,
            divideState?.Resolve(),
            itemsAlignment,
            position == "absolute" || srOnly == true,
            position == "sticky" && ((Visual)element).GetVisualParent() is not (Canvas or ScrollContentPresenter),
            values.ContainsKey(BoxShadowName) || backgroundState is { IsBlended: true } || mask.IsBlended ||
                values.GetValueOrDefault(CursorName) is DeferredValue,
            relativeSizes,
            classColors,
            surroundings.Sources);
    }

    private static TextDecorationCollection BuildTextDecorations(
        List<TextDecorationLocation> locations,
        double? thickness,
        double? underlineOffset,
        string? style,
        IBrush? brush)
    {
        var decorations = new TextDecorationCollection();

        foreach (var (location, shift) in locations.SelectMany(location => LineShifts(location, style, thickness)))
        {
            // As in CSS, the offset replaces the place that the font recommends and moves an underline only.
            var offset = location == TextDecorationLocation.Underline ? underlineOffset : null;
            var decoration = new TextDecoration { Location = offset is null ? location : TextDecorationLocation.Baseline };

            if (thickness is { } strokeThickness)
            {
                decoration.StrokeThicknessUnit = TextDecorationUnit.Pixel;
                decoration.StrokeThickness = strokeThickness;
            }
            else if (offset is not null)
            {
                // Avalonia only takes the thickness from the font when the font also places the line.
                decoration.StrokeThicknessUnit = TextDecorationUnit.FontRenderingEmSize;
                decoration.StrokeThickness = 1 / FontSizePerLineThickness;
            }

            if (offset is not null || shift is not null)
            {
                decoration.StrokeOffsetUnit = TextDecorationUnit.Pixel;
                decoration.StrokeOffset = (offset ?? 0) + (shift ?? 0);
            }

            if (brush is not null)
            {
                decoration.Stroke = brush;
            }

            // Dash lengths are multiples of the line thickness. Dotted uses round caps so the dots are round.
            if (style == "dotted")
            {
                decoration.StrokeDashArray = [0, 2];
                decoration.StrokeLineCap = PenLineCap.Round;
            }
            else if (style == "dashed")
            {
                decoration.StrokeDashArray = [4, 3];
            }

            decorations.Add(decoration);
        }

        return decorations;
    }

    /// <summary>
    /// The lines to draw for one location, each with its distance from the usual place. Avalonia has no double line, so
    /// decoration-double is two of them with a gap as wide as a line, away from the text or around the middle of it.
    /// </summary>
    private static (TextDecorationLocation Location, double? Shift)[] LineShifts(
        TextDecorationLocation location,
        string? style,
        double? thickness)
    {
        if (style != "double" || thickness is not { } line)
        {
            return [(location, null)];
        }

        return location switch
        {
            TextDecorationLocation.Overline => [(location, 0), (location, -2 * line)],
            TextDecorationLocation.Strikethrough => [(location, -line), (location, line)],
            _ => [(location, 0), (location, 2 * line)],
        };
    }

    // Tailwind keeps figure, spacing and fraction styles in one variable each, so the last class of a kind wins.
    private static readonly string[][] ExclusiveNumericFeatures = [["lnum", "onum"], ["pnum", "tnum"], ["frac", "afrc"]];

    private static void AddNumericFeature(List<string> features, string feature)
    {
        foreach (var kind in ExclusiveNumericFeatures)
        {
            if (kind.Contains(feature))
            {
                features.RemoveAll(kind.Contains);
            }
        }

        if (!features.Contains(feature))
        {
            features.Add(feature);
        }
    }

    /// <summary>
    /// Sets one edge of a thickness. A margin lies outside the element, in the coordinates of its parent; a padding or
    /// border width lies inside, in the element's own.
    /// </summary>
    private static Thickness ApplyEdge(
        Thickness current,
        SpacingEdge edge,
        double value,
        AvaloniaObject element,
        bool isOutside = false)
    {
        return ToOwnSide(edge, element, isOutside) switch
        {
            SpacingEdge.All => new Thickness(value),
            SpacingEdge.X => new Thickness(value, current.Top, value, current.Bottom),
            SpacingEdge.Y => new Thickness(current.Left, value, current.Right, value),
            SpacingEdge.Top => new Thickness(current.Left, value, current.Right, current.Bottom),
            SpacingEdge.Right => new Thickness(current.Left, current.Top, value, current.Bottom),
            SpacingEdge.Bottom => new Thickness(current.Left, current.Top, current.Right, value),
            SpacingEdge.Left => new Thickness(value, current.Top, current.Right, current.Bottom),
            SpacingEdge.BlockStart => new Thickness(current.Left, value, current.Right, current.Bottom),
            SpacingEdge.BlockEnd => new Thickness(current.Left, current.Top, current.Right, value),
            _ => current,
        };
    }

    /// <summary>
    /// Finds the side of a thickness that is drawn where a class wants it: left and right as the user sees them, start
    /// and end by the flow direction. The other edges stay the same.
    /// </summary>
    private static SpacingEdge ToOwnSide(SpacingEdge edge, AvaloniaObject element, bool isOutside)
    {
        if (!IsSide(edge))
        {
            return edge;
        }

        var sides = element is Visual visual ? SidesOf(visual, isOutside) : default;

        return edge switch
        {
            SpacingEdge.Left => sides.IsLeftOnRight ? SpacingEdge.Right : SpacingEdge.Left,
            SpacingEdge.Right => sides.IsLeftOnRight ? SpacingEdge.Left : SpacingEdge.Right,
            SpacingEdge.Start => sides.IsStartOnRight ? SpacingEdge.Right : SpacingEdge.Left,
            _ => sides.IsStartOnRight ? SpacingEdge.Left : SpacingEdge.Right,
        };
    }

    /// <summary>
    /// Where the sides that the user sees are in the coordinates of Avalonia, which draws most right-to-left elements
    /// mirrored: whether the left of the screen, and whether the start of a line of text, is the right side of a property.
    /// </summary>
    private readonly record struct Sides(bool IsLeftOnRight, bool IsStartOnRight);

    /// <summary>
    /// The sides inside an element, or outside it, where the coordinates are those of its parent.
    /// </summary>
    private static Sides SidesOf(Visual visual, bool isOutside)
    {
        var isMirrored = IsDrawnMirrored(isOutside ? visual.GetVisualParent() : visual);
        var isRightToLeft = Visual.GetFlowDirection(visual) == FlowDirection.RightToLeft;
        return new Sides(isMirrored, isRightToLeft != isMirrored);
    }

    // Not the same as being right-to-left: a TextBlock, for example, is never mirrored. Avalonia only tells whether an
    // element is mirrored relative to its parent, so two mirrored ones in a row cancel out.
    private static bool IsDrawnMirrored(Visual? visual)
    {
        var isMirrored = false;

        for (; visual is not null; visual = visual.GetVisualParent())
        {
            isMirrored ^= visual.HasMirrorTransform;
        }

        return isMirrored;
    }

    /// <summary>
    /// Finds the corners of a CornerRadius that are drawn where a class wants them (see <see cref="ToOwnSide"/>).
    /// </summary>
    private static CornerRadiusEdge ToOwnCorners(CornerRadiusEdge edge, AvaloniaObject element)
    {
        if (edge is CornerRadiusEdge.All or CornerRadiusEdge.Top or CornerRadiusEdge.Bottom)
        {
            return edge;
        }

        var (isLeftOnRight, isStartOnRight) = element is Visual visual ? SidesOf(visual, isOutside: false) : default;

        return edge switch
        {
            CornerRadiusEdge.Left => isLeftOnRight ? CornerRadiusEdge.Right : CornerRadiusEdge.Left,
            CornerRadiusEdge.Right => isLeftOnRight ? CornerRadiusEdge.Left : CornerRadiusEdge.Right,
            CornerRadiusEdge.TopLeft => isLeftOnRight ? CornerRadiusEdge.TopRight : CornerRadiusEdge.TopLeft,
            CornerRadiusEdge.TopRight => isLeftOnRight ? CornerRadiusEdge.TopLeft : CornerRadiusEdge.TopRight,
            CornerRadiusEdge.BottomRight => isLeftOnRight ? CornerRadiusEdge.BottomLeft : CornerRadiusEdge.BottomRight,
            CornerRadiusEdge.BottomLeft => isLeftOnRight ? CornerRadiusEdge.BottomRight : CornerRadiusEdge.BottomLeft,
            CornerRadiusEdge.Start => isStartOnRight ? CornerRadiusEdge.Right : CornerRadiusEdge.Left,
            CornerRadiusEdge.End => isStartOnRight ? CornerRadiusEdge.Left : CornerRadiusEdge.Right,
            CornerRadiusEdge.StartStart => isStartOnRight ? CornerRadiusEdge.TopRight : CornerRadiusEdge.TopLeft,
            CornerRadiusEdge.StartEnd => isStartOnRight ? CornerRadiusEdge.TopLeft : CornerRadiusEdge.TopRight,
            CornerRadiusEdge.EndEnd => isStartOnRight ? CornerRadiusEdge.BottomLeft : CornerRadiusEdge.BottomRight,
            CornerRadiusEdge.EndStart => isStartOnRight ? CornerRadiusEdge.BottomRight : CornerRadiusEdge.BottomLeft,
            _ => edge,
        };
    }

    private static CornerRadius ApplyCornerRadiusEdge(CornerRadius current, CornerRadiusEdge edge, double value) => edge switch
    {
        CornerRadiusEdge.All => new CornerRadius(value),
        CornerRadiusEdge.Top => new CornerRadius(value, value, current.BottomRight, current.BottomLeft),
        CornerRadiusEdge.Right => new CornerRadius(current.TopLeft, value, value, current.BottomLeft),
        CornerRadiusEdge.Bottom => new CornerRadius(current.TopLeft, current.TopRight, value, value),
        CornerRadiusEdge.Left => new CornerRadius(value, current.TopRight, current.BottomRight, value),
        CornerRadiusEdge.TopLeft => new CornerRadius(value, current.TopRight, current.BottomRight, current.BottomLeft),
        CornerRadiusEdge.TopRight => new CornerRadius(current.TopLeft, value, current.BottomRight, current.BottomLeft),
        CornerRadiusEdge.BottomRight => new CornerRadius(current.TopLeft, current.TopRight, value, current.BottomLeft),
        CornerRadiusEdge.BottomLeft => new CornerRadius(current.TopLeft, current.TopRight, current.BottomRight, value),
        _ => current,
    };
}
