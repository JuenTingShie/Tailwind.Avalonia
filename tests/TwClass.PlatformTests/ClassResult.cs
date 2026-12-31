using System.Collections;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Styling;

namespace TwClass.PlatformTests;

/// <summary>
/// Writes down what classes do, to compare them with other ones.
/// </summary>
internal static class ClassResult
{
    /// <summary>
    /// Everything that the classes set on elements of several types and on their children.
    /// </summary>
    public static string Of(string classes, bool isDark = false)
    {
        Control[] elements =
        [
            new Border(), new TextBlock(), new TextBox(), new Image(), new Rectangle(), new Button(), new ScrollViewer(),
            new StackPanel { Children = { new Border(), new Border() } },
            new FlexPanel { Children = { new Border(), new Border() } },
            new Grid { Children = { new Border(), new Border() } },
        ];
        var results = new List<string>();

        foreach (var element in elements)
        {
            var parent = new StackPanel { Children = { element } };
            TextElement.SetForeground(parent, new SolidColorBrush(Color.Parse("#010203")));
            TextElement.SetFontSize(parent, 20);
            TextElement.SetFontWeight(parent, FontWeight.Light);
            TextElement.SetLetterSpacing(parent, 3);
            TextBlock.SetLineHeight(parent, 33);
            Tw.SetClass(parent, "indent-[7px] tab-5");
            _ = new ThemeVariantScope { RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light, Child = parent };

            Tw.SetClass(element, classes);
            results.Add(Describe(element));

            if (element is Panel panel)
            {
                results.AddRange(panel.Children.Select(Describe));
            }
        }

        return string.Join('\n', results);
    }

    public static string Describe(object? value)
    {
        switch (value)
        {
            case null:
                return "null";
            case string or IFormattable or FontFamily or FontFeatureCollection:
                return Convert.ToString(value, CultureInfo.InvariantCulture)!;
            case IEnumerable items and not Control:
                return $"[{string.Join(", ", items.Cast<object?>().Select(Describe))}]";
            case not AvaloniaObject:
                return value.ToString()!;
        }

        var target = (AvaloniaObject)value;
        var type = target.GetType();
        var values = AvaloniaPropertyRegistry.Instance.GetRegistered(type)
            .Concat(AvaloniaPropertyRegistry.Instance.GetRegisteredAttached(type))
            .Distinct()
            .Where(property => !property.IsDirect && target.IsSet(property) && property.Name is not ("Class" or "Child" or "Content"))
            .OrderBy(static property => $"{property.OwnerType.Name}.{property.Name}", StringComparer.Ordinal)
            .Select(property => $"  {property.OwnerType.Name}.{property.Name} = {Describe(target.GetValue(property))}");
        return $"{type.Name}\n{string.Join('\n', values)}";
    }
}
