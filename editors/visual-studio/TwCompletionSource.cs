using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Core.Imaging;
using Microsoft.VisualStudio.Imaging;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion;
using Microsoft.VisualStudio.Language.Intellisense.AsyncCompletion.Data;
using Microsoft.VisualStudio.Language.StandardClassification;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.Text.Adornments;

namespace TwClass.VisualStudio;

/// <summary>
/// Offers the classes of TwClass inside tw:Tw.Class, the theme variables inside tw:Tw.Theme, and nothing anywhere else.
/// </summary>
internal sealed class TwCompletionSource : IAsyncCompletionSource
{
    private static readonly ImageElement ClassIcon = new(KnownMonikers.ConstantPublic.ToImageId(), "Class");
    private static readonly ImageElement VariantIcon = new(KnownMonikers.Namespace.ToImageId(), "Variant");

    private static readonly ImageElement VariableIcon = new(KnownMonikers.Property.ToImageId(), "Theme variable");

    private readonly ColorSwatches _swatches;
    private readonly string _path;

    /// <summary>
    /// The last list with the class list and variants it is for, so typing the next class does not build thousands of items
    /// again.
    /// </summary>
    private (ClassList List, string Variants, ImmutableArray<CompletionItem> Items)? _last;

    public TwCompletionSource(ColorSwatches swatches, string path)
    {
        _swatches = swatches;
        _path = path;
    }

    /// <summary>
    /// Whether a class or a part of a theme goes at the caret.
    /// </summary>
    public static bool TakesPartAt(SnapshotPoint caret) => FindContext(caret) is not (null, null);

    /// <summary>
    /// Whether something has to follow an item, as a class after a variant.
    /// </summary>
    public static bool IsOpen(CompletionItem item) =>
        item.Properties.TryGetProperty<Suggestion>(typeof(Suggestion), out var suggestion) && suggestion.IsOpen;

    public CompletionStartData InitializeCompletion(CompletionTrigger trigger, SnapshotPoint triggerLocation, CancellationToken token)
    {
        var (partial, after) = FindContext(triggerLocation) switch
        {
            ({ } inClass, _) => (inClass.Partial, inClass.After),
            (_, { } inTheme) => (inTheme.Partial, inTheme.After),
            _ => (null, 0),
        };

        if (partial is null)
        {
            return CompletionStartData.DoesNotParticipateInCompletion;
        }

        var span = new SnapshotSpan(triggerLocation.Snapshot, triggerLocation.Position - partial.Length, partial.Length + after);

        return new CompletionStartData(CompletionParticipation.ProvidesItems, span);
    }

    public async Task<CompletionContext> GetCompletionContextAsync(
        IAsyncCompletionSession session,
        CompletionTrigger trigger,
        SnapshotPoint triggerLocation,
        SnapshotSpan applicableToSpan,
        CancellationToken token)
    {
        var (inClass, inTheme) = FindContext(triggerLocation);

        if (inClass is null && inTheme is null)
        {
            return CompletionContext.Empty;
        }

        var (theme, list, _) = ThemeFiles.Shared.Find(_path, triggerLocation.Snapshot.GetText(), token);

        if (inClass is null)
        {
            return new CompletionContext(await CreateItemsAsync(list.SuggestForTheme(inTheme!, theme), token));
        }

        if (inClass.Variable is { } place)
        {
            return new CompletionContext(await CreateItemsAsync(list.SuggestVariables(inClass.Variants, place, theme), token, place.Closing));
        }

        var variants = string.Join(":", inClass.Variants);

        if (_last is not { } last || last.List != list || last.Variants != variants)
        {
            last = (list, variants, await CreateItemsAsync(list.Suggest(inClass.Variants), token));
            _last = last;
        }

        return new CompletionContext(last.Items);
    }

    private static (ClassContext? InClass, ThemeContext? InTheme) FindContext(SnapshotPoint caret)
    {
        var line = caret.GetContainingLine();
        var before = caret.Snapshot.GetText(0, caret.Position);
        var after = caret.Snapshot.GetText(caret.Position, line.End.Position - caret.Position);
        var inClass = ClassContext.Find(before, after);

        return (inClass, inClass is null ? ThemeContext.Find(before, after) : null);
    }

    private async Task<ImmutableArray<CompletionItem>> CreateItemsAsync(IReadOnlyList<Suggestion> suggestions, CancellationToken token, string closing = "")
    {
        await _swatches.LoadAsync(suggestions.Select(static item => item.Color).OfType<string>(), token);
        var items = ImmutableArray.CreateBuilder<CompletionItem>(suggestions.Count);

        foreach (var suggestion in suggestions)
        {
            // Sorted by position, which keeps Tailwind's order: p-2 before p-10.
            var item = new CompletionItem(
                suggestion.Text,
                this,
                GetIcon(suggestion),
                ImmutableArray<CompletionFilter>.Empty,
                suffix: string.Empty,
                insertText: suggestion.Text + closing,
                sortText: items.Count.ToString("D5"),
                filterText: suggestion.Text,
                attributeIcons: ImmutableArray<ImageElement>.Empty);
            item.Properties.AddProperty(typeof(Suggestion), suggestion);
            items.Add(item);
        }

        return items.MoveToImmutable();
    }

    public Task<object?> GetDescriptionAsync(IAsyncCompletionSession session, CompletionItem item, CancellationToken token)
    {
        if (!item.Properties.TryGetProperty<Suggestion>(typeof(Suggestion), out var suggestion) || suggestion.Detail.Length == 0)
        {
            return Task.FromResult<object?>(null);
        }

        var text = new ClassifiedTextElement(new ClassifiedTextRun(PredefinedClassificationTypeNames.NaturalLanguage, suggestion.Detail));

        return Task.FromResult<object?>(
            suggestion.Color is null ? text : new ContainerElement(ContainerElementStyle.Wrapped, GetIcon(suggestion), text));
    }

    private ImageElement GetIcon(Suggestion suggestion)
    {
        if (suggestion.IsVariant)
        {
            return VariantIcon;
        }

        var icon = suggestion.Text.StartsWith("--", StringComparison.Ordinal) ? VariableIcon : ClassIcon;
        return suggestion.Color is { } color ? _swatches.Get(color) ?? icon : icon;
    }
}
