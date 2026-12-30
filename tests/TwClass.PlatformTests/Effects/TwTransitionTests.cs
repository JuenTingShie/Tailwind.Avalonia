using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Diagnostics;
using Avalonia.Media;
using Avalonia.Threading;

namespace TwClass.PlatformTests.Effects;

public class TwTransitionTests
{
    private static T Single<T>(Border border) where T : class, ITransition
    {
        Assert.NotNull(border.Transitions);
        return Assert.Single(border.Transitions.OfType<T>());
    }

    [Fact]
    public void SetClass_TransitionColors_Animates_The_Brush_Properties()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition-colors");

            var properties = border.Transitions!.OfType<BrushTransition>().Select(static t => t.Property).ToArray();
            Assert.Contains(Border.BackgroundProperty, properties);
            Assert.Contains(Border.BorderBrushProperty, properties);
            Assert.DoesNotContain(border.Transitions!.OfType<DoubleTransition>(), static t => true);
        });
    }

    [Fact]
    public void SetClass_TransitionOpacity_Animates_Opacity_Only()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition-opacity");

            var transition = Assert.Single(border.Transitions!);
            var opacity = Assert.IsType<DoubleTransition>(transition);
            Assert.Equal(Border.OpacityProperty, opacity.Property);
        });
    }

    [Fact]
    public void SetClass_TransitionTransform_Animates_RenderTransform()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition-transform");

            var transform = Assert.IsAssignableFrom<InterpolatingTransitionBase<ITransform>>(Assert.Single(border.Transitions!));
            Assert.Equal(Border.RenderTransformProperty, transform.Property);
        });
    }

    [Fact]
    public void SetClass_TransitionShadow_Animates_BoxShadow()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition-shadow");

            var shadow = Assert.IsType<BoxShadowsTransition>(Assert.Single(border.Transitions!));
            Assert.Equal(Border.BoxShadowProperty, shadow.Property);
        });
    }

    [Fact]
    public void SetClass_Transition_Covers_Colors_Opacity_Transform_And_Shadow()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition");

            Assert.NotEmpty(border.Transitions!.OfType<BrushTransition>());
            Single<DoubleTransition>(border);
            Single<InterpolatingTransitionBase<ITransform>>(border);
            Single<BoxShadowsTransition>(border);
        });
    }

    [Fact]
    public void SetClass_Default_Duration_Is_150ms()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition-opacity");

            Assert.Equal(TimeSpan.FromMilliseconds(150), Single<DoubleTransition>(border).Duration);
        });
    }

    [Theory]
    [InlineData("duration-300", 300)]
    [InlineData("duration-75", 75)]
    [InlineData("duration-[250ms]", 250)]
    [InlineData("duration-[0.5s]", 500)]
    [InlineData("duration-[5ms]", 5)]
    [InlineData("duration-[", 150)]
    [InlineData("duration-]", 150)]
    [InlineData("duration-[]", 150)]
    [InlineData("duration-[11", 150)]
    [InlineData("duration-11]", 150)]
    public void SetClass_Applies_Duration(string className, double milliseconds)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, $"transition-opacity {className}");

            Assert.Equal(TimeSpan.FromMilliseconds(milliseconds), Single<DoubleTransition>(border).Duration);
        });
    }

    [Fact]
    public void SetClass_Applies_Delay()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "delay-200 transition-opacity");

            Assert.Equal(TimeSpan.FromMilliseconds(200), Single<DoubleTransition>(border).Delay);
        });
    }

    [Theory]
    [InlineData("ease-linear", typeof(LinearEasing))]
    [InlineData("ease-in", typeof(SplineEasing))]
    [InlineData("ease-out", typeof(SplineEasing))]
    [InlineData("ease-in-out", typeof(SplineEasing))]
    public void SetClass_Applies_Easing(string className, Type expected)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, $"transition-opacity {className}");

            Assert.IsType(expected, Single<DoubleTransition>(border).Easing);
        });
    }

    private static Easing EasingOf(string className)
    {
        var border = new Border();
        Tw.SetClass(border, $"transition-opacity {className}");
        return Single<DoubleTransition>(border).Easing;
    }

    [Theory]
    [InlineData("ease-[cubic-bezier(0.95,0.05,0.795,0.035)]", 0.95, 0.05, 0.795, 0.035)]
    [InlineData("ease-[cubic-bezier(.17,_.67,_.83,_.67)]", 0.17, 0.67, 0.83, 0.67)]
    [InlineData("ease-[cubic-bezier(0.68,-0.6,0.32,1.6)]", 0.68, -0.6, 0.32, 1.6)]
    [InlineData("ease-[ease]", 0.25, 0.1, 0.25, 1)]
    // The CSS keywords are other curves than Tailwind's classes with the same names.
    [InlineData("ease-[ease-in]", 0.42, 0, 1, 1)]
    [InlineData("ease-[ease-out]", 0, 0, 0.58, 1)]
    [InlineData("ease-[ease-in-out]", 0.42, 0, 0.58, 1)]
    public void SetClass_Applies_An_Arbitrary_Curve(string className, double x1, double y1, double x2, double y2)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var spline = Assert.IsType<SplineEasing>(EasingOf(className));

            Assert.Equal((x1, y1, x2, y2), (spline.X1, spline.Y1, spline.X2, spline.Y2));
        });
    }

    // The values just before and at the end of the first of four quarters, and at the start and the end.
    [Theory]
    [InlineData("ease-[linear]", 0, 0.24, 0.25, 1)]
    [InlineData("ease-[steps(4)]", 0, 0, 0.25, 1)]
    [InlineData("ease-[steps(4,end)]", 0, 0, 0.25, 1)]
    [InlineData("ease-[steps(4,_jump-end)]", 0, 0, 0.25, 1)]
    [InlineData("ease-[steps(4,start)]", 0.25, 0.25, 0.5, 1)]
    [InlineData("ease-[steps(4,jump-start)]", 0.25, 0.25, 0.5, 1)]
    [InlineData("ease-[steps(4,jump-none)]", 0, 0, 1 / 3d, 1)]
    [InlineData("ease-[steps(4,jump-both)]", 0.2, 0.2, 0.4, 1)]
    [InlineData("ease-[step-start]", 1, 1, 1, 1)]
    [InlineData("ease-[step-end]", 0, 0, 0, 1)]
    public void SetClass_Applies_Arbitrary_Steps(string className, double start, double before, double at, double end)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var easing = EasingOf(className);

            Assert.Equal(start, easing.Ease(0), 6);
            Assert.Equal(before, easing.Ease(0.24), 6);
            Assert.Equal(at, easing.Ease(0.25), 6);
            Assert.Equal(end, easing.Ease(1), 6);
        });
    }

    [Theory]
    [InlineData("ease-[linear(0,1)]", 0.3, 0.3)]
    [InlineData("ease-[linear(0,0.25,1)]", 0.25, 0.125)]
    [InlineData("ease-[linear(0,0.25,1)]", 0.75, 0.625)]
    [InlineData("ease-[linear(0,_0.25_75%,_1)]", 0.375, 0.125)]
    [InlineData("ease-[linear(0,75%_0.25,1)]", 0.375, 0.125)]
    // Two percentages hold the value between them.
    [InlineData("ease-[linear(0,0.5_25%_75%,1)]", 0.125, 0.25)]
    [InlineData("ease-[linear(0,0.5_25%_75%,1)]", 0.5, 0.5)]
    [InlineData("ease-[linear(0,0.5_25%_75%,1)]", 0.875, 0.75)]
    // Values without a percentage are spread evenly up to the next one that has it.
    [InlineData("ease-[linear(0,0_40%,1,0.5,1)]", 0.6, 1)]
    [InlineData("ease-[linear(0,0_40%,1,0.5,1)]", 0.7, 0.75)]
    // The value can overshoot, and jumps where two points share a place.
    [InlineData("ease-[linear(0,1.5,1)]", 0.5, 1.5)]
    [InlineData("ease-[linear(0,0.2_50%,0.8_50%,1)]", 0.25, 0.1)]
    [InlineData("ease-[linear(0,0.2_50%,0.8_50%,1)]", 0.5, 0.8)]
    // A percentage below an earlier one counts as the earlier one.
    [InlineData("ease-[linear(0_20%,0.5_10%,1)]", 0.2, 0.5)]
    [InlineData("ease-[linear(0_20%,0.5_10%,1)]", 0.6, 0.75)]
    // Outside the points, the nearest line goes on.
    [InlineData("ease-[linear(0_25%,1_75%)]", 0, -0.5)]
    [InlineData("ease-[linear(0_25%,1_75%)]", 1, 1.5)]
    [InlineData("ease-[linear(-1_-100%,1_100%)]", 0, 0)]
    [InlineData("ease-[linear(0.3_50%,0.6_50%)]", 0, 0.3)]
    [InlineData("ease-[linear(0.3_50%,0.6_50%)]", 1, 0.6)]
    public void SetClass_Applies_Arbitrary_Points(string className, double progress, double expected) =>
        HeadlessPlatformFixture.Run(() => Assert.Equal(expected, EasingOf(className).Ease(progress), 6));

    [Theory]
    [InlineData("ease-[linear()]")]
    [InlineData("ease-[linear(0)]")]
    [InlineData("ease-[linear(0_0%_100%)]")]
    [InlineData("ease-[linear(0,)]")]
    [InlineData("ease-[linear(0,50%)]")]
    [InlineData("ease-[linear(0,50%_1_60%)]")]
    [InlineData("ease-[linear(0,1_2)]")]
    [InlineData("ease-[linear(0,1_10%_20%_30%)]")]
    [InlineData("ease-[linear(0,x)]")]
    [InlineData("ease-[linear(0,1_50px)]")]
    [InlineData("ease-[linear(0,1]")]
    [InlineData("ease-[]")]
    [InlineData("ease-[bounce]")]
    [InlineData("ease-[cubic-bezier(0.4,0,1)]")]
    [InlineData("ease-[cubic-bezier(0.4,0,1,1,1)]")]
    [InlineData("ease-[cubic-bezier(1.4,0,1,1)]")]
    [InlineData("ease-[cubic-bezier(0.4,0,-1,1)]")]
    [InlineData("ease-[cubic-bezier(0.4,0,1,x)]")]
    [InlineData("ease-[cubic-bezier(0.4,0,1,1)")]
    [InlineData("ease-[steps(0)]")]
    [InlineData("ease-[steps(1,jump-none)]")]
    [InlineData("ease-[steps(4,middle)]")]
    [InlineData("ease-[steps(2.5)]")]
    public void SetClass_Ignores_Other_Arbitrary_Easings(string className) => HeadlessPlatformFixture.Run(() => Assert.Same(EasingOf(string.Empty), EasingOf(className)));

    [Fact]
    public void SetClass_Arbitrary_Easing_Does_Not_Restart_The_Animation()
    {
        HeadlessPlatformFixture.Run(() => Assert.Same(
            EasingOf("ease-[cubic-bezier(0.1,0.2,0.3,0.4)]"),
            EasingOf("ease-[cubic-bezier(0.1,0.2,0.3,0.4)]")));
    }

    [Fact]
    public void SetClass_Only_The_Last_Transition_Of_Tailwind_Counts()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition-transform transition-colors transition");

            var transform = Assert.IsAssignableFrom<InterpolatingTransitionBase<ITransform>>(Assert.Single(border.Transitions!));
            Assert.Equal(Border.RenderTransformProperty, transform.Property);
        });
    }

    [Fact]
    public void SetClass_TransitionNone_Removes_Transitions()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition-opacity transition-none");

            Assert.Empty(border.Transitions!);
        });
    }

    [Fact]
    public void SetClass_Clears_Transitions_When_Classes_Removed()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "transition duration-500");
            Tw.SetClass(border, null);

            Assert.Null(border.Transitions);
        });
    }

    [Fact]
    public void SetClass_Duration_Without_Transition_Adds_Nothing()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "duration-500 ease-out");

            Assert.Null(border.Transitions);
        });
    }

    [Theory]
    [InlineData("duration-")]
    [InlineData("duration-abc")]
    [InlineData("duration--5")]
    [InlineData("delay-1.5")]
    [InlineData("ease-bounce")]
    public void SetClass_Ignores_Invalid_Timing_Tokens(string className)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, $"transition-opacity {className}");

            var transition = Single<DoubleTransition>(border);
            Assert.Equal(TimeSpan.FromMilliseconds(150), transition.Duration);
            Assert.Equal(TimeSpan.Zero, transition.Delay);
        });
    }

    [Fact]
    public void SetClass_Colors_Animate_On_TextBlock_Foreground()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var textBlock = new TextBlock();

            Tw.SetClass(textBlock, "transition-colors");

            var properties = textBlock.Transitions!.OfType<BrushTransition>().Select(static t => t.Property).ToArray();
            Assert.Contains(TextBlock.ForegroundProperty, properties);
            Assert.Contains(TextBlock.BackgroundProperty, properties);
        });
    }

    private static string[] AnimatedBy<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control.Transitions?.OfType<TransitionBase>().Select(static transition => transition.Property!.Name).ToArray() ?? [];
    }

    [Theory]
    [InlineData("transition-[opacity]", "Opacity")]
    [InlineData("transition-[width,height]", "Width,Height")]
    [InlineData("transition-[width,_height]", "Width,Height")]
    [InlineData("transition-[min-width,max-height]", "MinWidth,MaxHeight")]
    [InlineData("transition-[background-color,border-color]", "Background,BorderBrush")]
    [InlineData("transition-[margin,padding,border-width]", "Margin,Padding,BorderThickness")]
    [InlineData("transition-[border-radius]", "CornerRadius")]
    [InlineData("transition-[translate,scale]", "RenderTransform")]
    [InlineData("transition-[transform-origin]", "RenderTransformOrigin")]
    [InlineData("transition-[filter,backdrop-filter]", "Effect,BackdropEffect")]
    [InlineData("transition-[left,top]", "Left,Top")]
    // What a Border does not have, or nothing in Avalonia has, is left out.
    [InlineData("transition-[color,opacity]", "Opacity")]
    [InlineData("transition-[visibility,opacity]", "Opacity")]
    [InlineData("transition-[none]", "")]
    [InlineData("transition-[visibility]", "")]
    [InlineData("transition-[]", "")]
    public void SetClass_Arbitrary_Transition_Animates_The_Listed_Properties(string classes, string expected) =>
        HeadlessPlatformFixture.Run(() => Assert.Equal(expected, string.Join(',', AnimatedBy<Border>(classes))));

    [Fact]
    public void SetClass_Arbitrary_Transition_Uses_The_Properties_Of_The_Control() => HeadlessPlatformFixture.Run(() =>
    {
        Assert.Equal(["Foreground", "FontSize", "LetterSpacing", "LineHeight"], AnimatedBy<TextBlock>("transition-[color,font-size,letter-spacing,line-height]"));
        Assert.Equal(["Fill", "Stroke", "StrokeThickness"], AnimatedBy<Rectangle>("transition-[fill,stroke,stroke-width]"));
        Assert.Equal(["CaretBrush"], AnimatedBy<TextBox>("transition-[caret-color]"));
        Assert.Equal(["Spacing"], AnimatedBy<StackPanel>("transition-[gap]"));
        Assert.Equal(["ColumnSpacing", "RowSpacing"], AnimatedBy<Grid>("transition-[gap]"));
        Assert.Equal(AnimatedBy<Border>("transition-all"), AnimatedBy<Border>("transition-[all]"));
    });

    [Fact]
    public void SetClass_Initial_Goes_Back_To_The_Default() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        Tw.SetClass(border, "transition-opacity duration-500 ease-linear duration-initial ease-initial");

        var transition = Single<DoubleTransition>(border);
        Assert.Equal(TimeSpan.FromMilliseconds(150), transition.Duration);
        Assert.Same(EasingOf(string.Empty), transition.Easing);
    });

    [Fact]
    public void SetClass_Initial_Gives_An_Animation_Its_Own_Timing_Back() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        Tw.SetClass(border, "animate-pulse duration-500 ease-linear duration-initial ease-initial");

        var animation = Tw.GetAnimationDefinition(border)!;
        Assert.Equal(TimeSpan.FromSeconds(2), animation.Duration);
        Assert.IsType<SplineEasing>(animation.Easing);
    });

    /// <summary>
    /// Changes the class list and looks at the element while the transition runs. It takes far longer than the test.
    /// </summary>
    private static void During(Border border, string before, string after, Action test)
    {
        var timing = before.Contains("ease-", StringComparison.Ordinal) ? "duration-[1000s]" : "duration-[1000s] ease-linear";
        Tw.SetClass(border, $"{timing} {before}");
        var window = LayoutWindow.Show(new Canvas { Children = { border } });

        try
        {
            Tw.SetClass(border, $"{timing} {after}");
            Dispatcher.UIThread.RunJobs();
            test();
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void Width_Moves_From_One_Length_To_Another() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        During(border, "transition-[width] w-10", "transition-[width] w-40", () => Assert.InRange(border.Width, 40, 41));
    });

    // As in CSS, there is nothing between auto and a length.
    [Theory]
    [InlineData("w-auto", "w-40", 160)]
    [InlineData("w-40", "w-auto", double.NaN)]
    public void Width_Jumps_From_And_To_Auto(string before, string after, double expected) => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        During(border, $"transition-[width] {before}", $"transition-[width] {after}", () => Assert.Equal(expected, border.Width));
    });

    [Fact]
    public void A_Size_Does_Not_Become_Negative() => HeadlessPlatformFixture.Run(() =>
    {
        // This easing starts at -1.
        const string easing = "transition-[width,left] ease-[linear(-1,1)]";
        var border = new Border();

        During(border, $"{easing} w-1 left-1", $"{easing} w-40 left-40", () =>
        {
            Assert.InRange(border.Width, 0, 1);
            Assert.InRange(Canvas.GetLeft(border), -160, -150);
        });
    });

    [Fact]
    public void A_Relative_Width_Does_Not_Animate_With_The_Window() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border();
        Tw.SetClass(border, "w-1/2 transition-[width] duration-[1000s]");
        var parent = new Border { Width = 400, Child = border };
        var window = LayoutWindow.Show(parent);
        Assert.Equal(200, border.Width);

        parent.Width = 300;
        LayoutWindow.Settle(window);

        Assert.Equal(150, border.Width);
        Assert.Single(border.Transitions!);

        // Another class still does.
        Tw.SetClass(border, "w-1/4 transition-[width] duration-[1000s]");
        Assert.InRange(border.Width, 140, 150);
        window.Close();
    });

    [Fact]
    public void Percentages_In_A_Transform_Follow_The_Size_Of_The_Element() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border { Width = 100, Height = 40 };
        Tw.SetClass(border, "transform-[translate(-50%,25%)_translateX(4px)]");
        var window = LayoutWindow.Show(new Canvas { Children = { border } });
        Assert.Equal(new Point(-46, 10), border.RenderTransform!.Value.Transform(default));

        border.Width = 200;
        LayoutWindow.Settle(window);

        Assert.Equal(new Point(-96, 10), border.RenderTransform!.Value.Transform(default));
        window.Close();
    });

    // While a transition runs, its value hides the one of the class, and Avalonia does not clear a hidden one.
    [Theory]
    [InlineData("transition-colors duration-200", "bg-red-500", "")]
    [InlineData("transition-colors duration-200", "bg-red-500", "sm:bg-blue-500")]
    [InlineData("transition-opacity duration-200", "opacity-20", "")]
    [InlineData("transition-transform duration-200", "rotate-45", "")]
    [InlineData("transition-[width] duration-200", "w-40", "")]
    [InlineData("transition-shadow duration-200", "shadow-lg", "")]
    public void A_Class_Taken_Out_During_Its_Transition_Leaves_Nothing_Behind(string transition, string value, string after) =>
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border { Height = 40 };
            var fresh = new Border { Height = 40 };
            Tw.SetClass(border, transition);
            Tw.SetClass(fresh, $"{transition} {after}");
            var (window, clock) = LayoutWindow.ShowWithClock(new StackPanel { Children = { border, fresh } });

            Tw.SetClass(border, $"{transition} {value}");
            clock.Advance(60);
            Tw.SetClass(border, $"{transition} {after}");
            clock.Advance(400);

            Assert.Equal(fresh.Background?.ToString(), border.Background?.ToString());
            Assert.Equal((fresh.Opacity, fresh.Width, fresh.BoxShadow), (border.Opacity, border.Width, border.BoxShadow));
            Assert.Equal(Matrix.Identity, border.RenderTransform?.Value ?? Matrix.Identity);
            Assert.False(border.IsSet(Border.BackgroundProperty) && after.Length == 0);
            window.Close();
        });

    [Theory]
    [InlineData("opacity-20", 60)]
    [InlineData("opacity-20", 400)]
    [InlineData("disabled:opacity-20", 60)]
    [InlineData("disabled:opacity-20", 400)]
    public void A_Current_Value_Comes_Back_When_The_Property_Has_A_Transition(string value, int milliseconds) => HeadlessPlatformFixture.Run(() =>
    {
        const string transition = "transition-opacity duration-200";
        var border = new Border { Width = 40, Height = 40, IsEnabled = false };
        border.SetCurrentValue(Visual.OpacityProperty, 0.7);
        Tw.SetClass(border, transition);
        var (window, clock) = LayoutWindow.ShowWithClock(border);

        for (var i = 0; i < 2; i++)
        {
            Tw.SetClass(border, $"{transition} {value}");
            clock.Advance(milliseconds);
            Assert.InRange(border.Opacity, 0.19, 0.69);

            // At once, because the transitions of Avalonia do not know such a value and would go to 1.
            Tw.SetClass(border, transition);
            Assert.Equal(0.7, border.Opacity);
            clock.Advance(50);
            Assert.Equal(0.7, border.Opacity);
        }

        window.Close();
    });

    [Theory]
    [InlineData("opacity-20")]
    [InlineData("disabled:opacity-20")]
    public void A_Current_Value_Comes_Back_During_An_Animation(string value) => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border { Width = 40, Height = 40, IsEnabled = false };
        border.SetCurrentValue(Visual.OpacityProperty, 0.7);
        Tw.SetClass(border, value);
        var (window, clock) = LayoutWindow.ShowWithClock(border);

        Tw.SetClass(border, $"animate-pulse {value}");
        clock.Advance(50);
        Tw.SetClass(border, "animate-pulse");
        clock.Advance(50);
        Tw.SetClass(border, null);
        clock.Advance(50);
        Assert.Equal(0.7, border.Opacity);
        Assert.NotEqual(BindingPriority.LocalValue, border.GetDiagnostic(Visual.OpacityProperty).Priority);

        // It is not a local value now, so a class with a variant still has an effect.
        Tw.SetClass(border, "disabled:opacity-50");
        Assert.Equal(0.5, border.Opacity);
        Tw.SetClass(border, null);
        Assert.Equal(0.7, border.Opacity);
        window.Close();
    });

    [Fact]
    public void A_Value_Of_The_Application_Stays_When_A_Class_With_The_Same_One_Was_Taken_Out() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border { Width = 40, Height = 40 };
        Tw.SetClass(border, "animate-pulse opacity-50");
        var (window, clock) = LayoutWindow.ShowWithClock(border);
        clock.Advance(50);

        Tw.SetClass(border, "animate-pulse");
        border.Opacity = 0.5;
        clock.Advance(50);
        Tw.SetClass(border, "");
        clock.Advance(50);

        Assert.Equal(0.5, border.Opacity);
        window.Close();
    });

    [Theory]
    [InlineData("opacity-0", "")]
    [InlineData("sm:opacity-0", "")]
    [InlineData("sm:opacity-0", "sm:opacity-100")]
    public void A_Class_Taken_Out_During_Its_Transition_Goes_Back_From_Where_It_Is(string before, string after) => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border { Width = 40, Height = 40 };
        Tw.SetClass(border, "transition ease-linear duration-1000");
        var (window, clock) = LayoutWindow.ShowWithClock(border);
        Tw.SetClass(border, "transition ease-linear duration-1000 rotate-90 " + before);
        clock.Advance(200);
        var (opacity, angle) = (border.Opacity, Angle());
        Assert.InRange(opacity, 0.3, 0.95);

        Tw.SetClass(border, "transition ease-linear duration-1000 rotate-90 " + after);
        Assert.InRange(border.Opacity, opacity - 0.05, opacity + 0.05);

        // The other transition goes on.
        Assert.InRange(Angle(), angle - 1, 60);
        clock.Advance(100);
        Assert.InRange(border.Opacity, opacity + 0.01, 0.999);
        Assert.InRange(Angle(), angle, 89);
        window.Close();

        double Angle() => Math.Atan2(border.RenderTransform!.Value.M12, border.RenderTransform.Value.M11) * 180 / Math.PI;
    });
}
