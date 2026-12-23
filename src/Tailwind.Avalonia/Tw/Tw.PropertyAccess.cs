using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private static AvaloniaProperty? FindPropertyField(PropertyLookupKey key)
    {
        var field = key.Type.GetField(
            $"{key.PropertyName}Property",
            BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);

        return field?.GetValue(null) as AvaloniaProperty;
    }

    private readonly record struct PropertyLookupKey
    {
        public PropertyLookupKey(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] Type type,
            string propertyName)
        {
            Type = type;
            PropertyName = propertyName;
        }

        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)]
        public Type Type { get; }

        public string PropertyName { get; }
    }
}
