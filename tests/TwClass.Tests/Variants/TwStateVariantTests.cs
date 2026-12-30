using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Logging;
using Avalonia.Media;

namespace TwClass.Tests.Variants;

/// <summary>
/// The variants for positions, form controls, assistive technology and the reading direction.
/// </summary>
public class TwStateVariantTests
{
    private static T With<T>(string classes)
        where T : Control, new()
    {
        var control = new T();
        Tw.SetClass(control, classes);
        return control;
    }

    [Theory]
    [InlineData("nth-3", "3")]
    [InlineData("nth-[odd]", "1 3 5")]
    [InlineData("nth-[2n]", "2 4 6")]
    [InlineData("nth-[2n+1]", "1 3 5")]
    [InlineData("nth-[3n_+_1]", "1 4")]
    [InlineData("nth-[-n+2]", "1 2")]
    [InlineData("nth-[n+5]", "5 6")]
    [InlineData("nth-last-2", "5")]
    [InlineData("nth-last-[-n+2]", "5 6")]
    [InlineData("not-nth-[2n]", "1 3 5")]
    [InlineData("first-of-type", "1 3")]
    [InlineData("last-of-type", "5 6")]
    [InlineData("nth-of-type-2", "2 6")]
    [InlineData("nth-last-of-type-2", "3 4")]
    [InlineData("only", "")]
    public void Position_Among_Siblings(string variant, string expected)
    {
        // Border, Border, Button, Border, Border, Button.
        var panel = new StackPanel();

        for (var position = 1; position <= 6; position++)
        {
            panel.Children.Add(position % 3 == 0 ? With<Button>($"{variant}:w-2") : With<Border>($"{variant}:w-2"));
        }

        var found = panel.Children.Select(static (child, index) => (child, index)).Where(static entry => entry.child.Width == 8);
        Assert.Equal(expected, string.Join(' ', found.Select(static entry => entry.index + 1)));
    }

    [Fact]
    public void Positions_Follow_Their_Siblings()
    {
        var border = With<Border>("only:w-2 only-of-type:h-2");
        var panel = new StackPanel { Children = { border } };
        Assert.Equal(8, border.Width);
        panel.Children.Add(new Button());
        Assert.Equal(double.NaN, border.Width);
        Assert.Equal(8, border.Height);
        panel.Children.Add(new Border());
        Assert.Equal(double.NaN, border.Height);
        panel.Children.RemoveAt(2);
        Assert.Equal(8, border.Height);
    }

    private static void Follows<T>(string variant, Action<T> turnOn, Action<T> turnOff)
        where T : Control, new()
    {
        var control = With<T>($"{variant}:min-w-2");
        turnOff(control);
        Assert.Equal(0, control.MinWidth);
        turnOn(control);
        Assert.Equal(8, control.MinWidth);
        turnOff(control);
        Assert.Equal(0, control.MinWidth);
    }

    [Fact]
    public void Indeterminate() => Follows<CheckBox>("indeterminate", static box => box.IsChecked = null, static box => box.IsChecked = false);

    [Fact]
    public void Default() => Follows<Button>("default", static button => button.IsDefault = true, static button => button.IsDefault = false);

    [Fact]
    public void Open() => Follows<Expander>("open", static expander => expander.IsExpanded = true, static expander => expander.IsExpanded = false);

    [Fact]
    public void Placeholder_Shown()
    {
        Follows<TextBox>("placeholder-shown", static box => box.Text = "", static box => (box.PlaceholderText, box.Text) = ("Name", "x"));
        Follows<ComboBox>(
            "placeholder-shown",
            static box => box.SelectedIndex = -1,
            static box =>
            {
                box.PlaceholderText = "Pick one";
                box.ItemsSource = new[] { "a" };
                box.SelectedIndex = 0;
            });
        Assert.Equal(0, With<TextBox>("placeholder-shown:min-w-2").MinWidth);
    }

    [Fact]
    public void Required_And_Optional()
    {
        Follows<TextBox>(
            "required",
            static box => AutomationProperties.SetIsRequiredForForm(box, true),
            static box => AutomationProperties.SetIsRequiredForForm(box, false));
        Follows<TextBox>(
            "optional",
            static box => AutomationProperties.SetIsRequiredForForm(box, false),
            static box => AutomationProperties.SetIsRequiredForForm(box, true));
        Assert.Equal(0, With<Border>("optional:min-w-2").MinWidth);
    }

    [Fact]
    public void Valid_And_Invalid()
    {
        Follows<TextBox>(
            "invalid", static box => DataValidationErrors.SetError(box, new InvalidOperationException()), DataValidationErrors.ClearErrors);
        Follows<TextBox>(
            "valid", DataValidationErrors.ClearErrors, static box => DataValidationErrors.SetError(box, new InvalidOperationException()));
        Assert.Equal(0, With<Border>("valid:min-w-2").MinWidth);
    }

    [Fact]
    public void In_And_Out_Of_Range()
    {
        static void SetUp(NumericUpDown box, decimal value) =>
            (box.ClipValueToMinMax, box.Maximum, box.Value) = (false, 10, value);
        Follows<NumericUpDown>("out-of-range", static box => SetUp(box, 11), static box => SetUp(box, 5));
        Follows<NumericUpDown>("in-range", static box => SetUp(box, 5), static box => SetUp(box, 11));
        Assert.Equal(0, With<NumericUpDown>("in-range:min-w-2").MinWidth);
    }

    [Fact]
    public void Read_Only()
    {
        Follows<TextBox>("read-only", static box => box.IsReadOnly = true, static box => box.IsReadOnly = false);
        Follows<TextBox>("read-only", static box => box.IsEnabled = false, static box => box.IsEnabled = true);
        Assert.Equal(8, With<Border>("read-only:min-w-2").MinWidth);
    }

    [Fact]
    public void Empty()
    {
        Follows<StackPanel>("empty", static panel => panel.Children.Clear(), static panel => panel.Children.Add(new Border()));
        Follows<Border>("empty", static border => border.Child = null, static border => border.Child = new Border());
        Follows<TextBlock>("empty", static text => text.Text = null, static text => text.Text = "a");
        Follows<Button>("empty", static button => button.Content = null, static button => button.Content = "a");
        Follows<ItemsControl>("empty", static list => list.ItemsSource = null, static list => list.ItemsSource = new[] { "a" });
    }

    [Theory]
    [InlineData("aria-checked", ":checked")]
    [InlineData("aria-disabled", ":disabled")]
    [InlineData("aria-expanded", ":expanded")]
    [InlineData("aria-selected", ":selected")]
    public void Aria_States_From_Pseudo_Classes(string variant, string pseudoClass) => Follows<Border>(
        variant,
        border => ((IPseudoClasses)border.Classes).Set(pseudoClass, true),
        border => ((IPseudoClasses)border.Classes).Set(pseudoClass, false));

    [Fact]
    public void Aria_States_From_Properties()
    {
        Follows<ToggleButton>("aria-pressed", static button => button.IsChecked = true, static button => button.IsChecked = false);
        Assert.Equal(0, new CheckBox { IsChecked = true, [Tw.ClassProperty] = "aria-pressed:min-w-2" }.MinWidth);
        Follows<TextBox>("aria-readonly", static box => box.IsReadOnly = true, static box => box.IsReadOnly = false);
        Follows<TextBox>(
            "aria-required",
            static box => AutomationProperties.SetIsRequiredForForm(box, true),
            static box => AutomationProperties.SetIsRequiredForForm(box, false));
        Follows<Border>(
            "aria-hidden",
            static border => AutomationProperties.SetAccessibilityView(border, AccessibilityView.Raw),
            static border => AutomationProperties.SetAccessibilityView(border, AccessibilityView.Default));
    }

    [Fact]
    public void Direction_Is_Inherited()
    {
        var child = With<Border>("ltr:w-2 rtl:w-4");
        var parent = new Border { Child = child };
        Assert.Equal(8, child.Width);
        parent.FlowDirection = FlowDirection.RightToLeft;
        Assert.Equal(16, child.Width);
    }

    [Theory]
    [InlineData("nth-foo:w-2")]
    [InlineData("nth-03:w-2")]
    [InlineData("nth-[2n1]:w-2")]
    [InlineData("nth-[2n+1_of_li]:w-2")]
    [InlineData("data-:w-2")]
    [InlineData("data-[a^=b]:w-2")]
    [InlineData("data-é:w-2")]
    [InlineData("data-a٣:w-2")]
    [InlineData("not-data-é:w-2")]
    [InlineData("group-data-é:w-2")]
    [InlineData("group-hover/é:w-2")]
    [InlineData("group-hover/a/b:w-2")]
    [InlineData("not-group-hover/a+b:w-2")]
    [InlineData("peer-checked/項目:w-2")]
    [InlineData("@md/é:w-2")]
    [InlineData("@max-[475px]/a+b:w-2")]
    [InlineData("@container/é")]
    [InlineData("aria-busy:w-2")]
    [InlineData("aria-foo:w-2")]
    [InlineData("target:w-2")]
    [InlineData("before:w-2")]
    [InlineData("not-not-hover:w-2")]
    [InlineData("group-not-hover:w-2")]
    [InlineData("not-starting:w-2")]
    [InlineData("in-dark:w-2")]
    [InlineData("has-md:w-2")]
    [InlineData("has-group-hover:w-2")]
    [InlineData("has-hover/x:w-2")]
    [InlineData("not-*:w-2")]
    [InlineData("*:*:w-2")]
    [InlineData("[&_p]:w-2")]
    [InlineData("[&_]:w-2")]
    [InlineData("[&>]:w-2")]
    [InlineData("[&+Border]:w-2")]
    [InlineData("[&_Panel_Border]:w-2")]
    [InlineData("[&_&]:w-2")]
    [InlineData("*:[&_Border]:w-2")]
    [InlineData("[&_Border]:*:w-2")]
    [InlineData("not-[&_Border]:w-2")]
    [InlineData("[p]:w-2")]
    [InlineData("[]:w-2")]
    [InlineData("[&]:w-2")]
    [InlineData("[@media_print]:w-2")]
    public void Unknown_Variants_Are_Reported(string classes)
    {
        var sink = new WarningCounter();
        var before = Logger.Sink;
        Logger.Sink = sink;

        try
        {
            Assert.Equal(double.NaN, With<Border>(classes).Width);
        }
        finally
        {
            Logger.Sink = before;
        }

        Assert.Equal(1, sink.Count);
    }

    private sealed class WarningCounter : ILogSink
    {
        public int Count { get; private set; }

        public bool IsEnabled(LogEventLevel level, string area) => area == "TwClass";

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Count++;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) => Count++;
    }
}
