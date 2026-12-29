using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia.Controls;

namespace TwClass.Sample;

/// <summary>
/// Every docs page in navigation order. To add a page, add one line here: sections appear in the order their
/// first page is listed, and pages keep their order within a section.
/// </summary>
internal static class SampleCatalog
{
    public static readonly IReadOnlyList<SamplePage> Pages =
    [
        Page<Spacing.Padding>("Spacing", "Padding"),
        Page<Spacing.Margin>("Spacing", "Margin"),
        Page<Sizing.Width>("Sizing", "Width"),
        Page<Sizing.Height>("Sizing", "Height"),
        Page<Sizing.SizeKeywords>("Sizing", "Size keywords"),
        Page<Backgrounds.Gradients>("Backgrounds", "Gradients"),
        Page<Backgrounds.BackgroundImage>("Backgrounds", "Background image"),
        Page<Backgrounds.BackgroundClip>("Backgrounds", "Background clip"),
        Page<Backgrounds.BackgroundBlendMode>("Backgrounds", "Background blend mode"),
        Page<Borders.Radius>("Borders", "Radius"),
        Page<Borders.Width>("Borders", "Width"),
        Page<Borders.ColorAndStyle>("Borders", "Color and style"),
        Page<Borders.Outline>("Borders", "Outline"),
        Page<Typography.FontSize>("Typography", "Font size"),
        Page<Typography.FontWeight>("Typography", "Font weight"),
        Page<Typography.FontStyle>("Typography", "Font style"),
        Page<Typography.FontFamily>("Typography", "Font family"),
        Page<Typography.FontVariantNumeric>("Typography", "Font variant numeric"),
        Page<Typography.FontStretch>("Typography", "Font stretch"),
        Page<Typography.FontSmoothing>("Typography", "Font smoothing"),
        Page<Typography.TextDecoration>("Typography", "Text decoration"),
        Page<Typography.LineClamp>("Typography", "Line clamp"),
        Page<Typography.TextTransform>("Typography", "Text transform"),
        Page<Typography.TextOverflow>("Typography", "Text overflow"),
        Page<Typography.TextIndent>("Typography", "Text indent"),
        Page<Typography.TabSize>("Typography", "Tab size"),
        Page<Typography.WhiteSpace>("Typography", "White space"),
        Page<Typography.WordBreak>("Typography", "Word break"),
        Page<Typography.OverflowWrap>("Typography", "Overflow wrap"),
        Page<Typography.LetterSpacingLineHeight>("Typography", "Tracking and leading"),
        Page<Typography.TextAlign>("Typography", "Text align"),
        Page<Typography.VerticalAlign>("Typography", "Vertical align"),
        Page<Typography.ColorUtilities>("Typography", "Colors"),
        Page<Layout.AspectRatio>("Layout", "Aspect ratio"),
        Page<Layout.Display>("Layout", "Display"),
        Page<Layout.Overflow>("Layout", "Overflow"),
        Page<Layout.ScrollSnap>("Layout", "Scroll snap"),
        Page<Layout.ScrollSpacing>("Layout", "Scroll margin and padding"),
        Page<Layout.SelfAlignment>("Layout", "Self alignment"),
        Page<Layout.ItemsAlignment>("Layout", "Items alignment"),
        Page<Layout.FlexDirectionGap>("Layout", "Direction and gap"),
        Page<Layout.FlexContainer>("Layout", "Flex container"),
        Page<Layout.FlexItems>("Layout", "Flex items"),
        Page<Layout.Position>("Layout", "Position"),
        Page<Layout.Grid>("Layout", "Grid"),
        Page<Layout.ObjectFit>("Layout", "Object fit"),
        Page<Layout.ObjectPosition>("Layout", "Object position"),
        Page<Layout.ZIndex>("Layout", "Z-index"),
        Page<Transforms.Rotate>("Transforms", "Rotate"),
        Page<Transforms.Perspective>("Transforms", "Perspective"),
        Page<Transforms.Scale>("Transforms", "Scale"),
        Page<Transforms.Translate>("Transforms", "Translate"),
        Page<Transforms.Skew>("Transforms", "Skew"),
        Page<Transforms.Transform>("Transforms", "Transform"),
        Page<Transforms.Zoom>("Transforms", "Zoom"),
        Page<Interactivity.PseudoClassVariants>("Interactivity", "Pseudo-class variants"),
        Page<Interactivity.MoreVariants>("Interactivity", "More variants"),
        Page<Interactivity.StructuralVariants>("Interactivity", "Structural variants"),
        Page<Interactivity.GroupAndPeer>("Interactivity", "Group and peer"),
        Page<Interactivity.FormVariants>("Interactivity", "Form states"),
        Page<Interactivity.AttributeVariants>("Interactivity", "Attributes and children"),
        Page<Interactivity.WindowVariants>("Interactivity", "Window and direction"),
        Page<Interactivity.ResponsiveDesign>("Interactivity", "Responsive design"),
        Page<Interactivity.ContainerQueries>("Interactivity", "Container queries"),
        Page<Interactivity.DarkMode>("Interactivity", "Dark mode"),
        Page<Interactivity.ThemeVariables>("Interactivity", "Theme variables"),
        Page<Interactivity.AccentColor>("Interactivity", "Accent color"),
        Page<Interactivity.ScrollbarColor>("Interactivity", "Scrollbar color"),
        Page<Interactivity.Cursor>("Interactivity", "Cursor"),
        Page<Interactivity.PointerEvents>("Interactivity", "Pointer events"),
        Page<Interactivity.CaretSelectionColor>("Interactivity", "Caret and selection color"),
        Page<Interactivity.PlaceholderColor>("Interactivity", "Placeholder color"),
        Page<Interactivity.ColorScheme>("Interactivity", "Color scheme"),
        Page<Effects.Opacity>("Effects", "Opacity"),
        Page<Effects.BoxShadow>("Effects", "Box shadow"),
        Page<Effects.Ring>("Effects", "Ring"),
        Page<Effects.TextShadow>("Effects", "Text shadow"),
        Page<Effects.MixBlend>("Effects", "Mix blend mode"),
        Page<Effects.Mask>("Effects", "Mask"),
        Page<Effects.Blur>("Effects", "Blur"),
        Page<Effects.ImageFilter>("Effects", "Image filters"),
        Page<Effects.BackdropBlur>("Effects", "Backdrop blur"),
        Page<Effects.DropShadow>("Effects", "Drop shadow"),
        Page<Effects.Transitions>("Effects", "Transitions"),
        Page<Effects.Animation>("Effects", "Animation"),
        Page<Svg.FillStroke>("SVG", "Fill and stroke"),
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

    private static SamplePage Page<T>(string section, string title)
        where T : Control, new() => new(section, title, typeof(T).FullName!, static () => new T());
}

/// <param name="Section">
/// Navigation section, in sentence case like the page eyebrow.
/// </param>
/// <param name="Title">
/// Page title shown in the navigation list.
/// </param>
/// <param name="TypeName">
/// Full name of the page control, which is also its <c>x:Class</c>.
/// </param>
/// <param name="Create">
/// Builds the page; called only when the page is first visited.
/// </param>
internal sealed record SamplePage(string Section, string Title, string TypeName, Func<Control> Create)
{
    /// <summary>
    /// The part of a link that names this page, such as <c>layout/flex-items</c>.
    /// </summary>
    public string Address { get; } = $"{Section}/{Title}".ToLowerInvariant().Replace(' ', '-');
}
