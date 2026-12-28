using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Threading;

namespace TailwindCSS.Avalonia.PlatformTests.Effects;

public class TwAnimationTests
{
    [Theory]
    [InlineData("animate-spin", "spin")]
    [InlineData("animate-ping", "ping")]
    [InlineData("animate-pulse", "pulse")]
    [InlineData("animate-bounce", "bounce")]
    public void SetClass_Animate_Registers_The_Named_Animation(string token, string name)
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, token);

            Assert.Equal(name, Tw.GetActiveAnimation(border));
        });
    }

    [Fact]
    public void SetClass_AnimateNone_And_Removal_Stop_The_Animation()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "animate-spin");
            Tw.SetClass(border, "animate-none");
            Assert.Null(Tw.GetActiveAnimation(border));

            Tw.SetClass(border, "animate-pulse");
            Tw.SetClass(border, "");
            Assert.Null(Tw.GetActiveAnimation(border));
        });
    }

    [Fact]
    public void SetClass_Animate_Does_Not_Restart_When_Unchanged()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "animate-spin");
            Tw.SetClass(border, "animate-spin p-2");

            Assert.Equal("spin", Tw.GetActiveAnimation(border));
        });
    }

    private static (Window Window, Border Border) ShowAnimated(string classes)
    {
        var border = new Border { Width = 40, Height = 40 };
        Tw.SetClass(border, classes);
        var window = new Window { Content = border };
        window.Show();
        RunFrames();

        return (window, border);
    }

    private static void RunFrames(Visual? moving = null)
    {
        Dispatcher.UIThread.RunJobs();

        for (var i = 0; i < 5; i++)
        {
            Thread.Sleep(30);

            // The headless clock only goes on while something asks to be drawn.
            moving?.InvalidateVisual();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(5);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [Fact]
    public void Spin_Applies_A_Rotation_While_Attached_And_Restores_When_Stopped()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (window, border) = ShowAnimated("animate-spin");

            Assert.True(Tw.IsAnimationRunning(border));
            Assert.Null(Tw.GetAnimationError(border));
            Assert.NotNull(border.RenderTransform);

            Tw.SetClass(border, "");
            Dispatcher.UIThread.RunJobs();

            Assert.False(Tw.IsAnimationRunning(border));
            Assert.Null(border.RenderTransform);
            window.Close();
        });
    }

    [Fact]
    public void Pulse_Fades_The_Element_While_Running_And_Restores_Opacity_When_Stopped()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (window, border) = ShowAnimated("animate-pulse");

            Assert.Null(Tw.GetAnimationError(border));
            Assert.True(border.Opacity < 1, $"opacity was {border.Opacity}");

            Tw.SetClass(border, "");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, border.Opacity);
            window.Close();
        });
    }

    [Fact]
    public void Detaching_Stops_The_Animation_And_Reattaching_Restarts_It()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (window, border) = ShowAnimated("animate-pulse");
            window.Content = null;
            Dispatcher.UIThread.RunJobs();

            Assert.False(Tw.IsAnimationRunning(border));
            Assert.Equal(1, border.Opacity);

            window.Content = border;
            Dispatcher.UIThread.RunJobs();

            Assert.True(Tw.IsAnimationRunning(border));
            window.Close();
        });
    }

    [Theory]
    [InlineData("animate-spin")]
    [InlineData("animate-pulse")]
    public void An_Animation_That_Was_Removed_Does_Not_Come_Back_With_The_Element(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border) = ShowAnimated(classes);
        Tw.SetClass(border, "");
        window.Content = null;
        window.Content = border;
        RunFrames();
        Assert.Null(border.RenderTransform);
        Assert.False(border.IsAnimating(Visual.OpacityProperty));
        window.Close();
    });

    [Fact]
    public void Defaults_Match_Tailwind_Keyframes()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var spin = new Border();
            var pulse = new Border();

            Tw.SetClass(spin, "animate-spin");
            Tw.SetClass(pulse, "animate-pulse");

            Assert.Equal(TimeSpan.FromSeconds(1), Tw.GetAnimationDefinition(spin)!.Duration);
            Assert.Equal(TimeSpan.FromSeconds(2), Tw.GetAnimationDefinition(pulse)!.Duration);
        });
    }

    [Fact]
    public void Duration_Delay_And_Ease_Override_The_Animation_Timing()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "animate-spin duration-500 delay-300 ease-in");

            var animation = Tw.GetAnimationDefinition(border)!;
            Assert.Equal(TimeSpan.FromMilliseconds(500), animation.Duration);
            Assert.Equal(TimeSpan.FromMilliseconds(300), animation.Delay);
            Assert.IsType<global::Avalonia.Animation.Easings.SplineEasing>(animation.Easing);
        });
    }

    // A parent that is drawn mirrored turns everything in it the other way around.
    [Fact]
    public void Spin_Is_Clockwise_On_The_Screen_In_Both_Directions()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            // Slow enough that it is still in the first half of the turn.
            var (window, border) = ShowAnimated("animate-spin duration-20000");
            Assert.True(TurnOf(border) > 0);

            window.FlowDirection = FlowDirection.RightToLeft;
            RunFrames();
            Assert.True(TurnOf(border) < 0);

            window.FlowDirection = FlowDirection.LeftToRight;
            RunFrames();
            Assert.True(TurnOf(border) > 0);
            window.Close();
        });

        // The sine of the angle.
        static double TurnOf(Border border) => border.RenderTransform!.Value.M12;
    }

    [Fact]
    public void Arbitrary_Duration_And_Linear_Ease_Apply()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "animate-pulse duration-[3s] ease-linear");

            var animation = Tw.GetAnimationDefinition(border)!;
            Assert.Equal(TimeSpan.FromSeconds(3), animation.Duration);
            Assert.IsType<global::Avalonia.Animation.Easings.LinearEasing>(animation.Easing);
        });
    }

    [Fact]
    public void Changing_Duration_Restarts_With_The_New_Timing_And_Removing_It_Restores_Defaults()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "animate-spin duration-500");
            Assert.Equal(TimeSpan.FromMilliseconds(500), Tw.GetAnimationDefinition(border)!.Duration);

            Tw.SetClass(border, "animate-spin duration-200");
            Assert.Equal(TimeSpan.FromMilliseconds(200), Tw.GetAnimationDefinition(border)!.Duration);

            Tw.SetClass(border, "animate-spin");
            Assert.Equal(TimeSpan.FromSeconds(1), Tw.GetAnimationDefinition(border)!.Duration);
        });
    }

    [Fact]
    public void Timing_Utilities_Alone_Do_Not_Start_An_Animation()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var border = new Border();

            Tw.SetClass(border, "duration-500 delay-300");

            Assert.Null(Tw.GetActiveAnimation(border));
        });
    }

    [Fact]
    public void A_Transform_Set_During_The_Animation_Is_Kept_When_It_Stops() => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border) = ShowAnimated("animate-spin");
        var own = new ScaleTransform(2, 2);

        border.RenderTransform = own;
        RunFrames(border);
        Assert.Same(own, border.RenderTransform);

        Tw.SetClass(border, "");
        Assert.Same(own, border.RenderTransform);
        window.Close();
    });

    [Fact]
    public void A_Transform_Set_During_The_Animation_Replaces_An_Earlier_One() => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border { Width = 40, Height = 40, RenderTransform = new RotateTransform(10) };
        Tw.SetClass(border, "animate-spin");
        var window = new Window { Content = border };
        window.Show();
        RunFrames();
        var own = new ScaleTransform(2, 2);

        border.RenderTransform = own;
        RunFrames(border);
        Assert.Same(own, border.RenderTransform);

        Tw.SetClass(border, "");
        Assert.Same(own, border.RenderTransform);
        window.Close();
    });

    [Theory]
    [InlineData("animate-spin")]
    [InlineData("animate-ping")]
    [InlineData("animate-bounce")]
    public void Only_The_Element_With_The_Class_Moves_When_A_Transform_Is_Shared(string classes) => HeadlessPlatformFixture.Run(() =>
    {
        var shared = new TransformGroup { Children = { new ScaleTransform(), new RotateTransform(), new TranslateTransform(5, 0) } };
        var animated = new Border { Width = 40, Height = 40, RenderTransform = shared };
        var other = new Border { Width = 40, Height = 40, RenderTransform = shared };
        Tw.SetClass(animated, classes);
        var window = new Window { Content = new StackPanel { Children = { animated, other } } };
        window.Show();
        RunFrames();

        Assert.Null(Tw.GetAnimationError(animated));
        Assert.Equal(Matrix.CreateTranslation(5, 0), other.RenderTransform!.Value);
        Assert.NotEqual(other.RenderTransform.Value, animated.RenderTransform!.Value);

        // It still follows its own transform.
        ((TranslateTransform)shared.Children[2]).X = 500;
        Assert.True(animated.RenderTransform.Value.M31 > 400);

        Tw.SetClass(animated, "");
        Assert.Same(shared, animated.RenderTransform);
        window.Close();
    });

    // The animation hides the value, and Avalonia does not clear a hidden one.
    [Theory]
    [InlineData("animate-pulse opacity-50", "")]
    [InlineData("animate-pulse opacity-50", "animate-pulse")]
    [InlineData("animate-ping opacity-50", "animate-ping")]
    [InlineData("animate-pulse opacity-50", "animate-pulse md:opacity-100")]
    public void A_Class_Taken_Out_During_The_Animation_Leaves_Nothing_Behind(string before, string after) => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border) = ShowAnimated(before);

        Tw.SetClass(border, after);
        RunFrames();
        Tw.SetClass(border, "");
        RunFrames();

        Assert.Equal((1, false), (border.Opacity, border.IsSet(Visual.OpacityProperty)));
        window.Close();
    });

    // Nothing touches the classes after the animation here.
    [Fact]
    public void A_Class_Taken_Out_During_The_Animation_Is_Gone_When_The_Element_Leaves() => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border) = ShowAnimated("animate-pulse opacity-50");
        Tw.SetClass(border, "animate-pulse");
        RunFrames();

        window.Content = null;
        RunFrames();

        Assert.Equal((1, false), (border.Opacity, border.IsSet(Visual.OpacityProperty)));
        window.Close();
    });

    [Fact]
    public void A_Value_Set_During_The_Animation_Is_Kept() => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border) = ShowAnimated("animate-pulse opacity-50");

        Tw.SetClass(border, "animate-pulse");
        border.Opacity = 0.7;
        Tw.SetClass(border, "");
        RunFrames();
        Assert.Equal(0.7, border.Opacity);

        Tw.SetClass(border, "animate-pulse opacity-50");
        RunFrames();
        Tw.SetClass(border, "animate-pulse");
        Tw.SetClass(border, "animate-pulse opacity-50");
        Tw.SetClass(border, "opacity-50");
        RunFrames();
        Assert.Equal(0.5, border.Opacity);
        window.Close();
    });

    [Theory]
    [InlineData("animate-spin rotate-45")]
    [InlineData("animate-spin sm:rotate-45 rotate-12")]
    public void The_Animation_Goes_On_When_A_Transform_Class_Goes(string before) => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border) = ShowAnimated(before);

        Tw.SetClass(border, "animate-spin");
        RunFrames(border);
        Assert.IsType<TransformGroup>(border.RenderTransform);
        Assert.False(border.RenderTransform.Value.IsIdentity);

        // The class can also come while the animation runs.
        Tw.SetClass(border, before);
        RunFrames(border);
        Tw.SetClass(border, "animate-spin");
        RunFrames(border);
        Assert.False(border.RenderTransform!.Value.IsIdentity);

        Tw.SetClass(border, "");
        RunFrames(border);
        Assert.Null(border.RenderTransform);
        window.Close();
    });
}
