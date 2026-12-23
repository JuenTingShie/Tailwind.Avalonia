using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.LogicalTree;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Hands the * classes of an element to its children and the ** classes to everything inside it, also to what is added
    /// later.
    /// </summary>
    private sealed class ChildStyler(StyledElement parent)
    {
        private readonly List<IAvaloniaReadOnlyList<ILogical>> _watched = [];
        private HashSet<StyledElement> _styled = [];
        private ClassToken[] _forChildren = [];
        private ClassToken[] _forDescendants = [];

        public void SetClasses(ClassToken[] tokens)
        {
            _forDescendants = tokens
                .Where(static token => token.Layer.Conditions.Any(static condition => condition.Kind == ConditionKind.Descendants))
                .ToArray();
            _forChildren = tokens.Except(_forDescendants).ToArray();
            Refresh();
        }

        private void OnContentChanged(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();

        private void Refresh()
        {
            _watched.ForEach(content => content.CollectionChanged -= OnContentChanged);
            _watched.Clear();

            var before = _styled;
            _styled = [];

            if (_forChildren.Length > 0 || _forDescendants.Length > 0)
            {
                Watch(parent);

                foreach (var child in ChildrenOf(parent))
                {
                    Style(child, [.. _forChildren, .. _forDescendants]);
                }

                if (_forDescendants.Length > 0)
                {
                    StyleInside(parent);
                }
            }

            foreach (var element in before.Except(_styled))
            {
                element.GetValue(ElementStateProperty)?.SetClassesFrom(this, []);
            }
        }

        private void StyleInside(StyledElement element)
        {
            foreach (var child in ChildrenOf(element))
            {
                Watch(child);

                if (element != parent)
                {
                    Style(child, _forDescendants);
                }

                StyleInside(child);
            }
        }

        private void Watch(StyledElement element)
        {
            var content = ((ILogical)element).LogicalChildren;
            content.CollectionChanged += OnContentChanged;
            _watched.Add(content);
        }

        private void Style(StyledElement element, ClassToken[] tokens)
        {
            _styled.Add(element);
            StateOf(element).SetClassesFrom(this, tokens);
        }

        // The TextBlock that shows a plain string is what CSS calls a text node, which * does not select.
        private static StyledElement[] ChildrenOf(StyledElement element) =>
            element is ContentControl { Content: string, ContentTemplate: null } or ContentPresenter { Content: string, ContentTemplate: null }
                ? []
                : ((ILogical)element).LogicalChildren.OfType<StyledElement>().ToArray();
    }
}
