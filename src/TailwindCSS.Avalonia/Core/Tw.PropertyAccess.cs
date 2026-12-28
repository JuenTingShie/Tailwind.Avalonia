using Avalonia;
using Avalonia.Controls;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    // The registry of Avalonia also knows the properties in a NativeAOT application, where reflection finds no fields.
    // FindRegistered would throw for a name with a dot, such as the one for the columns of a Grid.
    private static AvaloniaProperty? FindRegisteredProperty(PropertyLookupKey key) =>
        key.PropertyName == "RequestedThemeVariant" && !HasRequestedThemeVariant(key.Type)
            ? null
            : AvaloniaPropertyRegistry.Instance.GetRegistered(key.Type).FirstOrDefault(property => property.Name == key.PropertyName);

    // Avalonia registers the property for every element, but only makes it public on these.
    private static bool HasRequestedThemeVariant(Type type) =>
        type.IsAssignableTo(typeof(ThemeVariantScope)) || type.IsAssignableTo(typeof(TopLevel)) || type.IsAssignableTo(typeof(Application));

    private readonly record struct PropertyLookupKey(Type Type, string PropertyName);
}
