using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Tailwind.Avalonia.Sample.Docs;

/// <summary>
/// Marks preview elements whose markup a <see cref="DocsExample"/> prints as code. The snippet is built from
/// the element's own <c>tw:Tw.Class</c>, so the code shown can never drift from what the preview renders.
/// A marked element inside another marked one is printed inside it, together with the elements between the two.
/// </summary>
/// <example>
/// <code>&lt;Border Width="96" docs:DocsCode.Show="True" docs:DocsCode.Attributes="Width" tw:Tw.Class="h-[60px]" /&gt;</code>
/// prints <c>&lt;Border Width="96" tw:Tw.Class="h-[60px]" /&gt;</c>.
/// </example>
public static class DocsCode
{
    public static readonly AttachedProperty<bool> ShowProperty =
        AvaloniaProperty.RegisterAttached<AvaloniaObject, bool>("Show", typeof(DocsCode));

    /// <summary>
    /// Comma-separated properties (for example "Width,Grid.Row,Classes") printed before tw:Tw.Class.
    /// </summary>
    public static readonly AttachedProperty<string?> AttributesProperty =
        AvaloniaProperty.RegisterAttached<AvaloniaObject, string?>("Attributes", typeof(DocsCode));

    /// <summary>
    /// Also prints the direct children that carry tw:Tw.Class, so that they do not each need a mark.
    /// </summary>
    public static readonly AttachedProperty<bool> ShowChildrenProperty =
        AvaloniaProperty.RegisterAttached<AvaloniaObject, bool>("ShowChildren", typeof(DocsCode));

    /// <summary>
    /// The address of the picture of an <see cref="Image"/>. Use it instead of Source, which does not keep the address
    /// that the code has to show. It is printed last, because it is long and the classes matter more.
    /// </summary>
    public static readonly AttachedProperty<string?> SourceProperty =
        AvaloniaProperty.RegisterAttached<Image, string?>("Source", typeof(DocsCode));

    static DocsCode()
    {
        SourceProperty.Changed.AddClassHandler<Image>(static (image, _) =>
            image.Source = GetSource(image) is { } address ? new Bitmap(AssetLoader.Open(new Uri(address))) : null);
    }

    public static string? GetSource(Image image) => image.GetValue(SourceProperty);

    public static void SetSource(Image image, string? value) => image.SetValue(SourceProperty, value);

    public static bool GetShowChildren(AvaloniaObject element) => element.GetValue(ShowChildrenProperty);

    public static void SetShowChildren(AvaloniaObject element, bool value) => element.SetValue(ShowChildrenProperty, value);

    public static bool GetShow(AvaloniaObject element) => element.GetValue(ShowProperty);

    public static void SetShow(AvaloniaObject element, bool value) => element.SetValue(ShowProperty, value);

    public static string? GetAttributes(AvaloniaObject element) => element.GetValue(AttributesProperty);

    public static void SetAttributes(AvaloniaObject element, string? value) => element.SetValue(AttributesProperty, value);

    /// <summary>
    /// Snippets for the outermost marked elements under <paramref name="root"/>, in document order, without repeats.
    /// </summary>
    public static IReadOnlyList<string> Collect(object? root)
    {
        var snippets = new List<string>();

        if (root is ILogical logical)
        {
            Collect(logical, snippets);
        }

        return snippets;
    }

    private static void Collect(ILogical node, List<string> snippets)
    {
        if (node is AvaloniaObject element && GetShow(element))
        {
            var snippet = Build(element);

            if (!snippets.Contains(snippet))
            {
                snippets.Add(snippet);
            }

            return;
        }

        foreach (var child in node.LogicalChildren)
        {
            Collect(child, snippets);
        }
    }

    public static string Build(AvaloniaObject element)
    {
        var typeName = element is IDocsSnippetElement snippetElement ? snippetElement.SnippetTypeName : element.GetType().Name;
        var builder = new StringBuilder("<").Append(typeName);

        var names = (GetAttributes(element) ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var name in names)
        {
            Append(name, Format(GetValue(element, name)));
        }

        if (Tw.GetClass(element) is { Length: > 0 } classes)
        {
            Append("tw:Tw.Class", classes.Trim());
        }

        if (element is Image image && GetSource(image) is { } source)
        {
            Append("Source", source);
        }

        var showChildren = GetShowChildren(element);
        var children = element is ILogical logical
            ? logical.LogicalChildren.OfType<AvaloniaObject>()
                .Where(child => HasShown((ILogical)child) || (showChildren && Tw.GetClass(child) is { Length: > 0 }))
                .ToList()
            : [];

        if (children.Count == 0)
        {
            return builder.Append(" />").ToString();
        }

        builder.Append('>');

        foreach (var child in children)
        {
            builder.Append('\n').Append(Indent(Build(child)));
        }

        return builder.Append("\n</").Append(typeName).Append('>').ToString();

        void Append(string name, string value) =>
            builder.Append(' ').Append(name).Append("=\"").Append(Escape(value)).Append('"');
    }

    private static bool HasShown(ILogical node) =>
        node.GetSelfAndLogicalDescendants().OfType<AvaloniaObject>().Any(GetShow);

    private static object? GetValue(AvaloniaObject element, string name)
    {
        if (name == "Classes" && element is StyledElement styled)
        {
            return string.Join(' ', styled.Classes.Where(static c => !c.StartsWith(':')));
        }

        var registry = AvaloniaPropertyRegistry.Instance;
        var property = name.Contains('.')
            ? registry.GetRegisteredAttached(element.GetType()).FirstOrDefault(p => $"{p.OwnerType.Name}.{p.Name}" == name)
            : registry.FindRegistered(element, name);

        return property is null
            ? throw new ArgumentException($"{element.GetType().Name} has no property {name}.")
            : element.GetValue(property);
    }

    private static string Indent(string snippet) => "    " + snippet.Replace("\n", "\n    ");

    private static string Escape(string value) => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace("\"", "&quot;");

    private static string Format(object? value) => value switch
    {
        null => "{x:Null}",
        double number => number.ToString(CultureInfo.InvariantCulture),
        Thickness { IsUniform: true } thickness => Format(thickness.Left),
        CornerRadius { IsUniform: true } radius => Format(radius.TopLeft),
        ISolidColorBrush brush => brush.Color.ToString(),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };
}
