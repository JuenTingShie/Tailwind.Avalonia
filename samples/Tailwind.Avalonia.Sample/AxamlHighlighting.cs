using System;
using AvaloniaEdit;
using AvaloniaEdit.Rendering;
using TextMateSharp.Grammars;
using TextMateSharp.Registry;
using TextMateSharp.Themes;

namespace Tailwind.Avalonia.Sample;

/// <summary>
/// Applies XML syntax highlighting to AxamlCodeBlock editors via a synchronous, one-time
/// tokenize pass (see AxamlTextMateColorizer) rather than AvaloniaEdit.TextMate's
/// Installation/TMModel, which drives tokenization on a background thread that deadlocks
/// under WASM. The grammar itself is compiled once and shared across every editor, since
/// TextMateSharp.Registry.Registry.LoadGrammar is the expensive (Oniguruma pattern
/// compilation) step and doesn't need to be repeated per instance.
/// </summary>
internal static class AxamlHighlighting
{
    private static readonly RegistryOptions RegistryOptions = new(ThemeName.DarkPlus);
    private static readonly string XmlScope = RegistryOptions.GetScopeByExtension(".xml");
    private static readonly AxamlHighlightColorizer Colorizer = new();

    private static readonly Registry SharedRegistry = new(RegistryOptions);
    private static readonly Lazy<IGrammar> SharedGrammar = new(() => SharedRegistry.LoadGrammar(XmlScope));
    private static readonly Lazy<AxamlSyntaxColors> DarkColors = new(() => LoadColors(ThemeName.DarkPlus));

    // LightPlus paints attribute names pure red, which is hard to read at this size.
    private static readonly Lazy<AxamlSyntaxColors> LightColors = new(() => LoadColors(ThemeName.HighContrastLight));

    public static void Install(TextEditor editor)
    {
        var textMateColorizer = new AxamlTextMateColorizer(LightColors, DarkColors);
        textMateColorizer.Tokenize(SharedGrammar.Value, editor.Document);

        var textView = editor.TextArea.TextView;
        textView.LineTransformers.Add(textMateColorizer);
        textView.LineTransformers.Add(Colorizer);

        // Both colorizers look at the theme while they color a line.
        textView.ActualThemeVariantChanged += static (sender, _) => ((TextView)sender!).Redraw();
    }

    private static AxamlSyntaxColors LoadColors(ThemeName name) =>
        new(Theme.CreateFromRawTheme(RegistryOptions.LoadTheme(name), RegistryOptions));
}
