using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace TwClass.PlatformTests.Effects;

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

    private static (Window Window, Border Border, TestClock Clock) ShowAnimated(string classes)
    {
        var border = new Border { Width = 40, Height = 40 };
        Tw.SetClass(border, classes);
        var window = new Window { Content = border };
        var clock = TestClock.For(window);
        window.Show();
        clock.Advance(150);

        return (window, border, clock);
    }

    [Fact]
    public void Spin_Applies_A_Rotation_While_Attached_And_Restores_When_Stopped()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            var (window, border, clock) = ShowAnimated("animate-spin");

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
            var (window, border, clock) = ShowAnimated("animate-pulse");

            Assert.Null(Tw.GetAnimationError(border));
            // Halfway it is at its weakest.
            clock.Advance(850);
            Assert.Equal(0.5, border.Opacity, 3);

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
            var (window, border, clock) = ShowAnimated("animate-pulse");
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
        var (window, border, clock) = ShowAnimated(classes);
        Tw.SetClass(border, "");
        window.Content = null;
        window.Content = border;
        clock.Advance(150);
        Assert.Null(border.RenderTransform);
        Assert.False(border.IsAnimating(Visual.OpacityProperty));
        window.Close();
    });

    // A parent that is drawn mirrored turns everything in it the other way around.
    [Fact]
    public void Spin_Is_Clockwise_On_The_Screen_In_Both_Directions()
    {
        HeadlessPlatformFixture.Run(() =>
        {
            // Slow enough that it is still in the first half of the turn.
            var (window, border, clock) = ShowAnimated("animate-[spin_20s_linear_infinite]");
            Assert.True(TurnOf(border) > 0);

            window.FlowDirection = FlowDirection.RightToLeft;
            clock.Advance(150);
            Assert.True(TurnOf(border) < 0);

            window.FlowDirection = FlowDirection.LeftToRight;
            clock.Advance(150);
            Assert.True(TurnOf(border) > 0);
            window.Close();
        });

        // The sine of the angle.
        static double TurnOf(Border border) => border.RenderTransform!.Value.M12;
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

    // Like the rotate, scale and translate properties of CSS, a transform of the app goes together with the animation.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Transform_Set_During_The_Animation_Moves_With_It_And_Is_Kept(bool hasEarlier) => HeadlessPlatformFixture.Run(() =>
    {
        var border = new Border { Width = 40, Height = 40, RenderTransform = hasEarlier ? new RotateTransform(10) : null };
        Tw.SetClass(border, "animate-spin");
        var window = new Window { Content = border };
        var clock = TestClock.For(window);
        window.Show();
        clock.Advance(150);
        var own = new ScaleTransform(2, 2);

        border.RenderTransform = own;
        clock.Advance(100);
        Assert.Equal((0, 2), (Math.Round(border.RenderTransform!.Value.M11, 6), Math.Round(border.RenderTransform.Value.M12, 6)));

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
        var clock = TestClock.For(window);
        window.Show();
        clock.Advance(150);

        Assert.Null(Tw.GetAnimationError(animated));
        Assert.Equal(Matrix.CreateTranslation(5, 0), other.RenderTransform!.Value);
        Assert.NotEqual(other.RenderTransform.Value, animated.RenderTransform!.Value);

        // It still follows its own transform.
        ((TranslateTransform)shared.Children[2]).X = 500;
        clock.Advance(10);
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
        var (window, border, clock) = ShowAnimated(before);

        Tw.SetClass(border, after);
        clock.Advance(150);
        Tw.SetClass(border, "");
        clock.Advance(150);

        Assert.Equal((1, false), (border.Opacity, border.IsSet(Visual.OpacityProperty)));
        window.Close();
    });

    // Nothing touches the classes after the animation here.
    [Fact]
    public void A_Class_Taken_Out_During_The_Animation_Is_Gone_When_The_Element_Leaves() => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border, clock) = ShowAnimated("animate-pulse opacity-50");
        Tw.SetClass(border, "animate-pulse");
        clock.Advance(150);

        window.Content = null;
        clock.Advance(150);

        Assert.Equal((1, false), (border.Opacity, border.IsSet(Visual.OpacityProperty)));
        window.Close();
    });

    [Fact]
    public void A_Value_Set_During_The_Animation_Is_Kept() => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border, clock) = ShowAnimated("animate-pulse opacity-50");

        Tw.SetClass(border, "animate-pulse");
        border.Opacity = 0.7;
        Tw.SetClass(border, "");
        clock.Advance(150);
        Assert.Equal(0.7, border.Opacity);

        Tw.SetClass(border, "animate-pulse opacity-50");
        clock.Advance(150);
        Tw.SetClass(border, "animate-pulse");
        Tw.SetClass(border, "animate-pulse opacity-50");
        Tw.SetClass(border, "opacity-50");
        clock.Advance(150);
        Assert.Equal(0.5, border.Opacity);
        window.Close();
    });

    [Theory]
    [InlineData("animate-spin rotate-45")]
    [InlineData("animate-spin sm:rotate-45 rotate-12")]
    public void The_Animation_Goes_On_When_A_Transform_Class_Goes(string before) => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border, clock) = ShowAnimated(before);

        Tw.SetClass(border, "animate-spin");
        clock.Advance(150);
        Assert.False(border.RenderTransform!.Value.IsIdentity);

        // The class can also come while the animation runs.
        Tw.SetClass(border, before);
        clock.Advance(150);
        Tw.SetClass(border, "animate-spin");
        clock.Advance(150);
        Assert.False(border.RenderTransform!.Value.IsIdentity);

        Tw.SetClass(border, "");
        clock.Advance(150);
        Assert.Null(border.RenderTransform);
        window.Close();
    });

    private const string Keyframes = """
        @keyframes wiggle { 0%, 100% { transform: rotate(-3deg); } 50% { transform: rotate(3deg); } }
        @keyframes fade-in-scale { 0% { opacity: 0; transform: scale(0.95); } 100% { opacity: 1; transform: scale(1); } }
        @keyframes mixed { from { transform: translateX(10px) rotate(0deg); } to { transform: rotate(90deg) scale(2); } }
        """;

    // The values are the ones of Chrome, for an element of 80 by 40 with an opacity of 0.8.
    [Theory]
    [InlineData("spin 1s linear infinite",
        "0: 0.8 1 0 0 1 0 0; 100: 0.8 0.809017 0.587785 -0.587785 0.809017 0 0; 250: 0.8 0 1 -1 0 0 0; 300: 0.8 -0.309017 0.951057 -0.951057 -0.309017 0 0; 500: 0.8 -1 0 0 -1 0 0; 600: 0.8 -0.809017 -0.587785 0.587785 -0.809017 0 0; 900: 0.8 0.809017 -0.587785 0.587785 0.809017 0 0; 1200: 0.8 0.309017 0.951057 -0.951057 0.309017 0 0")]
    [InlineData("ping 1s cubic-bezier(0, 0, 0.2, 1) infinite",
        "0: 0.8 1 0 0 1 0 0; 100: 0.4987 1.37663 0 0 1.37663 0 0; 250: 0.2519 1.68509 0 0 1.68509 0 0; 300: 0.1958 1.75526 0 0 1.75526 0 0; 500: 0.0527 1.93407 0 0 1.93407 0 0; 600: 0.018 1.97756 0 0 1.97756 0 0; 900: 0 2 0 0 2 0 0; 1200: 0.3191 1.60108 0 0 1.60108 0 0")]
    [InlineData("pulse 2s cubic-bezier(0.4, 0, 0.6, 1) infinite",
        "0: 0.8 none; 100: 0.7936 none; 250: 0.7594 none; 300: 0.7418 none; 500: 0.65 none; 600: 0.6011 none; 900: 0.5064 none; 1200: 0.5259 none")]
    [InlineData("bounce 1s infinite",
        "0: 0.8 1 0 0 1 0 -10; 100: 0.8 1 0 0 1 0 -9.77559; 250: 0.8 1 0 0 1 0 -8.39245; 300: 0.8 1 0 0 1 0 -7.55263; 500: 0.8 1 0 0 1 0 0; 600: 0.8 1 0 0 1 0 -5; 900: 0.8 1 0 0 1 0 -9.77559; 1200: 0.8 1 0 0 1 0 -9.02111")]
    [InlineData("wiggle 1s ease-in-out infinite",
        "0: 0.8 0.99863 -0.052336 0.052336 0.99863 0 0; 100: 0.8 0.999041 -0.0437945 0.0437945 0.999041 0 0; 250: 0.8 1 0 0 1 0 0; 300: 0.8 0.999845 0.0176042 -0.0176042 0.999845 0 0; 500: 0.8 0.99863 0.052336 -0.052336 0.99863 0 0; 600: 0.8 0.999041 0.0437945 -0.0437945 0.999041 0 0; 900: 0.8 0.999041 -0.0437945 0.0437945 0.999041 0 0; 1200: 0.8 0.999845 -0.0176042 0.0176042 0.999845 0 0")]
    [InlineData("fade-in-scale 0.3s ease-out",
        "0: 0 0.95 0 0 0.95 0 0; 100: 0.4883 0.974417 0 0 0.974417 0 0; 250: 0.9555 0.997775 0 0 0.997775 0 0; 300: 0.8 none; 500: 0.8 none; 600: 0.8 none; 900: 0.8 none; 1200: 0.8 none")]
    [InlineData("fade-in-scale 400ms linear 200ms",
        "0: 0.8 none; 100: 0.8 none; 250: 0.125 0.95625 0 0 0.95625 0 0; 300: 0.25 0.9625 0 0 0.9625 0 0; 500: 0.75 0.9875 0 0 0.9875 0 0; 600: 0.8 none; 900: 0.8 none; 1200: 0.8 none")]
    [InlineData("fade-in-scale 400ms linear 200ms both",
        "0: 0 0.95 0 0 0.95 0 0; 100: 0 0.95 0 0 0.95 0 0; 250: 0.125 0.95625 0 0 0.95625 0 0; 300: 0.25 0.9625 0 0 0.9625 0 0; 500: 0.75 0.9875 0 0 0.9875 0 0; 600: 1 1 0 0 1 0 0; 900: 1 1 0 0 1 0 0; 1200: 1 1 0 0 1 0 0")]
    [InlineData("fade-in-scale 400ms linear -100ms forwards",
        "0: 0.25 0.9625 0 0 0.9625 0 0; 100: 0.5 0.975 0 0 0.975 0 0; 250: 0.875 0.99375 0 0 0.99375 0 0; 300: 1 1 0 0 1 0 0; 500: 1 1 0 0 1 0 0; 600: 1 1 0 0 1 0 0; 900: 1 1 0 0 1 0 0; 1200: 1 1 0 0 1 0 0")]
    [InlineData("fade-in-scale 400ms ease-in 2.5 alternate forwards",
        "0: 0 0.95 0 0 0.95 0 0; 100: 0.0935 0.954673 0 0 0.954673 0 0; 250: 0.4595 0.972973 0 0 0.972973 0 0; 300: 0.6219 0.981093 0 0 0.981093 0 0; 500: 0.6219 0.981093 0 0 0.981093 0 0; 600: 0.3154 0.965768 0 0 0.965768 0 0; 900: 0.0935 0.954673 0 0 0.954673 0 0; 1200: 0.3154 0.965768 0 0 0.965768 0 0")]
    [InlineData("fade-in-scale 400ms ease-in reverse forwards",
        "0: 1 1 0 0 1 0 0; 100: 0.6219 0.981093 0 0 0.981093 0 0; 250: 0.192 0.959601 0 0 0.959601 0 0; 300: 0.0935 0.954673 0 0 0.954673 0 0; 500: 0 0.95 0 0 0.95 0 0; 600: 0 0.95 0 0 0.95 0 0; 900: 0 0.95 0 0 0.95 0 0; 1200: 0 0.95 0 0 0.95 0 0")]
    [InlineData("pulse 1s linear infinite, fade-in-scale 400ms linear",
        "0: 0 0.95 0 0 0.95 0 0; 100: 0.25 0.9625 0 0 0.9625 0 0; 250: 0.625 0.98125 0 0 0.98125 0 0; 300: 0.75 0.9875 0 0 0.9875 0 0; 500: 0.5 none; 600: 0.56 none; 900: 0.74 none; 1200: 0.68 none")]
    [InlineData("mixed 400ms linear",
        "0: 0.8 1 0 0 1 10 0; 100: 0.8 1.15485 0.478354 -0.478354 1.15485 7.5 0; 250: 0.8 0.902802 1.35114 -1.35114 0.902802 3.75 0; 300: 0.8 0.669696 1.61679 -1.61679 0.669696 2.5 0; 500: 0.8 none; 600: 0.8 none; 900: 0.8 none; 1200: 0.8 none")]
    [InlineData("fade-in-scale 400ms steps(4, end) forwards",
        "0: 0 0.95 0 0 0.95 0 0; 100: 0.25 0.9625 0 0 0.9625 0 0; 250: 0.5 0.975 0 0 0.975 0 0; 500: 1 1 0 0 1 0 0; 600: 1 1 0 0 1 0 0; 900: 1 1 0 0 1 0 0; 1200: 1 1 0 0 1 0 0")]
    public void Every_Moment_Is_The_Same_As_In_A_Browser(string animation, string expected) => WithTheme($"--animate-test: {animation}; {Keyframes}", () =>
    {
        var border = new Border { Width = 80, Height = 40 };
        Tw.SetClass(border, "animate-test opacity-80");
        var window = new Window { Content = border };
        var clock = TestClock.For(window);
        window.Show();
        var now = 0;

        foreach (var moment in expected.Split("; "))
        {
            var parts = moment.Split(' ');
            var time = int.Parse(parts[0].TrimEnd(':'), CultureInfo.InvariantCulture);
            clock.Advance(time - now);
            now = time;
            Assert.Equal(double.Parse(parts[1], CultureInfo.InvariantCulture), border.Opacity, 0.002);

            if (parts[2] == "none")
            {
                Assert.Null(border.RenderTransform);
                continue;
            }

            var matrix = border.RenderTransform!.Value;
            double[] actual = [matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M31, matrix.M32];

            foreach (var (wanted, found) in parts[2..].Zip(actual))
            {
                Assert.Equal(double.Parse(wanted, CultureInfo.InvariantCulture), found, 0.02);
            }
        }

        Assert.Null(Tw.GetAnimationError(border));
        window.Close();
    });

    private static void WithTheme(string theme, Action test) => HeadlessPlatformFixture.Run(() =>
    {
        Tw.SetTheme(Application.Current!, theme);

        try
        {
            test();
        }
        finally
        {
            Tw.SetTheme(Application.Current!, null);
        }
    });

    [Theory]
    [InlineData("animate-[wiggle_1s_infinite]", "wiggle")]
    [InlineData("animate-[wiggle_1s_infinite,_fade-in-scale_2s]", "wiggle, fade-in-scale")]
    [InlineData("animate-[spin_3s_linear_infinite]", "spin")]
    [InlineData("animate-(--my-animation)", "fade-in-scale")]
    [InlineData("animate-[var(--my-animation)]", "fade-in-scale")]
    [InlineData("animate-[slow\\_fade_1s]", "slow_fade")]
    [InlineData("animate-slow", "slow_fade")]
    [InlineData("animate-1.5", "spin")]
    [InlineData("animate-spin", "wiggle")]
    [InlineData("animate-bounce animate-none", null)]
    [InlineData("animate-ping", null)]
    [InlineData("animate-[nothing_1s]", null)]
    [InlineData("animate-[1s_2s_3s]", null)]
    [InlineData("animate-spin/50", null)]
    [InlineData("-animate-spin", null)]
    public void A_Class_Runs_The_Keyframes_It_Names(string classes, string? names) => WithTheme(
        Keyframes + """
        --my-animation: fade-in-scale 1s;
        --animate-slow: slow_fade 9s;
        --animate-1_5: spin 1.5s;
        --animate-spin: wiggle 1s;
        --animate-ping: initial;
        @keyframes slow_fade { to { opacity: 0 } }
        """,
        () =>
        {
            var border = new Border();
            Tw.SetClass(border, classes);
            Assert.Equal(names, Tw.GetActiveAnimation(border));
        });

    [Fact]
    public void Transition_Timing_Does_Not_Change_The_Animation() => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border, clock) = ShowAnimated("animate-spin duration-5000 delay-1000 ease-in");
        clock.Advance(100);
        Assert.Equal(1, border.RenderTransform!.Value.M12, 6);
        window.Close();
    });

    // rotate-45 sets another CSS property than the animation, and skew-x-12 the same one.
    [Theory]
    [InlineData("rotate-45", 0.7071, 0.7071, -0.7071, 0.7071, 7.0711, -7.0711)]
    [InlineData("scale-200 translate-x-1", 2, 0, 0, 2, 4, -20)]
    [InlineData("skew-x-12", 1, 0, 0, 1, 0, -10)]
    public void Transform_Classes_Combine_As_In_Css(string classes, double a, double b, double c, double d, double x, double y) => HeadlessPlatformFixture.Run(() =>
    {
        var (window, border, clock) = ShowAnimated(classes + " animate-bounce");
        clock.Advance(850);
        var matrix = border.RenderTransform!.Value;
        double[] actual = [matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M31, matrix.M32];
        Assert.All(actual.Zip([a, b, c, d, x, y]), static pair => Assert.Equal(pair.Second, pair.First, 0.001));
        window.Close();
    });

    [Fact]
    public void Hiding_The_Element_Or_Its_Parent_Starts_The_Animation_Again() => WithTheme(Keyframes, () =>
    {
        var border = new Border { Width = 40, Height = 40 };
        Tw.SetClass(border, "animate-[fade-in-scale_1s_linear_forwards]");
        var parent = new Border { Child = border };
        var window = new Window { Content = parent };
        var clock = TestClock.For(window);
        window.Show();
        clock.Advance(2000);
        Assert.Equal(1, border.Opacity);

        foreach (var hidden in new Visual[] { border, parent })
        {
            hidden.IsVisible = false;
            clock.Advance(100);
            Assert.False(Tw.IsAnimationRunning(border));

            hidden.IsVisible = true;
            Assert.Equal(0, border.Opacity);
            clock.Advance(500);
            Assert.Equal(0.5, border.Opacity, 3);
            clock.Advance(1000);
        }

        window.Close();
    });

    // There is no step in time any more that would show it.
    [Fact]
    public void A_Class_Added_After_The_End_Still_Changes_The_Element() => WithTheme(Keyframes, () =>
    {
        var border = new Border { Width = 40, Height = 40 };
        Tw.SetClass(border, "animate-[fade-in-scale_100ms_forwards]");
        var window = new Window { Content = border };
        var clock = TestClock.For(window);
        window.Show();
        clock.Advance(500);

        Tw.SetClass(border, "animate-[fade-in-scale_100ms_forwards] rotate-90");
        Assert.Equal(1, border.RenderTransform!.Value.M12, 6);
        window.Close();
    });

    [Fact]
    public void Another_Theme_With_Other_Keyframes_Starts_The_Animation_Again() => WithTheme("--animate-a: a 1s linear; @keyframes a { from { opacity: 0 } }", () =>
    {
        var border = new Border { Width = 40, Height = 40 };
        Tw.SetClass(border, "animate-a");
        var window = new Window { Content = border };
        var clock = TestClock.For(window);
        window.Show();
        clock.Advance(500);
        Assert.Equal(0.5, border.Opacity, 3);

        Tw.SetTheme(Application.Current!, "--animate-a: a 1s linear; @keyframes a { from { opacity: 0.2 } }");
        Assert.Equal(0.2, border.Opacity, 3);
        window.Close();
    });

    // Avalonia would show the element without the animation for a moment.
    [Fact]
    public void The_First_Moment_Shows_At_Once() => WithTheme(Keyframes, () =>
    {
        var border = new Border { Width = 40, Height = 40 };
        Tw.SetClass(border, "animate-[fade-in-scale_1s]");
        var window = new Window();
        window.Show();
        window.Content = border;
        window.UpdateLayout();
        Assert.Equal(0, border.Opacity);
        window.Close();
    });
}
