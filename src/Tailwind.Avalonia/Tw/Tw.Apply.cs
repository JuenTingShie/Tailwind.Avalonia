using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace Tailwind.Avalonia;

public partial class Tw
{
    private static readonly AttachedProperty<ElementState?> ElementStateProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, ElementState?>("ElementState");

    /// <summary>
    /// Properties that other utilities read back from the element: relative line heights and letter spacing use the
    /// font size, a ring uses the text color and gap-x / gap-y the orientation.
    /// </summary>
    private static readonly string[] ReadBackProperties = ["FontSize", "Foreground", "Orientation"];

    private const string TransitionsName = "Transitions";

    private static void ApplyClasses(AvaloniaObject element)
    {
        var state = element.GetValue(ElementStateProperty);

        if (state is null)
        {
            state = new ElementState(element);
            element.SetValue(ElementStateProperty, state);
        }

        state.Update(UpdateReason.ClassesChanged);
    }

    /// <summary>
    /// What led to an update, from the smallest amount of work to the largest.
    /// </summary>
    private enum UpdateReason
    {
        None,

        /// <summary>
        /// Another set of variants applies. Only values that differ are written.
        /// </summary>
        StateChanged,

        /// <summary>
        /// The parent, flow direction or applied styles changed. Everything is written again.
        /// </summary>
        SurroundingsChanged,

        /// <summary>
        /// Tw.Class changed. As above, and problems are logged.
        /// </summary>
        ClassesChanged,
    }

    /// <summary>
    /// Keeps one element in line with its class list. The classes that apply right now, which are the base classes plus
    /// those of every variant whose states hold, are combined as if they were one class list. That way shadows, transforms
    /// and single edges compose across variants, any number of variants can hold at once, and features that are not a
    /// property value (animations, grid tracks) need no separate handling.
    /// </summary>
    /// <remarks>
    /// Variants are not turned into Avalonia Styles. An element's own Styles are matched against its whole subtree, and
    /// a Setter replaces a complete property, so composed utilities would need one Style per combination of variants.
    /// </remarks>
    private sealed class ElementState(AvaloniaObject element)
    {
        private readonly AppliedValues values = new(element);

        /// <summary>
        /// Properties that a variant can change. They stay off the local value in every state.
        /// </summary>
        private readonly HashSet<string> variantProperties = new(StringComparer.Ordinal);

        /// <summary>
        /// The properties each variant class sets on its own, by class as written.
        /// </summary>
        private readonly Dictionary<string, string[]> propertiesByVariantClass = new(StringComparer.Ordinal);

        private ClassToken[] tokens = [];
        private ConditionTracker? tracker;
        private TemplateParts? parts;
        private UpdateReason pending;
        private bool isUpdating;

        public bool HasVariants => tracker is not null;

        public bool HasApplied(string propertyName) => values.Contains(propertyName);

        /// <summary>
        /// Brings the element up to date. Writing a value can itself change a state (disabled:hidden moves focus), so
        /// updates requested meanwhile run afterwards instead of inside each other.
        /// </summary>
        public void Update(UpdateReason reason)
        {
            pending = (UpdateReason)Math.Max((int)pending, (int)reason);

            if (isUpdating)
            {
                return;
            }

            isUpdating = true;

            try
            {
                while (pending != UpdateReason.None)
                {
                    var current = pending;
                    pending = UpdateReason.None;
                    UpdateCore(current);
                }
            }
            finally
            {
                isUpdating = false;
                pending = UpdateReason.None;
            }
        }

        private void UpdateCore(UpdateReason reason)
        {
            var log = reason == UpdateReason.ClassesChanged;
            var reassert = reason >= UpdateReason.SurroundingsChanged;

            if (log)
            {
                values.Reset();
                tokens = ParseClassList(GetClass(element));
                TrackConditions();
            }

            if (reassert)
            {
                FindVariantProperties(log);
            }

            var active = tracker?.Active ?? Conditions.None;
            var resolved = ResolveCurrent(active, log);
            var baseValues = active == Conditions.None ? resolved.Values : ResolveFor(Conditions.None).Values;

            if (tracker is not null)
            {
                AddDifferences(baseValues, resolved.Values);
            }

            Write(resolved.Values, reassert);

            SyncAnimation(element, resolved.Animation, resolved.AnimationTiming);
            SyncScrollSnap(element);

            if (log || element is Image)
            {
                SyncObjectPosition(element, resolved.ObjectPosition);
            }

            UpdateParts(resolved.Values, active, reassert);
        }

        private void TrackConditions()
        {
            var needed = tokens.Aggregate(Conditions.None, static (all, token) => all | token.Conditions);
            tracker?.Dispose();
            tracker = needed != Conditions.None && element is StyledElement styled
                ? new ConditionTracker(styled, needed, tokens.Any(static token => SetsTheme(token.Utility)), () => Update(UpdateReason.StateChanged))
                : null;
        }

        private ResolvedUtilities ResolveFor(Conditions active, bool log = false) =>
            Resolve(element, tokens.Where(token => (token.Conditions & ~active) == 0), log);

        private ResolvedUtilities ResolveCurrent(Conditions active, bool log)
        {
            var resolved = ResolveFor(active, log && active == Conditions.None);

            if (log && active != Conditions.None)
            {
                // Variant classes are logged one by one; this reports the base classes.
                ResolveFor(Conditions.None, log: true);
            }

            var isStale = false;

            foreach (var propertyName in ReadBackProperties)
            {
                // The value of the previous state must not be read as if it were the element's own.
                if (values.Contains(propertyName) && !resolved.Values.ContainsKey(propertyName))
                {
                    values.Release(propertyName);
                    isStale = true;
                }
            }

            return isStale ? ResolveFor(active) : resolved;
        }

        // Looks at every variant class on its own, whether or not it applies yet, so that a property is on the right
        // priority from the start and mistakes are reported before the pointer happens to reach the element.
        private void FindVariantProperties(bool log)
        {
            variantProperties.Clear();
            propertiesByVariantClass.Clear();

            foreach (var token in tokens)
            {
                if (token.Conditions == Conditions.None || propertiesByVariantClass.ContainsKey(token.Raw))
                {
                    continue;
                }

                var resolved = Resolve(element, [token], log);
                propertiesByVariantClass[token.Raw] = resolved.Values.Keys.ToArray();
                variantProperties.UnionWith(resolved.Values.Keys);

                if (!log)
                {
                    continue;
                }

                foreach (var (propertyName, raw) in resolved.Values)
                {
                    values.TryFindProperty(propertyName, raw, out _);
                }

                if (resolved.ObjectPosition is { } position && element is not Image)
                {
                    SyncObjectPosition(element, position);
                }
            }
        }

        // Some classes only have an effect together with another one (hover:from-red-500 needs a direction from the
        // base), so the properties they change show up as a difference.
        private void AddDifferences(Dictionary<string, object> baseValues, Dictionary<string, object> current)
        {
            if (ReferenceEquals(baseValues, current))
            {
                return;
            }

            foreach (var propertyName in baseValues.Keys.Union(current.Keys))
            {
                if (!IsSameValue(baseValues.GetValueOrDefault(propertyName), current.GetValueOrDefault(propertyName)))
                {
                    variantProperties.Add(propertyName);
                }
            }
        }

        private void Write(Dictionary<string, object> resolved, bool reassert)
        {
            // CSS animates a change with the transition of the state being entered.
            WriteOne(TransitionsName, resolved, reassert);

            foreach (var propertyName in resolved.Keys)
            {
                if (propertyName != TransitionsName)
                {
                    WriteOne(propertyName, resolved, reassert);
                }
            }

            foreach (var propertyName in values.Names.Where(name => !resolved.ContainsKey(name)).ToArray())
            {
                values.Release(propertyName);
            }
        }

        private void WriteOne(string propertyName, Dictionary<string, object> resolved, bool reassert)
        {
            if (!resolved.TryGetValue(propertyName, out var raw) ||
                !values.Set(propertyName, raw, tracker is not null && variantProperties.Contains(propertyName), reassert))
            {
                values.Release(propertyName);
            }
        }

        private void UpdateParts(Dictionary<string, object> current, Conditions active, bool reassert)
        {
            if (tracker is null || element is not TemplatedControl control)
            {
                parts?.Dispose();
                parts = null;
                return;
            }

            parts ??= new TemplateParts(control, () => Update(UpdateReason.SurroundingsChanged));

            // dark: alone is another set of base classes, so the theme keeps its own hover and pressed look as it does
            // for classes without a variant.
            var states = active & ~Conditions.Dark;
            var baseValues = states == Conditions.None ? current : ResolveFor(active & Conditions.Dark).Values;
            var changedByVariant = new Dictionary<string, object>(StringComparer.Ordinal);

            foreach (var propertyName in ThemedPartProperties)
            {
                var isChanged =
                    tokens.Any(token =>
                        (token.Conditions & states) != 0 &&
                        (token.Conditions & ~active) == 0 &&
                        propertiesByVariantClass[token.Raw].Contains(propertyName)) ||
                    !IsSameValue(baseValues.GetValueOrDefault(propertyName), current.GetValueOrDefault(propertyName));

                if (isChanged && values.ValueOf(propertyName) is { } value)
                {
                    changedByVariant[propertyName] = value;
                }
            }

            parts.Apply(changedByVariant, reassert);
        }
    }

    /// <summary>
    /// Properties that themes set on a template part instead of leaving them to the control.
    /// </summary>
    private static readonly string[] ThemedPartProperties =
        ["Background", "Foreground", "BorderBrush", "BorderThickness", "CornerRadius", "BoxShadow"];

    /// <summary>
    /// Repeats what a variant changes on the parts that draw a control. Built-in themes set these properties on the part
    /// itself for :pointerover, :pressed or :focus (FluentTheme gives a focused TextBox a 2px PART_BorderElement), which
    /// hides the value of the control.
    /// </summary>
    private sealed class TemplateParts : IDisposable
    {
        private static readonly (string Name, Type Type)[] KnownParts =
        [
            ("PART_ContentPresenter", typeof(ContentPresenter)),
            ("PART_BorderElement", typeof(Border)),
        ];

        private readonly TemplatedControl control;
        private readonly Action templateChanged;
        private List<(Control Part, AppliedValues Values)>? found;

        public TemplateParts(TemplatedControl control, Action templateChanged)
        {
            this.control = control;
            this.templateChanged = templateChanged;
            control.TemplateApplied += OnTemplateApplied;
        }

        public void Apply(Dictionary<string, object> changed, bool reassert)
        {
            if (found is null)
            {
                if (changed.Count == 0)
                {
                    return;
                }

                found = FindParts();
            }

            foreach (var (part, values) in found)
            {
                foreach (var (propertyName, value) in changed)
                {
                    if (FindKeywordProperty(part.GetType(), propertyName) is not null)
                    {
                        values.Set(propertyName, value, asTrigger: true, reassert);
                    }
                }

                foreach (var propertyName in values.Names.Where(name => !changed.ContainsKey(name)).ToArray())
                {
                    values.Release(propertyName);
                }
            }
        }

        public void Dispose()
        {
            control.TemplateApplied -= OnTemplateApplied;
            Forget();
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        {
            Forget();
            templateChanged();
        }

        private void Forget()
        {
            found?.ForEach(static part => part.Values.ReleaseAll());
            found = null;
        }

        // The exact type matters: a ScrollContentPresenter has the same name but is not what draws the control.
        private List<(Control, AppliedValues)> FindParts() => control
            .GetVisualDescendants()
            .OfType<Control>()
            .Where(part => part.TemplatedParent == control && Array.Exists(KnownParts, known => known.Name == part.Name && known.Type == part.GetType()))
            .Select(part => (part, new AppliedValues(part)))
            .ToList();
    }
}
