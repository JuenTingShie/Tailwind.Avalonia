using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Backgrounds;

/// <summary>
/// The size, position and repetition of background images on an element of 200 by 100 in a white window.
/// </summary>
public class BackgroundImageRenderTests
{
    private const int Width = 200;
    private const int Height = 100;

    /// <summary>
    /// How much of a color may show through, to absorb rounding.
    /// </summary>
    private const int Tolerance = 6;

    /// <summary>
    /// A 20 x 20 image that is opaque in its left 10 columns and top 15 rows.
    /// </summary>
    private const string Url = "url(avares://TailwindCSS.Avalonia.RenderTests/Assets/mask.png)";

    private const string Image = "bg-[" + Url + "] ";

    private static RenderedFrame Render(string classes)
    {
        var box = new Border();
        Tw.SetClass(box, classes);
        return RenderPlatformFixture.Render(box, Width, Height);
    }

    private static bool IsPainted(RenderedFrame frame, int x, int y) => frame[x, y].G < 128;

    private static int[] PaintedColumns(RenderedFrame frame, int y) =>
        Enumerable.Range(0, Width).Where(x => IsPainted(frame, x, y)).ToArray();

    private static int[] PaintedRows(RenderedFrame frame, int x) =>
        Enumerable.Range(0, Height).Where(y => IsPainted(frame, x, y)).ToArray();

    [Theory]
    [InlineData("bg-top-left", 0, 0)]
    [InlineData("bg-bottom-right", 180, 80)]
    [InlineData("bg-position-[30px_10px]", 30, 10)]
    [InlineData("bg-position-[25%_75%]", 45, 60)]
    [InlineData("bg-position-[center_10px]", 90, 10)]
    [InlineData("bg-position-[center_top_1rem]", 90, 16)]
    [InlineData("bg-position-[right_10px_bottom_20px]", 170, 60)]
    [InlineData("bg-position-[bottom_20px_right_10px]", 170, 60)]
    [InlineData("bg-position-[right_10%_top]", 162, 0)]
    [InlineData("bg-center bg-position-[30px]", 30, 40)]
    [InlineData("bg-position-[30px] bg-center", 90, 40)]
    public void Position(string position, int x, int y) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(Image + "bg-no-repeat " + position);

        Assert.Equal(Enumerable.Range(x, 10), PaintedColumns(frame, y + 5));
        Assert.Equal(Enumerable.Range(y, 15), PaintedRows(frame, x + 5));
    });

    // The width and height of the opaque part, which is 1/2 by 3/4 of the image.
    [Theory]
    [InlineData("bg-auto", 10, 15)]
    [InlineData("bg-contain", 50, 75)]
    [InlineData("bg-cover", 100, 100)]
    [InlineData("bg-size-[40px]", 20, 30)]
    [InlineData("bg-size-[80px_40px]", 40, 30)]
    [InlineData("bg-size-[auto_40px]", 20, 30)]
    [InlineData("bg-size-[50%_40%]", 50, 30)]
    [InlineData("bg-size-[50%_40%] bg-auto", 10, 15)]
    public void Size(string size, int width, int height) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(Image + "bg-no-repeat " + size);

        Assert.InRange(PaintedColumns(frame, 2).Length, width - 2, width + 2);
        Assert.InRange(PaintedRows(frame, 2).Length, height - 2, height + 2);
    });

    // Tiles of 60 by 40. The last class decides, and the position moves the pattern as a whole.
    [Theory]
    [InlineData("bg-repeat", 0, 60, 4, 0, 40, 3)]
    [InlineData("bg-repeat bg-position-[10px_10px]", 10, 60, 4, 10, 40, 3)]
    [InlineData("bg-repeat-x", 0, 60, 4, 0, 0, 1)]
    [InlineData("bg-repeat-y", 0, 0, 1, 0, 40, 3)]
    // Three tiles of 60 fit into 200 with 10 between them, and two of 40 into 100 with 20.
    [InlineData("bg-repeat-space bg-center", 0, 70, 3, 0, 60, 2)]
    public void Repeat(string repeat, int x, int stepX, int countX, int y, int stepY, int countY) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(Image + "bg-size-[60px_40px] " + repeat);
        var columns = Starts(PaintedColumns(frame, y + 5));
        var rows = Starts(PaintedRows(frame, x + 5));

        Assert.Equal(Enumerable.Range(0, countX).Select(i => x + (i * stepX)), columns);
        Assert.Equal(Enumerable.Range(0, countY).Select(i => y + (i * stepY)), rows);

        static IEnumerable<int> Starts(int[] painted) => painted.Where(place => !painted.Contains(place - 1));
    });

    [Fact]
    public void Round_Stretches_The_Tiles_To_Fit() => RenderPlatformFixture.Run(() =>
    {
        // 200 / 60 is 3.3 tiles, so three of 66.7. 100 / 45 is 2.2, so two of 50.
        var frame = Render(Image + "bg-size-[60px_45px] bg-repeat-round");

        Assert.True(IsPainted(frame, 30, 5));
        Assert.False(IsPainted(frame, 36, 5));
        Assert.False(IsPainted(frame, 64, 5));
        Assert.True(IsPainted(frame, 69, 5));
        Assert.True(IsPainted(frame, 136, 5));
        Assert.False(IsPainted(frame, 198, 5));
        Assert.True(IsPainted(frame, 5, 35));
        Assert.False(IsPainted(frame, 5, 40));
        Assert.True(IsPainted(frame, 5, 53));
    });

    // The image is opaque, so red from behind it only shows where two tiles do not meet.
    [Theory]
    [InlineData("bg-repeat")]
    [InlineData("bg-repeat bg-center")]
    [InlineData("bg-size-[47.6px_18.5px]")]
    [InlineData("bg-size-[60px_45px] bg-repeat-round")]
    public void Tiles_Have_No_Gaps_On_Any_Screen(string classes) => RenderPlatformFixture.Run(() =>
    {
        foreach (var scaling in new[] { 1, 1.25, 1.5, 1.75, 2, 2.5, 2.625, 3 })
        {
            var box = new Border();
            Tw.SetClass(box, "bg-[url(avares://TailwindCSS.Avalonia.RenderTests/Assets/opaque.png)] " + classes);
            var frame = RenderPlatformFixture.Render(new Border { Background = Brushes.Red, Child = box }, Width, Height, scaling);

            for (var y = 0; y < (int)(Height * scaling); y++)
            {
                for (var x = 0; x < (int)(Width * scaling); x++)
                {
                    Assert.True(frame[x, y].R <= Tolerance, $"The background shows at {x}, {y} with a scaling of {scaling}: {frame[x, y]}.");
                }
            }
        }
    });

    [Fact]
    public void Space_Uses_The_Position_When_Only_One_Tile_Fits() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(Image + "bg-size-[120px_60px] bg-repeat-space bg-center");

        Assert.Equal((40, 60), (PaintedColumns(frame, 25)[0], PaintedColumns(frame, 25).Length));
        Assert.Equal((20, 45), (PaintedRows(frame, 45)[0], PaintedRows(frame, 45).Length));
    });

    // The opaque part is 10 of the 20 columns and 15 of the 20 rows. Positions are in device pixels.
    [Theory]
    [InlineData("bg-repeat", 1, 0, 0)]
    [InlineData("bg-repeat", 1.5, 0, 0)]
    [InlineData("bg-repeat", 2, 0, 0)]
    [InlineData("bg-repeat", 3, 0, 0)]
    [InlineData("bg-no-repeat", 1.5, 0, 0)]
    [InlineData("bg-no-repeat", 3, 0, 0)]
    [InlineData("bg-no-repeat bg-center", 3, 90, 40)]
    [InlineData("bg-no-repeat bg-bottom-right", 2, 180, 80)]
    public void Natural_Size_Is_In_Units_On_A_High_Density_Screen(string classes, double scaling, int left, int top) =>
        RenderPlatformFixture.Run(() =>
        {
            var box = new Border();
            Tw.SetClass(box, Image + classes);
            var frame = RenderPlatformFixture.Render(box, Width, Height, scaling);
            var isRepeated = classes == "bg-repeat";

            // The middle of a 5 x 5 block, which is opaque or transparent as a whole.
            for (var y = 2.5; y < Height; y += 5)
            {
                for (var x = 2.5; x < Width; x += 5)
                {
                    var isInTile = isRepeated || (x > left && x < left + 20 && y > top && y < top + 20);
                    var isOpaque = isInTile && (x - left) % 20 < 10 && (y - top) % 20 < 15;

                    Assert.True(isOpaque == IsPainted(frame, (int)(x * scaling), (int)(y * scaling)), $"Wrong at {x}, {y}.");
                }
            }
        });

    [Fact]
    public void Tiles_Are_Counted_From_The_Position() => RenderPlatformFixture.Run(() =>
    {
        // One of the tiles is in the middle, at 90, 40.
        var frame = Render(Image + "bg-center");

        Assert.Equal(Enumerable.Range(0, Width).Where(static x => (x + 10) % 20 < 10), PaintedColumns(frame, 45));
    });

    [Fact]
    public void Contained_Image_Repeats_Unless_A_Class_Says_Not_To() => RenderPlatformFixture.Run(() =>
    {
        Assert.True(IsPainted(Render(Image + "bg-contain"), 120, 20));
        Assert.False(IsPainted(Render(Image + "bg-contain bg-no-repeat"), 120, 20));
    });

    [Fact]
    public void Several_Images_Have_Their_Own_Size_And_Position() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render($"bg-[{Url},{Url}] bg-no-repeat bg-position-[0px_0px,100px_50px] bg-size-[20px,40px]");

        Assert.Equal(Enumerable.Range(0, 10), PaintedColumns(frame, 5));
        Assert.InRange(PaintedColumns(frame, 60).Length, 19, 21);
        Assert.Equal(100, PaintedColumns(frame, 60)[0]);
    });

    [Fact]
    public void Gradient_Can_Be_A_Pattern() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("bg-[linear-gradient(90deg,black_5px,transparent_5px)] bg-size-[20px_20px]");

        Assert.Equal(Enumerable.Range(0, Width).Where(static x => x % 20 < 5), PaintedColumns(frame, 50));
    });

    [Fact]
    public void Size_Applies_To_A_Gradient_From_Classes() => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("bg-linear-to-r from-[#ff0000] from-50% to-[#0000ff] to-50% bg-size-[50%_50%] bg-no-repeat bg-bottom-right");

        ColorAssert.Near("white", frame[50, 75]);
        ColorAssert.Near("white", frame[150, 25]);
        ColorAssert.Near("red", frame[125, 75]);
        ColorAssert.Near("blue", frame[175, 75]);
    });

    // The border is 20 wide and see-through, and the padding is 10.
    [Theory]
    [InlineData("bg-origin-border", 0)]
    [InlineData("bg-origin-padding", 20)]
    [InlineData("bg-origin-content", 30)]
    [InlineData("bg-origin-content bg-origin-border", 0)]
    [InlineData("bg-clip-padding bg-origin-content", 30)]
    [InlineData("bg-clip-padding bg-origin-padding", 20)]
    public void Origin_Is_Where_The_Image_Starts(string origin, int start) => RenderPlatformFixture.Run(() =>
    {
        var clip = origin.Contains("bg-clip") ? "" : "bg-clip-border ";
        var frame = Render(Image + clip + "bg-no-repeat border-20 border-transparent p-2.5 " + origin);

        Assert.Equal(Enumerable.Range(start, 10), PaintedColumns(frame, start + 5));
        Assert.Equal(Enumerable.Range(start, 15), PaintedRows(frame, start + 5));
    });

    [Fact]
    public void Origin_Sets_The_Box_That_A_Gradient_Fills() => RenderPlatformFixture.Run(() =>
    {
        // The box starts at 20 and is 160 wide. The gradient repeats on both sides of it.
        var frame = Render("bg-[linear-gradient(90deg,red_50%,blue_50%)] border-20 border-transparent bg-clip-border bg-origin-padding");

        ColorAssert.Near("blue", frame[10, 50]);
        ColorAssert.Near("red", frame[25, 50]);
        ColorAssert.Near("red", frame[95, 50]);
        ColorAssert.Near("blue", frame[105, 50]);
        ColorAssert.Near("red", frame[190, 50]);
    });

    [Fact]
    public void Image_And_Gradient_Replace_Each_Other() => RenderPlatformFixture.Run(() =>
    {
        const string Gradient = "bg-linear-to-r from-[#ff0000] to-[#ff0000] ";

        ColorAssert.Near("red", Render(Image + Gradient)[15, 5]);
        ColorAssert.Near("white", Render(Gradient + Image)[15, 5]);
        ColorAssert.Near("white", Render(Image + "bg-none")[5, 5]);
    });

    [Fact]
    public void Missing_Image_Leaves_What_The_Other_Classes_Set() => RenderPlatformFixture.Run(() =>
    {
        const string Missing = " bg-[url(avares://TailwindCSS.Avalonia.RenderTests/Assets/missing.png)] bg-size-[20px] ";

        ColorAssert.Near("red", Render("bg-[#ff0000]" + Missing)[5, 5]);
        ColorAssert.Near("red", Render("bg-linear-to-r from-[#ff0000] to-[#ff0000]" + Missing)[5, 5]);
    });

    [Theory]
    [InlineData("bg-size-[50%_100%] bg-no-repeat")]
    [InlineData("bg-size-[60px_100px] bg-no-repeat bg-right")]
    public void Follows_The_Size_Of_The_Element(string classes) => RenderPlatformFixture.Run(() =>
    {
        var box = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 60 };
        Tw.SetClass(box, Image + classes);
        var window = new Window { Width = Width, Height = Height, Background = Brushes.White, Content = box };
        window.Show();

        try
        {
            window.CaptureRenderedFrame()?.Dispose();
            box.Width = 200;
            using var bitmap = window.CaptureRenderedFrame();
            var painted = PaintedColumns(new RenderedFrame(bitmap!), 5);

            Assert.Equal(classes.Contains('%') ? 0 : 140, painted[0]);
            Assert.InRange(painted.Length, classes.Contains('%') ? 49 : 29, classes.Contains('%') ? 51 : 31);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void Origin_Follows_The_Border_Width() => RenderPlatformFixture.Run(() =>
    {
        var box = new Border { BorderThickness = new(10), BorderBrush = Brushes.Transparent };
        Tw.SetClass(box, Image + "bg-no-repeat bg-clip-border bg-origin-padding");
        var window = new Window { Width = Width, Height = Height, Background = Brushes.White, Content = box };
        window.Show();

        try
        {
            window.CaptureRenderedFrame()?.Dispose();
            box.BorderThickness = new(30);
            using var bitmap = window.CaptureRenderedFrame();

            Assert.Equal(Enumerable.Range(30, 10), PaintedColumns(new RenderedFrame(bitmap!), 35));
        }
        finally
        {
            window.Close();
        }
    });

    [Theory]
    [InlineData("bg-size-[-10px]")]
    [InlineData("bg-size-[1px_2px_3px]")]
    [InlineData("bg-size-40")]
    [InlineData("bg-position-[top_bottom]")]
    [InlineData("bg-position-[left_10px_right_20px]")]
    [InlineData("bg-position-[center_10px_top_20px]")]
    [InlineData("bg-position-40")]
    public void Invalid_Value_Is_Ignored(string value) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render(Image + "bg-no-repeat " + value);

        Assert.Equal(Enumerable.Range(0, 10), PaintedColumns(frame, 5));
    });

    // The image is opaque in the left 10 columns of each 20, and the color fills the rest.
    [Theory]
    [InlineData("bg-repeat")]
    [InlineData("bg-no-repeat")]
    [InlineData("bg-contain bg-no-repeat")]
    [InlineData("bg-cover")]
    public void Color_Is_Behind_The_Image(string classes) => RenderPlatformFixture.Run(() =>
    {
        var plain = Render(Image + classes);
        var frame = Render("bg-[#0000ff] " + Image + classes);

        for (var x = 1; x < Width; x += 3)
        {
            // Where the edge of the image is blurred, the colors mix.
            if (plain[x, 2].G is < 10 or > 245)
            {
                Assert.Equal(!IsPainted(plain, x, 2), frame[x, 2] is { R: < 10, G: < 10, B: > 245 });
            }
        }
    });

    [Theory]
    [InlineData("bg-linear-to-r from-[#ff0000] to-transparent")]
    [InlineData("bg-linear-[90deg,#ff0000,transparent]")]
    [InlineData("bg-[linear-gradient(90deg,#ff0000,transparent)]")]
    [InlineData("bg-[linear-gradient(90deg,#ff0000,transparent)] bg-origin-border")]
    public void Color_Is_Behind_A_Translucent_Gradient(string gradient) => RenderPlatformFixture.Run(() =>
    {
        var frame = Render("bg-[#0000ff] " + gradient);

        Assert.InRange(frame[1, 50].R, 245, 255);
        Assert.InRange(frame[100, 50].R, 120, 136);
        Assert.InRange(frame[100, 50].B, 120, 136);
        Assert.InRange(frame[198, 50].B, 245, 255);
        Assert.InRange(frame[198, 50].G, 0, 2);
    });

    // Such a brush spans each line of text, as without the color. Any other spans the whole element.
    [Fact]
    public void Gradient_On_A_Color_Stays_A_Gradient_Brush() => RenderPlatformFixture.Run(() =>
    {
        var text = new TextBlock();
        Tw.SetClass(text, "bg-red-500 bg-linear-to-r from-sky-500 to-transparent bg-clip-text text-transparent");
        Assert.IsType<LinearGradientBrush>(text.Foreground);
    });
}
