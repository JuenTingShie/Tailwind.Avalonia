using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// The name by which uppercase and its relatives refer to <see cref="TextCaseProperty"/>.
    /// </summary>
    private const string TextCaseName = "TextCase";

    // Text inside the element follows as well, as in CSS, such as the TextBlock that shows the content of a button.
    private static readonly AttachedProperty<TextCase> TextCaseProperty =
        AvaloniaProperty.RegisterAttached<Tw, StyledElement, TextCase>(TextCaseName, inherits: true);

    private static readonly AttachedProperty<bool> StopsTextCaseProperty =
        AvaloniaProperty.RegisterAttached<Tw, Control, bool>("StopsTextCase");

    private static readonly AttachedProperty<PreparedText?> PreparedTextProperty =
        AvaloniaProperty.RegisterAttached<Tw, TextBlock, PreparedText?>("PreparedText");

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
        TextCaseProperty.Changed.AddClassHandler<Control>((control, _) => StopAtFormControl(control, TextCaseProperty, TextCase.Normal, StopsTextCaseProperty));
        TextCaseProperty.Changed.AddClassHandler<TextBlock>((text, _) => PrepareText(text));
        TextCaseProperty.Changed.AddClassHandler<Inline>((inline, _) => PrepareTextAround(inline));

        // A Run can have its class before it is in a TextBlock.
        StyledElement.ParentProperty.Changed.AddClassHandler<Inline>((inline, _) =>
        {
            if (FlattenInlines([inline]).Any(static part => part.GetValue(TextCaseProperty) != TextCase.Normal))
            {
                PrepareTextAround(inline);
            }
        });
    }

    /// <summary>
    /// Browsers do not hand text-transform on to buttons and fields, only a class on the control itself counts there.
    /// </summary>
    private static void StopAtFormControl<T>(Control control, StyledProperty<T> property, T initial, StyledProperty<bool> isStopped)
    {
        // Set below the priority of a class, so it is there again when the class goes away. Once is enough, because
        // Avalonia adds another value each time and keeps them all.
        if (IsFormControl(control) && !control.GetValue(isStopped))
        {
            control.SetValue(isStopped, true);
            control.SetValue(property, initial, BindingPriority.Style);
        }
    }

    // The label of a check box is not part of it in HTML.
    private static bool IsFormControl(Control control) =>
        control is TextBox or ComboBox or (Button and not (CheckBox or RadioButton or ToggleSwitch));

    private static void PrepareTextAround(Inline inline)
    {
        if (inline.FindLogicalAncestorOfType<TextBlock>() is { } text)
        {
            PrepareText(text);
        }
    }

    private static void PrepareText(TextBlock text)
    {
        if (text.GetValue(PreparedTextProperty) is not { } prepared)
        {
            if (!NeedsPreparing(text))
            {
                return;
            }

            prepared = new PreparedText(text);
            text.SetValue(PreparedTextProperty, prepared);
        }

        prepared.Update();
    }

    private static bool NeedsPreparing(TextBlock text) => HasTextFlow(text) || (text.Inlines is { Count: > 0 } inlines
        ? FlattenInlines(inlines).Any(static inline => inline.GetValue(TextCaseProperty) != TextCase.Normal)
        : text.GetValue(TextCaseProperty) != TextCase.Normal);

    /// <summary>
    /// Lists inlines with those inside them, in the order of the text.
    /// </summary>
    private static IEnumerable<Inline> FlattenInlines(IEnumerable<Inline> inlines) =>
        inlines.SelectMany(static inline => inline is Span span ? FlattenInlines(span.Inlines).Prepend(inline) : [inline]);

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
    /// Members that TextBlock has for the controls derived from it. Nothing public changes what it shows but not its Text.
    /// </summary>
    private static class TextBlockMembers
    {
        [UnsafeAccessor(UnsafeAccessorKind.Method)]
        public static extern TextLayout CreateTextLayout(TextBlock text, string? content);

        [UnsafeAccessor(UnsafeAccessorKind.Method)]
        public static extern void InvalidateTextLayout(TextBlock text);

        /// <summary>
        /// The space that the text has to fit in.
        /// </summary>
        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_constraint")]
        public static extern ref Size Constraint(TextBlock text);

        /// <summary>
        /// What the inlines consist of, or null until a layout needs it.
        /// </summary>
        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_textRuns")]
        public static extern ref IReadOnlyList<TextRun>? TextRuns(TextBlock text);

        /// <summary>
        /// The characters that shaped glyphs stand for. Avalonia looks for line breaks in them.
        /// </summary>
        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "<Text>k__BackingField")]
        public static extern ref ReadOnlyMemory<char> TextOf(ShapedBuffer glyphs);
    }

    /// <summary>
    /// Shows the text of a TextBlock in another case, with other spaces or with other line breaks. Its Text and that of its
    /// runs stay as they are.
    /// </summary>
    /// <remarks>
    /// A TextBlock keeps the glyphs of its text in a private TextRunCache (_textRunCache) until the text or the font changes.
    /// InvalidateTextLayout empties that cache, and CreateTextLayout fills it when it is empty. This calls both with the
    /// changed text, every time the TextBlock has dropped the glyphs, and the TextBlock then measures and draws those
    /// without looking at its Text.
    /// </remarks>
    private sealed class PreparedText
    {
        /// <summary>
        /// The properties of a TextBlock or Inline with which the glyphs change, or how many lines have some.
        /// </summary>
        private static readonly HashSet<string> GlyphProperties = new(StringComparer.Ordinal)
        {
            nameof(TextBlock.Text), nameof(TextBlock.Inlines), nameof(TextBlock.FontFamily), nameof(TextBlock.FontSize),
            nameof(TextBlock.FontStyle), nameof(TextBlock.FontWeight), nameof(TextBlock.FontStretch),
            nameof(TextBlock.FontVariations), nameof(TextBlock.FontFeatures), nameof(TextBlock.LetterSpacing),
            nameof(TextBlock.Foreground), nameof(TextBlock.TextDecorations), nameof(TextBlock.FlowDirection),
            nameof(TextBlock.MaxLines), nameof(Inline.Background), nameof(Inline.BaselineAlignment),
            nameof(SelectableTextBlock.SelectionStart), nameof(SelectableTextBlock.SelectionEnd),
            nameof(SelectableTextBlock.SelectionForegroundBrush),
        };

        private readonly TextBlock _text;
        private readonly List<Inline> _inlines = [];
        private readonly List<InlineCollection> _collections = [];
        private TextRun[]? _runs;
        private bool _isReported;

        public PreparedText(TextBlock text)
        {
            _text = text;
            text.PropertyChanged += OnPropertyChanged;
        }

        public void Update()
        {
            var isNeeded = NeedsPreparing(_text);
            StopWatchingInlines();

            if (isNeeded)
            {
                WatchInlines(_text.Inlines);
            }
            else
            {
                _text.PropertyChanged -= OnPropertyChanged;
                _text.ClearValue(PreparedTextProperty);
            }

            try
            {
                TextBlockMembers.InvalidateTextLayout(_text);

                if (isNeeded)
                {
                    PrepareGlyphs();
                }
            }
            catch (MissingMemberException exception)
            {
                Report($"this version of Avalonia has no {exception.Message}");
            }
        }

        private void PrepareGlyphs()
        {
            ref var constraint = ref TextBlockMembers.Constraint(_text);
            var actual = constraint;

            // Without a limit there are glyphs for every line, also for those that only fit when the control grows.
            constraint = Size.Infinity;

            // The line before an ellipsis has copies of the glyphs, and changing those does not reach the cache.
            using var untrimmed = _text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.None, BindingPriority.Animation);

            try
            {
                if (_text.Inlines is { Count: > 0 } inlines)
                {
                    // The TextBlock lists the runs of its inlines for a layout. The changed ones then take their place.
                    TextBlockMembers.CreateTextLayout(_text, null).Dispose();
                    var runs = ChangeCaseOf(TextBlockMembers.TextRuns(_text) ?? [], inlines);

                    if (_text.GetValue(CollapsesSpacesProperty))
                    {
                        CollapseSpacesOf(runs);
                    }

                    TextBlockMembers.InvalidateTextLayout(_text);
                    TextBlockMembers.TextRuns(_text) = runs;
                    _runs = runs;
                }
                else if (_text is SelectableTextBlock)
                {
                    Report("a SelectableTextBlock only shows its Text as it is. Put the text into a Run");
                    return;
                }

                if (_text is SelectableTextBlock && ChangesGlyphs(_text))
                {
                    Report("a SelectableTextBlock does not keep its glyphs, so break-*, indent-* and tab-* do nothing there");
                }

                var content = _text.Text is { } text ? ChangeCase(text, _text.GetValue(TextCaseProperty)) : null;

                if (content is not null && _text.GetValue(CollapsesSpacesProperty))
                {
                    content = CollapseSpaces(content);
                }

                // Only the glyphs that this leaves in the cache of the TextBlock matter. The TextBlock makes its own layout
                // from them, for the space that it really has.
                using var layout = TextBlockMembers.CreateTextLayout(_text, content);
                ChangeGlyphs(_text, layout);
            }
            finally
            {
                TextBlockMembers.Constraint(_text) = actual;
            }
        }

        // A Run with a text and a LineBreak make one run of characters each, in the order of the text.
        private static TextRun[] ChangeCaseOf(IReadOnlyList<TextRun> runs, InlineCollection inlines)
        {
            var sources = new Queue<Inline>(FlattenInlines(inlines).Where(static inline => inline is LineBreak or Run { Text.Length: > 0 }));

            return runs.Select(run => run is TextCharacters && sources.TryDequeue(out var source) && source is Run
                ? new TextCharacters(ChangeCase(run.Text.ToString(), source.GetValue(TextCaseProperty)), run.Properties!)
                : run).ToArray();
        }

        private void Report(string reason)
        {
            if (!_isReported)
            {
                _isReported = true;
                Logger.TryGet(LogEventLevel.Warning, LogArea)?.Log(_text, "Tw.Class cannot change how the text is shown: {Reason}.", reason);
            }
        }

        private void WatchInlines(InlineCollection? inlines)
        {
            if (inlines is null)
            {
                return;
            }

            _collections.Add(inlines);
            inlines.Invalidated += OnInlinesChanged;

            if (inlines.Count > 0)
            {
                _text.LayoutUpdated += OnLayoutUpdated;
            }

            foreach (var inline in FlattenInlines(inlines))
            {
                _inlines.Add(inline);
                inline.PropertyChanged += OnPropertyChanged;

                if (inline is Span span)
                {
                    _collections.Add(span.Inlines);
                    span.Inlines.Invalidated += OnInlinesChanged;
                }
            }
        }

        private void StopWatchingInlines()
        {
            _runs = null;
            _text.LayoutUpdated -= OnLayoutUpdated;
            _collections.ForEach(inlines => inlines.Invalidated -= OnInlinesChanged);
            _collections.Clear();
            _inlines.ForEach(inline => inline.PropertyChanged -= OnPropertyChanged);
            _inlines.Clear();
        }

        // When the styles of an inline may have changed, such as in another window, the TextBlock makes its runs again and
        // has no event for it.
        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (_runs is not null && TextBlockMembers.TextRuns(_text) != _runs)
            {
                Update();
            }
        }

        // Both come after the TextBlock has dropped the glyphs.
        private void OnInlinesChanged(object? sender, EventArgs e) => Update();

        private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (GlyphProperties.Contains(e.Property.Name))
            {
                Update();
            }
        }
    }
}
