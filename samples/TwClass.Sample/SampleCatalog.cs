using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using Avalonia.Controls;

namespace TwClass.Sample;

/// <summary>
/// Every docs page in navigation order, which is that of the sidebar at https://tailwindcss.com/docs. To add a page, add
/// one line here: sections appear in the order their first page is listed, and pages keep their order within a section.
/// </summary>
internal static class SampleCatalog
{
    public static readonly IReadOnlyList<SamplePage> Pages =
    [
        Page<GettingStarted.Installation>("Getting started", "Installation"),
        Page<GettingStarted.EditorSetup>("Getting started", "Editor setup"),
        Page<GettingStarted.Compatibility>("Getting started", "Compatibility"),
        Page<GettingStarted.UpgradeGuide>("Getting started", "Upgrade guide"),
        Page<CoreConcepts.StylingWithUtilityClasses>("Core concepts", "Styling with utility classes"),
        Page<CoreConcepts.HoverFocusAndOtherStates>("Core concepts", "Hover, focus, and other states"),
        Page<CoreConcepts.ResponsiveDesign>("Core concepts", "Responsive design"),
        Page<CoreConcepts.DarkMode>("Core concepts", "Dark mode"),
        Page<CoreConcepts.ThemeVariables>("Core concepts", "Theme variables"),
        Page<CoreConcepts.Colors>("Core concepts", "Colors"),
        Page<CoreConcepts.AddingCustomStyles>("Core concepts", "Adding custom styles"),
        Page<CoreConcepts.DetectingClassesInSourceFiles>("Core concepts", "Detecting classes in source files"),
        Page<CoreConcepts.FunctionsAndDirectives>("Core concepts", "Functions and directives"),
        Page<BaseStyles.Preflight>("Base styles", "Preflight"),
        Page<Layout.AspectRatio>("Layout", "aspect-ratio"),
        Page<Layout.Columns>("Layout", "columns"),
        Page<Layout.BreakAfter>("Layout", "break-after"),
        Page<Layout.BreakBefore>("Layout", "break-before"),
        Page<Layout.BreakInside>("Layout", "break-inside"),
        Page<Layout.BoxDecorationBreak>("Layout", "box-decoration-break"),
        Page<Layout.BoxSizing>("Layout", "box-sizing"),
        Page<Layout.Display>("Layout", "display"),
        Page<Layout.Float>("Layout", "float"),
        Page<Layout.Clear>("Layout", "clear"),
        Page<Layout.Isolation>("Layout", "isolation"),
        Page<Layout.ObjectFit>("Layout", "object-fit"),
        Page<Layout.ObjectPosition>("Layout", "object-position"),
        Page<Layout.Overflow>("Layout", "overflow"),
        Page<Layout.OverscrollBehavior>("Layout", "overscroll-behavior"),
        Page<Layout.Position>("Layout", "position"),
        Page<Layout.TopRightBottomLeft>("Layout", "top / right / bottom / left"),
        Page<Layout.Visibility>("Layout", "visibility"),
        Page<Layout.ZIndex>("Layout", "z-index"),
        Page<FlexboxGrid.FlexBasis>("Flexbox & Grid", "flex-basis"),
        Page<FlexboxGrid.FlexDirection>("Flexbox & Grid", "flex-direction"),
        Page<FlexboxGrid.FlexWrap>("Flexbox & Grid", "flex-wrap"),
        Page<FlexboxGrid.Flex>("Flexbox & Grid", "flex"),
        Page<FlexboxGrid.FlexGrow>("Flexbox & Grid", "flex-grow"),
        Page<FlexboxGrid.FlexShrink>("Flexbox & Grid", "flex-shrink"),
        Page<FlexboxGrid.Order>("Flexbox & Grid", "order"),
        Page<FlexboxGrid.GridTemplateColumns>("Flexbox & Grid", "grid-template-columns"),
        Page<FlexboxGrid.GridColumn>("Flexbox & Grid", "grid-column"),
        Page<FlexboxGrid.GridTemplateRows>("Flexbox & Grid", "grid-template-rows"),
        Page<FlexboxGrid.GridRow>("Flexbox & Grid", "grid-row"),
        Page<FlexboxGrid.GridAutoFlow>("Flexbox & Grid", "grid-auto-flow"),
        Page<FlexboxGrid.GridAutoColumns>("Flexbox & Grid", "grid-auto-columns"),
        Page<FlexboxGrid.GridAutoRows>("Flexbox & Grid", "grid-auto-rows"),
        Page<FlexboxGrid.Gap>("Flexbox & Grid", "gap"),
        Page<FlexboxGrid.JustifyContent>("Flexbox & Grid", "justify-content"),
        Page<FlexboxGrid.JustifyItems>("Flexbox & Grid", "justify-items"),
        Page<FlexboxGrid.JustifySelf>("Flexbox & Grid", "justify-self"),
        Page<FlexboxGrid.AlignContent>("Flexbox & Grid", "align-content"),
        Page<FlexboxGrid.AlignItems>("Flexbox & Grid", "align-items"),
        Page<FlexboxGrid.AlignSelf>("Flexbox & Grid", "align-self"),
        Page<FlexboxGrid.PlaceContent>("Flexbox & Grid", "place-content"),
        Page<FlexboxGrid.PlaceItems>("Flexbox & Grid", "place-items"),
        Page<FlexboxGrid.PlaceSelf>("Flexbox & Grid", "place-self"),
        Page<Spacing.Padding>("Spacing", "padding"),
        Page<Spacing.Margin>("Spacing", "margin"),
        Page<Sizing.Width>("Sizing", "width"),
        Page<Sizing.MinWidth>("Sizing", "min-width"),
        Page<Sizing.MaxWidth>("Sizing", "max-width"),
        Page<Sizing.Height>("Sizing", "height"),
        Page<Sizing.MinHeight>("Sizing", "min-height"),
        Page<Sizing.MaxHeight>("Sizing", "max-height"),
        Page<Sizing.InlineSize>("Sizing", "inline-size"),
        Page<Sizing.MinInlineSize>("Sizing", "min-inline-size"),
        Page<Sizing.MaxInlineSize>("Sizing", "max-inline-size"),
        Page<Sizing.BlockSize>("Sizing", "block-size"),
        Page<Sizing.MinBlockSize>("Sizing", "min-block-size"),
        Page<Sizing.MaxBlockSize>("Sizing", "max-block-size"),
        Page<Typography.FontFamily>("Typography", "font-family"),
        Page<Typography.FontSize>("Typography", "font-size"),
        Page<Typography.FontSmoothing>("Typography", "font-smoothing"),
        Page<Typography.FontStyle>("Typography", "font-style"),
        Page<Typography.FontWeight>("Typography", "font-weight"),
        Page<Typography.FontStretch>("Typography", "font-stretch"),
        Page<Typography.FontVariantNumeric>("Typography", "font-variant-numeric"),
        Page<Typography.FontFeatureSettings>("Typography", "font-feature-settings"),
        Page<Typography.LetterSpacing>("Typography", "letter-spacing"),
        Page<Typography.LineClamp>("Typography", "line-clamp"),
        Page<Typography.LineHeight>("Typography", "line-height"),
        Page<Typography.ListStyleImage>("Typography", "list-style-image"),
        Page<Typography.ListStylePosition>("Typography", "list-style-position"),
        Page<Typography.ListStyleType>("Typography", "list-style-type"),
        Page<Typography.TextAlign>("Typography", "text-align"),
        Page<Typography.Color>("Typography", "color"),
        Page<Typography.TextDecorationLine>("Typography", "text-decoration-line"),
        Page<Typography.TextDecorationColor>("Typography", "text-decoration-color"),
        Page<Typography.TextDecorationStyle>("Typography", "text-decoration-style"),
        Page<Typography.TextDecorationThickness>("Typography", "text-decoration-thickness"),
        Page<Typography.TextUnderlineOffset>("Typography", "text-underline-offset"),
        Page<Typography.TextTransform>("Typography", "text-transform"),
        Page<Typography.TextOverflow>("Typography", "text-overflow"),
        Page<Typography.TextWrap>("Typography", "text-wrap"),
        Page<Typography.TextIndent>("Typography", "text-indent"),
        Page<Typography.TabSize>("Typography", "tab-size"),
        Page<Typography.VerticalAlign>("Typography", "vertical-align"),
        Page<Typography.WhiteSpace>("Typography", "white-space"),
        Page<Typography.WordBreak>("Typography", "word-break"),
        Page<Typography.OverflowWrap>("Typography", "overflow-wrap"),
        Page<Typography.Hyphens>("Typography", "hyphens"),
        Page<Typography.Content>("Typography", "content"),
        Page<Backgrounds.BackgroundAttachment>("Backgrounds", "background-attachment"),
        Page<Backgrounds.BackgroundClip>("Backgrounds", "background-clip"),
        Page<Backgrounds.BackgroundColor>("Backgrounds", "background-color"),
        Page<Backgrounds.BackgroundImage>("Backgrounds", "background-image"),
        Page<Backgrounds.BackgroundOrigin>("Backgrounds", "background-origin"),
        Page<Backgrounds.BackgroundPosition>("Backgrounds", "background-position"),
        Page<Backgrounds.BackgroundRepeat>("Backgrounds", "background-repeat"),
        Page<Backgrounds.BackgroundSize>("Backgrounds", "background-size"),
        Page<Borders.BorderRadius>("Borders", "border-radius"),
        Page<Borders.BorderWidth>("Borders", "border-width"),
        Page<Borders.BorderColor>("Borders", "border-color"),
        Page<Borders.BorderStyle>("Borders", "border-style"),
        Page<Borders.OutlineWidth>("Borders", "outline-width"),
        Page<Borders.OutlineColor>("Borders", "outline-color"),
        Page<Borders.OutlineStyle>("Borders", "outline-style"),
        Page<Borders.OutlineOffset>("Borders", "outline-offset"),
        Page<Effects.BoxShadow>("Effects", "box-shadow"),
        Page<Effects.TextShadow>("Effects", "text-shadow"),
        Page<Effects.Opacity>("Effects", "opacity"),
        Page<Effects.MixBlendMode>("Effects", "mix-blend-mode"),
        Page<Effects.BackgroundBlendMode>("Effects", "background-blend-mode"),
        Page<Effects.MaskClip>("Effects", "mask-clip"),
        Page<Effects.MaskComposite>("Effects", "mask-composite"),
        Page<Effects.MaskImage>("Effects", "mask-image"),
        Page<Effects.MaskMode>("Effects", "mask-mode"),
        Page<Effects.MaskOrigin>("Effects", "mask-origin"),
        Page<Effects.MaskPosition>("Effects", "mask-position"),
        Page<Effects.MaskRepeat>("Effects", "mask-repeat"),
        Page<Effects.MaskSize>("Effects", "mask-size"),
        Page<Effects.MaskType>("Effects", "mask-type"),
        Page<Filters.Filter>("Filters", "filter"),
        Page<Filters.FilterBlur>("Filters", "blur", "filter"),
        Page<Filters.FilterBrightness>("Filters", "brightness", "filter"),
        Page<Filters.FilterContrast>("Filters", "contrast", "filter"),
        Page<Filters.FilterDropShadow>("Filters", "drop-shadow", "filter"),
        Page<Filters.FilterGrayscale>("Filters", "grayscale", "filter"),
        Page<Filters.FilterHueRotate>("Filters", "hue-rotate", "filter"),
        Page<Filters.FilterInvert>("Filters", "invert", "filter"),
        Page<Filters.FilterSaturate>("Filters", "saturate", "filter"),
        Page<Filters.FilterSepia>("Filters", "sepia", "filter"),
        Page<Filters.BackdropFilter>("Filters", "backdrop-filter"),
        Page<Filters.BackdropFilterBlur>("Filters", "blur", "backdrop-filter"),
        Page<Filters.BackdropFilterBrightness>("Filters", "brightness", "backdrop-filter"),
        Page<Filters.BackdropFilterContrast>("Filters", "contrast", "backdrop-filter"),
        Page<Filters.BackdropFilterGrayscale>("Filters", "grayscale", "backdrop-filter"),
        Page<Filters.BackdropFilterHueRotate>("Filters", "hue-rotate", "backdrop-filter"),
        Page<Filters.BackdropFilterInvert>("Filters", "invert", "backdrop-filter"),
        Page<Filters.BackdropFilterOpacity>("Filters", "opacity", "backdrop-filter"),
        Page<Filters.BackdropFilterSaturate>("Filters", "saturate", "backdrop-filter"),
        Page<Filters.BackdropFilterSepia>("Filters", "sepia", "backdrop-filter"),
        Page<Tables.BorderCollapse>("Tables", "border-collapse"),
        Page<Tables.BorderSpacing>("Tables", "border-spacing"),
        Page<Tables.TableLayout>("Tables", "table-layout"),
        Page<Tables.CaptionSide>("Tables", "caption-side"),
        Page<TransitionsAnimation.TransitionProperty>("Transitions & Animation", "transition-property"),
        Page<TransitionsAnimation.TransitionBehavior>("Transitions & Animation", "transition-behavior"),
        Page<TransitionsAnimation.TransitionDuration>("Transitions & Animation", "transition-duration"),
        Page<TransitionsAnimation.TransitionTimingFunction>("Transitions & Animation", "transition-timing-function"),
        Page<TransitionsAnimation.TransitionDelay>("Transitions & Animation", "transition-delay"),
        Page<TransitionsAnimation.Animation>("Transitions & Animation", "animation"),
        Page<Transforms.BackfaceVisibility>("Transforms", "backface-visibility"),
        Page<Transforms.Perspective>("Transforms", "perspective"),
        Page<Transforms.PerspectiveOrigin>("Transforms", "perspective-origin"),
        Page<Transforms.Rotate>("Transforms", "rotate"),
        Page<Transforms.Scale>("Transforms", "scale"),
        Page<Transforms.Skew>("Transforms", "skew"),
        Page<Transforms.Transform>("Transforms", "transform"),
        Page<Transforms.TransformOrigin>("Transforms", "transform-origin"),
        Page<Transforms.TransformStyle>("Transforms", "transform-style"),
        Page<Transforms.Translate>("Transforms", "translate"),
        Page<Transforms.Zoom>("Transforms", "zoom"),
        Page<Interactivity.AccentColor>("Interactivity", "accent-color"),
        Page<Interactivity.Appearance>("Interactivity", "appearance"),
        Page<Interactivity.CaretColor>("Interactivity", "caret-color"),
        Page<Interactivity.ColorScheme>("Interactivity", "color-scheme"),
        Page<Interactivity.Cursor>("Interactivity", "cursor"),
        Page<Interactivity.FieldSizing>("Interactivity", "field-sizing"),
        Page<Interactivity.PointerEvents>("Interactivity", "pointer-events"),
        Page<Interactivity.Resize>("Interactivity", "resize"),
        Page<Interactivity.ScrollBehavior>("Interactivity", "scroll-behavior"),
        Page<Interactivity.ScrollbarColor>("Interactivity", "scrollbar-color"),
        Page<Interactivity.ScrollbarWidth>("Interactivity", "scrollbar-width"),
        Page<Interactivity.ScrollbarGutter>("Interactivity", "scrollbar-gutter"),
        Page<Interactivity.ScrollMargin>("Interactivity", "scroll-margin"),
        Page<Interactivity.ScrollPadding>("Interactivity", "scroll-padding"),
        Page<Interactivity.ScrollSnapAlign>("Interactivity", "scroll-snap-align"),
        Page<Interactivity.ScrollSnapStop>("Interactivity", "scroll-snap-stop"),
        Page<Interactivity.ScrollSnapType>("Interactivity", "scroll-snap-type"),
        Page<Interactivity.TouchAction>("Interactivity", "touch-action"),
        Page<Interactivity.UserSelect>("Interactivity", "user-select"),
        Page<Interactivity.WillChange>("Interactivity", "will-change"),
        Page<Svg.Fill>("SVG", "fill"),
        Page<Svg.Stroke>("SVG", "stroke"),
        Page<Svg.StrokeWidth>("SVG", "stroke-width"),
        Page<Accessibility.ForcedColorAdjust>("Accessibility", "forced-color-adjust"),
        Page<Examples.Card>("Examples", "Card"),
        Page<Examples.Form>("Examples", "Form"),
        Page<Examples.SettingsPage>("Examples", "Settings page"),
    ];

    /// <summary>
    /// Groups <see cref="Pages"/> into navigation sections.
    /// </summary>
    public static SampleShellSectionDescriptor[] CreateSections() =>
        Pages
            .GroupBy(page => page.Section)
            .Select(group => new SampleShellSectionDescriptor(
                group.Key,
                group.Select(page => new SampleShellPageDescriptor(page)).ToArray()))
            .ToArray();

    private static SamplePage Page<T>(string section, string name, string? parent = null)
        where T : Control, new() => new(section, name, parent, typeof(T).FullName!, static () => new T());
}

/// <param name="Section">
/// Navigation section, as in the eyebrow of the page.
/// </param>
/// <param name="Name">
/// Name in the navigation.
/// </param>
/// <param name="Parent">
/// Title of the page above that this one is a part of, such as <c>filter</c> for <c>blur</c>. The navigation shows it
/// indented.
/// </param>
/// <param name="TypeName">
/// Full name of the page control, which is also its <c>x:Class</c>.
/// </param>
/// <param name="Create">
/// Builds the page; called only when the page is first visited.
/// </param>
internal sealed partial record SamplePage(string Section, string Name, string? Parent, string TypeName, Func<Control> Create)
{
    /// <summary>
    /// Title where the pages around it are not shown, such as <c>filter: blur()</c>. The heading of the page is the same.
    /// </summary>
    public string Title { get; } = Parent is null ? Name : $"{Parent}: {Name}()";

    /// <summary>
    /// The part of a link that names this page, such as <c>flexbox-grid/flex-basis</c>.
    /// </summary>
    public string Address => $"{Slug(Section)}/{Slug(Title)}";

    private static string Slug(string text) => NotInAddress().Replace(text.ToLowerInvariant(), "-").Trim('-');

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotInAddress();
}
