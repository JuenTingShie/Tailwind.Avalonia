using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.PlatformTests.Backgrounds;

public class TwBackgroundImageTests
{
    private const string Pattern = "avares://TailwindCSS.Avalonia.PlatformTests/Assets/pattern.png";

    private static ImageBrush BrushOf(Border border) => Assert.IsType<ImageBrush>(border.Background);

    [Fact]
    public void SetClass_Url_Repeats_The_Image_At_Its_Natural_Size()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, $"bg-[url({Pattern})]");

            var brush = Assert.IsType<DrawingBrush>(border.Background);
            var image = Assert.IsType<ImageDrawing>(brush.Drawing);
            // The headless bitmap decoder may report a stub size, so compare with what the image itself reports.
            var tile = new RelativeRect(new Rect(image.ImageSource!.Size), RelativeUnit.Absolute);
            Assert.Equal(TileMode.Tile, brush.TileMode);
            Assert.Equal(tile, brush.SourceRect);
            Assert.Equal(tile, brush.DestinationRect);
        });
    }

    [Theory]
    [InlineData("bg-cover", Stretch.UniformToFill)]
    [InlineData("bg-contain bg-no-repeat", Stretch.Uniform)]
    public void SetClass_Size_Keywords_Set_Stretch(string size, Stretch expected)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, $"bg-[url({Pattern})] {size}");

            Assert.Equal(expected, BrushOf(border).Stretch);
        });
    }

    [Fact]
    public void SetClass_NoRepeat_And_Position_Keywords()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, $"bg-[url({Pattern})] bg-contain bg-no-repeat bg-bottom-right");

            var brush = BrushOf(border);
            Assert.Equal(TileMode.None, brush.TileMode);
            Assert.Equal(AlignmentX.Right, brush.AlignmentX);
            Assert.Equal(AlignmentY.Bottom, brush.AlignmentY);
        });
    }

    [Fact]
    public void SetClass_Center_Sets_Both_Axes()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, $"bg-[url({Pattern})] bg-cover bg-center");

            var brush = BrushOf(border);
            Assert.Equal(AlignmentX.Center, brush.AlignmentX);
            Assert.Equal(AlignmentY.Center, brush.AlignmentY);
        });
    }

    [Fact]
    public void SetClass_Missing_Or_NonAvares_Url_Is_Ignored_And_Removal_Restores()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "bg-[url(https://example.com/x.png)]");
            Assert.Null(border.Background);

            Tw.SetClass(border, "bg-[url(avares://TailwindCSS.Avalonia.PlatformTests/Assets/missing.png)]");
            Assert.Null(border.Background);

            Tw.SetClass(border, $"bg-[url({Pattern})]");
            Assert.NotNull(border.Background);
            Tw.SetClass(border, "");
            Assert.Null(border.Background);
        });
    }
}
