using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Tailwind.Avalonia.Sample.Docs;

/// <summary>
/// A preview element with the classes it demonstrates written above it. The caption wraps instead of making the
/// item wider, so neighbours stay evenly spaced and nothing is cut off on a phone.
/// </summary>
public class DocsCaptioned : Panel
{
    /// <summary>
    /// The width a caption may take above content that is narrower than this.
    /// </summary>
    private const double MinCaptionWidth = 176;

    private const double Spacing = 12;

    public static readonly StyledProperty<string?> CaptionProperty =
        AvaloniaProperty.Register<DocsCaptioned, string?>(nameof(Caption));

    private readonly TextBlock _caption = new()
    {
        Classes = { "docs-caption" },
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Bottom,
    };

    /// <summary>
    /// The width the caption was measured at; arranging it wider would unwrap its lines and leave a gap.
    /// </summary>
    private double _captionWidth;

    public DocsCaptioned()
    {
        // Captions in one row can take a different number of lines; the elements below them still line up.
        VerticalAlignment = VerticalAlignment.Bottom;
        Children.Add(_caption);
    }

    public string? Caption
    {
        get => GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CaptionProperty)
        {
            _caption.Text = Caption;
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = 0d;
        var height = 0d;

        foreach (var child in Children)
        {
            if (child != _caption)
            {
                child.Measure(availableSize);
                width = Math.Max(width, child.DesiredSize.Width);
                height = Math.Max(height, child.DesiredSize.Height);
            }
        }

        _captionWidth = Math.Min(availableSize.Width, Math.Max(width, MinCaptionWidth));
        _caption.Measure(new Size(_captionWidth, double.PositiveInfinity));

        return new Size(
            Math.Max(width, _caption.DesiredSize.Width),
            _caption.DesiredSize.Height + Spacing + height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var top = _caption.DesiredSize.Height + Spacing;
        // One unit more than needed, because rounding to device pixels could wrap a line that just fits.
        var width = Math.Min(_captionWidth, _caption.DesiredSize.Width + 1);
        _caption.Arrange(new Rect((finalSize.Width - width) / 2, 0, width, _caption.DesiredSize.Height));

        foreach (var child in Children)
        {
            if (child != _caption)
            {
                // The content keeps its own width, in the middle below its caption.
                var left = (finalSize.Width - child.DesiredSize.Width) / 2;
                child.Arrange(new Rect(left, top, child.DesiredSize.Width, child.DesiredSize.Height));
            }
        }

        return finalSize;
    }
}
