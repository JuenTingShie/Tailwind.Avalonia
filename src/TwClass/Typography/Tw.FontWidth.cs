using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace TwClass;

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
    /// The name by which the fonts of a theme refer to <see cref="FontVariationsProperty"/>.
    /// </summary>
    private const string FontVariationsName = "FontVariationSettings";

    /// <summary>
    /// The --font-*--font-variation-settings variable of the font, as CSS writes it: "opsz" 32.
    /// </summary>
    private static readonly AttachedProperty<string?> FontVariationsProperty =
        AvaloniaProperty.RegisterAttached<Tw, StyledElement, string?>(FontVariationsName, inherits: true);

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

        foreach (var property in new AvaloniaProperty[] { FontVariationsProperty, TextElement.FontFamilyProperty, TextElement.FontWeightProperty, TextElement.FontStyleProperty })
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
    /// Sets the width and the other variations of a variable font. It has <see cref="BindingPriority.Style"/>, so FontVariations in AXAML win.
    /// </summary>
    private static void UpdateFontWidth(StyledElement element)
    {
        var width = element.GetValue(FontWidthProperty);
        var settings = element.GetValue(FontVariationsProperty);
        var isSet = width is not null || settings is not null;
        var previous = element.GetValue(AppliedFontWidthProperty);

        // Without an application there are no fonts either.
        if ((!isSet && previous is null) || Application.Current is null)
        {
            return;
        }

        previous?.Dispose();
        var variations = isSet ? VariationsFor(element, width, settings) : null;

        // A font without these axes needs nothing, except when the text around it hands down the variations of another font.
        var isNeeded = variations is not null || (isSet && element.GetValue(TextElement.FontVariationsProperty) is { } inherited &&
            (settings is not null || inherited.TryGetValue(WidthAxis, out _)));
        element.SetValue(
            AppliedFontWidthProperty,
            isNeeded ? element.SetValue(TextElement.FontVariationsProperty, variations, BindingPriority.Style) : null);
    }

    private static FontVariationSettings? VariationsFor(StyledElement element, double? width, string? settings)
    {
        var typeface = new Typeface(
            element.GetValue(TextElement.FontFamilyProperty),
            element.GetValue(TextElement.FontStyleProperty),
            element.GetValue(TextElement.FontWeightProperty),
            width is { } percent ? NearestFontStretch(percent) : element.GetValue(TextElement.FontStretchProperty));

        if (!FontManager.Current.TryGetGlyphTypeface(typeface, out var glyphs))
        {
            return null;
        }

        var values = new Dictionary<OpenTypeTag, double>();

        if (width is { } known && HasAxis(WidthAxis))
        {
            values[WidthAxis] = known;
        }

        // As in CSS, these win over the width and the weight.
        foreach (var setting in settings is null or "normal" ? [] : settings.Split(','))
        {
            var parts = setting.Trim();
            var tag = OpenTypeTag.Parse(parts[1..5]);

            if (HasAxis(tag))
            {
                values[tag] = double.Parse(parts[6..], NumberStyles.Float, CultureInfo.InvariantCulture);
            }
        }

        if (values.Count == 0)
        {
            return null;
        }

        // Variations replace those of the chosen face as a whole, so its weight has to be repeated.
        if (HasAxis(WeightAxis))
        {
            values.TryAdd(WeightAxis, (int)glyphs.Weight);
        }

        return new FontVariationSettings([.. values.Select(static item => new FontVariation(item.Key, item.Value))]);

        bool HasAxis(OpenTypeTag tag) => glyphs.VariationAxes.Any(axis => axis.Tag == tag);
    }
}
