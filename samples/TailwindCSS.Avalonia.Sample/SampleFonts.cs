using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.Sample;

/// <summary>
/// The fonts that the sample brings along for a platform without installed fonts, such as the browser.
/// </summary>
public static class SampleFonts
{
    /// <summary>
    /// Makes Gelasio the font for the generic family serif, the last entry of the font-serif stack.
    /// </summary>
    /// <remarks>
    /// An installed font of the stack, such as Georgia, still comes first.
    /// </remarks>
    public static AppBuilder WithSampleSerifFont(this AppBuilder builder) => builder.With(new FontManagerOptions
    {
        FontFamilyMappings = new Dictionary<string, FontFamily>
        {
            ["serif"] = new("avares://TailwindCSS.Avalonia.Sample/Assets/Fonts#Gelasio"),
        },
    });
}
