using System.Globalization;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;

namespace TailwindCSS.Avalonia;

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

        public double DurationMs { get; set; } = DefaultDurationMs;

        public double DelayMs { get; set; }

        public Easing Easing { get; set; } = DefaultEasing;

        // Whether the class list set the value explicitly; animate-* only overrides its defaults when it did.
        public bool HasDuration { get; set; }

        public bool HasDelay { get; set; }

        public bool HasEasing { get; set; }

        private bool IsInherited { get; set; }

        /// <summary>
        /// Starts a new variant layer. Its transition-* replaces the properties chosen so far, as transition-property
        /// is one CSS property.
        /// </summary>
        public void BeginLayer() => IsInherited = true;

        /// <summary>
        /// Adds the properties of a transition-* class.
        /// </summary>
        public void Animate(IEnumerable<string> propertyNames)
        {
            if (IsInherited)
            {
                Properties.Clear();
                IsInherited = false;
            }

            HasTransition = true;
            Properties.AddRange(propertyNames.Except(Properties).ToArray());
        }

        public void AnimateNothing()
        {
            Animate([]);
            Properties.Clear();
        }
    }

    /// <summary>
    /// How long a transition takes when no duration-* class says otherwise.
    /// </summary>
    private const double DefaultDurationMs = 150;

    private static readonly Easing EaseLinear = new LinearEasing();
    private static readonly Easing EaseIn = new SplineEasing(0.4, 0, 1, 1);
    private static readonly Easing EaseOut = new SplineEasing(0, 0, 0.2, 1);
    private static readonly Easing EaseInOut = new SplineEasing(0.4, 0, 0.2, 1);

    /// <summary>
    /// The easing of a transition when no ease-* class says otherwise.
    /// </summary>
    private static readonly Easing DefaultEasing = EaseInOut;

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
                state.DurationMs = DefaultDurationMs;
                state.HasDuration = false;
                return true;
            case "ease-initial":
                state.Easing = DefaultEasing;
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
            var factor = 1d;

            if (inner.EndsWith("ms", StringComparison.Ordinal))
            {
                inner = inner[..^2];
            }
            else if (inner.EndsWith('s'))
            {
                inner = inner[..^1];
                factor = 1000;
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
