using System.Diagnostics.CodeAnalysis;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Logging;
using Avalonia.Media;
using Avalonia.Media.Transformation;

namespace TailwindCSS.Avalonia;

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

        /// <summary>
        /// What is on the element in place of values that were taken back while an animation hid them.
        /// </summary>
        private readonly Dictionary<AvaloniaProperty, OwnValue> _hidden = [];

        /// <summary>
        /// The columns and rows of each class, so that sizes the user changed are still there when a breakpoint returns.
        /// </summary>
        private readonly Dictionary<(string PropertyName, GridTrackList Tracks), GridDefinitions> _definitions = [];

        /// <summary>
        /// The values of the application that were put back last. An animation can hide them from the next class.
        /// </summary>
        private readonly Dictionary<AvaloniaProperty, OwnValue> _restored = [];

        /// <summary>
        /// A value that the application set on the element itself, which the value of a class takes the place of.
        /// </summary>
        /// <param name="Value">The value.</param>
        /// <param name="IsCurrent">Whether it is from SetCurrentValue, without a local value. Avalonia drops it for any other value.</param>
        private sealed record OwnValue(object? Value, bool IsCurrent = false);

        /// <param name="Raw">The value as the class list has it.</param>
        /// <param name="Value">The value that was written.</param>
        /// <param name="IsTrigger">Whether it is not a local value.</param>
        /// <param name="Handle">Takes it off again, when it is not a local value.</param>
        /// <param name="Shown">What the property had right after, which can differ when the element corrects values.</param>
        /// <param name="Own">What to put back when the class goes.</param>
        private readonly record struct AppliedValue(
            object Raw, object? Value, bool IsTrigger, IDisposable? Handle, object? Shown = null, OwnValue? Own = null);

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

            foreach (var (key, definitions) in _definitions.ToArray())
            {
                if ((ValueOf(key.PropertyName) as ReplacedDefinitions)?.Shown != definitions)
                {
                    _definitions.Remove(key);
                }
            }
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

            if (IsGridLayout(propertyName))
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

            if (IsGridLayout(propertyName))
            {
                return SetGridLayout(propertyName, raw, isSame, current.Value as ReplacedDefinitions);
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

            var own = hasCurrent ? FindOwnValue(property, current) : FindOwnValue(property);

            if (!asTrigger)
            {
                ForgetHidden(property);
            }
            else if (own is { IsCurrent: false })
            {
                // A local value stays on the element, above this one.
                own = null;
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
                TakeBack(property, own is null ? current : current with { Own = null });
            }

            _applied[propertyName] = new AppliedValue(raw, value, asTrigger, handle, IsAnimated(property) ? value : element.GetValue(property), own);
            return true;
        }

        public void Release(string propertyName)
        {
            if (!_applied.Remove(propertyName, out var current))
            {
                return;
            }

            if (IsGridLayout(propertyName))
            {
                RestoreGridLayout(propertyName, current.Value as ReplacedDefinitions);
            }
            else if (FindKeywordProperty(element.GetType(), propertyName) is { } property)
            {
                TakeBack(property, current);
            }
        }

        /// <summary>
        /// Looks which brush the element has under a drawn border. A style or theme can have set it after the classes, and
        /// Avalonia only tells that while the drawn one is away. Returns whether it is another one now.
        /// </summary>
        public bool RefreshOwnBorderBrush()
        {
            if (!_applied.TryGetValue(BorderBrushName, out var current) ||
                current.Own is not null ||
                PainterOf(current.Value) is not { } painter ||
                FindKeywordProperty(element.GetType(), BorderBrushName) is not { } property ||
                !ReferenceEquals(element.GetValue(property), current.Value) ||
                IsAnimated(property))
            {
                return false;
            }

            // This is not a change of the border, so it must not animate.
            using var _ = (element as Animatable)?.SetValue(Animatable.TransitionsProperty, null, BindingPriority.Animation);

            if (current.Handle is null)
            {
                element.ClearValue(property);
            }
            else
            {
                current.Handle.Dispose();
            }

            var before = painter.OwnBrush;
            painter.OwnBrush = element.GetValue(property) as IBrush;
            _applied[BorderBrushName] = current with
            {
                Handle = element.SetValue(property, current.Value, current.IsTrigger ? BindingPriority.StyleTrigger : BindingPriority.LocalValue),
            };
            return !IsSameValue(before, painter.OwnBrush);
        }

        /// <summary>
        /// Takes a value off the element, a local one when there is no handle. Avalonia ignores that while a transition or an
        /// animation gives the property its value: a local value would stay for good and another one until the end.
        /// </summary>
        private void TakeBack(AvaloniaProperty property, AppliedValue applied)
        {
            var (value, handle) = (applied.Value, applied.Handle);

            if (handle is null && IsReplaced(property, applied))
            {
                return;
            }

            if (property == Image.BlendModeProperty && element.GetValue(FilteredPictureProperty) is { } picture)
            {
                picture.ShowOriginal();
            }

            if (FindOwnValue(property, applied) is { IsCurrent: true } current)
            {
                RestoreCurrentValue(property, handle, current);
                return;
            }

            if (applied.Own is null && IsAnimated(property))
            {
                var shown = element.GetValue(property);

                // Without its transition for a moment, the property can take the value that shows now. The transition then
                // goes back from there.
                using (var suspended = SuspendTransitions(property))
                {
                    if (suspended is not null && !IsAnimated(property))
                    {
                        value = shown;
                        var shownHandle = element.SetValue(property, shown, handle is null ? BindingPriority.LocalValue : BindingPriority.StyleTrigger);
                        handle?.Dispose();
                        handle = shownHandle;
                    }
                }
            }

            if (handle is not null)
            {
                handle.Dispose();
                return;
            }

            if (applied.Own is { } own)
            {
                _restored[property] = own;
                element.SetValue(property, own.Value);
                return;
            }

            var isHidden = IsAnimated(property);
            element.ClearValue(property);

            if (isHidden)
            {
                // With another value in its place, the same one is from the application if it comes back.
                Hide(property, new OwnValue(new AvaloniaObject().GetValue(property)));
            }
        }

        /// <summary>
        /// Puts a value on the element for as long as an animation runs.
        /// </summary>
        private void Hide(AvaloniaProperty property, OwnValue own)
        {
            element.SetValue(property, own.Value);

            if (_hidden.Count == 0)
            {
                element.PropertyChanged += OnPropertyChanged;
            }

            _hidden[property] = own;
        }

        /// <summary>
        /// Takes the transitions of the property off until the result is disposed. Null when it has none.
        /// </summary>
        private IDisposable? SuspendTransitions(AvaloniaProperty property)
        {
            if (element is not Animatable { Transitions: { } transitions } animatable || !transitions.Any(IsForProperty))
            {
                return null;
            }

            var others = new Transitions();
            others.AddRange(transitions.Where(transition => !IsForProperty(transition)));
            return animatable.SetValue(Animatable.TransitionsProperty, others, BindingPriority.Animation);

            bool IsForProperty(ITransition transition) => (transition as TransitionBase)?.Property == property;
        }

        /// <summary>
        /// Takes a value off the element like <see cref="TakeBack"/>, and puts one from SetCurrentValue in its place. That
        /// happens at once, because a transition would go to the value of the styles instead.
        /// </summary>
        private void RestoreCurrentValue(AvaloniaProperty property, IDisposable? handle, OwnValue own)
        {
            using var _ = SuspendTransitions(property);
            _restored[property] = own;

            if (handle is null)
            {
                element.ClearValue(property);
            }
            else
            {
                handle.Dispose();
            }

            switch (element.GetDiagnostic(property).Priority)
            {
                case BindingPriority.LocalValue:
                    // The application has set it in the meantime.
                    break;
                case BindingPriority.Animation:
                    Hide(property, own);
                    break;
                default:
                    element.SetCurrentValue(property, own.Value);
                    break;
            }
        }

        /// <summary>
        /// Whether the application has set or cleared the property since the class wrote its local value.
        /// </summary>
        private bool IsReplaced(AvaloniaProperty property, AppliedValue applied) =>
            !IsAnimated(property) &&
            (element.GetDiagnostic(property).Priority != BindingPriority.LocalValue || !Equals(element.GetValue(property), applied.Shown));

        /// <summary>
        /// The value of the application now that a class has written one, or null when there is none.
        /// </summary>
        private OwnValue? FindOwnValue(AvaloniaProperty property, AppliedValue applied)
        {
            if (!applied.IsTrigger)
            {
                return IsReplaced(property, applied) ? FindOwnValue(property) : applied.Own;
            }

            var found = FindOwnValue(property);

            // Under an animation, one from SetCurrentValue would be from before this class.
            return !IsAnimated(property) ? found ?? applied.Own : applied.Own ?? (found is { IsCurrent: true } ? null : found);
        }

        /// <summary>
        /// The value of the application, or null when there is none.
        /// </summary>
        // shortcut: when a class comes for the first time while an animation runs on its property, the value is not found
        // and is lost. Upgrade when Avalonia tells the priority of the value under an animation.
        private OwnValue? FindOwnValue(AvaloniaProperty property)
        {
            if (_hidden.TryGetValue(property, out var hidden))
            {
                return hidden.IsCurrent ? hidden : null;
            }

            var shown = element.GetDiagnostic(property);

            return shown.Priority switch
            {
                BindingPriority.LocalValue => new OwnValue(element.GetValue(property)),
                BindingPriority.Animation => _restored.GetValueOrDefault(property),
                _ when shown.IsOverriddenCurrentValue => new OwnValue(element.GetValue(property), IsCurrent: true),
                _ => null,
            };
        }

        private bool IsAnimated(AvaloniaProperty property) => element.GetDiagnostic(property).Priority == BindingPriority.Animation;

        /// <summary>
        /// Clears what an animation hid until now.
        /// </summary>
        public void ClearHidden()
        {
            foreach (var (property, own) in _hidden.ToArray())
            {
                if (!IsAnimated(property))
                {
                    ForgetHidden(property);

                    // Another value is from the application.
                    if (Equals(element.GetValue(property), own.Value))
                    {
                        using var _ = own.IsCurrent ? SuspendTransitions(property) : null;
                        element.ClearValue(property);

                        // A class that came in the meantime has it as the value to put back.
                        if (own.IsCurrent && element.GetDiagnostic(property).Priority != BindingPriority.StyleTrigger)
                        {
                            element.SetCurrentValue(property, own.Value);
                        }
                    }
                }
            }
        }

        private void ForgetHidden(AvaloniaProperty property)
        {
            if (_hidden.Remove(property) && _hidden.Count == 0)
            {
                element.PropertyChanged -= OnPropertyChanged;
            }
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Priority != BindingPriority.Animation && _hidden.ContainsKey(e.Property))
            {
                ClearHidden();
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
        private bool SetGridLayout(string propertyName, object raw, bool isSame, ReplacedDefinitions? before)
        {
            // Non-Grid elements ignore the token silently, consistent with other layout-only utilities.
            if (element is not Grid grid)
            {
                return false;
            }

            if (isSame)
            {
                return true;
            }

            // GridPlacer reads the others.
            if (propertyName is not (GridColumnDefinitions or GridRowDefinitions))
            {
                _applied[propertyName] = new AppliedValue(raw, raw, false, null);
                return true;
            }

            var tracks = (GridTrackList)raw;

            if (_definitions.TryGetValue((propertyName, tracks.Source), out var shown))
            {
                shown.Resize(tracks);
            }
            else
            {
                shown = new GridDefinitions(tracks, isColumn: propertyName == GridColumnDefinitions);
                _definitions.Add((propertyName, tracks.Source), shown);
            }

            var own = ReplaceDefinitions(grid, propertyName, before, shown);
            _applied[propertyName] = new AppliedValue(raw, new ReplacedDefinitions(own, shown), false, null);
            return true;
        }

        private void RestoreGridLayout(string propertyName, ReplacedDefinitions? before)
        {
            if (before is not null)
            {
                ReplaceDefinitions((Grid)element, propertyName, before, null);
            }
        }

        /// <summary>
        /// Shows other columns or rows, or the ones of the grid itself for null, and returns those of the grid itself.
        /// </summary>
        private static DefinitionBase[] ReplaceDefinitions(Grid grid, string propertyName, ReplacedDefinitions? before, GridDefinitions? shown)
        {
            grid.GetValue(GridPlacerProperty)?.RemoveAddedTracks();
            InvalidateCells(grid);

            return propertyName == GridColumnDefinitions
                ? Replace(grid.ColumnDefinitions, before, shown)
                : Replace(grid.RowDefinitions, before, shown);
        }

        private static DefinitionBase[] Replace<T>(DefinitionList<T> definitions, ReplacedDefinitions? before, GridDefinitions? shown)
            where T : DefinitionBase
        {
            DefinitionBase[] current = [.. definitions];

            // Without any column of the class left, the application replaced them all.
            if (before is null || (before.Shown.Definitions.Length > 0 && !before.Shown.Definitions.Intersect(current).Any()))
            {
                before = new ReplacedDefinitions(current, new GridDefinitions(new GridTrackList([]), isColumn: false));
                current = [];
            }

            if (before.Shown == shown)
            {
                return before.Own;
            }

            var next = shown?.Definitions ?? before.Own;
            definitions.Clear();
            definitions.AddRange(next.Cast<T>());

            // The ones that the application added in the meantime stay where they are.
            foreach (var added in current.Except(before.Shown.Definitions).Except(next))
            {
                definitions.Insert(Math.Min(Array.IndexOf(current, added), definitions.Count), (T)added);
            }

            return before.Own;
        }
    }
}
