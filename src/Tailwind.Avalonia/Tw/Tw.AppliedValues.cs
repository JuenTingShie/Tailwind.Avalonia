using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Media.Transformation;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// A value that is created when it is first applied, because it belongs to one element (effects, transitions) or is
    /// expensive (images). Two of them are equal when their signatures are, so an unchanged value is recognized without
    /// creating it again. <see cref="Create"/> returns null when the value is not available.
    /// </summary>
    private sealed class DeferredValue(object signature, Func<object?> create) : IEquatable<DeferredValue>
    {
        public Func<object?> Create { get; } = create;

        private object Signature { get; } = signature;

        public bool Equals(DeferredValue? other) => other is not null && Signature.Equals(other.Signature);

        public override bool Equals(object? obj) => Equals(obj as DeferredValue);

        public override int GetHashCode() => Signature.GetHashCode();
    }

    /// <summary>
    /// Something to compare a raw value by. Parsing a color creates a new brush each time, so brushes compare by color.
    /// Likewise, transforms compare by the classes they were built from.
    /// </summary>
    private static object? SignatureOf(object? raw) => raw switch
    {
        ISolidColorBrush brush => (brush.Color, brush.Opacity),
        TransformOperations transform => SourceOf(transform) ?? raw,
        _ => raw,
    };

    private static bool IsSameValue(object? first, object? second) => Equals(SignatureOf(first), SignatureOf(second));

    /// <summary>
    /// The values Tw has written to one element, so that they can be compared, replaced and taken back.
    /// </summary>
    /// <remarks>
    /// A value is written in one of two ways. Local values are what a class list without variants uses. Values that a
    /// variant can change use <see cref="BindingPriority.StyleTrigger"/> instead, in every state: that is stronger than
    /// a theme's own :pointerover setter, but leaves a value or binding the application set on the element alone.
    /// </remarks>
    private sealed class AppliedValues(AvaloniaObject element)
    {
        private readonly Dictionary<string, AppliedValue> _applied = new(StringComparer.Ordinal);
        private readonly Dictionary<object, object?> _created = [];
        private readonly HashSet<string> _reported = new(StringComparer.Ordinal);

        private readonly record struct AppliedValue(object Raw, object? Value, bool IsTrigger, IDisposable? Handle);

        public IReadOnlyCollection<string> Names => _applied.Keys;

        public bool Contains(string propertyName) => _applied.ContainsKey(propertyName);

        public object? ValueOf(string propertyName) => _applied.TryGetValue(propertyName, out var current) ? current.Value : null;

        /// <summary>
        /// Forgets created values and reported problems when the class list changes.
        /// </summary>
        public void Reset()
        {
            _created.Clear();
            _reported.Clear();
        }

        /// <summary>
        /// Leaves problems with these properties out of the log.
        /// </summary>
        public void KeepQuietAbout(IEnumerable<string> propertyNames) => _reported.UnionWith(propertyNames);

        /// <summary>
        /// Finds the property for a utility, and logs once per class list when the element has none.
        /// </summary>
        public bool TryFindProperty(string propertyName, object raw, [NotNullWhen(true)] out AvaloniaProperty? property)
        {
            property = null;

            if (IsGridTracks(propertyName))
            {
                return false;
            }

            property = FindKeywordProperty(element.GetType(), propertyName);

            if (property is not null && (raw is DeferredValue or Func<object> || property.PropertyType.IsInstanceOfType(raw)))
            {
                return true;
            }

            ReportMissing(propertyName);
            return false;
        }

        /// <summary>
        /// Writes a value unless it is already there. <paramref name="reassert"/> writes it again, which puts it back on
        /// top of styles that were applied in the meantime. Returns false when the value cannot be applied.
        /// </summary>
        public bool Set(string propertyName, object raw, bool asTrigger, bool reassert)
        {
            var hasCurrent = _applied.TryGetValue(propertyName, out var current);
            var isSame = hasCurrent && IsSameValue(current.Raw, raw);

            if (isSame && !reassert && current.IsTrigger == asTrigger)
            {
                return true;
            }

            if (IsGridTracks(propertyName))
            {
                return SetGridTracks(propertyName, raw, isSame, hasCurrent ? current.Value : null);
            }

            if (!TryFindProperty(propertyName, raw, out var property))
            {
                return false;
            }

            var value = isSame ? current.Value : CreateValue(propertyName, raw);

            if (value is null)
            {
                return false;
            }

            if (!property.PropertyType.IsInstanceOfType(value))
            {
                ReportMissing(propertyName);
                return false;
            }

            if (!IsAccepted(property, value))
            {
                ReportRejected(propertyName, value);
                return false;
            }

            // The new value goes in before the old one is taken out, so the property changes once and a transition runs
            // straight from the old value to the new one.
            var handle = element.SetValue(property, value, asTrigger ? BindingPriority.StyleTrigger : BindingPriority.LocalValue);

            if (hasCurrent && current.IsTrigger)
            {
                current.Handle?.Dispose();
            }
            else if (hasCurrent && asTrigger)
            {
                element.ClearValue(property);
            }

            _applied[propertyName] = new AppliedValue(raw, value, asTrigger, handle);
            return true;
        }

        public void Release(string propertyName)
        {
            if (!_applied.Remove(propertyName, out var current))
            {
                return;
            }

            if (IsGridTracks(propertyName))
            {
                RestoreGridTracks(propertyName, current.Value);
            }
            else if (current.Handle is { } handle)
            {
                handle.Dispose();
            }
            else if (FindKeywordProperty(element.GetType(), propertyName) is { } property)
            {
                element.ClearValue(property);
            }
        }

        public void ReleaseAll()
        {
            foreach (var propertyName in _applied.Keys.ToArray())
            {
                Release(propertyName);
            }
        }

        private object? CreateValue(string propertyName, object raw)
        {
            if (raw is not (DeferredValue or Func<object>))
            {
                return raw;
            }

            // Kept for as long as the class list is, so that hovering does not load an image again, and one that cannot
            // be loaded is only reported once.
            if (!_created.TryGetValue(raw, out var value))
            {
                value = raw is DeferredValue deferred
                    ? deferred.Create()
                    : TryResolveKeywordValue(element, propertyName, raw, out var resolved) ? resolved : null;
                _created[raw] = value;
            }

            return value;
        }

        private void ReportMissing(string propertyName)
        {
            if (_reported.Add(propertyName))
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                    element,
                    "Tw.Class could not find a compatible '{PropertyName}' property on {ElementType}; the utility was ignored.",
                    propertyName,
                    element.GetType());
            }
        }

        /// <summary>
        /// Asks the property's own validation, because SetValue throws when it says no. Every validated property that a
        /// utility can set has one of these types.
        /// </summary>
        private static bool IsAccepted(AvaloniaProperty property, object value) => value switch
        {
            double number => PassesValidation(property, number),
            int number => PassesValidation(property, number),
            Thickness thickness => PassesValidation(property, thickness),
            _ => true,
        };

        private static bool PassesValidation<T>(AvaloniaProperty property, T value) =>
            property is not StyledProperty<T> { ValidateValue: { } isValid } || isValid(value);

        private void ReportRejected(string propertyName, object value)
        {
            if (_reported.Add(propertyName))
            {
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                    element,
                    "Tw.Class could not set '{PropertyName}' on {ElementType} to {Value}, which it does not accept; the utility was ignored.",
                    propertyName,
                    element.GetType(),
                    value);
            }
        }

        // Tracks are not an Avalonia property. The grid's own definitions are set aside and put back afterwards. The
        // collection itself stays, because Grid only notices changes inside it and not that it was swapped back.
        private bool SetGridTracks(string propertyName, object raw, bool isSame, object? original)
        {
            // Non-Grid elements ignore the token silently, consistent with other layout-only utilities.
            if (element is not Grid grid || raw is not GridTrackList list)
            {
                return false;
            }

            if (isSame)
            {
                return true;
            }

            if (propertyName == GridColumnDefinitions)
            {
                original ??= grid.ColumnDefinitions.ToArray();
                InvalidateCells(grid);
                Replace(grid.ColumnDefinitions, list.Tracks.Select(static track => new ColumnDefinition(track.Size) { MinWidth = track.Min, MaxWidth = track.Max }));
            }
            else
            {
                original ??= grid.RowDefinitions.ToArray();
                InvalidateCells(grid);
                Replace(grid.RowDefinitions, list.Tracks.Select(static track => new RowDefinition(track.Size) { MinHeight = track.Min, MaxHeight = track.Max }));
            }

            _applied[propertyName] = new AppliedValue(raw, original, false, null);
            return true;
        }

        private void RestoreGridTracks(string propertyName, object? original)
        {
            var grid = (Grid)element;
            InvalidateCells(grid);

            if (propertyName == GridColumnDefinitions)
            {
                Replace(grid.ColumnDefinitions, (ColumnDefinition[])original!);
            }
            else
            {
                Replace(grid.RowDefinitions, (RowDefinition[])original!);
            }
        }

        // A grid remembers whether each cell is in a fixed, an auto or a star track, and does not notice when other
        // definitions replace the ones it has. It does when the unit of a definition changes.
        private static void InvalidateCells(Grid grid)
        {
            var column = new ColumnDefinition();
            grid.ColumnDefinitions.Add(column);
            column.Width = GridLength.Auto;
            grid.ColumnDefinitions.Remove(column);
        }

        private static void Replace<T>(DefinitionList<T> definitions, IEnumerable<T> replacement)
            where T : DefinitionBase
        {
            definitions.Clear();
            definitions.AddRange(replacement);
        }
    }
}
