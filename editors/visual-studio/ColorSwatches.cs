using System.Collections.Concurrent;
using System.ComponentModel.Composition;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Internal.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Core.Imaging;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.Imaging.Interop;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text.Adornments;

namespace TwClass.VisualStudio;

/// <summary>
/// A small square icon for each color of the class list and of the themes.
/// </summary>
[Export]
[PartCreationPolicy(CreationPolicy.Shared)]
internal sealed class ColorSwatches
{
    /// <summary>
    /// The size of a completion icon. A larger image is scaled down first, which blurs away <see cref="KeepColorsPixel"/>.
    /// </summary>
    private const int ImageSize = 16;

    private const double Dpi = 96;

    private static readonly Rect Square = new(2.5, 2.5, ImageSize - 5, ImageSize - 5);

    /// <summary>
    /// Visual Studio inverts icons in dark themes, which would show another color. A cyan pixel in the top right corner
    /// turns that off, and Visual Studio does not draw the pixel itself.
    /// </summary>
    private static readonly Rect KeepColorsPixel = new(ImageSize - 1, 0, 1, 1);

    private readonly ConcurrentDictionary<string, ImageElement> _icons = new();

    /// <summary>
    /// Visual Studio drops a custom image when nothing holds its handle any more.
    /// </summary>
    private readonly List<IImageHandle> _handles = [];

    /// <summary>
    /// Creates the icons that do not exist yet.
    /// </summary>
    public async Task LoadAsync(IEnumerable<string> colors, CancellationToken token)
    {
        var missing = colors.Distinct().Where(color => !_icons.ContainsKey(color)).ToArray();

        if (missing.Length == 0)
        {
            return;
        }

        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(token);

        if (Package.GetGlobalService(typeof(SVsImageService)) is not IVsImageService2 images)
        {
            return;
        }

        var outline = new Pen(new SolidColorBrush(Color.FromArgb(0x80, 0x80, 0x80, 0x80)), 1);

        // Another list can have made some of them in the meantime.
        foreach (var color in missing.Where(color => !_icons.ContainsKey(color)))
        {
            var handle = images.AddCustomImage(WpfPropertyValue.CreateBitmapObject(Draw(ParseColor(color), outline)));
            _handles.Add(handle);
            _icons[color] = new ImageElement(handle.Moniker.ToImageId(), color);
        }
    }

    public ImageElement? Get(string color) => _icons.TryGetValue(color, out var icon) ? icon : null;

    private static BitmapSource Draw(Color color, Pen outline)
    {
        var visual = new DrawingVisual();

        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new SolidColorBrush(color), outline, Square);
            context.DrawRectangle(Brushes.Cyan, null, KeepColorsPixel);
        }

        var bitmap = new RenderTargetBitmap(ImageSize, ImageSize, Dpi, Dpi, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>
    /// Reads #rrggbb or #rrggbbaa. WPF expects the alpha first.
    /// </summary>
    private static Color ParseColor(string color)
    {
        var hasAlpha = color.Length > "#rrggbb".Length;
        return (Color)ColorConverter.ConvertFromString(hasAlpha ? $"#{color.Substring(7)}{color.Substring(1, 6)}" : color);
    }
}
