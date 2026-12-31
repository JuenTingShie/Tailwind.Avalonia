using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace TwClass.RenderTests.Effects;

/// <summary>
/// Pictures of 20 x 20 with one color on the left and one on the right.
/// </summary>
public class ImageFilterRenderTests
{
    private const uint Blue = 0xff4080c0;

    private static WriteableBitmap Picture(uint left, uint right)
    {
        var bitmap = new WriteableBitmap(new PixelSize(20, 20), new Vector(96, 96), PixelFormats.Bgra8888, AlphaFormat.Premul);
        Fill(bitmap, left, right);
        return bitmap;
    }

    private static void Fill(WriteableBitmap bitmap, uint left, uint right)
    {
        using var buffer = bitmap.Lock();

        for (var i = 0; i < 400; i++)
        {
            Marshal.WriteInt32(buffer.Address + (i / 20 * buffer.RowBytes) + (i % 20 * 4), (int)(i % 20 < 10 ? left : right));
        }
    }

    private static Image CreateImage(string classes, IImage? source = null)
    {
        var image = new Image { Source = source ?? Picture(Blue, Blue), Width = 20, Height = 20 };
        Tw.SetClass(image, classes);
        return image;
    }

    private static Color ColorOf(Image image, int x = 4) => RenderPlatformFixture.Render(new Border { Child = image }, 20, 20)[x, 4];

    // The colors are those that Chrome shows.
    [Theory]
    [InlineData("brightness-50", "#204060")]
    [InlineData("brightness-[1.25]", "#50a0f0")]
    [InlineData("contrast-50", "#6080a0")]
    [InlineData("grayscale", "#777777")]
    [InlineData("grayscale-[50%]", "#5b7b9b")]
    [InlineData("grayscale-300", "#777777")]
    [InlineData("hue-rotate-180", "#ae6e2e")]
    [InlineData("-hue-rotate-180", "#ae6e2e")]
    [InlineData("hue-rotate-[0.5turn]", "#ae6e2e")]
    [InlineData("invert", "#bf7f3f")]
    [InlineData("invert-50", "#808080")]
    [InlineData("saturate-0", "#777777")]
    [InlineData("sepia", "#a08e6f")]
    public void Filter_Changes_The_Colors(string classes, string expected) =>
        RenderPlatformFixture.Run(() => ColorAssert.Near(expected, ColorOf(CreateImage(classes)), tolerance: 1));

    // 200% of the blue is #80ffff, because every function cuts off what is too bright.
    [Theory]
    [InlineData("brightness-200 invert")]
    [InlineData("invert brightness-200")]
    public void Order_Of_The_Classes_Does_Not_Matter(string classes) =>
        RenderPlatformFixture.Run(() => ColorAssert.Near("#7f0000", ColorOf(CreateImage(classes)), tolerance: 1));

    [Theory]
    [InlineData("grayscale grayscale-0")]
    [InlineData("filter-none grayscale sepia")]
    [InlineData("hue-rotate-180 hue-rotate-[0]")]
    [InlineData("brightness-100")]
    [InlineData("brightness-12.5")]
    [InlineData("brightness-[-1]")]
    [InlineData("-sepia-50")]
    public void Class_Without_An_Effect_Leaves_The_Picture_Alone(string classes) =>
        RenderPlatformFixture.Run(() => ColorAssert.Near("#4080c0", ColorOf(CreateImage(classes)), tolerance: 1));

    [Fact]
    public void Half_Transparent_Picture_Stays_Half_Transparent() => RenderPlatformFixture.Run(() =>
    {
        // Half black, which becomes half white.
        var image = CreateImage("invert", Picture(0x80000000, 0x80000000));
        var box = new Border { Child = image, Background = Brushes.Black };

        ColorAssert.Near("#808080", RenderPlatformFixture.Render(box, 20, 20)[4, 4], tolerance: 1);
    });

    [Fact]
    public void Values_Of_The_Application_Stay_The_Same() => RenderPlatformFixture.Run(() =>
    {
        var source = Picture(Blue, Blue);
        var image = new Image { Source = source, Width = 20, Height = 20, BlendMode = BitmapBlendingMode.Multiply };
        Tw.SetClass(image, "invert");

        Assert.Same(source, image.Source);
        Assert.Equal(BitmapBlendingMode.Multiply, image.GetBaseValue(Image.BlendModeProperty).Value);

        // The filtered picture is the one that is multiplied with what is behind it.
        var box = new Border { Child = image, Background = Brushes.Red };
        ColorAssert.Near("#bf0000", RenderPlatformFixture.Render(box, 20, 20)[4, 4], tolerance: 1);

        Tw.SetClass(image, null);
        box.Child = null;

        Assert.Equal(BitmapBlendingMode.Multiply, image.BlendMode);
        Assert.Empty(image.GetVisualChildren());
        ColorAssert.Near("#4080c0", ColorOf(image), tolerance: 1);
    });

    [Fact]
    public void Picture_And_Class_Can_Change_Later() => RenderPlatformFixture.Run(() =>
    {
        var image = CreateImage("grayscale");
        var box = new Border { Child = image };

        ColorAssert.Near("#00ffff", RenderPlatformFixture.Render(box, 20, 20, change: () =>
        {
            image.Source = Picture(0xffff0000, 0xffff0000);
            Tw.SetClass(image, "invert");
        })[4, 4]);
    });

    [Fact]
    public void Only_The_Picture_Can_Change_Later() => RenderPlatformFixture.Run(() =>
    {
        var image = CreateImage("invert");
        var square = new GeometryDrawing { Geometry = new RectangleGeometry(new Rect(0, 0, 20, 20)), Brush = Brushes.Red };

        ColorAssert.Near("#00ffff", ColorAfter(image, () => image.Source = Picture(0xffff0000, 0xffff0000)));
        ((Border)image.Parent!).Child = null;
        ColorAssert.Near("#ff0000", ColorAfter(image, () => image.Source = new DrawingImage(square)));
        ((Border)image.Parent!).Child = null;
        ColorAssert.Near("#bf7f3f", ColorAfter(image, () => image.Source = Picture(Blue, Blue)), tolerance: 1);
    });

    // With both, the picture would be too dark.
    [Fact]
    public void Original_Is_Hidden_Again_When_The_Filter_Comes_Back() => RenderPlatformFixture.Run(() =>
    {
        var image = CreateImage("invert", Picture(0x80000000, 0x80000000));

        ColorAssert.Near("#ffffff", ColorAfter(image, () =>
        {
            Tw.SetClass(image, "invert-0");
            Tw.SetClass(image, "invert");
        }), tolerance: 1);
    });

    [Fact]
    public void Part_Of_A_Bitmap_Is_Filtered() => RenderPlatformFixture.Run(() =>
    {
        var part = new CroppedBitmap(Picture(Blue, 0xffff0000), new PixelRect(10, 0, 10, 10));
        ColorAssert.Near("#00ffff", ColorOf(CreateImage("invert", part)));

        var box = new Border { Child = CreateImage("invert", part) };
        ColorAssert.Near("#bf7f3f", RenderPlatformFixture.Render(box, 20, 20, change: () => part.SourceRect = new PixelRect(0, 0, 10, 10))[4, 4]);
    });

    [Fact]
    public void Picture_Keeps_Its_Place() => RenderPlatformFixture.Run(() =>
    {
        // The box is half as wide as the picture, so object-right shows the right half of it, on the right.
        var right = CreateImage("invert object-cover object-right", Picture(Blue, 0xffff0000));
        right.Width = 10;
        ColorAssert.Near("#00ffff", RenderPlatformFixture.Render(new Border { Child = right }, 20, 20)[12, 10]);

        var arabic = CreateImage("invert", Picture(Blue, 0xffff0000));
        var box = new Border { Child = arabic, FlowDirection = FlowDirection.RightToLeft };
        var frame = RenderPlatformFixture.Render(box, 20, 20);
        ColorAssert.Near("#bf7f3f", frame[4, 4]);
        ColorAssert.Near("#00ffff", frame[15, 4]);
    });

    [Fact]
    public void Vector_Picture_Is_Drawn_Without_The_Filter() => RenderPlatformFixture.Run(() =>
    {
        var square = new GeometryDrawing { Geometry = new RectangleGeometry(new Rect(0, 0, 20, 20)), Brush = Brushes.Red };

        ColorAssert.Near("#ff0000", ColorOf(CreateImage("grayscale", new DrawingImage(square))));
    });

    [Fact]
    public void Filtered_Image_Still_Gets_The_Pointer() => RenderPlatformFixture.Run(() =>
    {
        var image = CreateImage("grayscale");
        var window = new Window { Width = 20, Height = 20, Content = image };
        window.Show();

        try
        {
            window.CaptureRenderedFrame()?.Dispose();
            Assert.Same(image, window.InputHitTest(new Point(4, 4)));
        }
        finally
        {
            window.Close();
        }
    });

    [Theory]
    [InlineData("grayscale mix-blend-multiply", "grayscale")]
    [InlineData("grayscale mix-blend-multiply", "")]
    [InlineData("grayscale mix-blend-multiply", "invert object-cover")]
    [InlineData("grayscale mix-blend-multiply object-fill", "")]
    [InlineData("grayscale mix-blend-multiply", "grayscale sm:mix-blend-screen")]
    public void Blend_Mode_Goes_With_Its_Class(string before, string after) => RenderPlatformFixture.Run(() =>
    {
        var image = CreateImage(before);
        var expected = CreateImage(after);
        var box = new Border { Child = image, Background = Brushes.Red };
        var frame = RenderPlatformFixture.Render(box, 20, 20, change: () => Tw.SetClass(image, after));

        Assert.Equal(expected.GetBaseValue(Image.BlendModeProperty), image.GetBaseValue(Image.BlendModeProperty));
        Assert.Equal(RenderPlatformFixture.Render(new Border { Child = expected, Background = Brushes.Red }, 20, 20)[4, 4], frame[4, 4]);

        box.Child = null;
        Tw.SetClass(image, "");
        Assert.Equal(BitmapBlendingMode.Unspecified, image.BlendMode);
    });

    /// <summary>
    /// The color after a frame, a change and enough frames to notice it.
    /// </summary>
    private static Color ColorAfter(Image image, Action change)
    {
        var window = new Window { Width = 20, Height = 20, Background = Brushes.White, Content = new Border { Child = image } };
        window.Show();

        try
        {
            window.CaptureRenderedFrame()?.Dispose();
            change();

            for (var i = 0; i < 3; i++)
            {
                window.CaptureRenderedFrame()?.Dispose();
                Dispatcher.UIThread.RunJobs();
            }

            using var bitmap = window.CaptureRenderedFrame()!;
            return new RenderedFrame(bitmap)[4, 4];
        }
        finally
        {
            window.Close();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Picture_That_Is_Written_Again_Is_Filtered_Again(bool isPart) => RenderPlatformFixture.Run(() =>
    {
        var bitmap = Picture(Blue, Blue);
        var image = CreateImage("invert", isPart ? new CroppedBitmap(bitmap, new PixelRect(0, 0, 10, 10)) : bitmap);

        ColorAssert.Near("#00ffff", ColorAfter(image, () =>
        {
            Fill(bitmap, 0xffff0000, 0xffff0000);
            image.InvalidateVisual();
        }));
    });

    [Fact]
    public void Picture_That_Is_Drawn_Again_Is_Filtered_Again() => RenderPlatformFixture.Run(() =>
    {
        var target = new RenderTargetBitmap(new PixelSize(20, 20));
        Draw(Brushes.Blue);
        var image = CreateImage("invert", target);

        ColorAssert.Near("#00ffff", ColorAfter(image, () =>
        {
            Draw(Brushes.Red);
            image.InvalidateVisual();
        }));

        void Draw(IBrush brush)
        {
            using var context = target.CreateDrawingContext();
            context.FillRectangle(brush, new Rect(0, 0, 20, 20));
        }
    });

    [Fact]
    public void Picture_That_The_Application_Disposed_Keeps_Its_Last_Look() => RenderPlatformFixture.Run(() =>
    {
        var bitmap = Picture(Blue, Blue);

        // A frame that draws the same place again asks whether the bitmap has changed.
        var image = CreateImage("invert", bitmap);
        ColorAssert.Near("#bf7f3f", ColorAfter(image, () =>
        {
            bitmap.Dispose();
            ((Border)image.Parent!).Opacity = 0.99;
        }));
    });

    [Fact]
    public void Picture_That_Was_Written_Out_Of_Sight_Is_Filtered_Again() => RenderPlatformFixture.Run(() =>
    {
        var bitmap = Picture(Blue, Blue);
        ColorAssert.Near("#bf7f3f", ColorOf(CreateImage("invert", bitmap)), tolerance: 1);

        Fill(bitmap, 0xffff0000, 0xffff0000);
        ColorAssert.Near("#00ffff", ColorOf(CreateImage("invert", bitmap)));
    });

    // Nothing public tells whether the application has written to a bitmap, so the library reads a counter inside Avalonia.
    // When this fails after an upgrade of Avalonia, the counter is gone or counts something else.
    [Fact]
    public void Avalonia_Still_Counts_What_Is_Written_To_A_Bitmap() => RenderPlatformFixture.Run(() =>
    {
        var versionOf = typeof(Tw)
            .GetNestedType("BitmapMembers", BindingFlags.NonPublic)!
            .GetMethod("VersionOf")!
            .CreateDelegate<Func<Bitmap, int>>();

        var written = Picture(Blue, Blue);
        var before = versionOf(written);
        Fill(written, 0xffff0000, 0xffff0000);
        Assert.True(versionOf(written) > before, "Writing to a WriteableBitmap is not counted.");

        // One more or none for reading, which the library takes into account.
        before = versionOf(written);
        using (var copy = new WriteableBitmap(written.PixelSize, written.Dpi, PixelFormats.Bgra8888, AlphaFormat.Premul))
        using (var buffer = copy.Lock())
        {
            written.CopyPixels(buffer);
        }

        Assert.InRange(versionOf(written) - before, 0, 1);

        var drawn = new RenderTargetBitmap(new PixelSize(20, 20));
        before = versionOf(drawn);

        using (var context = drawn.CreateDrawingContext())
        {
            context.FillRectangle(Brushes.Red, new Rect(0, 0, 20, 20));
        }

        Assert.True(versionOf(drawn) > before, "Drawing into a RenderTargetBitmap is not counted.");

        // Otherwise the picture would be filtered again for every frame.
        foreach (var bitmap in new Bitmap[] { written, drawn })
        {
            before = versionOf(bitmap);
            ColorOf(CreateImage("", bitmap));
            Assert.Equal(before, versionOf(bitmap));
        }
    });

    // All pixels were compared each time that something moved on top of the picture.
    [Fact]
    public void Picture_That_Can_Change_Costs_Nothing_While_It_Stays_The_Same() => RenderPlatformFixture.Run(() =>
    {
        var image = CreateImage("invert", new WriteableBitmap(new PixelSize(4000, 3000), new Vector(96, 96), PixelFormats.Bgra8888, AlphaFormat.Premul));
        var moving = new Border { Width = 5, Height = 5, Background = Brushes.Red };
        var window = new Window { Width = 20, Height = 20, Content = new Panel { Children = { image, moving } } };
        window.Show();

        try
        {
            window.CaptureRenderedFrame()?.Dispose();
            var watch = System.Diagnostics.Stopwatch.StartNew();

            for (var i = 0; i < 20; i++)
            {
                moving.InvalidateVisual();
                window.CaptureRenderedFrame()?.Dispose();
            }

            Assert.True(watch.ElapsedMilliseconds < 150, $"20 frames took {watch.ElapsedMilliseconds} ms.");
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void Each_Filter_Of_A_Shared_Bitmap_Is_Kept() => RenderPlatformFixture.Run(() =>
    {
        // Large enough for filtering it to take much longer than drawing it.
        var bitmap = new WriteableBitmap(new PixelSize(2000, 2000), new Vector(96, 96), PixelFormats.Bgra8888, AlphaFormat.Premul);
        using var stream = new MemoryStream();
        bitmap.Save(stream, PngBitmapEncoderOptions.Default);
        stream.Position = 0;
        var photo = new Bitmap(stream);
        var images = new[] { "invert", "sepia", "grayscale" }.Select(filter => CreateImage(filter, photo)).ToArray();
        var panel = new StackPanel();
        panel.Children.AddRange(images);
        var window = new Window { Width = 20, Height = 60, Content = panel };
        window.Show();

        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            window.CaptureRenderedFrame()?.Dispose();
            var first = watch.Elapsed;
            watch.Restart();
            Tw.SetClass(images[0], "invert object-fill");
            window.CaptureRenderedFrame()?.Dispose();
            Tw.SetClass(images[1], "sepia object-fill");
            window.CaptureRenderedFrame()?.Dispose();
            Assert.True(watch.Elapsed < first / 4, $"It took {watch.ElapsedMilliseconds} ms, and {first.TotalMilliseconds} ms at first.");
        }
        finally
        {
            window.Close();
        }
    });
}
