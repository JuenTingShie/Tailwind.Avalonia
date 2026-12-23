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

namespace Tailwind.Avalonia.VisualStudio;

/// <summary>
/// Offers the classes of Tailwind.Avalonia inside tw:Tw.Class, and nothing anywhere else.
/// </summary>
internal sealed class TwCompletionSource : IAsyncCompletionSource
{
    private static readonly ImageElement ClassIcon = new(KnownMonikers.ConstantPublic.ToImageId(), "Class");
    private static readonly ImageElement VariantIcon = new(KnownMonikers.Namespace.ToImageId(), "Variant");

    private readonly ColorSwatches _swatches;

    /// <summary>
    /// The last list and the variants it is for, so typing the next class does not build thousands of items again.
    /// </summary>
    private (string Variants, ImmutableArray<CompletionItem> Items)? _last;

    public TwCompletionSource(ColorSwatches swatches) => _swatches = swatches;

    /// <summary>
    /// The class at the caret, or null when the caret is somewhere else.
    /// </summary>
    public static ClassContext? FindContext(SnapshotPoint caret)
    {
        var line = caret.GetContainingLine();

        return ClassContext.Find(
            caret.Snapshot.GetText(0, caret.Position), caret.Snapshot.GetText(caret.Position, line.End.Position - caret.Position));
    }

    /// <summary>
    /// Whether an item is a variant, which needs a class after it.
    /// </summary>
    public static bool IsVariant(CompletionItem item) =>
        item.Properties.TryGetProperty<Suggestion>(typeof(Suggestion), out var suggestion) && suggestion.IsVariant;

    public CompletionStartData InitializeCompletion(CompletionTrigger trigger, SnapshotPoint triggerLocation, CancellationToken token)
    {
        if (FindContext(triggerLocation) is not { } context)
        {
            return CompletionStartData.DoesNotParticipateInCompletion;
        }

        var span = new SnapshotSpan(
            triggerLocation.Snapshot, triggerLocation.Position - context.Partial.Length, context.Partial.Length + context.After);

        return new CompletionStartData(CompletionParticipation.ProvidesItems, span);
    }

    public async Task<CompletionContext> GetCompletionContextAsync(
        IAsyncCompletionSession session,
        CompletionTrigger trigger,
        SnapshotPoint triggerLocation,
        SnapshotSpan applicableToSpan,
        CancellationToken token)
    {
        if (FindContext(triggerLocation) is not { } context)
        {
            return CompletionContext.Empty;
        }

        var variants = string.Join(":", context.Variants);

        if (_last is { } last && last.Variants == variants)
        {
            return new CompletionContext(last.Items);
        }

        await _swatches.LoadAsync(token);

        var suggestions = ClassList.Embedded.Suggest(context.Variants);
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
                insertText: suggestion.Text,
                sortText: items.Count.ToString("D5"),
                filterText: suggestion.Text,
                attributeIcons: ImmutableArray<ImageElement>.Empty);
            item.Properties.AddProperty(typeof(Suggestion), suggestion);
            items.Add(item);
        }

        _last = (variants, items.MoveToImmutable());
        return new CompletionContext(_last.Value.Items);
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

        return suggestion.Color is { } color ? _swatches.Get(color) ?? ClassIcon : ClassIcon;
    }
}
