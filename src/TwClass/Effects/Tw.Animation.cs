using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Styling;
using Avalonia.VisualTree;
using TwClass.Theme;

namespace TwClass;

public partial class Tw
{
    // animate-* runs the @keyframes of the theme. Avalonia's own keyframes have one easing for the whole round and cannot
    // start from the value that the element has, so Avalonia only counts the time here.
    private static readonly AttachedProperty<AnimationRunner?> AnimationRunnerProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, AnimationRunner?>("AnimationRunner");

    /// <summary>
    /// How long the animations of an element have been running, in milliseconds. Less than 0 when they are not.
    /// </summary>
    private static readonly AttachedProperty<double> AnimationTimeProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, double>("AnimationTime", -1);

    /// <summary>
    /// The animations by the text of the CSS property, null for a text that is not valid.
    /// </summary>
    private static readonly ConcurrentDictionary<string, IReadOnlyList<CssAnimation>?> ParsedAnimations = new(StringComparer.Ordinal);

    private static readonly ConditionalWeakTable<CssKeyframes, KeyframeTracks> TracksOfKeyframes = [];

    /// <summary>
    /// The names of the @keyframes that an element runs, or null for none.
    /// </summary>
    internal static string? GetActiveAnimation(AvaloniaObject element) =>
        element.GetValue(AnimationRunnerProperty) is { } runner ? string.Join(", ", runner.Animations.Select(static animation => animation.Css.Name)) : null;

    internal static Exception? GetAnimationError(AvaloniaObject element) => element.GetValue(AnimationRunnerProperty)?.LastError;

    internal static bool IsAnimationRunning(AvaloniaObject element) => element.GetValue(AnimationRunnerProperty)?.IsRunning == true;

    // Returns true for animate-* tokens. The list is empty for animate-none.
    private static bool TryParseAnimationUtility(string token, out IReadOnlyList<CssAnimation> animations)
    {
        animations = [];

        if (!TryStripPrefix(token, "animate-", out var name))
        {
            return false;
        }

        if (name == CssAnimation.None)
        {
            return true;
        }

        // As in Tailwind, an underscore in brackets is a space unless a backslash is in front of it.
        var text = TryUnwrapArbitrary(name, out var content)
            ? content.Replace(@"\_", "\n", StringComparison.Ordinal).Replace('_', ' ').Replace('\n', '_')
            : ThemeVariables.FindDefaultAnimation(name);

        if (text is null || ParsedAnimations.GetOrAdd(text, static css => CssAnimation.Parse(css)) is not { } found)
        {
            return false;
        }

        animations = found;
        return true;
    }

    /// <summary>
    /// The first name without @keyframes, or null. As in CSS, nothing moves then.
    /// </summary>
    private static string? FindMissingKeyframes(IReadOnlyList<CssAnimation> animations) =>
        animations.FirstOrDefault(static animation => animation.Name != CssAnimation.None && ThemeVariables.Current.FindKeyframes(animation.Name) is null)?.Name;

    private static void SyncAnimation(AvaloniaObject element, IReadOnlyList<CssAnimation> animations)
    {
        var current = element.GetValue(AnimationRunnerProperty);

        if (current is null && animations.Count == 0)
        {
            return;
        }

        var found = animations
            .Select(static css => (Css: css, Keyframes: ThemeVariables.Current.FindKeyframes(css.Name)))
            .Where(static item => item.Keyframes is not null)
            .Select(static item => new RunningAnimation(item.Css, item.Keyframes!.Text, TracksOfKeyframes.GetValue(item.Keyframes, static keyframes => new KeyframeTracks(keyframes))))
            .ToArray();

        if (current is not null && current.Animations.SequenceEqual(found))
        {
            current.Refresh();
            return;
        }

        current?.Dispose();
        element.SetValue(AnimationRunnerProperty, found.Length > 0 && element is Visual visual ? new AnimationRunner(visual, found) : null);
    }

    // A transform is applied in the coordinates of the parent, so clockwise is the other way around in a mirrored one.
    private static bool IsTurnedAround(Visual visual) => SidesOf(visual, isOutside: true).IsLeftOnRight;

    /// <summary>
    /// The steps of @keyframes for each property.
    /// </summary>
    private sealed class KeyframeTracks(CssKeyframes keyframes)
    {
        public KeyframeTrack<double> Opacity { get; } = new(
            keyframes.Steps.Where(static step => step.Opacity is not null)
                .Select(static step => new KeyframeStep<double>(step.Offset, step.Opacity!.Value, EasingOf(step))));

        public KeyframeTrack<IReadOnlyList<TransformFunction>> Transform { get; } = new(
            keyframes.Steps.Where(static step => step.Transform is not null)
                .Select(static step => new KeyframeStep<IReadOnlyList<TransformFunction>>(step.Offset, FunctionsOf(step.Transform!), EasingOf(step))));

        private static Easing? EasingOf(CssKeyframe step) => step.Easing is null ? null : FindCssEasing(step.Easing);

        private static IReadOnlyList<TransformFunction> FunctionsOf(string transform) =>
            TryParseTransformFunctions(transform == CssAnimation.None ? transform : $"[{VariableClass.WithoutSpaces(transform)}]", out var functions) ? functions : [];
    }

    private static Easing FindCssEasing(string css) => ParseArbitraryEasing(VariableClass.WithoutSpaces(css)) ?? EaseLinear;

    /// <param name="Offset">The place, from 0 to 1.</param>
    /// <param name="Value">The value at that place.</param>
    /// <param name="Easing">The easing up to the next step, or null for that of the animation.</param>
    private readonly record struct KeyframeStep<T>(double Offset, T Value, Easing? Easing);

    private sealed class KeyframeTrack<T>(IEnumerable<KeyframeStep<T>> steps)
    {
        private readonly KeyframeStep<T>[] _steps = [.. steps];

        public bool IsEmpty => _steps.Length == 0;

        /// <summary>
        /// The value at a place. As in CSS, the start and the end are the value that the element has without the animation
        /// when there is no step for them.
        /// </summary>
        public T ValueAt(double place, T own, Easing easing, Func<T, T, double, T> mix)
        {
            var next = Array.FindIndex(_steps, step => step.Offset > place);
            var end = next >= 0 ? _steps[next] : _steps[^1].Offset < 1 ? new KeyframeStep<T>(1, own, null) : _steps[^1];
            var start = next == 0 ? new KeyframeStep<T>(0, own, null) : _steps[next < 0 ? _steps.Length - 1 : next - 1];

            return end.Offset <= start.Offset || place >= end.Offset
                ? end.Value
                : mix(start.Value, end.Value, (start.Easing ?? easing).Ease((place - start.Offset) / (end.Offset - start.Offset)));
        }
    }

    /// <summary>
    /// One animation of an element. Two are the same when they have the same CSS.
    /// </summary>
    private sealed class RunningAnimation(CssAnimation css, string keyframes, KeyframeTracks tracks) : IEquatable<RunningAnimation>
    {
        private readonly string _keyframes = keyframes;

        public CssAnimation Css { get; } = css;

        public KeyframeTracks Tracks { get; } = tracks;

        public Easing Easing { get; } = FindCssEasing(css.Easing);

        /// <summary>
        /// When it stands still for good, which can be never.
        /// </summary>
        public double End => Css.IsPaused || Css.Duration == 0 || Css.Rounds == 0 ? (Css.IsPaused ? 0 : Math.Max(0, Css.Delay)) : Math.Max(0, Css.Delay + (Css.Duration * Css.Rounds));

        /// <summary>
        /// Finds the place in the keyframes at a time, or null while the animation has no effect.
        /// </summary>
        public double? PlaceAt(double time)
        {
            var running = (Css.IsPaused ? 0 : time) - Css.Delay;
            var length = Css.Duration == 0 || Css.Rounds == 0 ? 0 : Css.Duration * Css.Rounds;
            double rounds;

            if (running < 0)
            {
                if (Css.Fill is not ("backwards" or "both"))
                {
                    return null;
                }

                rounds = 0;
            }
            else if (running >= length)
            {
                if (Css.Fill is not ("forwards" or "both"))
                {
                    return null;
                }

                rounds = double.IsInfinity(Css.Rounds) ? 1 : Css.Rounds;
            }
            else
            {
                rounds = running / Css.Duration;
            }

            var round = Math.Floor(rounds);
            var place = rounds - round;

            // At the very end, it is at the end of the last round and not at the start of another one.
            if (running >= length && place == 0 && rounds > 0)
            {
                (round, place) = (round - 1, 1);
            }

            var isBackwards = Css.Direction switch
            {
                "reverse" => true,
                "alternate" => round % 2 == 1,
                "alternate-reverse" => round % 2 == 0,
                _ => false,
            };

            return isBackwards ? 1 - place : place;
        }

        public bool Equals(RunningAnimation? other) => other is not null && other.Css == Css && other._keyframes == _keyframes;

        public override bool Equals(object? obj) => Equals(obj as RunningAnimation);

        public override int GetHashCode() => HashCode.Combine(Css, _keyframes);
    }

    /// <summary>
    /// Runs the animations of an element while it is in a window and visible. They start again when it comes back, as after
    /// display: none in CSS.
    /// </summary>
    private sealed class AnimationRunner : IDisposable
    {
        /// <summary>
        /// Avalonia needs an end. After these 100 days, an endless animation starts again.
        /// </summary>
        private static readonly TimeSpan Endless = TimeSpan.FromDays(100);

        private readonly Visual _visual;
        private readonly bool _movesOpacity;
        private readonly bool _movesTransform;
        private CancellationTokenSource? _cancellation;
        private double _time;

        /// <summary>
        /// The element and everything around it, while it is in a window.
        /// </summary>
        private Visual[] _path = [];
        private AnimatedValue<double>? _opacity;

        /// <summary>
        /// Lies over the transform of the element, which other elements can share.
        /// </summary>
        private AnimatedValue<ITransform?>? _transform;
        private MatrixTransform? _matrix;

        public AnimationRunner(Visual visual, IReadOnlyList<RunningAnimation> animations)
        {
            _visual = visual;
            Animations = animations;
            _movesOpacity = animations.Any(static animation => !animation.Tracks.Opacity.IsEmpty);
            _movesTransform = animations.Any(static animation => !animation.Tracks.Transform.IsEmpty);
            visual.AttachedToVisualTree += OnAttached;
            visual.DetachedFromVisualTree += OnDetached;
            visual.PropertyChanged += OnPropertyChanged;

            if (visual.IsAttachedToVisualTree())
            {
                Enter();
            }
        }

        public IReadOnlyList<RunningAnimation> Animations { get; }

        public bool IsRunning { get; private set; }

        public Exception? LastError { get; private set; }

        public void Dispose()
        {
            _visual.AttachedToVisualTree -= OnAttached;
            _visual.DetachedFromVisualTree -= OnDetached;
            _visual.PropertyChanged -= OnPropertyChanged;
            Leave();
        }

        /// <summary>
        /// Shows the same moment again with the values that the element has now.
        /// </summary>
        public void Refresh()
        {
            if (IsRunning)
            {
                Show(_time);
            }
        }

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == AnimationTimeProperty)
            {
                // Avalonia takes the time away at the end.
                if (IsRunning && e.GetNewValue<double>() is >= 0 and var time)
                {
                    Show(time);
                }
            }
            else if (e.Property == Visual.BoundsProperty && _movesTransform)
            {
                // Percentages are parts of the size.
                Refresh();
            }
        }

        private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Enter();

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Leave();

        private void Enter()
        {
            Leave();

            // The event for this is internal in Avalonia. The ones around the element stay the same until it leaves.
            _path = [.. _visual.GetSelfAndVisualAncestors()];
            Array.ForEach(_path, visual => visual.PropertyChanged += OnPathChanged);
            Start();
        }

        private void Leave()
        {
            Array.ForEach(_path, visual => visual.PropertyChanged -= OnPathChanged);
            _path = [];
            Stop();
        }

        private void OnPathChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.IsVisibleProperty && IsVisible != IsRunning)
            {
                Start();
            }
        }

        private bool IsVisible => Array.TrueForAll(_path, static visual => visual.IsVisible);

        private void Start()
        {
            Stop();

            if (!IsVisible)
            {
                return;
            }

            IsRunning = true;

            // At once, so that nothing shows without the animation first.
            Show(0);
            var end = Animations.Max(static animation => animation.End);

            if (end > 0)
            {
                _cancellation = new CancellationTokenSource();
                _ = RunAsync(end, _cancellation.Token);
            }
        }

        private async Task RunAsync(double end, CancellationToken token)
        {
            var isEndless = end >= Endless.TotalMilliseconds;
            var length = isEndless ? Endless : TimeSpan.FromMilliseconds(end);

            var clock = new Animation
            {
                Duration = length,
                Easing = new LinearEasing(),
                Children =
                {
                    new KeyFrame { Cue = new Cue(0), Setters = { new Setter(AnimationTimeProperty, 0d) } },
                    new KeyFrame { Cue = new Cue(1), Setters = { new Setter(AnimationTimeProperty, length.TotalMilliseconds) } },
                },
            };

            try
            {
                do
                {
                    await clock.RunAsync(_visual, token);
                }
                while (isEndless && !token.IsCancellationRequested);

                if (!token.IsCancellationRequested)
                {
                    Show(end);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                LastError = exception;
            }
        }

        private void Stop()
        {
            IsRunning = false;
            _cancellation?.Cancel();
            _cancellation?.Dispose();
            _cancellation = null;
            ShowOpacity(null);
            ShowTransform(null);
        }

        private void Show(double time)
        {
            _time = time;

            if (_movesOpacity)
            {
                ShowOpacity(OpacityAt(time));
            }

            if (_movesTransform)
            {
                ShowTransform(TransformAt(time));
            }
        }

        private double? OpacityAt(double time)
        {
            double? opacity = null;

            // Each one starts from what the ones before it leave, and the last one counts.
            foreach (var animation in Animations)
            {
                if (!animation.Tracks.Opacity.IsEmpty && animation.PlaceAt(time) is { } place)
                {
                    var own = opacity ?? _visual.GetBaseValue(Visual.OpacityProperty).GetValueOrDefault(1d);
                    opacity = Math.Clamp(animation.Tracks.Opacity.ValueAt(place, own, animation.Easing, Between), 0, 1);
                }
            }

            return opacity;
        }

        private Matrix? TransformAt(double time)
        {
            var own = _visual.GetBaseValue(Visual.RenderTransformProperty).GetValueOrDefault();

            // The classes for translate, rotate and scale set other CSS properties than the one of the animation.
            var state = own is null ? NoTransform : own is TransformOperations operations ? SourceOf(operations) : null;
            var isMirrored = IsTurnedAround(_visual);
            IReadOnlyList<TransformFunction>? functions = null;

            foreach (var animation in Animations)
            {
                if (!animation.Tracks.Transform.IsEmpty && animation.PlaceAt(time) is { } place)
                {
                    // The transform of the element is mirrored already.
                    var before = functions ?? (state is null || ReferenceEquals(state, NoTransform) ? [] : [.. Mirror(state.OwnFunctions)]);
                    functions = animation.Tracks.Transform.ValueAt(place, before, animation.Easing, Mix);
                }
            }

            if (functions is null)
            {
                return null;
            }

            var moved = (state ?? NoTransform) with { Functions = new ValueList<TransformFunction>([.. Mirror(functions).Select(Resolve)]) };

            if (moved.Is3D && moved.Projection is null)
            {
                moved.Projection = ProjectionOf(_visual, null);
            }

            // The animation cannot change a transform of the application, so it moves the element with it.
            return state is null ? MatrixOf(moved) * own!.Value : MatrixOf(moved);

            IEnumerable<TransformFunction> Mirror(IReadOnlyList<TransformFunction> list) =>
                isMirrored ? list.Select(static function => function.Mirror()) : list;
        }

        private IReadOnlyList<TransformFunction> Mix(IReadOnlyList<TransformFunction> from, IReadOnlyList<TransformFunction> to, double progress)
        {
            TransformFunction[] start = [.. from.Select(Resolve)], end = [.. to.Select(Resolve)];

            if (TryInterpolateFunctions(start, end, progress, out var functions))
            {
                return functions;
            }

            // As in CSS, only what follows the first two that do not match is mixed as a whole.
            var same = 0;

            while (same < Math.Min(start.Length, end.Length) && start[same].Towards(end[same], progress) is not null)
            {
                same++;
            }

            var matrix = TransformOperations.Interpolate(Combine(start), Combine(end), progress).Value;
            return
            [
                .. start.Take(same).Select((function, index) => function.Towards(end[index], progress)!),
                new MatrixFunction(new ValueList<double>(
                    matrix.M11, matrix.M12, 0, matrix.M13, matrix.M21, matrix.M22, 0, matrix.M23, 0, 0, 1, 0, matrix.M31, matrix.M32, 0, matrix.M33)),
            ];

            TransformOperations Combine(TransformFunction[] list)
            {
                var builder = new TransformOperations.Builder(1);
                builder.AppendMatrix(MatrixOf(new TransformState { Functions = new ValueList<TransformFunction>(list[same..]) }));
                return builder.Build();
            }
        }

        private TransformFunction Resolve(TransformFunction function) =>
            function is TranslateFunction { IsRelative: true } translation ? translation.Resolve(_visual.Bounds.Size) : function;

        private void ShowOpacity(double? opacity)
        {
            if (opacity is not { } value)
            {
                _opacity?.Dispose();
                _opacity = null;
                return;
            }

            _opacity ??= new AnimatedValue<double>(_visual, Visual.OpacityProperty, value);
            _opacity.Set(value);
        }

        private void ShowTransform(Matrix? matrix)
        {
            if (matrix is not { } value)
            {
                _transform?.Dispose();
                (_transform, _matrix) = (null, null);
                return;
            }

            if (_matrix is null)
            {
                _matrix = new MatrixTransform(value);
                _transform = new AnimatedValue<ITransform?>(_visual, Visual.RenderTransformProperty, _matrix);
            }

            _matrix.Matrix = value;
        }
    }

    /// <summary>
    /// Gives a property a value over the one that the element has, until it is disposed.
    /// </summary>
    private sealed class AnimatedValue<T> : IObservable<T>, IDisposable
    {
        private readonly IDisposable _binding;
        private IObserver<T>? _observer;
        private T _value;

        public AnimatedValue(AvaloniaObject element, StyledProperty<T> property, T value)
        {
            _value = value;
            _binding = element.Bind(property, this, BindingPriority.Animation);
        }

        public void Set(T value)
        {
            if (!EqualityComparer<T>.Default.Equals(_value, value))
            {
                _value = value;
                _observer?.OnNext(value);
            }
        }

        public IDisposable Subscribe(IObserver<T> observer)
        {
            _observer = observer;
            observer.OnNext(_value);
            return new Unsubscriber(this);
        }

        public void Dispose() => _binding.Dispose();

        private sealed class Unsubscriber(AnimatedValue<T> value) : IDisposable
        {
            public void Dispose() => value._observer = null;
        }
    }
}
