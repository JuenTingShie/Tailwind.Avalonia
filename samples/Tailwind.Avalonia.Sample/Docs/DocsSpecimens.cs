using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Tailwind.Avalonia.Sample.Docs;

/// <summary>
/// A preview element that should print as a plain Avalonia control in generated code
/// (the helper type is a docs convenience, not something a reader would write).
/// </summary>
public interface IDocsSnippetElement
{
    string SnippetTypeName { get; }
}

/// <summary>
/// The small centered label used inside preview boxes.
/// </summary>
public class DocsChip : TextBlock
{
    public DocsChip()
    {
        Classes.Add("docs-chip");
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
    }

    protected override Type StyleKeyOverride => typeof(TextBlock);
}

/// <summary>
/// A box with a class name or a number in it. The whole look, also the color, comes from its tw:Tw.Class, so that the code
/// shows all of it.
/// </summary>
public class DocsTile : Border, IDocsSnippetElement
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<DocsTile, string?>(nameof(Text));

    public static readonly StyledProperty<bool> IsVerticalProperty =
        AvaloniaProperty.Register<DocsTile, bool>(nameof(IsVertical));

    private const double PaleLightness = 0.66;

    private DocsChip? _chip;

    /// <summary>
    /// The label. Without one the tile is empty.
    /// </summary>
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Writes the label upwards from the lower end, for a narrow tile.
    /// </summary>
    public bool IsVertical
    {
        get => GetValue(IsVerticalProperty);
        set => SetValue(IsVerticalProperty, value);
    }

    public string SnippetTypeName => nameof(Border);

    protected override Type StyleKeyOverride => typeof(Border);

    protected override void OnInitialized()
    {
        base.OnInitialized();

        if (Text is null)
        {
            return;
        }

        _chip = new DocsChip { Text = Text };
        Child = IsVertical
            ? new LayoutTransformControl
            {
                Child = _chip,
                LayoutTransform = new RotateTransform(-90),
                Margin = new Thickness(0, 0, 0, 12),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
            }
            : _chip;
        UpdateLabelColor();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BackgroundProperty)
        {
            UpdateLabelColor();
        }
    }

    // White on the usual strong colors, and dark on pale ones, where white could not be read.
    private void UpdateLabelColor()
    {
        if (_chip is not null && Background is ISolidColorBrush { Color: var color })
        {
            var lightness = ((0.2126 * color.R) + (0.7152 * color.G) + (0.0722 * color.B)) / byte.MaxValue;
            _chip.Foreground = lightness > PaleLightness ? Brushes.Black : Brushes.White;
        }
    }
}

/// <summary>
/// The space around the children of an example: diagonal lines with a dashed border.
/// </summary>
public class DocsHatch : Panel
{
    private static readonly IBrush Line = new ImmutableSolidColorBrush(Color.Parse("#996A7282"));

    public DocsHatch() => Children.Add(new Rectangle
    {
        Fill = DocsStripes.Create(null, Color.Parse("#406A7282")),
        Stroke = Line,
        StrokeDashArray = [3, 3],
        StrokeThickness = 1,
        RadiusX = 8,
        RadiusY = 8,
        IsHitTestVisible = false,
    });
}

/// <summary>
/// The diagonal lines that stand for empty space.
/// </summary>
internal static class DocsStripes
{
    private const double Size = 7;

    public static IBrush Create(IBrush? background, Color line)
    {
        var lines = new GeometryDrawing
        {
            Pen = new Pen(new ImmutableSolidColorBrush(line)),
            Geometry = Geometry.Parse($"M-1,1 L1,-1 M0,{Size} L{Size},0 M{Size - 1},{Size + 1} L{Size + 1},{Size - 1}"),
        };
        var tile = new DrawingGroup
        {
            ClipGeometry = new RectangleGeometry(new Rect(0, 0, Size, Size)),
            Children =
            {
                new GeometryDrawing { Brush = background ?? Brushes.Transparent, Geometry = new RectangleGeometry(new Rect(0, 0, Size, Size)) },
                lines,
            },
        };
        return new DrawingBrush
        {
            Drawing = tile,
            DestinationRect = new RelativeRect(0, 0, Size, Size, RelativeUnit.Absolute),
            Stretch = Stretch.None,
            TileMode = TileMode.Tile,
        };
    }
}

/// <summary>
/// Padding diagram: a shell whose tw:Tw.Class sets the padding, which is striped, around a core labelled with that class.
/// </summary>
public class PaddingSpecimen : Border, IDocsSnippetElement
{
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<PaddingSpecimen, string?>(nameof(Label));

    public static readonly StyledProperty<IBrush> ColorProperty =
        AvaloniaProperty.Register<PaddingSpecimen, IBrush>(nameof(Color), Brushes.Transparent);

    public PaddingSpecimen()
    {
        CornerRadius = new CornerRadius(8);
        ClipToBounds = true;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// The text in the core; defaults to the specimen's own tw:Tw.Class.
    /// </summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public IBrush Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    public string SnippetTypeName => nameof(Border);

    protected override Type StyleKeyOverride => typeof(Border);

    protected override void OnInitialized()
    {
        base.OnInitialized();

        Background = DocsStripes.Create(Color, global::Avalonia.Media.Color.Parse("#99FFFFFF"));
        Child = new Border
        {
            Background = Color,
            MinHeight = 56,
            Padding = new Thickness(16, 0),
            Child = new DocsChip { Text = Label ?? Tw.GetClass(this) },
        };
    }
}

/// <summary>
/// Left-to-right and right-to-left versions of the same diagram: side by side where the window has room, one above the
/// other on a phone.
/// </summary>
public class DirectionCompare : UniformGrid
{
    public static readonly StyledProperty<Control?> LeftToRightProperty =
        AvaloniaProperty.Register<DirectionCompare, Control?>(nameof(LeftToRight));

    public static readonly StyledProperty<Control?> RightToLeftProperty =
        AvaloniaProperty.Register<DirectionCompare, Control?>(nameof(RightToLeft));

    public Control? LeftToRight
    {
        get => GetValue(LeftToRightProperty);
        set => SetValue(LeftToRightProperty, value);
    }

    public Control? RightToLeft
    {
        get => GetValue(RightToLeftProperty);
        set => SetValue(RightToLeftProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(UniformGrid);

    protected override void OnInitialized()
    {
        base.OnInitialized();

        Columns = 2;
        ColumnSpacing = 24;
        Children.Add(Side("Left-to-right", LeftToRight));
        Children.Add(Side("Right-to-left", RightToLeft));
    }

    private static StackPanel Side(string title, Control? content)
    {
        var side = new StackPanel
        {
            Spacing = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { new TextBlock { Classes = { "docs-exampleTitle" }, Text = title } },
        };

        if (content is not null)
        {
            side.Children.Add(content);
        }

        return side;
    }
}

/// <summary>
/// Margin diagram: striped empty space around a box whose tw:Tw.Class is <see cref="Box"/>. The box is what the code shows.
/// </summary>
public class MarginSpecimen : DocsHatch
{
    public static readonly StyledProperty<string?> BoxProperty =
        AvaloniaProperty.Register<MarginSpecimen, string?>(nameof(Box));

    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<MarginSpecimen, string?>(nameof(Label));

    public MarginSpecimen()
    {
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
    }

    /// <summary>
    /// Utilities on the box, for example "m-8 rounded-lg bg-blue-500 p-4".
    /// </summary>
    public string? Box
    {
        get => GetValue(BoxProperty);
        set => SetValue(BoxProperty, value);
    }

    /// <summary>
    /// The text in the box; defaults to the first class in <see cref="Box"/>.
    /// </summary>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(Panel);

    protected override void OnInitialized()
    {
        base.OnInitialized();

        var box = new DocsTile { Text = Label ?? Box?.Split(' ')[0] };
        Tw.SetClass(box, Box);
        DocsCode.SetShow(box, true);

        if (IsSet(FlowDirectionProperty))
        {
            DocsCode.SetAttributes(box, nameof(FlowDirection));
        }

        Children.Add(box);
    }
}
