using Avalonia.Threading;

namespace TwClass;

public partial class Tw
{
    /// <summary>
    /// Ends a layout that would go on forever, because the space for a percentage follows from the percentage itself. That
    /// happens in an item of a FlexPanel without a width of its own: the item shrinks, so the percentage shrinks, so
    /// there is room for the item to be as large as before.
    /// </summary>
    /// <remarks>
    /// CSS leaves such a percentage out when it measures the item, which Avalonia has no way to do. What this keeps is the
    /// smaller size, until the dispatcher gets to other work. The next layout then starts over.
    /// </remarks>
    private sealed class SizeLoopBreaker
    {
        /// <summary>
        /// How often a size can come back before it counts as a loop. Avalonia gives up after 153 layouts in a row.
        /// </summary>
        private const int MaxReturns = 4;

        /// <summary>
        /// How many earlier sizes are remembered, which is the longest loop that is found.
        /// </summary>
        private const int MaxEarlierSizes = 16;

        private readonly Dictionary<string, History> _histories = new(StringComparer.Ordinal);
        private bool _isClearing;

        /// <summary>
        /// The size to use for a property: the measured one, unless that would start the loop again.
        /// </summary>
        public double Limit(string propertyName, double measured) =>
            _histories.TryGetValue(propertyName, out var history) && history.Stop is { } stop && stop.Refused.Equals(measured)
                ? stop.Kept
                : measured;

        /// <summary>
        /// Takes note of a new size. Returns false when the property has to keep the one it has.
        /// </summary>
        public bool CanChange(string propertyName, double from, double to)
        {
            if (!_histories.TryGetValue(propertyName, out var history))
            {
                _histories[propertyName] = history = new History();
            }

            if (history.Earlier.Contains(to))
            {
                history.Returns++;
                ClearLater();

                if (history.Returns >= MaxReturns && !(to < from))
                {
                    history.Stop = (to, from);
                    return false;
                }
            }

            history.Stop = null;
            history.Earlier.Remove(from);
            history.Earlier.Add(from);

            if (history.Earlier.Count > MaxEarlierSizes)
            {
                history.Earlier.RemoveAt(0);
            }

            return true;
        }

        public void Clear() => _histories.Clear();

        // A layout that goes on forever never lets the dispatcher get this far.
        private void ClearLater()
        {
            if (_isClearing)
            {
                return;
            }

            _isClearing = true;
            Dispatcher.UIThread.Post(
                () =>
                {
                    _isClearing = false;
                    Clear();
                },
                DispatcherPriority.Background);
        }

        private sealed class History
        {
            public List<double> Earlier { get; } = [];

            public int Returns { get; set; }

            public (double Refused, double Kept)? Stop { get; set; }
        }
    }
}
