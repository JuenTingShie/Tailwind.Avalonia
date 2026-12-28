using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Effects;

/// <summary>
/// A red box over a white window: the green channel is 0 where the mask is opaque and 255 where it hides the box.
/// </summary>
public class MaskRenderTests
{
    private const int Width = 200;
    private const int Height = 100;
    private const int Tolerance = 4;

    /// <summary>
    /// A 20 x 20 image that is opaque in its left 10 columns and top 15 rows.
    /// </summary>
    private const string Image = "mask-[url(avares://TailwindCSS.Avalonia.RenderTests/Assets/mask.png)] ";

    private static RenderedFrame RenderMask(string classes)
    {
        var box = new Border { Background = Brushes.Red };
        Tw.SetClass(box, classes);
        return RenderPlatformFixture.Render(box, Width, Height);
    }

    private static void AssertAlpha(double expected, RenderedFrame frame, int x, int y)
    {
        var actual = 255 - frame[x, y].G;
        Assert.True(Math.Abs((expected * 255) - actual) <= Tolerance, $"Expected alpha {expected} at {x}, {y}, but it is {actual / 255d:0.###}.");
    }

    private static bool IsVisible(RenderedFrame frame, int x, int y) => frame[x, y].G < 128;

    private static int[] VisibleColumns(RenderedFrame frame, int y) =>
        Enumerable.Range(0, Width).Where(x => IsVisible(frame, x, y)).ToArray();

    private static int[] VisibleRows(RenderedFrame frame, int x) =>
        Enumerable.Range(0, Height).Where(y => IsVisible(frame, x, y)).ToArray();

    // The image is opaque, so the box is hidden only where two tiles do not meet.
    [Theory]
    [InlineData("mask-repeat")]
    [InlineData("mask-size-[60px_45px] mask-repeat-round")]
    public void Tiles_Have_No_Gaps_On_Any_Screen(string classes) => RenderPlatformFixture.Run(() =>
    {
        foreach (var scaling in new[] { 1, 1.25, 1.5, 1.75, 2, 2.5, 2.625, 3 })
        {
            var box = new Border { Background = Brushes.Red };
            Tw.SetClass(box, "mask-[url(avares://TailwindCSS.Avalonia.RenderTests/Assets/opaque.png)] " + classes);
            var frame = RenderPlatformFixture.Render(box, Width, Height, scaling);

            for (var y = 0; y < (int)(Height * scaling); y++)
            {
                for (var x = 0; x < (int)(Width * scaling); x++)
                {
                    AssertAlpha(1, frame, x, y);
                }
            }
        }
    });

    [Fact]
    public void Edge_Fades_Out_Towards_Its_Side() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask("mask-b-from-50%");

        AssertAlpha(1, frame, 100, 10);
        AssertAlpha(1, frame, 100, 48);
        AssertAlpha(0.5, frame, 100, 75);
        AssertAlpha(0, frame, 100, 99);
    });

    [Fact]
    public void Spacing_And_Pixel_Stops_Are_Lengths() => RenderPlatformFixture.Run(() =>
    {
        // 40px to 80px from the left.
        var frame = RenderMask("mask-r-from-10 mask-r-to-[80px]");

        AssertAlpha(1, frame, 38, 50);
        AssertAlpha(0.5, frame, 60, 50);
        AssertAlpha(0, frame, 82, 50);
    });

    [Fact]
    public void Both_Edges_Of_An_Axis_Fade() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask("mask-x-from-50%");

        AssertAlpha(0.5, frame, 50, 50);
        AssertAlpha(1, frame, 100, 50);
        AssertAlpha(0.5, frame, 150, 50);
    });

    [Fact]
    public void Several_Masks_Multiply() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask("mask-r-from-0% mask-b-from-0%");

        AssertAlpha(0.25, frame, 100, 50);
        AssertAlpha(0.75, frame, 50, 0);
        AssertAlpha(0.125, frame, 150, 50);
    });

    [Fact]
    public void Linear_Angle_Reaches_The_Corners() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask("mask-linear-45");

        AssertAlpha(1, frame, 0, 99);
        AssertAlpha(0.5, frame, 100, 50);
        AssertAlpha(0, frame, 199, 0);
        AssertAlpha((255 - frame[70, 20].G) / 255d, frame, 130, 80);
    });

    // The distance from the center at which the mask is half transparent: along the x axis and along the y axis.
    [Theory]
    [InlineData("mask-radial-closest-side", 50, 25d)]
    [InlineData("mask-radial-farthest-side", 50, 25d)]
    [InlineData("mask-radial-farthest-corner", 70.7, 35.4)]
    [InlineData("mask-radial-closest-corner", 70.7, 35.4)]
    [InlineData("mask-circle mask-radial-closest-side", 25, 25d)]
    [InlineData("mask-circle mask-radial-farthest-side", 50, null)]
    [InlineData("mask-circle mask-radial-farthest-corner", 55.9, null)]
    [InlineData("mask-circle mask-radial-closest-corner", 55.9, null)]
    [InlineData("mask-circle mask-radial-[40px]", 20, 20d)]
    [InlineData("mask-radial-[60px_40px]", 30, 20d)]
    [InlineData("mask-radial-[50%_90%]", 50, 45d)]
    public void Radial_Size(string classes, double x, double? y) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask(classes + " mask-radial-from-0%");

        AssertAlpha(0.5, frame, (int)Math.Round(100 + x), 50);

        if (y is { } distance)
        {
            AssertAlpha(0.5, frame, 100, (int)Math.Round(50 + distance));
        }
    });

    [Fact]
    public void Radial_Size_Follows_The_Position() => RenderPlatformFixture.Run(() =>
    {
        var closest = RenderMask("mask-radial-closest-side mask-radial-from-100% mask-radial-at-[30%_30%]");
        var farthest = RenderMask("mask-radial-farthest-side mask-radial-from-100% mask-radial-at-[30%_30%]");

        // 60px to the left and 140px to the right of the center.
        AssertAlpha(1, closest, 117, 30);
        AssertAlpha(0, closest, 123, 30);
        AssertAlpha(1, farthest, 196, 30);
        AssertAlpha(1, farthest, 60, 97);
    });

    [Fact]
    public void Conic_Hides_The_Last_Quarter() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask("mask-conic-from-75% mask-conic-to-75%");

        AssertAlpha(1, frame, 150, 20);
        AssertAlpha(1, frame, 150, 80);
        AssertAlpha(1, frame, 50, 80);
        AssertAlpha(0, frame, 50, 20);
    });

    [Fact]
    public void Conic_Combined_With_An_Edge_Keeps_Its_Angles() => RenderPlatformFixture.Run(() =>
    {
        // The quarter ends at 45 degrees, which passes through (120, 30) in a box that is not a square.
        var frame = RenderMask("mask-conic-45 mask-conic-from-50% mask-conic-to-50% mask-b-from-100%");

        AssertAlpha(1, frame, 125, 30);
        AssertAlpha(0, frame, 115, 30);
    });

    [Fact]
    public void Image_Repeats_From_The_Top_Left_By_Default() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask(Image);

        Assert.Equal(Enumerable.Range(0, Width).Where(static x => x % 20 < 10), VisibleColumns(frame, 5));
        Assert.Equal(Enumerable.Range(0, Height).Where(static y => y % 20 < 15), VisibleRows(frame, 5));
    });

    [Theory]
    [InlineData("mask-top-left", 0, 0)]
    [InlineData("mask-top", 90, 0)]
    [InlineData("mask-top-right", 180, 0)]
    [InlineData("mask-left", 0, 40)]
    [InlineData("mask-center", 90, 40)]
    [InlineData("mask-right", 180, 40)]
    [InlineData("mask-bottom-left", 0, 80)]
    [InlineData("mask-bottom", 90, 80)]
    [InlineData("mask-bottom-right", 180, 80)]
    [InlineData("mask-position-[30px_10px]", 30, 10)]
    [InlineData("mask-position-[25%_75%]", 45, 60)]
    [InlineData("mask-position-[center_10px]", 90, 10)]
    public void Image_Position(string position, int x, int y) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask(Image + "mask-no-repeat " + position);

        Assert.Equal(Enumerable.Range(x, 10), VisibleColumns(frame, y + 5));
        Assert.Equal(Enumerable.Range(y, 15), VisibleRows(frame, x + 5));
    });

    // The width and height of the opaque part, which is 1/2 by 3/4 of the image.
    [Theory]
    [InlineData("mask-auto", 10, 15)]
    [InlineData("mask-contain", 50, 75)]
    [InlineData("mask-cover", 100, 100)]
    [InlineData("mask-size-[40px]", 20, 30)]
    [InlineData("mask-size-[80px_40px]", 40, 30)]
    [InlineData("mask-size-[auto_40px]", 20, 30)]
    [InlineData("mask-size-[50%_40%]", 50, 30)]
    public void Image_Size(string size, int width, int height) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask(Image + "mask-no-repeat " + size);

        Assert.InRange(VisibleColumns(frame, 2).Length, width - 2, width + 2);
        Assert.InRange(VisibleRows(frame, 2).Length, height - 2, height + 2);
    });

    [Fact]
    public void Image_Repeats_Along_One_Axis() => RenderPlatformFixture.Run(() =>
    {
        var alongX = RenderMask(Image + "mask-repeat-x mask-center");
        var alongY = RenderMask(Image + "mask-repeat-y mask-center");

        // One tile starts at 90, 40.
        Assert.Equal(Enumerable.Range(0, Width).Where(static x => (x + 10) % 20 < 10), VisibleColumns(alongX, 45));
        Assert.Equal(Enumerable.Range(40, 15), VisibleRows(alongX, 95));
        Assert.Equal(Enumerable.Range(90, 10), VisibleColumns(alongY, 45));
        Assert.Equal(Enumerable.Range(0, Height).Where(static y => y % 20 < 15), VisibleRows(alongY, 95));
    });

    [Theory]
    [InlineData("mask-linear-[90deg,black_50%,transparent_50%]")]
    [InlineData("mask-linear-[to_right,black_100px,transparent_100px]")]
    [InlineData("mask-[linear-gradient(90deg,black_50%,transparent_50%)]")]
    [InlineData("mask-linear-45 mask-linear-[90deg,black_50%,transparent_50%]")]
    [InlineData("mask-[linear-gradient(black,black)] mask-size-[50%_100%] mask-no-repeat")]
    // The images of one class add up, and mask-intersect changes that.
    [InlineData("mask-[linear-gradient(black,black),linear-gradient(black,black)] mask-size-[20%_100%,50%_100%] mask-no-repeat")]
    [InlineData("mask-[linear-gradient(90deg,black_50%,transparent_50%),linear-gradient(black,black)] mask-intersect")]
    public void Left_Half_Is_Visible(string classes) => RenderPlatformFixture.Run(() =>
    {
        Assert.Equal(Enumerable.Range(0, 100), VisibleColumns(RenderMask(classes), 50));
    });

    [Fact]
    public void Gradients_In_Brackets_Fade() => RenderPlatformFixture.Run(() =>
    {
        AssertAlpha(0.5, RenderMask("mask-linear-[90deg,black,transparent]"), 100, 50);
        AssertAlpha(0.5, RenderMask("mask-radial-[circle_40px,black,transparent]"), 120, 50);
        AssertAlpha(0.5, RenderMask("mask-conic-[black,transparent]"), 100, 75);
    });

    // Tailwind has a layer for every gradient, and those that no class sets show everything.
    [Fact]
    public void Added_Gradients_Only_Hide_What_No_Layer_Shows() => RenderPlatformFixture.Run(() =>
    {
        const string Quarter = "mask-r-from-50% mask-r-to-50% ";

        AssertAlpha(0, RenderMask(Quarter), 150, 50);
        AssertAlpha(1, RenderMask(Quarter + "mask-add"), 150, 50);
        AssertAlpha(0, RenderMask(Quarter + "mask-add mask-intersect"), 150, 50);

        var all = RenderMask(
            "mask-add mask-linear-90 mask-linear-from-50% mask-linear-to-50% mask-conic-from-50% mask-conic-to-50% " +
            "mask-circle mask-radial-[10px] mask-radial-at-[20px_20px] mask-radial-from-100%");

        AssertAlpha(1, all, 50, 80);
        AssertAlpha(1, all, 150, 80);
    });

    [Fact]
    public void Added_Gradients_Hide_What_All_Of_Them_Hide() => RenderPlatformFixture.Run(() =>
    {
        // Left half, right half and a dot in the middle of the left one.
        var frame = RenderMask(
            "mask-add mask-linear-90 mask-linear-from-25% mask-linear-to-25% mask-conic-from-50% mask-conic-to-50% " +
            "mask-circle mask-radial-[10px] mask-radial-at-[75px_50px] mask-radial-from-100%");

        AssertAlpha(1, frame, 25, 50);
        AssertAlpha(1, frame, 150, 50);
        AssertAlpha(1, frame, 75, 50);
        AssertAlpha(0, frame, 60, 20);
        AssertAlpha(0, frame, 90, 80);
    });

    // The dot is in front of the left half. The numbers are the alpha inside the dot, left of the middle and right of it.
    [Theory]
    [InlineData("mask-subtract", 0, 1, 0)]
    [InlineData("mask-exclude", 0, 1, 1)]
    [InlineData("mask-intersect", 1, 0, 0)]
    [InlineData("mask-add", 1, 1, 1)]
    public void Images_In_Brackets_Combine(string classes, double both, double dotOnly, double halfOnly) => RenderPlatformFixture.Run(() =>
    {
        const string Images =
            "mask-[radial-gradient(circle_at_100px_50px,black_20px,transparent_20px),linear-gradient(90deg,black_50%,transparent_50%)] ";

        foreach (var scaling in new[] { 1, 3 })
        {
            var box = new Border { Background = Brushes.Red };
            Tw.SetClass(box, Images + classes);
            var frame = RenderPlatformFixture.Render(box, Width, Height, scaling);

            AssertAlpha(both, frame, 90 * scaling, 50 * scaling);
            AssertAlpha(dotOnly, frame, 110 * scaling, 50 * scaling);
            AssertAlpha(halfOnly, frame, 20 * scaling, 50 * scaling);
            AssertAlpha(0, frame, 180 * scaling, 50 * scaling);
        }
    });

    [Fact]
    public void Gradients_Without_A_Class_Count_As_Opaque() => RenderPlatformFixture.Run(() =>
    {
        // Left, right, bottom and top edge, then radial and conic, with the first in front. Alone, every one is taken away
        // from the opaque one behind it, and the two edges are the fourth and third from the back.
        var right = RenderMask("mask-subtract mask-r-from-50% mask-r-to-50%");
        AssertAlpha(0, right, 50, 50);
        AssertAlpha(1, right, 150, 50);

        var dot = RenderMask("mask-subtract mask-linear-90 mask-linear-from-50% mask-linear-to-50% mask-circle mask-radial-[20px] mask-radial-from-100%");
        AssertAlpha(1, dot, 50, 50);
        AssertAlpha(1, dot, 95, 50);
        AssertAlpha(0, dot, 105, 50);
    });

    [Fact]
    public void Image_Repeats_With_Space_Or_Rounded() => RenderPlatformFixture.Run(() =>
    {
        // Three tiles of 60 fit into 200 with 10 between them, or are stretched to 66.7.
        var spaced = RenderMask(Image + "mask-size-[60px_40px] mask-repeat-space");
        var rounded = RenderMask(Image + "mask-size-[60px_40px] mask-repeat-round");

        Assert.Equal(Enumerable.Range(0, Width).Where(static x => x % 70 < 30), VisibleColumns(spaced, 5));
        AssertAlpha(0, rounded, 64, 5);
        AssertAlpha(1, rounded, 69, 5);
        AssertAlpha(0, rounded, 198, 5);
    });

    [Fact]
    public void Missing_Image_Leaves_The_Element_Visible() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask("mask-[url(avares://TailwindCSS.Avalonia.RenderTests/Assets/missing.png)]");

        AssertAlpha(1, frame, 100, 50);
    });

    [Theory]
    [InlineData("mask-r-from-[50px] mask-r-to-[50px]")]
    [InlineData(Image + "mask-size-[100px] mask-no-repeat")]
    public void Lengths_Stay_The_Same_When_The_Element_Is_Resized(string classes) => RenderPlatformFixture.Run(() =>
    {
        var box = new Border { Background = Brushes.Red, HorizontalAlignment = HorizontalAlignment.Left, Width = 60 };
        Tw.SetClass(box, classes);
        var window = new Window { Width = Width, Height = Height, Background = Brushes.White, Content = box };
        window.Show();

        try
        {
            window.CaptureRenderedFrame()?.Dispose();
            box.Width = 200;
            using var bitmap = window.CaptureRenderedFrame();
            var frame = new RenderedFrame(bitmap!);

            AssertAlpha(1, frame, 46, 10);
            AssertAlpha(0, frame, 54, 10);
        }
        finally
        {
            window.Close();
        }
    });

    private static RenderedFrame RenderInset(string classes)
    {
        var box = new Border { Background = Brushes.Red, BorderBrush = Brushes.Red };
        Tw.SetClass(box, "border-10 p-5 " + classes);
        return RenderPlatformFixture.Render(box, Width, Height);
    }

    [Theory]
    [InlineData("mask-clip-border", 0)]
    [InlineData("mask-clip-padding", 10)]
    [InlineData("mask-clip-content", 30)]
    [InlineData("mask-clip-content mask-clip-padding", 10)]
    [InlineData("mask-clip-content mask-origin-content", 30)]
    public void Clip_Hides_What_Is_Outside_The_Box(string clip, int inset) => RenderPlatformFixture.Run(() =>
    {
        foreach (var mask in new[] { "mask-[linear-gradient(black,black)] ", "mask-t-from-100% ", "mask-r-from-100% mask-radial-from-100% mask-radial-[400px_400px] " })
        {
            var frame = RenderInset(mask + clip);

            Assert.True(VisibleColumns(frame, 50).SequenceEqual(Enumerable.Range(inset, Width - (2 * inset))), mask + string.Join(",", VisibleColumns(frame, 50)));
            Assert.Equal(Enumerable.Range(inset, Height - (2 * inset)), VisibleRows(frame, 100));
        }
    });

    [Theory]
    [InlineData("mask-origin-border", 0)]
    [InlineData("mask-origin-padding", 10)]
    [InlineData("mask-origin-content", 30)]
    public void Origin_Places_The_Image(string origin, int inset) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderInset(Image + "mask-no-repeat " + origin);

        Assert.Equal(Enumerable.Range(inset, 10), VisibleColumns(frame, inset + 5));
        Assert.Equal(Enumerable.Range(inset, 15), VisibleRows(frame, inset + 5));
    });

    [Fact]
    public void Origin_Shortens_A_Gradient() => RenderPlatformFixture.Run(() =>
    {
        // The gradient goes from 30 to 170, and starts again outside.
        var frame = RenderInset("mask-r-from-0% mask-origin-content");

        AssertAlpha(1, frame, 30, 50);
        AssertAlpha(0.5, frame, 100, 50);
        AssertAlpha(0, frame, 169, 50);
        AssertAlpha(1, frame, 170, 50);

        AssertAlpha(0, RenderInset("mask-r-from-0% mask-origin-content mask-no-repeat"), 175, 50);
    });

    [Fact]
    public void Clip_Follows_The_Padding() => RenderPlatformFixture.Run(() =>
    {
        const string Classes = "mask-[linear-gradient(black,black)] mask-clip-content";

        Assert.Equal(20, FirstColumnAfter(static box => box.Padding = new global::Avalonia.Thickness(20)));
        Assert.Equal(40, FirstColumnAfter(static box => Tw.SetClass(box, Classes + " p-10")));

        static int FirstColumnAfter(Action<Border> change)
        {
            var box = new Border { Background = Brushes.Red };
            Tw.SetClass(box, Classes);
            return VisibleColumns(RenderPlatformFixture.Render(box, Width, Height, change: () => change(box)), 50)[0];
        }
    });

    [Fact]
    public void Size_Applies_To_Gradient_Classes() => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderMask("mask-r-from-50% mask-r-to-50% mask-size-[40px]");

        Assert.Equal(Enumerable.Range(0, Width).Where(static x => x % 40 < 20), VisibleColumns(frame, 50));
    });

    [Fact]
    public void Mask_That_Has_No_Room_Before_Layout_Is_There_Afterwards() => RenderPlatformFixture.Run(() =>
    {
        const string Classes = "p-4 mask-l-from-50% mask-clip-content";
        var box = new Border { Background = Brushes.Red };
        Tw.SetClass(box, "p-4");
        Tw.SetClass(box, Classes);

        var (frame, fresh) = (RenderPlatformFixture.Render(box, Width, Height), RenderMask(Classes));

        for (var x = 0; x < Width; x += 5)
        {
            Assert.Equal(fresh[x, 50], frame[x, 50]);
        }

        Assert.False(IsVisible(frame, 5, 50));
    });

    [Fact]
    public void Mask_Comes_Back_When_The_Element_Grows_Again() => RenderPlatformFixture.Run(() =>
    {
        var box = new Border { Background = Brushes.Red, Width = 20 };
        Tw.SetClass(box, "p-4 mask-l-from-50% mask-clip-content");
        var frame = RenderPlatformFixture.Render(new Panel { Children = { box } }, Width, Height, change: () => box.Width = Width);

        Assert.False(IsVisible(frame, 5, 50));
        Assert.True(IsVisible(frame, 180, 50));
    });

    // Avalonia lays a mask over everything that the element draws. In CSS it is on the box of the element, and hides the rest.
    [Theory]
    [InlineData("mask-l-from-50%")]
    [InlineData("mask-b-from-50%")]
    [InlineData("mask-radial-from-50%")]
    [InlineData("mask-conic-90 mask-conic-from-25%")]
    [InlineData("mask-l-from-50% mask-b-from-50%")]
    [InlineData("p-4 mask-l-from-50% mask-clip-content")]
    [InlineData("mask-subtract mask-l-from-50% mask-linear-90 mask-radial-from-50%")]
    [InlineData(Image + "mask-no-repeat")]
    public void Shadow_And_Overflow_Do_Not_Move_The_Mask(string classes) => RenderPlatformFixture.Run(() =>
    {
        foreach (var scaling in new[] { 1, 1.5, 3 })
        {
            foreach (var direction in new[] { FlowDirection.LeftToRight, FlowDirection.RightToLeft })
            {
                var plain = Render(classes, isOverflowing: false);

                foreach (var other in new[] { Render(classes + " shadow-lg", isOverflowing: false), Render(classes + " shadow-lg", isOverflowing: true) })
                {
                    for (var y = 0; y < (int)(Height * scaling); y += 3)
                    {
                        for (var x = 0; x < (int)(Width * scaling); x += 3)
                        {
                            var (expected, actual) = (plain[x, y].G, other[x, y].G);
                            Assert.True(Math.Abs(expected - actual) <= Tolerance, $"{direction} at {scaling}: {actual} instead of {expected} at {x}, {y}.");
                        }
                    }
                }

                RenderedFrame Render(string all, bool isOverflowing)
                {
                    var box = new Border { Background = Brushes.Red, Width = 120, Height = 60 };

                    if (isOverflowing)
                    {
                        box.Child = new Border { Background = Brushes.Red, Margin = new Thickness(-30, 10, 40, 10) };
                    }

                    Tw.SetClass(box, all);
                    return RenderPlatformFixture.Render(new Panel { Children = { box }, FlowDirection = direction }, Width, Height, scaling);
                }
            }
        }
    });

    [Theory]
    [InlineData("p-4 mask-radial-from-30% mask-clip-content", "mask-r-from-50%")]
    [InlineData("p-4 border-4 mask-l-from-50% mask-clip-content", "mask-b-from-20%")]
    [InlineData("p-4 mask-l-from-50% mask-clip-content", "mask-r-from-50% mask-clip-padding border-4")]
    [InlineData("p-4 mask-l-from-50% mask-clip-content", "")]
    public void Another_Mask_Replaces_One_That_Followed_The_Padding(string before, string after) => RenderPlatformFixture.Run(() =>
    {
        var box = new Border { Background = Brushes.Red };
        Tw.SetClass(box, before);
        var frame = RenderPlatformFixture.Render(box, Width, Height, change: () => Tw.SetClass(box, after));
        var fresh = RenderMask(after);

        for (var y = 0; y < Height; y += 5)
        {
            for (var x = 0; x < Width; x += 5)
            {
                Assert.Equal(fresh[x, y], frame[x, y]);
            }
        }
    });
}
