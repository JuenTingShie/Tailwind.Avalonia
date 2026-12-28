using System.Runtime.InteropServices;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace TailwindCSS.Avalonia.RenderTests;

/// <summary>
/// A copy of the pixels of one rendered frame.
/// </summary>
internal sealed class RenderedFrame
{
    private const int BytesPerPixel = 4;

    private readonly byte[] _pixels;
    private readonly int _stride;
    private readonly bool _isBgra;

    public RenderedFrame(WriteableBitmap bitmap)
    {
        using var buffer = bitmap.Lock();
        if (buffer.Format != PixelFormats.Bgra8888 && buffer.Format != PixelFormats.Rgba8888)
        {
            throw new NotSupportedException($"Unexpected pixel format {buffer.Format}.");
        }

        _isBgra = buffer.Format == PixelFormats.Bgra8888;
        _stride = buffer.RowBytes;
        _pixels = new byte[_stride * buffer.Size.Height];
        Marshal.Copy(buffer.Address, _pixels, 0, _pixels.Length);
    }

    public Color this[int x, int y]
    {
        get
        {
            var start = (y * _stride) + (x * BytesPerPixel);
            var (first, green, third) = (_pixels[start], _pixels[start + 1], _pixels[start + 2]);
            return _isBgra ? Color.FromRgb(third, green, first) : Color.FromRgb(first, green, third);
        }
    }

    /// <summary>
    /// How many pixels can be seen to differ from those of a frame of the same size.
    /// </summary>
    public int CountDifferences(RenderedFrame other)
    {
        const int Tolerance = 2;
        var count = 0;

        for (var pixel = 0; pixel < _pixels.Length; pixel += BytesPerPixel)
        {
            for (var channel = pixel; channel < pixel + BytesPerPixel; channel++)
            {
                if (Math.Abs(_pixels[channel] - other._pixels[channel]) > Tolerance)
                {
                    count++;
                    break;
                }
            }
        }

        return count;
    }
}

internal static class ColorAssert
{
    /// <summary>
    /// The largest per-channel difference that still counts as the same color, to absorb rounding and
    /// anti-aliasing differences between platforms.
    /// </summary>
    private const int DefaultTolerance = 6;

    public static void Near(string expected, Color actual, int tolerance = DefaultTolerance)
    {
        var color = Color.Parse(expected);
        var difference = Math.Max(
            Math.Abs(color.R - actual.R),
            Math.Max(Math.Abs(color.G - actual.G), Math.Abs(color.B - actual.B)));
        Assert.True(difference <= tolerance, $"Expected about {color}, but the pixel is {actual}.");
    }
}
