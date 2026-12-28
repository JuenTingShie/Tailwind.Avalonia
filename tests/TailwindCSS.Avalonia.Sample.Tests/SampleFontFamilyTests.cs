using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using TailwindCSS.Avalonia.Sample.Docs;

namespace TailwindCSS.Avalonia.Sample.Tests;

/// <summary>
/// The fonts that the application brings along are found on every platform.
/// </summary>
public class SampleFontFamilyTests
{
    [Fact]
    public void Sans_Uses_The_Inter_Font_Of_The_Application() => Assert.StartsWith("Inter", Faces(0)["font-sans"]);

    [Fact]
    public void Sans_Serif_And_Mono_Have_Their_Own_Faces() => Assert.Equal(3, Faces(0).Values.Distinct().Count());

    [Fact]
    public void Serif_Without_An_Installed_Font_Uses_The_Font_Of_The_Sample()
    {
        string? face = null;

        SampleHeadless.Run(() => face = new Typeface("No Such Font, serif").GlyphTypeface.FamilyName);

        Assert.Equal("Gelasio", face);
    }

    [Fact]
    public void Custom_Value_Uses_The_Font_In_The_Assets() =>
        Assert.StartsWith("Archivo", Faces(1)["font-[avares://TailwindCSS.Avalonia.Sample/Assets/Fonts#Archivo]"]);

    // The font that draws each line of an example, by the class of the line.
    private static Dictionary<string, string> Faces(int example)
    {
        var faces = new Dictionary<string, string>();

        SampleHeadless.Run(() =>
        {
            var shell = new SampleShell();
            var window = new Window { Width = 1280, Height = 900, Content = shell };
            window.Show();

            try
            {
                var view = shell.Navigate("Typography", "Font family");
                window.UpdateLayout();

                foreach (var line in view.GetVisualDescendants().OfType<DocsExample>().ElementAt(example).GetVisualDescendants().OfType<TextBlock>())
                {
                    if (Tw.GetClass(line) is { } token && token.StartsWith("font-", StringComparison.Ordinal))
                    {
                        faces[token.Split(' ')[0]] = line.TextLayout.TextLines[0].TextRuns.OfType<ShapedTextRun>().First().GlyphRun.GlyphTypeface.FamilyName;
                    }
                }
            }
            finally
            {
                window.Close();
            }
        });

        return faces;
    }
}
