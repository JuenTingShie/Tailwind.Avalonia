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
    private const double MinCaptionWidth = 128;

    private const double Spacing = 8;

    public static readonly StyledProperty<string?> CaptionProperty =
        AvaloniaProperty.Register<DocsCaptioned, string?>(nameof(Caption));

    public static readonly StyledProperty<bool> OnLightProperty =
        AvaloniaProperty.Register<DocsCaptioned, bool>(nameof(OnLight));

    private readonly TextBlock _caption = new()
    {
        Classes = { "docs-caption" },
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

    /// <summary>
    /// For a caption on a panel that stays light in the dark theme.
    /// </summary>
    public bool OnLight
    {
        get => GetValue(OnLightProperty);
        set => SetValue(OnLightProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CaptionProperty)
        {
            _caption.Text = Caption;
        }
        else if (change.Property == OnLightProperty)
        {
            _caption.Classes.Set("on-light", OnLight);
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
        _caption.Arrange(new Rect(0, 0, _captionWidth, _caption.DesiredSize.Height));

        foreach (var child in Children)
        {
            if (child != _caption)
            {
                // The content keeps its own width, so it starts at the left edge like its caption.
                child.Arrange(new Rect(0, top, child.DesiredSize.Width, child.DesiredSize.Height));
            }
        }

        return finalSize;
    }
}
