using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace TailwindCSS.Avalonia.RenderTests.Core;

/// <summary>
/// Checks that transforms, gradients, masks and shadows look the same in a right-to-left layout, as in CSS. Avalonia draws
/// such a layout mirrored.
/// </summary>
public class MirroringRenderTests
{
    private const FlowDirection Ltr = FlowDirection.LeftToRight;
    private const FlowDirection Rtl = FlowDirection.RightToLeft;

    private const int WindowWidth = 160;
    private const int WindowHeight = 100;

    /// <summary>
    /// Different pixels that are allowed, for edges that are not smoothed in exactly the same way.
    /// </summary>
    private const int Tolerance = 20;

    private const string Url = "avares://TailwindCSS.Avalonia.RenderTests/Assets/mask.png";
    private const string Small = "w-15 h-5 justify-self-center self-center bg-lime-500 ";
    private const string Colors = "from-red-500 to-blue-500 ";

    [Theory]
    [InlineData(Small + "translate-x-5")]
    [InlineData(Small + "-translate-1/2")]
    [InlineData(Small + "rotate-30")]
    [InlineData(Small + "rotate-z-30")]
    [InlineData(Small + "rotate-[1_1_0_60deg]")]
    [InlineData(Small + "skew-x-12")]
    [InlineData(Small + "skew-y-12")]
    [InlineData(Small + "translate-x-5 rotate-30 skew-x-12 scale-x-50")]
    [InlineData(Small + "origin-left scale-50")]
    [InlineData(Small + "origin-top-left rotate-12")]
    [InlineData(Small + "origin-[25%_50%] scale-50")]
    [InlineData(Small + "origin-[10px_5px] scale-50")]
    [InlineData(Small + "transform-[translateX(20px)_rotate(12deg)_skewX(20deg)]")]
    [InlineData(Small + "transform-[translateX(50%)]")]
    [InlineData(Small + "transform-[matrix(1,0.2,-0.4,1,10,0)]")]
    [InlineData(Small + "transform-[perspective(100px)_rotateY(45deg)]")]
    [InlineData(Small + "rotate-y-45", "perspective-dramatic")]
    [InlineData(Small + "rotate-x-45", "perspective-dramatic perspective-origin-left")]
    [InlineData(Small + "rotate-x-45", "perspective-dramatic perspective-origin-[10px_10px]")]
    [InlineData(Small + "origin-left rotate-y-45 translate-x-2", "perspective-dramatic perspective-origin-top-right")]
    public void Transform(string classes, string parentClasses = "") => AssertSameInEveryDirection(classes, parentClasses);

    [Theory]
    [InlineData("bg-linear-to-r " + Colors)]
    [InlineData("bg-linear-to-br " + Colors)]
    [InlineData("bg-linear-45 " + Colors)]
    [InlineData("bg-linear-[25deg,red,blue]")]
    [InlineData("bg-radial-[at_25%_50%] " + Colors)]
    [InlineData("bg-conic " + Colors)]
    [InlineData("bg-[linear-gradient(90deg,red,blue)]")]
    [InlineData("bg-linear-to-r bg-size-[40px_40px] bg-left bg-no-repeat " + Colors)]
    [InlineData("bg-linear-to-b bg-size-[40px_40px] bg-position-[right_10px_top] bg-no-repeat " + Colors)]
    [InlineData("bg-linear-to-r bg-origin-padding border-l-[30px] border-lime-500 " + Colors)]
    [InlineData("bg-linear-to-r bg-origin-content pl-10 border-r-[10px] border-lime-500 bg-no-repeat " + Colors)]
    [InlineData("bg-linear-to-r bg-clip-padding bg-size-[50px] border-l-[30px] border-lime-500/50 " + Colors)]
    [InlineData("bg-[url(" + Url + ")] bg-no-repeat bg-left")]
    [InlineData("bg-[url(" + Url + ")] bg-no-repeat bg-center")]
    [InlineData("bg-[url(" + Url + ")] bg-cover")]
    [InlineData("bg-[url(" + Url + ")]")]
    [InlineData("bg-[url(" + Url + ")] bg-repeat-space bg-position-[10px_5px]")]
    public void Background(string classes) => AssertSameInEveryDirection(classes);

    [Theory]
    [InlineData("mask-r-from-10%")]
    [InlineData("mask-l-from-10% mask-t-from-50%")]
    [InlineData("mask-linear-45 mask-linear-from-10%")]
    [InlineData("mask-radial-at-left mask-radial-from-10%")]
    [InlineData("mask-conic-from-10%")]
    [InlineData("mask-[linear-gradient(90deg,black,transparent)]")]
    [InlineData("mask-[linear-gradient(black,black)] mask-size-[40px_40px] mask-left mask-no-repeat")]
    [InlineData("mask-[url(" + Url + ")] mask-no-repeat mask-right")]
    public void Mask(string classes) => AssertSameInEveryDirection("bg-lime-500 " + classes);

    [Theory]
    [InlineData("shadow-[20px_0_0_red]")]
    [InlineData("inset-shadow-[4px_0_12px_red]")]
    [InlineData("inset-shadow-[4px_0_12px_red] shadow-[20px_0_0_blue]")]
    [InlineData("drop-shadow-[20px_0_0_red]")]
    [InlineData("drop-shadow-[-20px_5px_4px_red]")]
    public void Shadow(string classes) => AssertSameInEveryDirection(Small + classes);

    [Theory]
    [InlineData("object-contain object-left")]
    [InlineData("object-contain object-right")]
    [InlineData("object-none object-[right_10px_top_5px]")]
    [InlineData("object-cover object-left")]
    public void ObjectPosition(string classes) => AssertSameInEveryDirection(classes, create: CreateImage);

    // The text itself is not mirrored, so neither is what fills it.
    [Theory]
    [InlineData("bg-linear-to-r bg-clip-text text-transparent text-left " + Colors)]
    [InlineData("text-shadow-[10px_0_0_red] text-left")]
    [InlineData("bg-linear-to-r text-left " + Colors)]
    public void Text(string classes) => AssertSameInEveryDirection(
        classes,
        create: static () => new TextBlock { Text = "||||", FontSize = 40, Foreground = Brushes.Black });

    [Theory]
    [InlineData(null)]
    [InlineData(Ltr)]
    [InlineData(Rtl)]
    public void Stays_The_Same_When_The_Direction_Changes(FlowDirection? own) => RenderPlatformFixture.Run(() =>
    {
        const string Classes = Small + "translate-x-3 rotate-12 drop-shadow-[5px_0_0_red] mask-r-from-50% bg-linear-to-r " + Colors;
        var expected = Render(Classes, string.Empty, Ltr, Ltr, CreateBox);

        var box = CreateBox();
        Tw.SetClass(box, Classes);
        if (own is { } direction)
        {
            box.FlowDirection = direction;
        }

        var host = new Panel { Children = { box } };
        var window = new Window { Width = WindowWidth, Height = WindowHeight, Background = Brushes.White, Content = new Panel { Children = { host } } };
        window.Show();

        foreach (var parent in new[] { Ltr, Rtl, Ltr })
        {
            host.FlowDirection = parent;
            using var bitmap = window.CaptureRenderedFrame()!;
            AssertSame(expected, new RenderedFrame(bitmap), $"{parent}");
        }

        window.Close();
    });

    private static Control CreateBox() => new Border();

    private static Control CreateImage()
    {
        using var stream = AssetLoader.Open(new Uri(Url));
        return new Image { Source = new Bitmap(stream) };
    }

    private static void AssertSameInEveryDirection(string classes, string parentClasses = "", Func<Control>? create = null) =>
        RenderPlatformFixture.Run(() =>
        {
            create ??= CreateBox;
            var expected = Render(classes, parentClasses, Ltr, Ltr, create);

            // A picture that is its own mirror image would prove nothing.
            Assert.True(Differences(expected, expected, mirrorsSecond: true) > Tolerance * 2, "The picture is symmetric.");

            AssertSame(expected, Render(classes, parentClasses, Rtl, Rtl, create), "both right-to-left");
            AssertSame(expected, Render(classes, parentClasses, Ltr, Rtl, create), "element right-to-left");
            AssertSame(expected, Render(classes, parentClasses, Rtl, Ltr, create), "parent right-to-left");
        });

    private static RenderedFrame Render(
        string classes,
        string parentClasses,
        FlowDirection parent,
        FlowDirection own,
        Func<Control> create)
    {
        var element = create();
        element.FlowDirection = own;
        Tw.SetClass(element, classes);
        var host = new Panel { Children = { element }, FlowDirection = parent };
        Tw.SetClass(host, parentClasses);
        return RenderPlatformFixture.Render(new Panel { Children = { host } }, WindowWidth, WindowHeight);
    }

    private static void AssertSame(RenderedFrame expected, RenderedFrame actual, string direction)
    {
        var differences = Differences(expected, actual, mirrorsSecond: false);
        Assert.True(differences <= Tolerance, $"{differences} pixels differ: {direction}.");
    }

    private static int Differences(RenderedFrame first, RenderedFrame second, bool mirrorsSecond)
    {
        const int VisibleDifference = 32;
        var count = 0;

        for (var y = 0; y < WindowHeight; y++)
        {
            for (var x = 0; x < WindowWidth; x++)
            {
                var (a, b) = (first[x, y], second[mirrorsSecond ? WindowWidth - 1 - x : x, y]);
                var difference = Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);
                count += difference > VisibleDifference ? 1 : 0;
            }
        }

        return count;
    }
}
