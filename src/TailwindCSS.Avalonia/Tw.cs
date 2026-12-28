using Avalonia;
using Avalonia.Data;

namespace TailwindCSS.Avalonia;

public partial class Tw : AvaloniaObject
{
    private const string LogArea = "TailwindCSS.Avalonia";

    public static readonly AttachedProperty<string?> ClassProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, string?>(
            "Class",
            default,
            false,
            BindingMode.OneWay);

    private static readonly AttachedProperty<bool> AttachHandlerRegisteredProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, bool>("AttachHandlerRegistered");

    static Tw()
    {
        ClassProperty.Changed.AddClassHandler<AvaloniaObject>(HandleClassChanged);
        Visual.FlowDirectionProperty.Changed.AddClassHandler<Visual>(HandleFlowDirectionChanged);
        RegisterTextCaseHandlers();
        RegisterTextFlowHandlers();
        RegisterThemeColorHandlers();
        RegisterFontWidthHandlers();
        RegisterScrollSpacingHandlers();
    }

    public static void SetClass(AvaloniaObject element, string? value) => element.SetValue(ClassProperty, value);

    public static string? GetClass(AvaloniaObject element) => element.GetValue(ClassProperty);
}
