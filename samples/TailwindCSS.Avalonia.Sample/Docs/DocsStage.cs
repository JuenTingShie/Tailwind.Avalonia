using System;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;

namespace TailwindCSS.Avalonia.Sample.Docs;

/// <summary>
/// One example on its own, without the page around it, on the same surface as in <see cref="DocsExample"/>. It is as
/// high as its content and tells the web page how high that is.
/// </summary>
internal sealed class DocsStage : UserControl
{
    private int _reportedHeight;

    /// <param name="page">
    /// The page the block comes from. The stage takes over its styles, so a page with styles can fill only one stage.
    /// </param>
    /// <param name="block">
    /// One of the <see cref="DocsBlocks.Live"/> blocks of the page.
    /// </param>
    public DocsStage(StyledElement page, Control block)
    {
        if (page.Styles.Count > 0)
        {
            var styles = page.Styles.ToArray();
            page.Styles.Clear();
            Styles.AddRange(styles);
        }

        Content = new Border
        {
            Classes = { "docs-stage" },
            Child = new ScrollViewer
            {
                AllowAutoHide = false,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = new StageFit
                {
                    Child = new ContentPresenter { Classes = { "docs-stageContent" }, Content = Detach(block) },
                },
            },
        };
    }

    /// <summary>
    /// The width of the stage when the view around it is wider, or 0 to be as wide as the view.
    /// </summary>
    public double StageWidth
    {
        get;
        set
        {
            field = value;
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// Called with the height of the example at first and whenever it changes.
    /// </summary>
    public Action<int>? HeightChanged
    {
        get;
        set
        {
            field = value;
            _reportedHeight = 0;
            InvalidateMeasure();
        }
    }

    protected override Type StyleKeyOverride => typeof(UserControl);

    protected override Size MeasureOverride(Size availableSize)
    {
        // A view in the browser is 1 pixel wide until the page has been laid out.
        if (availableSize.Width <= 1)
        {
            return default;
        }

        var size = base.MeasureOverride(new Size(WidthIn(availableSize), double.PositiveInfinity));
        var height = (int)Math.Ceiling(size.Height);

        if (height != _reportedHeight)
        {
            _reportedHeight = height;
            HeightChanged?.Invoke(height);
        }

        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        base.ArrangeOverride(new Size(WidthIn(finalSize), DesiredSize.Height));
        return finalSize;
    }

    private double WidthIn(Size size) => StageWidth > 0 ? Math.Min(StageWidth, size.Width) : size.Width;

    private static object? Detach(Control block)
    {
        switch (block)
        {
            case DocsExample example:
                var content = example.Content;
                example.Content = null;
                return content;
            case { Parent: Panel panel }:
                panel.Children.Remove(block);
                break;
            case { Parent: ContentControl owner }:
                owner.Content = null;
                break;
        }

        return block;
    }
}
