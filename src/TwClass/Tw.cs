using Avalonia;
using Avalonia.Data;

namespace TwClass;

public partial class Tw : AvaloniaObject
{
    private const string LogArea = "TwClass";

    public static readonly AttachedProperty<string?> ClassProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, string?>(
            "Class",
            default,
            false,
            BindingMode.OneWay);

    /// <summary>
    /// The theme variables of the application, written as in Tailwind's @theme: <c>--spacing: 5px; --color-brand: #0af;</c>.
    /// They add to Tailwind's default theme, and elements that are shown already follow a change.
    /// </summary>
    public static readonly AttachedProperty<string?> ThemeProperty =
        AvaloniaProperty.RegisterAttached<Tw, Application, string?>("Theme");

    private static readonly AttachedProperty<bool> AttachHandlerRegisteredProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, bool>("AttachHandlerRegistered");

    static Tw()
    {
        ClassProperty.Changed.AddClassHandler<AvaloniaObject>(HandleClassChanged);
        ThemeProperty.Changed.AddClassHandler<Application>(HandleThemeChanged);
        Visual.FlowDirectionProperty.Changed.AddClassHandler<Visual>(HandleFlowDirectionChanged);
        RegisterTextCaseHandlers();
        RegisterTextFlowHandlers();
        RegisterThemeColorHandlers();
        RegisterFontWidthHandlers();
        RegisterScrollSpacingHandlers();
    }

    public static void SetClass(AvaloniaObject element, string? value) => element.SetValue(ClassProperty, value);

    public static string? GetClass(AvaloniaObject element) => element.GetValue(ClassProperty);

    /// <summary>
    /// Replaces the theme variables of the application. Null goes back to Tailwind's default theme.
    /// </summary>
    public static void SetTheme(Application application, string? value) => application.SetValue(ThemeProperty, value);

    public static string? GetTheme(Application application) => application.GetValue(ThemeProperty);
}
