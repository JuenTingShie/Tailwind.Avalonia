using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.LogicalTree;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// Hands the * classes of an element to its children and the ** classes to everything inside it, also to what is added
    /// later.
    /// </summary>
    private sealed class ChildStyler(StyledElement parent)
    {
        /// <summary>
        /// The lists of children that are followed, with the element each belongs to.
        /// </summary>
        private readonly Dictionary<IAvaloniaReadOnlyList<ILogical>, StyledElement> _watched = [];
        private HashSet<StyledElement> _styled = [];
        private ClassToken[] _forChildren = [];
        private ClassToken[] _forDescendants = [];

        public void SetClasses(ClassToken[] tokens)
        {
            _forDescendants = tokens
                .Where(static token => token.Layer.Conditions.Any(static condition => condition.Kind == ConditionKind.Descendants))
                .ToArray();
            _forChildren = [.. tokens.Except(_forDescendants), .. _forDescendants];
            Refresh();
        }

        // Only what came or went, because a panel can have thousands of children.
        private void OnContentChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (sender is not IAvaloniaReadOnlyList<ILogical> content || !_watched.TryGetValue(content, out var element))
            {
                return;
            }

            var children = ItemsOf(e.NewItems);
            var gone = ItemsOf(e.OldItems).Except(children).ToArray();

            // An element that still has a parent is also listed somewhere else, maybe in here.
            if (e.Action == NotifyCollectionChangedAction.Reset || Array.Exists(gone, static removed => removed.Parent is not null))
            {
                Refresh();
                return;
            }

            foreach (var removed in gone)
            {
                Forget(removed);
            }

            foreach (var child in ShowsText(element) ? [] : children)
            {
                Add(child, element);
            }
        }

        private void Refresh()
        {
            foreach (var content in _watched.Keys)
            {
                content.CollectionChanged -= OnContentChanged;
            }

            _watched.Clear();

            var before = _styled;
            _styled = [];

            if (_forChildren.Length > 0)
            {
                Watch(parent);
                AddChildrenOf(parent);
            }

            foreach (var element in before.Except(_styled))
            {
                element.GetValue(ElementStateProperty)?.SetClassesFrom(this, []);
            }
        }

        private void AddChildrenOf(StyledElement element)
        {
            foreach (var child in ChildrenOf(element))
            {
                Add(child, element);
            }
        }

        private void Add(StyledElement child, StyledElement owner)
        {
            if (_forDescendants.Length > 0)
            {
                Watch(child);
            }

            // For an element that is listed twice, its place further inside counts.
            if (_styled.Add(child) || owner != parent)
            {
                StateOf(child).SetClassesFrom(this, owner == parent ? _forChildren : _forDescendants);
            }

            if (_forDescendants.Length > 0)
            {
                AddChildrenOf(child);
            }
        }

        private void Forget(StyledElement element)
        {
            var content = ((ILogical)element).LogicalChildren;

            if (_watched.Remove(content))
            {
                content.CollectionChanged -= OnContentChanged;

                foreach (var child in ItemsOf(content))
                {
                    Forget(child);
                }
            }

            if (_styled.Remove(element))
            {
                element.GetValue(ElementStateProperty)?.SetClassesFrom(this, []);
            }
        }

        private void Watch(StyledElement element)
        {
            var content = ((ILogical)element).LogicalChildren;

            if (_watched.TryAdd(content, element))
            {
                content.CollectionChanged += OnContentChanged;
            }
        }

        private static StyledElement[] ItemsOf(IEnumerable? items) => items?.OfType<StyledElement>().ToArray() ?? [];

        // The TextBlock that shows a plain string is what CSS calls a text node, which * does not select.
        private static bool ShowsText(StyledElement element) =>
            element is ContentControl { Content: string, ContentTemplate: null } or ContentPresenter { Content: string, ContentTemplate: null };

        private static StyledElement[] ChildrenOf(StyledElement element) =>
            ShowsText(element) ? [] : ItemsOf(((ILogical)element).LogicalChildren);
    }
}
