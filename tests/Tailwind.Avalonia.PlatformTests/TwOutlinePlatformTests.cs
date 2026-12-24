using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace Tailwind.Avalonia.PlatformTests;

/// <summary>
/// Outlines of elements that leave their window and come back.
/// </summary>
public class TwOutlinePlatformTests
{
    private static Border Outlined()
    {
        var border = new Border { Width = 40, Height = 20 };
        Tw.SetClass(border, "outline-2 outline-red-500");
        return border;
    }

    private static void ShowPanel(Action<StackPanel> test) => HeadlessPlatformFixture.Run(() =>
    {
        // The template of the window has the layer that outlines are drawn in.
        if (!Application.Current!.Styles.OfType<FluentTheme>().Any())
        {
            Application.Current.Styles.Add(new FluentTheme());
        }

        var panel = new StackPanel();
        var window = new Window { Width = 400, Height = 300, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            test(panel);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void Removed_Element_Is_Not_Kept_Alive() => ShowPanel(panel =>
    {
        var reference = AddAndRemove(panel);

        for (var i = 0; i < 5 && reference.IsAlive; i++)
        {
            // The renderer holds on to a removed element until it has drawn the next frame.
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        Assert.False(reference.IsAlive);
        GC.KeepAlive(panel);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference AddAndRemove(StackPanel panel)
        {
            var child = Outlined();
            panel.Children.Add(child);
            Dispatcher.UIThread.RunJobs();
            Assert.Single(AdornerLayer.GetAdornerLayer(panel)!.Children);
            panel.Children.Remove(child);
            return new WeakReference(child);
        }
    });

    [Fact]
    public void Outline_Shows_Again_After_The_Element_Is_Added_Back() => ShowPanel(panel =>
    {
        var layer = AdornerLayer.GetAdornerLayer(panel)!;
        var child = Outlined();
        panel.Children.Add(child);
        var adorner = Assert.Single(layer.Children);

        panel.Children.Remove(child);
        Assert.Empty(layer.Children);

        panel.Children.Add(child);
        Assert.Same(adorner, Assert.Single(layer.Children));
        Assert.Same(panel, AdornerLayer.GetAdornedElement(adorner));
    });
}
