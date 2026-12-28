using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// One image of background-image or mask-image: a picture or a gradient.
    /// </summary>
    private abstract record CssImage;

    private sealed record ImageUrl(string Url) : CssImage;

    private enum ImageFit
    {
        Auto,
        Cover,
        Contain,
    }

    /// <summary>
    /// The size of an image. A length replaces the <paramref name="Fit"/>, and the other side follows if it has none.
    /// </summary>
    private readonly record struct ImageSize(ImageFit Fit, CssLength? Width = null, CssLength? Height = null)
    {
        public bool IsKeyword => Width is null && Height is null;
    }

    private enum ImageRepeat
    {
        Repeat,
        None,

        /// <summary>
        /// The tiles are stretched or shrunk until a whole number of them fits.
        /// </summary>
        Round,

        /// <summary>
        /// The space that is left over goes between the tiles.
        /// </summary>
        Space,
    }

    /// <summary>
    /// The images of a background or mask with their placement. If there are more images than sizes or positions, those
    /// start over, as in CSS. The front image comes first.
    /// </summary>
    private readonly record struct ImageLayers(
        ValueList<CssImage> Images,
        ValueList<ImageSize> Sizes,
        ValueList<CssPosition> Positions,
        ImageRepeat RepeatX,
        ImageRepeat RepeatY)
    {
        public static ImageLayers Default { get; } = new(
            new ValueList<CssImage>(),
            new ValueList<ImageSize>(default(ImageSize)),
            new ValueList<CssPosition>(default(CssPosition)),
            ImageRepeat.Repeat,
            ImageRepeat.Repeat);

        public ImageSize SizeOf(int image) => Sizes[image % Sizes.Count];

        public CssPosition PositionOf(int image) => Positions[image % Positions.Count];
    }

    /// <summary>
    /// Parses the part of bg-[...] or mask-[...] after the first dash when it is a list of images.
    /// </summary>
    private static bool TryParseImages(string name, [NotNullWhen(true)] out ValueList<CssImage>? images) =>
        TryParseList(name, TryParseImage, out images);

    private static bool TryParseImage(string text, [NotNullWhen(true)] out CssImage? image)
    {
        image = null;

        if (TryStripPrefix(text, "url(", out var rest) && rest.EndsWith(')') && rest[..^1].Trim('\'', '"') is { Length: > 0 } url)
        {
            image = new ImageUrl(url);
        }
        else if (TryParseGradientFunction(text, out var gradient))
        {
            image = gradient;
        }

        return image is not null;
    }

    /// <summary>
    /// Applies the part of a class after "bg-" or "mask-" that says how large the images are and where they go.
    /// </summary>
    private static bool TryApplyImagePlacement(string name, ref ImageLayers layers)
    {
        ImageFit? fit = name switch
        {
            "auto" => ImageFit.Auto,
            "cover" => ImageFit.Cover,
            "contain" => ImageFit.Contain,
            _ => null,
        };

        if (fit is { } keyword)
        {
            layers = layers with { Sizes = new ValueList<ImageSize>(new ImageSize(keyword)) };
            return true;
        }

        (ImageRepeat X, ImageRepeat Y)? repeat = name switch
        {
            "repeat" => (ImageRepeat.Repeat, ImageRepeat.Repeat),
            "no-repeat" => (ImageRepeat.None, ImageRepeat.None),
            "repeat-x" => (ImageRepeat.Repeat, ImageRepeat.None),
            "repeat-y" => (ImageRepeat.None, ImageRepeat.Repeat),
            "repeat-round" => (ImageRepeat.Round, ImageRepeat.Round),
            "repeat-space" => (ImageRepeat.Space, ImageRepeat.Space),
            _ => null,
        };

        if (repeat is { } axes)
        {
            layers = layers with { RepeatX = axes.X, RepeatY = axes.Y };
            return true;
        }

        if (TryGetNamedPosition(name, out var named))
        {
            var position = new CssPosition(new CssLength(named.FractionX, 0), new CssLength(named.FractionY, 0));
            layers = layers with { Positions = new ValueList<CssPosition>(position) };
            return true;
        }

        if (TryStripPrefix(name, "position-", out var value) && TryParseList<CssPosition>(value, TryParseImagePosition, out var positions))
        {
            layers = layers with { Positions = positions };
            return true;
        }

        if (TryStripPrefix(name, "size-", out value) && TryParseList<ImageSize>(value, TryParseImageSize, out var sizes))
        {
            layers = layers with { Sizes = sizes };
            return true;
        }

        return false;
    }

    // The same nine positions as object-<position>.
    private static bool TryGetNamedPosition(string name, out ObjectPosition position) =>
        ObjectPositionPresets.TryGetValue("object-" + name, out position);

    private static bool TryParseImagePosition(string text, out CssPosition position)
    {
        var isValid = TryParsePositionPair(text, out var horizontal, out var vertical, allowsThreeValues: true);
        position = new CssPosition(
            new CssLength(horizontal.Fraction, horizontal.Pixels),
            new CssLength(vertical.Fraction, vertical.Pixels));
        return isValid;
    }

    private static bool TryParseImageSize(string text, out ImageSize size)
    {
        size = default;

        if (text is "cover" or "contain")
        {
            size = new ImageSize(text == "cover" ? ImageFit.Cover : ImageFit.Contain);
            return true;
        }

        var parts = text.Split('_', StringSplitOptions.RemoveEmptyEntries);
        CssLength? height = null;

        if (parts.Length is not (1 or 2) ||
            !TryParseSide(parts[0], out var width) ||
            (parts.Length == 2 && !TryParseSide(parts[1], out height)))
        {
            return false;
        }

        size = new ImageSize(ImageFit.Auto, width, height);
        return true;

        static bool TryParseSide(string part, out CssLength? side)
        {
            side = null;

            if (part == "auto")
            {
                return true;
            }

            var isValid = TryParseCssLength(part, out var length) && length is { Fraction: >= 0, Pixels: >= 0 };
            side = length;
            return isValid;
        }
    }

    /// <summary>
    /// Draws one image as often as its placement asks for. A gradient has no bitmap.
    /// </summary>
    /// <param name="image">The picture or gradient.</param>
    /// <param name="bitmap">The pixels of a picture.</param>
    /// <param name="layers">The placement of all images.</param>
    /// <param name="index">The place of this image in the list.</param>
    /// <param name="area">The box that sizes and positions refer to.</param>
    /// <param name="canvas">The box to fill with tiles, which can be another one.</param>
    private static Drawing? DrawImage(CssImage image, Bitmap? bitmap, ImageLayers layers, int index, Rect area, Rect canvas)
    {
        var tile = GetTileSize(layers.SizeOf(index), bitmap?.Size, area.Size);

        if (tile.Width <= 0 || tile.Height <= 0 || canvas.Width <= 0 || canvas.Height <= 0)
        {
            return null;
        }

        tile = new Size(
            layers.RepeatX == ImageRepeat.Round ? RoundToFit(tile.Width, area.Width) : tile.Width,
            layers.RepeatY == ImageRepeat.Round ? RoundToFit(tile.Height, area.Height) : tile.Height);

        // A percentage aligns the same point of the image and the element, as in CSS.
        var position = layers.PositionOf(index);
        var x = PlaceTiles(
            position.X.Resolve(area.Width - tile.Width), tile.Width, layers.RepeatX, area.X, area.Width, canvas.X, canvas.Right);
        var y = PlaceTiles(
            position.Y.Resolve(area.Height - tile.Height), tile.Height, layers.RepeatY, area.Y, area.Height, canvas.Y, canvas.Bottom);

        if (x.Length <= 0 || y.Length <= 0)
        {
            return null;
        }

        var content = image is CssGradient gradient
            ? new GeometryDrawing { Geometry = new RectangleGeometry(new Rect(tile)), Brush = BuildGradientBrush(gradient, tile) }
            : DrawBitmap(bitmap!, tile);

        // Avalonia lines tiles up with the origin of the drawing, so the drawing moves instead of the DestinationRect.
        return new DrawingGroup
        {
            Transform = new TranslateTransform(x.Start, y.Start),
            Children =
            {
                new GeometryDrawing
                {
                    Geometry = new RectangleGeometry(new Rect(0, 0, x.Length, y.Length)),
                    Brush = Tile(content, new Size(x.Step, y.Step)),
                },
            },
        };
    }

    private static Drawing DrawBitmap(Bitmap bitmap, Size size) =>
        new ImageDrawing { ImageSource = bitmap, Rect = new Rect(size) };

    /// <summary>
    /// Repeats a drawing in cells, which are larger than the drawing when there is space between them.
    /// </summary>
    /// <remarks>
    /// An ImageBrush would leave gaps: it draws a tile of 47.5 device pixels on 48, so the last one is half transparent.
    /// The tile of a DrawingBrush always ends at a whole device pixel.
    /// </remarks>
    private static DrawingBrush Tile(Drawing content, Size cell)
    {
        var box = new RelativeRect(new Rect(cell), RelativeUnit.Absolute);

        return new DrawingBrush(content)
        {
            Stretch = Stretch.Fill,
            TileMode = TileMode.Tile,
            SourceRect = box,
            DestinationRect = box,
        };
    }

    private static double RoundToFit(double tile, double area) =>
        area <= 0 ? tile : area / Math.Max(1, Math.Round(area / tile, MidpointRounding.AwayFromZero));

    /// <summary>
    /// Finds where the tiles along one axis start, how long they are together and how far it is from one to the next.
    /// </summary>
    private static (double Start, double Length, double Step) PlaceTiles(
        double offset,
        double tile,
        ImageRepeat repeat,
        double areaStart,
        double areaLength,
        double canvasStart,
        double canvasEnd)
    {
        var step = tile;

        if (repeat == ImageRepeat.Space)
        {
            var count = Math.Floor((areaLength / tile) + SizeTolerance);

            // The first and last tile touch the edges. A single one goes where the position says.
            if (count > 1)
            {
                step = tile + ((areaLength - (count * tile)) / (count - 1));
                offset = 0;
            }
            else
            {
                repeat = ImageRepeat.None;
            }
        }

        var start = areaStart + offset;

        if (repeat == ImageRepeat.None)
        {
            return (start, tile, tile);
        }

        start -= Math.Ceiling((start - canvasStart) / step) * step;
        return (start, canvasEnd - start, step);
    }

    /// <summary>
    /// Finds the size of one tile. A gradient has no size of its own and fills the box unless a length says otherwise.
    /// </summary>
    private static Size GetTileSize(ImageSize size, Size? natural, Size box)
    {
        if (!size.IsKeyword)
        {
            var width = size.Width?.Resolve(box.Width);
            var height = size.Height?.Resolve(box.Height);
            return new Size(
                width ?? (natural is { } picture ? height!.Value * picture.Width / picture.Height : box.Width),
                height ?? (natural is { } image ? width!.Value * image.Height / image.Width : box.Height));
        }

        if (natural is not { } own)
        {
            return box;
        }

        return size.Fit switch
        {
            ImageFit.Cover => own * Math.Max(box.Width / own.Width, box.Height / own.Height),
            ImageFit.Contain => own * Math.Min(box.Width / own.Width, box.Height / own.Height),
            _ => own,
        };
    }

    // Draws at the natural size from the top left corner and leaves out what is outside the box.
    private static DrawingBrush DrawInBox(Drawing drawing, Rect box) => new(drawing)
    {
        Stretch = Stretch.None,
        AlignmentX = AlignmentX.Left,
        AlignmentY = AlignmentY.Top,
        SourceRect = new RelativeRect(box, RelativeUnit.Absolute),
    };
}
