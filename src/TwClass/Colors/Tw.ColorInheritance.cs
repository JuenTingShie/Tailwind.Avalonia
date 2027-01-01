using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// The colors that an element hands down to *-inherit classes of its children.
    /// </summary>
    private static readonly AttachedProperty<ClassColors?> ClassColorsProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, ClassColors?>("ClassColors");

    /// <summary>
    /// The color classes of an element that are not the value of a property. Null stands for a kind without a class.
    /// </summary>
    private sealed record ClassColors(
        ColorUtility? Shadow = null,
        ColorUtility? InsetShadow = null,
        ColorUtility? Ring = null,
        ColorUtility? InsetRing = null,
        ColorUtility? TextShadow = null,
        ColorUtility? Outline = null,
        ColorUtility? Decoration = null,
        ColorUtility? DropShadow = null,
        ColorUtility? GradientFrom = null,
        ColorUtility? GradientVia = null,
        ColorUtility? GradientTo = null)
    {
        public static ClassColors None { get; } = new();
    }

    private delegate ColorUtility? ClassColorPicker(ClassColors colors);

    /// <summary>
    /// Looks up what a class list takes from outside itself: the text color, font size and orientation of the element, the
    /// colors and font size of its parents, and the theme of the application. Everything it reads is noted, so that the
    /// element can be updated when that changes.
    /// </summary>
    private sealed class Surroundings(AvaloniaObject element)
    {
        /// <summary>
        /// The properties that were read, and those that decide which element is the parent.
        /// </summary>
        public HashSet<(AvaloniaObject Element, AvaloniaProperty Property)> Sources { get; } = [];

        /// <summary>
        /// currentColor: the text color set in the same class list, otherwise the one the element has.
        /// </summary>
        public Color CurrentColor(IBrush? classForeground)
        {
            if (classForeground is null)
            {
                Sources.Add((element, TextElement.ForegroundProperty));
            }

            return ResolveCurrentColor(element, classForeground);
        }

        /// <summary>
        /// The text color for text-inherit, and for text-current, which is the same in CSS.
        /// </summary>
        public IBrush? InheritedForeground(double opacity)
        {
            var brush = ReadFromTextParent(TextElement.ForegroundProperty);

            return opacity == 1 ? brush : new SolidColorBrush(MultiplyOpacity(SolidColorOf(brush), opacity));
        }

        /// <summary>
        /// The font size of the element, for classes that are relative to it when no class sets one.
        /// </summary>
        public double CurrentFontSize()
        {
            // Also an element without text inherits a font size, which its padding in em uses.
            Sources.Add((element, TextElement.FontSizeProperty));
            return element.GetValue(TextElement.FontSizeProperty);
        }

        /// <summary>
        /// The font of the element, for lines whose place depends on it.
        /// </summary>
        public Typeface CurrentTypeface()
        {
            return new Typeface(
                Read(TextElement.FontFamilyProperty),
                Read(TextElement.FontStyleProperty),
                Read(TextElement.FontWeightProperty),
                Read(TextElement.FontStretchProperty));

            T Read<T>(StyledProperty<T> property)
            {
                Sources.Add((element, property));
                return element.GetValue(property);
            }
        }

        /// <summary>
        /// The brush that the application or the theme gave the border.
        /// </summary>
        public IBrush? OwnBorderBrush()
        {
            Sources.Add((element, ThemeVariantScope.ActualThemeVariantProperty));
            return OwnBorderBrushOf(element);
        }

        public Orientation CurrentOrientation() => ReadOwn("Orientation", Orientation.Vertical);

        public double InheritedFontSize() => ReadFromTextParent(TextElement.FontSizeProperty);

        /// <summary>
        /// The size of 1ch, 1ex and so on for the font of the element.
        /// </summary>
        /// <param name="unit">The unit.</param>
        /// <param name="fontSize">The font size, which can come from a class.</param>
        /// <param name="typeface">The font, which can come from a class too.</param>
        /// <param name="hasLineHeight">Whether a class asks for the line height of the font itself.</param>
        public double SizeOfFontUnit(string unit, double fontSize, Typeface typeface, bool hasLineHeight)
        {
            if (unit == "lh" && !hasLineHeight)
            {
                Sources.Add((element, TextBlock.LineHeightProperty));

                if (element.GetValue(TextBlock.LineHeightProperty) is var lineHeight && !double.IsNaN(lineHeight))
                {
                    return lineHeight;
                }
            }

            Sources.Add((element, TextElement.FontVariationsProperty));
            return Tw.SizeOfFontUnit(unit, fontSize, typeface, element.GetValue(TextElement.FontVariationsProperty));
        }

        /// <summary>
        /// Does the same with the font of the parent, for a font size.
        /// </summary>
        public double SizeOfInheritedFontUnit(string unit)
        {
            if (unit == "lh" && ReadFromTextParent(TextBlock.LineHeightProperty) is var lineHeight && !double.IsNaN(lineHeight))
            {
                return lineHeight;
            }

            var typeface = new Typeface(
                ReadFromTextParent(TextElement.FontFamilyProperty),
                ReadFromTextParent(TextElement.FontStyleProperty),
                ReadFromTextParent(TextElement.FontWeightProperty),
                ReadFromTextParent(TextElement.FontStretchProperty));
            return Tw.SizeOfFontUnit(unit, InheritedFontSize(), typeface, ReadFromTextParent(TextElement.FontVariationsProperty));
        }

        /// <summary>
        /// The text properties of the parent, for a variable that is not valid. Null for one without a value of its own.
        /// </summary>
        public object? InheritedTextValue(string propertyName) => propertyName switch
        {
            "FontWeight" => ReadFromTextParent(TextElement.FontWeightProperty),
            "FontFamily" => ReadFromTextParent(TextElement.FontFamilyProperty),
            "LetterSpacing" => ReadFromTextParent(TextElement.LetterSpacingProperty),
            "LineHeight" => ReadFromTextParent(TextBlock.LineHeightProperty),
            TextIndentName => ReadFromTextParent(TextIndentProperty),
            _ => ReadFromTextParent(TabWidthProperty),
        };

        /// <summary>
        /// The brush of the closest parent that has the property. Elements without one, such as the StackPanel between
        /// two borders, have no counterpart in CSS and are passed over.
        /// </summary>
        public IBrush? InheritedBrush(string propertyName, bool includesElement = false)
        {
            for (var source = includesElement ? element : ParentOf(element); source is not null; source = ParentOf(source))
            {
                if (FindKeywordProperty(source.GetType(), propertyName) is { } property)
                {
                    Sources.Add((source, property));
                    return source.GetValue(property) as IBrush;
                }
            }

            return null;
        }

        /// <summary>
        /// The color class of the closest parent that has one or could show it, which is when it has the given property.
        /// </summary>
        public ColorUtility? InheritedClassColor(ClassColorPicker pick, string propertyName)
        {
            for (var source = ParentOf(element); source is not null; source = ParentOf(source))
            {
                Sources.Add((source, ClassColorsProperty));

                if (source.GetValue(ClassColorsProperty) is { } colors && pick(colors) is { } color)
                {
                    return color;
                }

                if (FindKeywordProperty(source.GetType(), propertyName) is not null)
                {
                    return null;
                }
            }

            return null;
        }

        /// <summary>
        /// The theme of the application, which is the one of the system unless the application asks for another.
        /// </summary>
        public ThemeVariant ApplicationTheme()
        {
            if (Application.Current is not { } application)
            {
                return ThemeVariant.Default;
            }

            Sources.Add((application, Application.ActualThemeVariantProperty));
            return application.ActualThemeVariant;
        }

        private T ReadOwn<T>(string propertyName, T fallback)
        {
            if (FindKeywordProperty(element.GetType(), propertyName) is not { } property)
            {
                return fallback;
            }

            Sources.Add((element, property));
            return element.GetValue(property) is T value ? value : fallback;
        }

        private StyledElement? ParentOf(AvaloniaObject source)
        {
            Sources.Add((source, StyledElement.ParentProperty));
            return (source as StyledElement)?.Parent;
        }

        // Text properties come from the visual parent. Inside a button that is the part that has the hover color of the theme.
        private T ReadFromTextParent<T>(StyledProperty<T> property)
        {
            Sources.Add((element, Visual.VisualParentProperty));
            var parent = (element as Visual)?.GetVisualParent() ?? (AvaloniaObject?)ParentOf(element);

            if (parent is null)
            {
                return property.GetDefaultValue(element.GetType());
            }

            Sources.Add((parent, property));
            return parent.GetValue(property);
        }
    }
}
