using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace TailwindCSS.Avalonia.RenderTests.Borders;

public class DivideAndScreenReaderRenderTests
{
    private const string White = "#ffffff";
    private const string Red = "#ff0000";

    private static StackPanel Row(string classes, FlowDirection direction)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, FlowDirection = direction };

        for (var i = 0; i < 3; i++)
        {
            row.Children.Add(new Border { Width = 40, Height = 40 });
        }

        Tw.SetClass(row, "divide-[#ff0000] " + classes);
        return row;
    }

    // Avalonia mirrors a right-to-left panel, so the first child is on the right and its end is its left side.
    [Theory]
    [InlineData(FlowDirection.LeftToRight, 38)]
    [InlineData(FlowDirection.RightToLeft, 81)]
    public void Divider_Is_At_The_Inline_End_Of_The_First_Child(FlowDirection direction, int x) => RenderPlatformFixture.Run(() =>
    {
        var frame = RenderPlatformFixture.Render(Row("divide-x-4", direction), 120, 40);

        ColorAssert.Near(Red, frame[x, 20]);
        ColorAssert.Near(White, frame[1, 20]);
        ColorAssert.Near(White, frame[118, 20]);
    });

    [Fact]
    public void SrOnly_Draws_Nothing_Even_When_Focused() => RenderPlatformFixture.Run(() =>
    {
        var button = new Button { Background = Brushes.Red, Content = "Skip to content" };
        Tw.SetClass(button, "sr-only shadow-lg ring-4 outline-4 outline-red-500 bg-red-500");
        var canvas = new Canvas { Children = { button } };
        Canvas.SetLeft(button, 20);
        Canvas.SetTop(button, 20);
        var window = new Window
        {
            Width = 60,
            Height = 60,
            Background = Brushes.White,
            Content = new VisualLayerManager { Child = canvas },
        };
        window.Show();
        Assert.True(button.Focus(NavigationMethod.Tab));

        using var bitmap = global::Avalonia.Headless.HeadlessWindowExtensions.CaptureRenderedFrame(window)!;
        var frame = new RenderedFrame(bitmap);

        for (var y = 0; y < 60; y++)
        {
            for (var x = 0; x < 60; x++)
            {
                ColorAssert.Near(White, frame[x, y], tolerance: 0);
            }
        }

        window.Close();
    });
}
