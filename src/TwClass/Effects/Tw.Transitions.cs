using System.Globalization;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    // transition-*, duration-*, ease-* and delay-* collect into one Transitions collection on the element. Avalonia
    // animates a property when its value changes and a Transition exists for that exact property, so the property
    // list is resolved against the element type (Border.Background and TextBlock.Background are different properties).
    private sealed class TransitionState
    {
        public bool HasTransition { get; set; }

        /// <summary>
        /// The names of the Avalonia properties to animate.
        /// </summary>
        public List<string> Properties { get; } = [];

        public double DurationMs { get; set; } = TransitionDefaults.Current.DurationMs;

        public double DelayMs { get; set; }

        public Easing Easing { get; set; } = TransitionDefaults.Current.Easing;

        // Whether the class list set the value explicitly; animate-* only overrides its defaults when it did.
        public bool HasDuration { get; set; }

        public bool HasDelay { get; set; }

        public bool HasEasing { get; set; }

        /// <summary>
        /// Takes the properties of a transition-* class. They replace those of an earlier one, as transition-property is one
        /// CSS property.
        /// </summary>
        public void Animate(IEnumerable<string> propertyNames)
        {
            HasTransition = true;
            Properties.Clear();
            Properties.AddRange(propertyNames.Distinct());
        }

        public void AnimateNothing() => Animate([]);
    }

    private static readonly Easing EaseLinear = new LinearEasing();
    private static readonly Easing EaseIn = new SplineEasing(0.4, 0, 1, 1);
    private static readonly Easing EaseOut = new SplineEasing(0, 0, 0.2, 1);
    private static readonly Easing EaseInOut = new SplineEasing(0.4, 0, 0.2, 1);

    /// <summary>
    /// How a transition runs when no duration-* or ease-* class says otherwise: the --default-transition-* variables.
    /// </summary>
    private sealed record TransitionDefaults(ThemeVariables Theme, double DurationMs, Easing Easing)
    {
        private static TransitionDefaults? _current;

        public static TransitionDefaults Current =>
            _current is { } known && known.Theme == ThemeVariables.Current ? known : _current = Read(ThemeVariables.Current);

        private static TransitionDefaults Read(ThemeVariables theme)
        {
            // Without a value that is right, CSS has its own initial values.
            var duration = IsDefault(ThemeNamespace.TransitionDuration) ? 150
                : TextOf("duration", ThemeNamespace.TransitionDuration) is { } time && TryParseMilliseconds($"[{time.Split(',')[0]}]", out var milliseconds) ? milliseconds
                : 0;
            var easing = IsDefault(ThemeNamespace.TransitionEasing) ? EaseInOut
                : (TextOf("ease", ThemeNamespace.TransitionEasing) is { } function ? ParseArbitraryEasing(function) : null) ?? ParseArbitraryEasing("ease")!;
            return new TransitionDefaults(theme, duration, easing);

            bool IsDefault(string name) => !theme.IsChanged(name) && !theme.IsRemoved(name);

            string? TextOf(string root, string name) =>
                theme.TryGetValue(name, out var value, out _) && VariableUses.Find(root, string.Empty)!.Takes(value) ? VariableClass.WithoutSpaces(value.Text) : null;
        }
    }

    private static readonly string[] ColorTransitions = ["Background", "Foreground", BorderBrushName];

    private static readonly string[] AllTransitions = [.. ColorTransitions, "Opacity", RenderTransformName, BoxShadowName];

    /// <summary>
    /// The Avalonia properties that stand for the CSS properties in transition-[...]. An element only animates the ones it
    /// has. Avalonia keeps all sides of a margin, padding or border in one property, and all of the transform, too.
    /// </summary>
    private static readonly Dictionary<string, string[]> TransitionProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        ["all"] = AllTransitions,
        ["background"] = ["Background"],
        ["background-color"] = ["Background"],
        ["color"] = ["Foreground"],
        ["border-color"] = [BorderBrushName],
        ["caret-color"] = ["CaretBrush"],
        ["fill"] = ["Fill"],
        ["stroke"] = ["Stroke"],
        ["stroke-width"] = ["StrokeThickness"],
        ["opacity"] = ["Opacity"],
        ["box-shadow"] = [BoxShadowName],
        ["text-shadow"] = [EffectName],
        ["filter"] = [EffectName],
        ["backdrop-filter"] = ["BackdropEffect"],
        ["transform"] = [RenderTransformName],
        ["translate"] = [RenderTransformName],
        ["rotate"] = [RenderTransformName],
        ["scale"] = [RenderTransformName],
        ["transform-origin"] = ["RenderTransformOrigin"],
        ["width"] = ["Width"],
        ["min-width"] = ["MinWidth"],
        ["max-width"] = ["MaxWidth"],
        ["height"] = ["Height"],
        ["min-height"] = ["MinHeight"],
        ["max-height"] = ["MaxHeight"],
        ["margin"] = ["Margin"],
        ["margin-top"] = ["Margin"],
        ["margin-right"] = ["Margin"],
        ["margin-bottom"] = ["Margin"],
        ["margin-left"] = ["Margin"],
        ["padding"] = ["Padding"],
        ["padding-top"] = ["Padding"],
        ["padding-right"] = ["Padding"],
        ["padding-bottom"] = ["Padding"],
        ["padding-left"] = ["Padding"],
        ["border-width"] = ["BorderThickness"],
        ["border-radius"] = [CornerRadiusName],
        ["gap"] = ["ColumnSpacing", "RowSpacing", "ItemSpacing", "LineSpacing", "Spacing"],
        ["inset"] = ["Canvas.Left", "Canvas.Top", "Canvas.Right", "Canvas.Bottom"],
        ["left"] = [CanvasScreenLeft],
        ["top"] = ["Canvas.Top"],
        ["right"] = [CanvasScreenRight],
        ["bottom"] = ["Canvas.Bottom"],
        ["font-size"] = ["FontSize"],
        ["letter-spacing"] = ["LetterSpacing"],
        ["line-height"] = ["LineHeight"],
    };

    private static bool TryApplyTransitionToken(string token, TransitionState state)
    {
        if (TryStripPrefix(token, "ease-", out var curve) && TryUnwrapArbitrary(curve, out var function))
        {
            if (ParseArbitraryEasing(function) is not { } easing)
            {
                return false;
            }

            state.Easing = easing;
            state.HasEasing = true;
            return true;
        }

        if (token.Contains(':') || token.Contains('('))
        {
            return false;
        }

        if (TryStripPrefix(token, "transition-", out var transition) && TryUnwrapArbitrary(transition, out var list))
        {
            return TryApplyTransitionList(list, state);
        }

        switch (token)
        {
            case "transition":
            case "transition-all":
                state.Animate(AllTransitions);
                return true;
            case "transition-colors":
                state.Animate(ColorTransitions);
                return true;
            case "transition-opacity":
                state.Animate(["Opacity"]);
                return true;
            case "transition-transform":
                state.Animate([RenderTransformName]);
                return true;
            case "transition-shadow":
                state.Animate([BoxShadowName]);
                return true;
            case "transition-none":
                state.AnimateNothing();
                return true;
            case "duration-initial":
                state.DurationMs = TransitionDefaults.Current.DurationMs;
                state.HasDuration = false;
                return true;
            case "ease-initial":
                state.Easing = TransitionDefaults.Current.Easing;
                state.HasEasing = false;
                return true;
            case "ease-linear":
                state.Easing = EaseLinear;
                state.HasEasing = true;
                return true;
            case "ease-in":
                state.Easing = EaseIn;
                state.HasEasing = true;
                return true;
            case "ease-out":
                state.Easing = EaseOut;
                state.HasEasing = true;
                return true;
            case "ease-in-out":
                state.Easing = EaseInOut;
                state.HasEasing = true;
                return true;
        }

        if (token.StartsWith("duration-", StringComparison.Ordinal) && TryParseMilliseconds(token["duration-".Length..], out var duration))
        {
            state.DurationMs = duration;
            state.HasDuration = true;
            return true;
        }

        if (token.StartsWith("delay-", StringComparison.Ordinal) && TryParseMilliseconds(token["delay-".Length..], out var delay))
        {
            state.DelayMs = delay;
            state.HasDelay = true;
            return true;
        }

        return false;
    }

    // The names of CSS properties with commas in between. As in CSS, a name that stands for nothing here does no harm next to
    // others, but the class is reported when none of them does.
    private static bool TryApplyTransitionList(string list, TransitionState state)
    {
        if (list == "none")
        {
            state.AnimateNothing();
            return true;
        }

        var known = list.Split(',')
            .Select(static name => TransitionProperties.GetValueOrDefault(name.Trim('_')))
            .OfType<string[]>()
            .ToArray();

        if (known.Length == 0)
        {
            return false;
        }

        state.Animate(known.SelectMany(static names => names));
        return true;
    }

    // Milliseconds: a bare non-negative integer (duration-300) or an arbitrary value such as duration-[250ms] or duration-[0.5s].
    private static bool TryParseMilliseconds(string value, out double milliseconds)
    {
        milliseconds = default;

        if (TryUnwrapArbitrary(value, out var inner))
        {
            double factor;

            if (inner.EndsWith("ms", StringComparison.Ordinal))
            {
                inner = inner[..^2];
                factor = 1;
            }
            else if (inner.EndsWith('s'))
            {
                inner = inner[..^1];
                factor = 1000;
            }
            else
            {
                // As in CSS, a time needs a unit, also when it is 0.
                return false;
            }

            if (TryParseNumber(inner, out var number))
            {
                milliseconds = number * factor;
                return true;
            }

            return false;
        }

        if (value.Length > 0 &&
            value.All(char.IsAsciiDigit) &&
            double.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out milliseconds))
        {
            return true;
        }

        return false;
    }

    private static Transitions BuildTransitions(AvaloniaObject element, TransitionState state, IEnumerable<string> properties)
    {
        var transitions = new Transitions();

        foreach (var propertyName in properties)
        {
            if (FindKeywordProperty(element.GetType(), propertyName) is { IsDirect: false } property && CreateTransition(property) is { } transition)
            {
                transition.Property = property;
                transition.Duration = TimeSpan.FromMilliseconds(state.DurationMs);
                transition.Delay = TimeSpan.FromMilliseconds(state.DelayMs);
                transition.Easing = state.Easing;
                transitions.Add(transition);
            }
        }

        return transitions;
    }

    private static TransitionBase? CreateTransition(AvaloniaProperty property)
    {
        var type = property.PropertyType;

        return typeof(IBrush).IsAssignableFrom(type) ? new BrushTransition()
            : property == Visual.OpacityProperty ? new DoubleTransition()
            : type == typeof(double) ? new LengthTransition(canBeNegative: property.OwnerType == typeof(Canvas) || property.Name == "LetterSpacing")
            : type == typeof(ITransform) ? new TransformTransition()
            : type == typeof(BoxShadows) ? new BoxShadowsTransition()
            : type == typeof(IEffect) ? new EffectTransition()
            : type == typeof(Thickness) ? new ThicknessTransition()
            : type == typeof(CornerRadius) ? new CornerRadiusTransition()
            : type == typeof(RelativePoint) ? new RelativePointTransition()
            : null;
    }

    /// <summary>
    /// Animates a length. As in CSS, there is nothing between a length and auto, which is NaN in Avalonia, or no limit, which
    /// is infinite. Avalonia's own transition would hold such a value back until the end.
    /// </summary>
    private sealed class LengthTransition(bool canBeNegative) : InterpolatingTransitionBase<double>
    {
        protected override double Interpolate(double progress, double from, double to)
        {
            if (!double.IsFinite(from) || !double.IsFinite(to))
            {
                return to;
            }

            // An easing can go past both ends, where a size would become negative.
            var length = Between(from, to, progress);
            return canBeNegative ? length : Math.Max(length, 0);
        }
    }
}
