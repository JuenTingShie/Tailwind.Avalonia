using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Backgrounds;

public class BackgroundBlendRenderTests
{
    private const string Orange = "bg-[linear-gradient(#ff8040,#ff8040)] ";

    private static Border CreateBox(string classes)
    {
        var box = new Border();
        Tw.SetClass(box, classes);
        return box;
    }

    // The colors are those that Chrome shows.
    [Theory]
    [InlineData("bg-blend-normal", "#ff8040")]
    [InlineData("bg-blend-multiply", "#404030")]
    [InlineData("bg-blend-screen", "#ffc0d0")]
    [InlineData("bg-blend-darken", "#408040")]
    [InlineData("bg-blend-lighten", "#ff80c0")]
    [InlineData("bg-blend-difference", "#bf0080")]
    [InlineData("bg-blend-multiply bg-blend-normal", "#ff8040")]
    [InlineData("bg-blend-plus-lighter", "#ff8040")]
    public void Image_Is_Mixed_With_The_Color(string classes, string expected) => RenderPlatformFixture.Run(() =>
    {
        foreach (var scaling in new[] { 1, 1.5, 3 })
        {
            var frame = RenderPlatformFixture.Render(CreateBox(Orange + "bg-[#4080c0] " + classes), 40, 40, scaling);
            var last = (int)(40 * scaling) - 2;

            ColorAssert.Near(expected, frame[2, 2], tolerance: 2);
            ColorAssert.Near(expected, frame[last, last], tolerance: 2);
        }
    });

    [Fact]
    public void Images_Are_Mixed_With_Each_Other_But_Not_With_What_Is_Behind_The_Element() => RenderPlatformFixture.Run(() =>
    {
        var box = CreateBox("bg-blend-multiply bg-[linear-gradient(#ffff00,#ffff00),linear-gradient(#00ffff,#00ffff)]");
        var parent = new Border { Background = Brushes.Red, Child = box };

        ColorAssert.Near("#00ff00", RenderPlatformFixture.Render(parent, 40, 40)[20, 20]);
    });

    [Fact]
    public void Background_Fits_A_New_Size() => RenderPlatformFixture.Run(() =>
    {
        var box = CreateBox(Orange + "bg-[#4080c0] bg-blend-multiply size-4");
        var frame = RenderPlatformFixture.Render(box, 40, 40, change: () => Tw.SetClass(box, Orange + "bg-[#4080c0] bg-blend-multiply size-10"));

        ColorAssert.Near("#404030", frame[1, 1]);
        ColorAssert.Near("#404030", frame[38, 38]);
    });
}
