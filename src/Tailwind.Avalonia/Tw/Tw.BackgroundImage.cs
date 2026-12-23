using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Tailwind.Avalonia;

public partial class Tw
{
    // bg-[url(avares://...)] plus bg-cover / bg-contain / bg-auto, bg-repeat / bg-no-repeat and the bg-<position>
    // keywords collect into one ImageBrush that replaces the element's Background (Avalonia has a single Background).
    // Unset parts follow the CSS defaults: natural size, repeating, anchored top-left.
    private sealed class BackgroundImageState
    {
        public string? Url { get; set; }

        public Stretch Stretch { get; set; } = Stretch.None;

        public bool Repeat { get; set; } = true;

        public AlignmentX AlignmentX { get; set; } = AlignmentX.Left;

        public AlignmentY AlignmentY { get; set; } = AlignmentY.Top;

        public bool IsUsable => Url is not null;
    }

    private static bool TryApplyBackgroundImageToken(string token, BackgroundImageState state)
    {
        if (token.StartsWith("bg-[url(", StringComparison.Ordinal) && token.EndsWith(")]", StringComparison.Ordinal))
        {
            var url = token["bg-[url(".Length..^2].Trim('\'', '"');

            if (url.Length == 0)
            {
                return false;
            }

            state.Url = url;
            return true;
        }

        if (token.Contains(':') || token.Contains('('))
        {
            return false;
        }

        switch (token)
        {
            case "bg-auto": state.Stretch = Stretch.None; return true;
            case "bg-cover": state.Stretch = Stretch.UniformToFill; return true;
            case "bg-contain": state.Stretch = Stretch.Uniform; return true;
            case "bg-repeat": state.Repeat = true; return true;
            case "bg-no-repeat": state.Repeat = false; return true;
            case "bg-center": state.AlignmentX = AlignmentX.Center; state.AlignmentY = AlignmentY.Center; return true;
            case "bg-top": state.AlignmentX = AlignmentX.Center; state.AlignmentY = AlignmentY.Top; return true;
            case "bg-bottom": state.AlignmentX = AlignmentX.Center; state.AlignmentY = AlignmentY.Bottom; return true;
            case "bg-left": state.AlignmentX = AlignmentX.Left; state.AlignmentY = AlignmentY.Center; return true;
            case "bg-right": state.AlignmentX = AlignmentX.Right; state.AlignmentY = AlignmentY.Center; return true;
            case "bg-top-left": state.AlignmentX = AlignmentX.Left; state.AlignmentY = AlignmentY.Top; return true;
            case "bg-top-right": state.AlignmentX = AlignmentX.Right; state.AlignmentY = AlignmentY.Top; return true;
            case "bg-bottom-left": state.AlignmentX = AlignmentX.Left; state.AlignmentY = AlignmentY.Bottom; return true;
            case "bg-bottom-right": state.AlignmentX = AlignmentX.Right; state.AlignmentY = AlignmentY.Bottom; return true;
            default: return false;
        }
    }

    /// <summary>
    /// Parses bg-clip-*. The sizing is null for bg-clip-text, which moves the background into the Foreground.
    /// </summary>
    private static bool TryParseBackgroundClipUtility(string token, out BackgroundSizing? sizing)
    {
        sizing = token switch
        {
            "bg-clip-border" => BackgroundSizing.OuterBorderEdge,
            "bg-clip-padding" => BackgroundSizing.InnerBorderEdge,
            _ => null,
        };

        return sizing is not null || token == "bg-clip-text";
    }

    private static IBrush? TryBuildImageBrush(AvaloniaObject element, BackgroundImageState state)
    {
        if (!TryLoadImage(element, state.Url, "background", out var bitmap))
        {
            return null;
        }

        var brush = new ImageBrush(bitmap)
        {
            Stretch = state.Stretch,
            AlignmentX = state.AlignmentX,
            AlignmentY = state.AlignmentY,
        };

        // Tiling only makes sense at the image's natural size; a stretched image already fills the element.
        if (state.Repeat && state.Stretch == Stretch.None)
        {
            brush.TileMode = TileMode.Tile;
            brush.DestinationRect = new RelativeRect(0, 0, bitmap.Size.Width, bitmap.Size.Height, RelativeUnit.Absolute);
        }

        return brush;
    }

    /// <summary>
    /// Images that a brush still uses, by URL, so that a mask is not decoded again for every size of its element.
    /// </summary>
    private static readonly ConcurrentDictionary<string, WeakReference<Bitmap>> LoadedImages = new(StringComparer.Ordinal);

    /// <summary>
    /// Loads an avares:// image, or logs why that is not possible.
    /// </summary>
    private static bool TryLoadImage(AvaloniaObject element, string? url, string purpose, [NotNullWhen(true)] out Bitmap? bitmap)
    {
        if (url is not null && LoadedImages.TryGetValue(url, out var loaded) && loaded.TryGetTarget(out bitmap))
        {
            return true;
        }

        try
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != "avares")
            {
                throw new InvalidOperationException($"'{url}' is not an avares:// resource URI.");
            }

            using var stream = AssetLoader.Open(uri);
            bitmap = new Bitmap(stream);
            LoadedImages[url] = new WeakReference<Bitmap>(bitmap);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or IOException or ArgumentException or UriFormatException)
        {
            global::Avalonia.Logging.Logger.TryGet(global::Avalonia.Logging.LogEventLevel.Warning, LogArea)?.Log(
                element,
                "Tw.Class could not load the {Purpose} image '{Url}' ({Reason}); the utility was ignored.",
                purpose,
                url,
                exception.Message);
            bitmap = null;
            return false;
        }
    }
}
