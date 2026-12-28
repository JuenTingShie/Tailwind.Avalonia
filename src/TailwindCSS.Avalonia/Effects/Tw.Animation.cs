using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    // animate-spin / ping / pulse / bounce run Tailwind's built-in keyframes with Avalonia's Animation. The animation
    // starts once the element is in the visual tree, restarts when it is re-attached, and stops when it is detached
    // or the class is removed (Avalonia then restores the property values the animation was overriding).
    private static readonly AttachedProperty<AnimationRunner?> AnimationRunnerProperty =
        AvaloniaProperty.RegisterAttached<Tw, AvaloniaObject, AnimationRunner?>("AnimationRunner");

    internal static string? GetActiveAnimation(AvaloniaObject element) => element.GetValue(AnimationRunnerProperty)?.Name;

    // The animation as it would run now (defaults plus duration-*/delay-*/ease-* overrides); used by tests.
    internal static Animation? GetAnimationDefinition(AvaloniaObject element) =>
        element.GetValue(AnimationRunnerProperty) is { } runner && element is Visual visual
            ? BuildAnimation(runner.Name, visual, runner.Timing)
            : null;

    internal static Exception? GetAnimationError(AvaloniaObject element) => element.GetValue(AnimationRunnerProperty)?.LastError;

    internal static bool IsAnimationRunning(AvaloniaObject element) => element.GetValue(AnimationRunnerProperty)?.IsRunning == true;

    // Returns true for animate-* tokens; the name is null for animate-none.
    private static bool TryParseAnimationUtility(string token, out string? name)
    {
        name = null;

        switch (token)
        {
            case "animate-none":
                return true;
            case "animate-spin":
            case "animate-ping":
            case "animate-pulse":
            case "animate-bounce":
                name = token["animate-".Length..];
                return true;
            default:
                return false;
        }
    }

    // duration-*, delay-* and ease-* from the same class list override the animation's default timing.
    private readonly record struct AnimationTiming(double? DurationMs, double? DelayMs, Easing? Easing);

    private static AnimationTiming TimingFrom(TransitionState? state) => state is null
        ? default
        : new AnimationTiming(
            state.HasDuration ? state.DurationMs : null,
            state.HasDelay ? state.DelayMs : null,
            state.HasEasing ? state.Easing : null);

    private static void SyncAnimation(AvaloniaObject element, string? name, AnimationTiming timing)
    {
        var current = element.GetValue(AnimationRunnerProperty);
        var isMirrored = name is not null && element is Visual moving && IsTurnedAround(moving);

        if (current is null ? name is null : current.Name == name && current.Timing == timing && current.IsMirrored == isMirrored)
        {
            return;
        }

        current?.Dispose();
        element.SetValue(AnimationRunnerProperty, null);

        if (name is not null && element is Visual visual)
        {
            element.SetValue(AnimationRunnerProperty, new AnimationRunner(visual, name, timing, isMirrored));
        }
    }

    // A transform is applied in the coordinates of the parent, so clockwise is the other way around in a mirrored one.
    private static bool IsTurnedAround(Visual visual) => SidesOf(visual, isOutside: true).IsLeftOnRight;

    private sealed class AnimationRunner : IDisposable
    {
        private readonly Visual _visual;
        private CancellationTokenSource? _cancellation;

        /// <summary>
        /// The transform that the animation moves, and the one of the element that is part of it.
        /// </summary>
        private TransformGroup? _transform;
        private Transform? _ownTransform;

        /// <summary>
        /// Takes <see cref="_transform"/> off again when it lies over a value of the element.
        /// </summary>
        private IDisposable? _transformHandle;

        public AnimationRunner(Visual visual, string name, AnimationTiming timing, bool isMirrored)
        {
            _visual = visual;
            Name = name;
            Timing = timing;
            IsMirrored = isMirrored;
            visual.AttachedToVisualTree += OnAttached;
            visual.DetachedFromVisualTree += OnDetached;
            visual.PropertyChanged += OnPropertyChanged;

            if (visual.IsAttachedToVisualTree())
            {
                Start();
            }
        }

        public string Name { get; }

        public AnimationTiming Timing { get; }

        /// <summary>
        /// Whether the parent was drawn mirrored when the animation started.
        /// </summary>
        public bool IsMirrored { get; }

        public bool IsRunning { get; private set; }

        public Exception? LastError { get; private set; }

        public void Dispose()
        {
            _visual.AttachedToVisualTree -= OnAttached;
            _visual.DetachedFromVisualTree -= OnDetached;
            _visual.PropertyChanged -= OnPropertyChanged;
            Stop();
        }

        // A class such as rotate-45 takes the place of the transform that the animation moves. This starts it again without.
        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.RenderTransformProperty && e.NewValue is null && IsRunning && Name != "pulse")
            {
                Start();
            }
        }

        private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Start();

        private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Stop();

        private void Start()
        {
            Stop();
            var source = _cancellation = new CancellationTokenSource();

            // Wait for layout so bounce can use the element's real height.
            Dispatcher.UIThread.Post(
                () =>
                {
                    if (source.IsCancellationRequested)
                    {
                        return;
                    }

                    if (Name != "pulse")
                    {
                        AddTransform();
                    }

                    IsRunning = true;
                    _ = LoopAsync(source.Token);
                },
                DispatcherPriority.Loaded);
        }

        private async Task LoopAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await BuildAnimation(Name, _visual, Timing).RunAsync(_visual, token);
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

            RemoveTransform();
        }

        /// <summary>
        /// Gives the animation a transform of its own. Avalonia would animate the one of the element otherwise, which
        /// other elements can share.
        /// </summary>
        private void AddTransform()
        {
            var own = _visual.RenderTransform;

            // Avalonia does not animate an element with rotate-* or another transform of this kind.
            if (own is not (null or Transform))
            {
                return;
            }

            _transform = new TransformGroup { Children = { new ScaleTransform(), new RotateTransform(), new TranslateTransform() } };

            if (!_visual.IsSet(Visual.RenderTransformProperty))
            {
                // A local value, so that one the application sets later replaces it.
                _visual.RenderTransform = _transform;
                return;
            }

            _ownTransform = own as Transform;

            if (_ownTransform is not null)
            {
                _transform.Children.Add(_ownTransform);
            }

            _transformHandle = _visual.SetValue(Visual.RenderTransformProperty, _transform, BindingPriority.Animation);
            _transform.Changed += OnTransformChanged;
        }

        // Avalonia does not report a new value under the one of the animation, so this looks for it at each step.
        private void OnTransformChanged(object? sender, EventArgs e)
        {
            if (_visual.GetBaseValue(Visual.RenderTransformProperty).GetValueOrDefault() != _ownTransform)
            {
                RemoveTransform();
            }
        }

        private void RemoveTransform()
        {
            if (_transform is not { } transform)
            {
                return;
            }

            _transform = null;
            transform.Changed -= OnTransformChanged;

            if (_transformHandle is not null)
            {
                _transformHandle.Dispose();
                _transformHandle = null;
            }
            else if (_visual.GetBaseValue(Visual.RenderTransformProperty).GetValueOrDefault() == transform)
            {
                _visual.ClearValue(Visual.RenderTransformProperty);
            }

            // It would keep the group alive.
            if (_ownTransform is not null)
            {
                transform.Children.Remove(_ownTransform);
                _ownTransform = null;
            }
        }
    }

    // RunAsync rejects IterationCount.Infinite, so the animations use a count so large it never ends in practice
    // (about 11 days for a one second cycle); LoopAsync restarts the animation if it ever does.
    private static readonly IterationCount LongRunning = new(1_000_000);

    private static Animation BuildAnimation(string name, Visual visual, AnimationTiming timing)
    {
        var animation = BuildDefaultAnimation(name, visual);

        if (timing.DurationMs is { } duration)
        {
            animation.Duration = TimeSpan.FromMilliseconds(Math.Max(duration, 1));
        }

        if (timing.DelayMs is { } delay)
        {
            animation.Delay = TimeSpan.FromMilliseconds(delay);
        }

        if (timing.Easing is { } easing)
        {
            animation.Easing = easing;
        }

        return animation;
    }

    private static Animation BuildDefaultAnimation(string name, Visual visual)
    {
        static KeyFrame Frame(double cue, params Setter[] setters)
        {
            var frame = new KeyFrame { Cue = new Cue(cue) };

            foreach (var setter in setters)
            {
                frame.Setters.Add(setter);
            }

            return frame;
        }

        // Transform sub-properties (RotateTransform.Angle, ScaleTransform.ScaleX, ...) are animated by Avalonia's
        // TransformAnimator, which finds the matching transform in the group that AnimationRunner puts on RenderTransform.
        static Setter Rotate(double angle) => new(RotateTransform.AngleProperty, angle);
        static Setter ScaleX(double value) => new(ScaleTransform.ScaleXProperty, value);
        static Setter ScaleY(double value) => new(ScaleTransform.ScaleYProperty, value);
        static Setter TranslateY(double value) => new(TranslateTransform.YProperty, value);
        static Setter Opacity(double value) => new(Visual.OpacityProperty, value);

        switch (name)
        {
            case "spin":
                return new Animation
                {
                    IterationCount = LongRunning,
                    Duration = TimeSpan.FromSeconds(1),

                    Easing = new LinearEasing(),
                    Children = { Frame(0, Rotate(0)), Frame(1, Rotate(IsTurnedAround(visual) ? -360 : 360)) },
                };

            case "ping":
                return new Animation
                {
                    IterationCount = LongRunning,
                    Duration = TimeSpan.FromSeconds(1),

                    Easing = new SplineEasing(0, 0, 0.2, 1),
                    Children =
                    {
                        Frame(0, ScaleX(1), ScaleY(1), Opacity(1)),
                        Frame(0.75, ScaleX(2), ScaleY(2), Opacity(0)),
                        Frame(1, ScaleX(2), ScaleY(2), Opacity(0)),
                    },
                };

            case "pulse":
                return new Animation
                {
                    IterationCount = LongRunning,
                    Duration = TimeSpan.FromSeconds(2),

                    Easing = new SplineEasing(0.4, 0, 0.6, 1),
                    Children = { Frame(0, Opacity(1)), Frame(0.5, Opacity(0.5)), Frame(1, Opacity(1)) },
                };

            default:
                // bounce: translateY(-25%) is resolved to pixels from the element's height when the animation starts.
                var lift = visual.Bounds.Height > 0 ? visual.Bounds.Height * 0.25 : 6;
                return new Animation
                {
                    IterationCount = LongRunning,
                    Duration = TimeSpan.FromSeconds(1),

                    Easing = new SplineEasing(0.4, 0, 0.6, 1),
                    Children = { Frame(0, TranslateY(-lift)), Frame(0.5, TranslateY(0)), Frame(1, TranslateY(-lift)) },
                };
        }
    }
}
