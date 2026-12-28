using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Mixes drawings into one picture. Each is mixed with the result of those before it, so the first one is at the back.
    /// Avalonia only has blend modes for bitmaps, so every drawing becomes one first.
    /// </summary>
    private static ImageDrawing Blend(IEnumerable<Drawing> drawings, Rect box, BitmapBlendingMode mode, double scaling)
    {
        var pixels = PixelSize.FromSize(box.Size, scaling);

        // The pixel density goes into the transform and not into the bitmap, where Avalonia would only draw a part of it.
        var toPixels = Matrix.CreateTranslation(-box.X, -box.Y) * Matrix.CreateScale(scaling, scaling);
        var result = new RenderTargetBitmap(pixels);
        var whole = new Rect(result.Size);

        using (var context = result.CreateDrawingContext())
        {
            var isFirst = true;

            foreach (var drawing in drawings)
            {
                using var picture = new RenderTargetBitmap(pixels);

                using (var pictureContext = picture.CreateDrawingContext())
                using (pictureContext.PushTransform(toPixels))
                {
                    drawing.Draw(pictureContext);
                }

                using (context.PushRenderOptions(new RenderOptions { BitmapBlendingMode = isFirst ? BitmapBlendingMode.SourceOver : mode }))
                {
                    context.DrawImage(picture, whole);
                }

                isFirst = false;
            }
        }

        return new ImageDrawing { ImageSource = result, Rect = new Rect(box.Position, whole.Size / scaling) };
    }
}
