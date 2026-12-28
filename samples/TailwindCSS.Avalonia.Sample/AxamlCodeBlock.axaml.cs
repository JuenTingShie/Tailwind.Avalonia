using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Metadata;
using Avalonia.Styling;

namespace TailwindCSS.Avalonia.Sample;

/// <summary>
/// Displays a single read-only AXAML snippet with syntax highlighting.
/// </summary>
public partial class AxamlCodeBlock : UserControl
{
    private string _formattedCode = string.Empty;

    static AxamlCodeBlock()
    {
        CodeProperty.Changed.AddClassHandler<AxamlCodeBlock>((control, _) => control.ApplyCode());
    }

    public AxamlCodeBlock()
    {
        InitializeComponent();
        ActualThemeVariantChanged += (_, _) => ApplyCode();
    }

    [Content]
    [GeneratedStyledProperty]
    public partial string? Code { get; set; }

    private void ApplyCode()
    {
        _formattedCode = AxamlSnippetFormatter.Format(Code ?? string.Empty);
        var dark = ActualThemeVariant == ThemeVariant.Dark;
        var inlines = new InlineCollection();

        foreach (var (text, kind) in AxamlHighlighting.Tokenize(_formattedCode))
        {
            var run = new Run(text);

            if (AxamlHighlighting.GetBrush(kind, dark) is { } brush)
            {
                run.Foreground = brush;
            }

            inlines.Add(run);
        }

        CodeText.Inlines = inlines;
    }

    private async void OnCopyButtonClick(object? sender, RoutedEventArgs e)
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;

        if (clipboard is null)
        {
            return;
        }

        await clipboard.SetTextAsync(_formattedCode);

        CopyButton.Content = "Copied";
        await Task.Delay(TimeSpan.FromSeconds(1.5));
        CopyButton.Content = "Copy";
    }
}
