using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia.Controls;

namespace Tailwind.Avalonia.Sample;

/// <summary>
/// Every docs page in navigation order. To add a page, add one line here: sections appear in the order their
/// first page is listed, and pages keep their order within a section.
/// </summary>
internal static class SampleCatalog
{
    public static readonly IReadOnlyList<SamplePage> Pages =
    [
        Page("Spacing",       "Padding",                   static () => new Spacing.Padding()),
        Page("Spacing",       "Margin",                    static () => new Spacing.Margin()),
        Page("Sizing",        "Width",                     static () => new Sizing.Width()),
        Page("Sizing",        "Height",                    static () => new Sizing.Height()),
        Page("Sizing",        "Size keywords",             static () => new Sizing.SizeKeywords()),
        Page("Backgrounds",   "Gradients",                 static () => new Backgrounds.Gradients()),
        Page("Backgrounds",   "Background image",          static () => new Backgrounds.BackgroundImage()),
        Page("Backgrounds",   "Background clip",           static () => new Backgrounds.BackgroundClip()),
        Page("Borders",       "Radius",                    static () => new Borders.Radius()),
        Page("Borders",       "Width",                     static () => new Borders.Width()),
        Page("Borders",       "Color and style",           static () => new Borders.ColorAndStyle()),
        Page("Borders",       "Outline",                   static () => new Borders.Outline()),
        Page("Typography",    "Font size",                 static () => new Typography.FontSize()),
        Page("Typography",    "Font weight",               static () => new Typography.FontWeight()),
        Page("Typography",    "Font style",                static () => new Typography.FontStyle()),
        Page("Typography",    "Font family",               static () => new Typography.FontFamily()),
        Page("Typography",    "Font variant numeric",      static () => new Typography.FontVariantNumeric()),
        Page("Typography",    "Font stretch",              static () => new Typography.FontStretch()),
        Page("Typography",    "Font smoothing",            static () => new Typography.FontSmoothing()),
        Page("Typography",    "Text decoration",           static () => new Typography.TextDecoration()),
        Page("Typography",    "Line clamp",                static () => new Typography.LineClamp()),
        Page("Typography",    "Text transform",            static () => new Typography.TextTransform()),
        Page("Typography",    "Text overflow",             static () => new Typography.TextOverflow()),
        Page("Typography",    "White space",               static () => new Typography.WhiteSpace()),
        Page("Typography",    "Overflow wrap",             static () => new Typography.OverflowWrap()),
        Page("Typography",    "Tracking and leading",      static () => new Typography.LetterSpacingLineHeight()),
        Page("Typography",    "Text align",                static () => new Typography.TextAlign()),
        Page("Typography",    "Vertical align",            static () => new Typography.VerticalAlign()),
        Page("Typography",    "Colors",                    static () => new Typography.ColorUtilities()),
        Page("Layout",        "Aspect ratio",              static () => new Layout.AspectRatio()),
        Page("Layout",        "Display",                   static () => new Layout.Display()),
        Page("Layout",        "Overflow",                  static () => new Layout.Overflow()),
        Page("Layout",        "Scroll snap",               static () => new Layout.ScrollSnap()),
        Page("Layout",        "Scroll margin and padding", static () => new Layout.ScrollSpacing()),
        Page("Layout",        "Self alignment",            static () => new Layout.SelfAlignment()),
        Page("Layout",        "Items alignment",           static () => new Layout.ItemsAlignment()),
        Page("Layout",        "Direction and gap",         static () => new Layout.FlexDirectionGap()),
        Page("Layout",        "Flex container",            static () => new Layout.FlexContainer()),
        Page("Layout",        "Flex items",                static () => new Layout.FlexItems()),
        Page("Layout",        "Position",                  static () => new Layout.Position()),
        Page("Layout",        "Grid",                      static () => new Layout.Grid()),
        Page("Layout",        "Object fit",                static () => new Layout.ObjectFit()),
        Page("Layout",        "Object position",           static () => new Layout.ObjectPosition()),
        Page("Layout",        "Z-index",                   static () => new Layout.ZIndex()),
        Page("Transforms",    "Rotate",                    static () => new Transforms.Rotate()),
        Page("Transforms",    "Perspective",               static () => new Transforms.Perspective()),
        Page("Transforms",    "Scale",                     static () => new Transforms.Scale()),
        Page("Transforms",    "Translate",                 static () => new Transforms.Translate()),
        Page("Transforms",    "Skew",                      static () => new Transforms.Skew()),
        Page("Transforms",    "Transform",                 static () => new Transforms.Transform()),
        Page("Interactivity", "Pseudo-class variants",     static () => new Interactivity.PseudoClassVariants()),
        Page("Interactivity", "More variants",             static () => new Interactivity.MoreVariants()),
        Page("Interactivity", "Structural variants",       static () => new Interactivity.StructuralVariants()),
        Page("Interactivity", "Group and peer",            static () => new Interactivity.GroupAndPeer()),
        Page("Interactivity", "Form states",               static () => new Interactivity.FormVariants()),
        Page("Interactivity", "Attributes and children",   static () => new Interactivity.AttributeVariants()),
        Page("Interactivity", "Window and direction",      static () => new Interactivity.WindowVariants()),
        Page("Interactivity", "Responsive design",         static () => new Interactivity.ResponsiveDesign()),
        Page("Interactivity", "Container queries",         static () => new Interactivity.ContainerQueries()),
        Page("Interactivity", "Dark mode",                 static () => new Interactivity.DarkMode()),
        Page("Interactivity", "Cursor",                    static () => new Interactivity.Cursor()),
        Page("Interactivity", "Pointer events",            static () => new Interactivity.PointerEvents()),
        Page("Interactivity", "Caret and selection color", static () => new Interactivity.CaretSelectionColor()),
        Page("Interactivity", "Placeholder color",         static () => new Interactivity.PlaceholderColor()),
        Page("Interactivity", "Color scheme",              static () => new Interactivity.ColorScheme()),
        Page("Effects",       "Opacity",                   static () => new Effects.Opacity()),
        Page("Effects",       "Box shadow",                static () => new Effects.BoxShadow()),
        Page("Effects",       "Ring",                      static () => new Effects.Ring()),
        Page("Effects",       "Text shadow",               static () => new Effects.TextShadow()),
        Page("Effects",       "Mix blend mode",            static () => new Effects.MixBlend()),
        Page("Effects",       "Mask",                      static () => new Effects.Mask()),
        Page("Effects",       "Blur",                      static () => new Effects.Blur()),
        Page("Effects",       "Backdrop blur",             static () => new Effects.BackdropBlur()),
        Page("Effects",       "Drop shadow",               static () => new Effects.DropShadow()),
        Page("Effects",       "Transitions",               static () => new Effects.Transitions()),
        Page("Effects",       "Animation",                 static () => new Effects.Animation()),
        Page("SVG",           "Fill and stroke",           static () => new Svg.FillStroke()),
    ];

    /// <summary>
    /// Groups <see cref="Pages"/> into navigation sections.
    /// </summary>
    public static SampleShellSectionDescriptor[] CreateSections() =>
        Pages
            .GroupBy(page => page.Section)
            .Select(group => new SampleShellSectionDescriptor(
                group.Key,
                group.Select(page => new SampleShellPageDescriptor(page.Title, page.Create)).ToArray()))
            .ToArray();

    private static SamplePage Page(string section, string title, Func<Control> create) => new(section, title, create);
}

/// <param name="Section">
/// Navigation section, in sentence case like the page eyebrow.
/// </param>
/// <param name="Title">
/// Page title shown in the navigation list.
/// </param>
/// <param name="Create">
/// Builds the page; called only when the page is first visited.
/// </param>
internal sealed record SamplePage(string Section, string Title, Func<Control> Create);
