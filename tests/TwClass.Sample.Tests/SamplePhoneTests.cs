using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TwClass.Sample.Docs;

namespace TwClass.Sample.Tests;

/// <summary>
/// Opens every page as on a phone with a high-density screen and fails when a reader could not see all of an example.
/// </summary>
/// <remarks>
/// This looks at the layout and not at the picture. It does not notice a color that is wrong, an effect nobody can see
/// or a box without a label.
/// </remarks>
public class SamplePhoneTests
{
    private const double PhoneWidth = 390;
    private const double PhoneHeight = 844;

    /// <summary>
    /// Device pixels per unit, as on most current phones.
    /// </summary>
    private const double PhoneScaling = 3;

    /// <summary>
    /// How far something may stick out, to absorb rounding to device pixels.
    /// </summary>
    private const double Tolerance = 1;

    /// <summary>
    /// Pages about text that does not fit, which is cut off on purpose.
    /// </summary>
    private static readonly string[] PagesWithCutText = ["text-overflow", "text-wrap", "white-space", "word-break", "overflow-wrap", "line-clamp"];

    [Theory]
    [MemberData(nameof(SamplePageTests.Pages), MemberType = typeof(SamplePageTests))]
    public void Examples_Are_Shown_In_Full(string section, string page)
    {
        var problems = new List<string>();

        SampleHeadless.Run(() =>
        {
            var shell = new SampleShell();
            var window = new Window { Width = PhoneWidth, Height = PhoneHeight, Content = shell };
            window.Show();

            try
            {
                window.SetRenderScaling(PhoneScaling);
                var view = shell.Navigate(section, page);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                var number = 0;

                foreach (var example in view.GetVisualDescendants().OfType<DocsExample>())
                {
                    number++;

                    if (example.Content is null)
                    {
                        continue;
                    }

                    var stage = example.GetVisualDescendants().OfType<ScrollViewer>().First();
                    problems.AddRange(FindProblems(stage, page).Distinct().Take(5).Select(problem => $"#{number}: {problem}"));
                }
            }
            finally
            {
                window.Close();
            }
        });

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static IEnumerable<string> FindProblems(ScrollViewer stage, string page)
    {
        if (stage.Extent.Width > stage.Viewport.Width + Tolerance)
        {
            yield return $"needs {stage.Extent.Width:0} units of width but a phone has {stage.Viewport.Width:0}";
        }

        var content = stage.GetVisualDescendants().OfType<StageFit>().First();

        foreach (var control in VisibleControls(content))
        {
            if (control is TextBlock { Text.Length: > 0 } text && !PagesWithCutText.Contains(page))
            {
                var needed = text.TextLayout.Width + text.Padding.Left + text.Padding.Right;

                if (text.Bounds.Width < needed - Tolerance)
                {
                    yield return $"\"{text.Text}\" is {needed:0} wide but has {text.Bounds.Width:0}";
                }
            }

            if (Tw.GetClass(control) is { Length: > 0 } classes && control is Border { Child: not null, Bounds.Width: < 1 })
            {
                yield return $"[{classes}] has no width";
            }

            var painted = PaintedArea(control, content);
            var visible = new Rect(content.Bounds.Size);

            if (painted.Width > 0 && painted.Height > 0 && !visible.Inflate(Tolerance).Contains(painted))
            {
                yield return $"{control.GetType().Name} [{Tw.GetClass(control)}] at {painted} is cut off by the preview of {visible.Size}";
            }
        }
    }

    // What is inside a control that clips or scrolls is hidden on purpose.
    private static IEnumerable<Control> VisibleControls(Visual parent)
    {
        foreach (var child in parent.GetVisualChildren().OfType<Control>().Where(static child => child.IsVisible))
        {
            yield return child;

            if (child is ScrollViewer or { ClipToBounds: true })
            {
                continue;
            }

            foreach (var inner in VisibleControls(child))
            {
                yield return inner;
            }
        }
    }

    // With the transforms of the control and the sharp shadows around it, which is how a ring is drawn.
    private static Rect PaintedArea(Control control, Visual content)
    {
        var area = new Rect(control.Bounds.Size);

        if (control is Border border)
        {
            for (var i = 0; i < border.BoxShadow.Count; i++)
            {
                if (border.BoxShadow[i] is not { IsInset: false, Blur: 0, Color.A: > 0 } ring)
                {
                    continue;
                }

                area = area.Union(new Rect(border.Bounds.Size).Inflate(ring.Spread).Translate(new Vector(ring.OffsetX, ring.OffsetY)));
            }
        }

        var corners = new[] { area.TopLeft, area.TopRight, area.BottomRight, area.BottomLeft }
            .Select(corner => control.TranslatePoint(corner, content) ?? default)
            .ToArray();
        return new Rect(
            new Point(corners.Min(static corner => corner.X), corners.Min(static corner => corner.Y)),
            new Point(corners.Max(static corner => corner.X), corners.Max(static corner => corner.Y)));
    }
}
