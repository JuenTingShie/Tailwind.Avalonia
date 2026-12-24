using System.Globalization;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Logging;

namespace Tailwind.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The name by which uppercase and its relatives refer to <see cref="TextCaseProperty"/>.
    /// </summary>
    private const string TextCaseName = "TextCase";

    // Text inside the element follows as well, as in CSS, such as the TextBlock that shows the content of a button.
    private static readonly AttachedProperty<TextCase> TextCaseProperty =
        AvaloniaProperty.RegisterAttached<Tw, StyledElement, TextCase>(TextCaseName, inherits: true);

    private static readonly AttachedProperty<CasedText?> CasedTextProperty =
        AvaloniaProperty.RegisterAttached<Tw, StyledElement, CasedText?>("CasedText");

    /// <summary>
    /// How the letters of a text are shown.
    /// </summary>
    private enum TextCase
    {
        Normal,
        Upper,
        Lower,
        Capitalized,
    }

    private static void RegisterTextCaseHandlers()
    {
        TextCaseProperty.Changed.AddClassHandler<Control>(StopTextCaseAtFormControl);
        TextCaseProperty.Changed.AddClassHandler<TextBlock>((text, _) => ApplyTextCase(text, TextBlock.TextProperty));
        TextCaseProperty.Changed.AddClassHandler<Run>((run, _) => ApplyTextCaseToRun(run));
        TextBlock.TextProperty.Changed.AddClassHandler<TextBlock>((text, _) => ApplyTextCase(text, TextBlock.TextProperty));
        Run.TextProperty.Changed.AddClassHandler<Run>((run, _) => ApplyTextCaseToRun(run));
    }

    /// <summary>
    /// Browsers do not hand text-transform on to buttons and fields, only a class on the control itself counts there.
    /// </summary>
    private static void StopTextCaseAtFormControl(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        // The label of a check box is not part of it in HTML.
        var isFormControl = control is TextBox or ComboBox or (Button and not (CheckBox or RadioButton or ToggleSwitch));

        // Set below the priority of a class, so it is there again when the class goes away.
        if (isFormControl && e.GetNewValue<TextCase>() != TextCase.Normal)
        {
            control.SetValue(TextCaseProperty, TextCase.Normal, BindingPriority.Style);
        }
    }

    /// <summary>
    /// Replaces the text with the one to show, and puts the application's text back when no class asks for it anymore.
    /// </summary>
    /// <remarks>
    /// The new text is written with SetCurrentValue, which keeps a binding or style on the property alive: the next value
    /// from there arrives here as a change again.
    /// </remarks>
    private static void ApplyTextCase(StyledElement element, StyledProperty<string?> property)
    {
        var textCase = element.GetValue(TextCaseProperty);
        var state = element.GetValue(CasedTextProperty);

        if (state is null)
        {
            if (textCase == TextCase.Normal || string.IsNullOrEmpty(element.GetValue(property)))
            {
                return;
            }

            state = new CasedText();
            element.SetValue(CasedTextProperty, state);
        }

        state.Update(element, property, textCase);
    }

    /// <summary>
    /// Leaves a Run with a binding alone. Its Text binds in both directions unless told otherwise, so the changed text would
    /// be written into the data of the application.
    /// </summary>
    private static void ApplyTextCaseToRun(Run run)
    {
        if (BindingOperations.GetBindingExpressionBase(run, Run.TextProperty) is null)
        {
            ApplyTextCase(run, Run.TextProperty);
            return;
        }

        if (run.GetValue(TextCaseProperty) != TextCase.Normal)
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(
                run,
                "Tw.Class does not change the case of a Run whose Text has a binding.");
        }
    }

    private static string ChangeCase(string text, TextCase textCase) => textCase switch
    {
        TextCase.Upper => text.ToUpper(CultureInfo.CurrentUICulture),
        TextCase.Lower => text.ToLower(CultureInfo.CurrentUICulture),
        TextCase.Capitalized => Capitalize(text, CultureInfo.CurrentUICulture),
        _ => text,
    };

    /// <summary>
    /// Makes the first letter of every word a capital and leaves the other letters alone.
    /// </summary>
    private static string Capitalize(string text, CultureInfo culture)
    {
        var result = new StringBuilder(text.Length);
        var isInWord = false;

        foreach (var rune in text.EnumerateRunes())
        {
            var isLetter = Rune.IsLetter(rune);
            result.Append(isLetter && !isInWord ? Rune.ToUpper(rune, culture) : rune);

            if (isLetter || Rune.IsDigit(rune))
            {
                isInWord = true;
            }
            else if (rune.Value is not ('\'' or '’' or '.' or '_') && !IsMark(rune))
            {
                // "don't" and "e.g." are one word, "well-known" is two. An underscore marks the access key of a button.
                isInWord = false;
            }
        }

        return result.ToString();
    }

    private static bool IsMark(Rune rune) => Rune.GetUnicodeCategory(rune) is
        UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

    /// <summary>
    /// The text of an element as the application wrote it, while the element shows it in another case.
    /// </summary>
    private sealed class CasedText
    {
        private string? _source;
        private string? _shown;
        private bool _isChanged;
        private bool _isWriting;

        public void Update(StyledElement element, StyledProperty<string?> property, TextCase textCase)
        {
            if (_isWriting)
            {
                return;
            }

            var current = element.GetValue(property);

            if (!_isChanged || current != _shown)
            {
                _source = current;
            }

            _isChanged = textCase != TextCase.Normal && !string.IsNullOrEmpty(_source);
            _shown = _isChanged ? ChangeCase(_source!, textCase) : _source;

            if (_shown == current)
            {
                return;
            }

            _isWriting = true;

            try
            {
                element.SetCurrentValue(property, _shown);
            }
            finally
            {
                _isWriting = false;
            }
        }
    }
}
