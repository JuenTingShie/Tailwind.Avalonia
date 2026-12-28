using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The name by which the font-stretch classes refer to <see cref="FontWidthProperty"/>.
    /// </summary>
    private const string FontWidthName = "FontWidth";

    /// <summary>
    /// The width that a font-stretch class asks for, in percent of the normal one. FontStretch only has nine steps; a
    /// variable font can also have every width in between.
    /// </summary>
    private static readonly AttachedProperty<double?> FontWidthProperty =
        AvaloniaProperty.RegisterAttached<Tw, StyledElement, double?>(FontWidthName, inherits: true);

    /// <summary>
    /// Takes back the variations that <see cref="UpdateFontWidth"/> has set.
    /// </summary>
    private static readonly AttachedProperty<IDisposable?> AppliedFontWidthProperty =
        AvaloniaProperty.RegisterAttached<Tw, StyledElement, IDisposable?>("AppliedFontWidth");

    private static readonly OpenTypeTag WidthAxis = OpenTypeTag.Parse("wdth");

    private static readonly OpenTypeTag WeightAxis = OpenTypeTag.Parse("wght");

    /// <summary>
    /// The nine widths that Avalonia and font files have names for, from narrow to wide, in percent as CSS defines them.
    /// </summary>
    // A property, because KeywordUtilities needs it, and the order in which fields of different files are set is not defined.
    private static (double Percent, FontStretch Stretch)[] NamedFontWidths =>
    [
        (50, FontStretch.UltraCondensed),
        (62.5, FontStretch.ExtraCondensed),
        (75, FontStretch.Condensed),
        (87.5, FontStretch.SemiCondensed),
        (100, FontStretch.Normal),
        (112.5, FontStretch.SemiExpanded),
        (125, FontStretch.Expanded),
        (150, FontStretch.ExtraExpanded),
        (200, FontStretch.UltraExpanded),
    ];

    private static void RegisterFontWidthHandlers()
    {
        // The elements that draw text. Everything else only hands the width down.
        FontWidthProperty.Changed.AddClassHandler<TextBlock>((text, _) => UpdateFontWidth(text));
        FontWidthProperty.Changed.AddClassHandler<TextPresenter>((text, _) => UpdateFontWidth(text));
        FontWidthProperty.Changed.AddClassHandler<Inline>((text, _) => UpdateFontWidth(text));

        foreach (var property in new AvaloniaProperty[] { TextElement.FontFamilyProperty, TextElement.FontWeightProperty, TextElement.FontStyleProperty })
        {
            property.Changed.AddClassHandler<TextBlock>((text, _) => UpdateFontWidth(text));
            property.Changed.AddClassHandler<TextPresenter>((text, _) => UpdateFontWidth(text));
            property.Changed.AddClassHandler<Inline>((text, _) => UpdateFontWidth(text));
        }
    }

    private static KeywordAssignment[] FontWidthAssignments(double percent) =>
    [
        new KeywordAssignment("FontStretch", NearestFontStretch(percent)),
        new KeywordAssignment(FontWidthName, percent),
    ];

    // As CSS chooses a face: a narrow width takes the next narrower one, and a wide width the next wider one.
    private static FontStretch NearestFontStretch(double percent) => percent <= 100
        ? NamedFontWidths.Where(width => width.Percent <= percent).DefaultIfEmpty(NamedFontWidths[0]).Last().Stretch
        : NamedFontWidths.Where(width => width.Percent >= percent).DefaultIfEmpty(NamedFontWidths[^1]).First().Stretch;

    /// <summary>
    /// Sets the width of a variable font. It has <see cref="BindingPriority.Style"/>, so FontVariations in AXAML win.
    /// </summary>
    private static void UpdateFontWidth(StyledElement element)
    {
        var width = element.GetValue(FontWidthProperty);
        var previous = element.GetValue(AppliedFontWidthProperty);

        // Without an application there are no fonts either.
        if ((width is null && previous is null) || Application.Current is null)
        {
            return;
        }

        previous?.Dispose();
        var variations = width is { } percent ? VariationsFor(element, percent) : null;

        // A font without widths needs nothing, except when the text around it hands down the variations of another font.
        var isNeeded = variations is not null ||
            (width is not null && element.GetValue(TextElement.FontVariationsProperty)?.TryGetValue(WidthAxis, out _) == true);
        element.SetValue(
            AppliedFontWidthProperty,
            isNeeded ? element.SetValue(TextElement.FontVariationsProperty, variations, BindingPriority.Style) : null);
    }

    private static FontVariationSettings? VariationsFor(StyledElement element, double percent)
    {
        var typeface = new Typeface(
            element.GetValue(TextElement.FontFamilyProperty),
            element.GetValue(TextElement.FontStyleProperty),
            element.GetValue(TextElement.FontWeightProperty),
            NearestFontStretch(percent));

        if (!FontManager.Current.TryGetGlyphTypeface(typeface, out var glyphs) || !HasAxis(WidthAxis))
        {
            return null;
        }

        // Variations replace those of the chosen face as a whole, so its weight has to be repeated.
        return new FontVariationSettings(HasAxis(WeightAxis)
            ? [new FontVariation(WidthAxis, percent), new FontVariation(WeightAxis, (int)glyphs.Weight)]
            : [new FontVariation(WidthAxis, percent)]);

        bool HasAxis(OpenTypeTag tag) => glyphs.VariationAxes.Any(axis => axis.Tag == tag);
    }
}
