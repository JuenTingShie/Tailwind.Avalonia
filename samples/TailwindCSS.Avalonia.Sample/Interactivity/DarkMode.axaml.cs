using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;

namespace TailwindCSS.Avalonia.Sample.Interactivity;

public partial class DarkMode : UserControl
{
    /// <summary>
    /// Initializes the dark variant docs page.
    /// </summary>
    public DarkMode()
    {
        InitializeComponent();
    }

    private void OnThemeToggled(object? sender, RoutedEventArgs e) =>
        PreviewScope.RequestedThemeVariant = ThemeToggle.IsChecked == true ? ThemeVariant.Dark : ThemeVariant.Light;
}
