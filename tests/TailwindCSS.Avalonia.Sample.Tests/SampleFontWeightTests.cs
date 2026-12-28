using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using TailwindCSS.Avalonia.Sample.Docs;

namespace TailwindCSS.Avalonia.Sample.Tests;

/// <summary>
/// The Font weight page shows nine weights, which only look different if its font has a face for each of them.
/// </summary>
public class SampleFontWeightTests
{
    [Fact]
    public void Every_Weight_In_The_Scale_Has_Its_Own_Face()
    {
        var expected = new List<string>();
        var drawn = new List<string>();

        SampleHeadless.Run(() =>
        {
            var shell = new SampleShell();
            var window = new Window { Width = 1280, Height = 900, Content = shell };
            window.Show();

            try
            {
                var view = shell.Navigate("Typography", "Font weight");
                window.UpdateLayout();
                var scale = view.GetVisualDescendants().OfType<DocsExample>().First();

                foreach (var line in scale.GetVisualDescendants().OfType<TextBlock>().Where(static text => Tw.GetClass(text)?.StartsWith("font-", StringComparison.Ordinal) == true))
                {
                    var face = line.TextLayout.TextLines[0].TextRuns.OfType<ShapedTextRun>().First().GlyphRun.GlyphTypeface;
                    expected.Add($"{line.Text}: {(int)line.FontWeight} {FontSimulations.None}");
                    drawn.Add($"{line.Text}: {(int)face.Weight} {face.FontSimulations}");
                }
            }
            finally
            {
                window.Close();
            }
        });

        Assert.Equal(9, expected.Count);
        Assert.Equal(expected, drawn);
    }
}
