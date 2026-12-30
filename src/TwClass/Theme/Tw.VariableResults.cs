using System.Diagnostics.CodeAnalysis;
using Avalonia.Media;

namespace TwClass;

public partial class Tw
{
    // What CSS does with a variable that does not exist or has the wrong type is mostly the same as another class does. These
    // are the results that no class has. VariableUses names them with a space at the start.

    /// <summary>
    /// The classes that share a CSS property, of which one makes the whole property invalid.
    /// </summary>
    private enum SharedProperty
    {
        BoxShadow,
        TextShadow,
        Filter,
        Transform,
        Scale,
        Translate,
        MaskImage,
    }

    /// <summary>
    /// The parts of shared CSS properties that are not valid. Tailwind keeps each part in a variable of its own, so another
    /// class for the same part makes the property valid again.
    /// </summary>
    private sealed class InvalidParts
    {
        private readonly HashSet<string> _parts = new(StringComparer.Ordinal);

        public void Add(string part) => _parts.UnionWith(Split(part));

        public void Remove(string part) => _parts.Remove(part);

        public bool Contains(string part) => _parts.Contains(part);

        public bool ContainsAny(params string[] parts) => _parts.Overlaps(parts);

        public bool ContainsAny(SharedProperty property) => _parts.Any(part => PropertyOf(part) == property);

        /// <summary>
        /// Takes away what a valid class replaces.
        /// </summary>
        public void Replace(string utility)
        {
            if (_parts.Count == 0)
            {
                return;
            }

            // These set the whole property without the variables.
            if (utility is "scale-none" or "translate-none" ||
                (utility.StartsWith("scale-", StringComparison.Ordinal) && PartOf(utility) == "scale") ||
                utility.StartsWith("transform-", StringComparison.Ordinal))
            {
                var property = utility[0] == 's' ? SharedProperty.Scale : utility.StartsWith("translate", StringComparison.Ordinal) ? SharedProperty.Translate : SharedProperty.Transform;
                _parts.RemoveWhere(part => PropertyOf(part) == property);
            }
            else if (PartOf(utility) is { } replaced)
            {
                _parts.ExceptWith(Split(replaced));
            }
        }

        private static SharedProperty PropertyOf(string part) => part switch
        {
            _ when part.StartsWith("mask-", StringComparison.Ordinal) => SharedProperty.MaskImage,
            _ when part.StartsWith("scale-", StringComparison.Ordinal) => SharedProperty.Scale,
            _ when part.StartsWith("translate-", StringComparison.Ordinal) => SharedProperty.Translate,
            _ when part.StartsWith("rotate-", StringComparison.Ordinal) || part.StartsWith("skew-", StringComparison.Ordinal) => SharedProperty.Transform,
            _ when part.StartsWith("text-shadow", StringComparison.Ordinal) => SharedProperty.TextShadow,
            _ when part.StartsWith("shadow", StringComparison.Ordinal) || part.Contains("inset-", StringComparison.Ordinal) || part.StartsWith("ring", StringComparison.Ordinal) => SharedProperty.BoxShadow,
            _ => SharedProperty.Filter,
        };

        // One class can set two parts.
        private static string[] Split(string part)
        {
            var isColor = part.EndsWith("-color", StringComparison.Ordinal);
            var name = isColor ? part[..^"-color".Length] : part;
            string[] names = name switch
            {
                "skew" or "translate" => [name + "-x", name + "-y"],
                "mask-x-from" or "mask-x-to" => [name.Replace("-x-", "-l-"), name.Replace("-x-", "-r-")],
                "mask-y-from" or "mask-y-to" => [name.Replace("-y-", "-t-"), name.Replace("-y-", "-b-")],
                _ => [name],
            };
            return isColor ? Array.ConvertAll(names, static other => other + "-color") : names;
        }

        // The part that a class sets, or null for a class of another property.
        private static string? PartOf(string utility)
        {
            var name = utility.StartsWith('-') ? utility[1..] : utility;
            var root = Array.Find(Roots, root => name == root || (name.StartsWith(root, StringComparison.Ordinal) && name[root.Length] == '-'));

            if (root is null)
            {
                return null;
            }

            var isColor = root switch
            {
                "shadow" or "inset-shadow" or "text-shadow" or "drop-shadow" => !IsShadowSize(utility),
                "ring" or "inset-ring" => name.Length > root.Length && TryParseColorUtility(name[(root.Length + 1)..], out _),
                _ => root.StartsWith("mask-", StringComparison.Ordinal) && (root.EndsWith("-from", StringComparison.Ordinal) || root.EndsWith("-to", StringComparison.Ordinal)) &&
                    TryParseColorUtility(name[(root.Length + 1)..], out _),
            };
            return isColor ? root + "-color" : root;
        }

        /// <summary>
        /// The longer names first, so that skew-x is not taken for skew.
        /// </summary>
        private static readonly string[] Roots =
        [
            .. new[] { "t", "r", "b", "l", "x", "y", "linear", "radial", "conic" }.SelectMany(static side => new[] { $"mask-{side}-from", $"mask-{side}-to" }),
            "mask-radial-at", "mask-radial", "mask-linear", "mask-conic",
            "inset-shadow", "inset-ring", "text-shadow", "drop-shadow", "shadow", "ring",
            "blur", "brightness", "contrast", "grayscale", "hue-rotate", "invert", "saturate", "sepia",
            "rotate-x", "rotate-y", "rotate-z", "skew-x", "skew-y", "skew",
            "scale-x", "scale-y", "scale-z", "scale", "translate-x", "translate-y", "translate-z", "translate",
        ];
    }

    /// <summary>
    /// Whether the color of a shadow counts: only when there is a shadow that takes it.
    /// </summary>
    private static bool UsesColor([NotNullWhen(true)] ShadowLayers? layers) => layers is { Size.Count: > 0, IsFixed: false };

    private static bool IsBoxShadowInvalid(InvalidParts invalid, ShadowState? state) =>
        invalid.ContainsAny("shadow", "inset-shadow", "ring", "inset-ring") ||
        (invalid.Contains("shadow-color") && UsesColor(state?.Shadow)) ||
        (invalid.Contains("inset-shadow-color") && UsesColor(state?.InsetShadow)) ||
        (invalid.Contains("ring-color") && state?.Ring.Width is not null) ||
        (invalid.Contains("inset-ring-color") && state?.InsetRing.Width is not null);

    private static bool IsFilterInvalid(InvalidParts invalid, ShadowLayers? dropShadow) =>
        invalid.ContainsAny("blur", "brightness", "contrast", "grayscale", "hue-rotate", "invert", "saturate", "sepia", "drop-shadow") ||
        (invalid.Contains("drop-shadow-color") && UsesColor(dropShadow));

    private static bool IsMaskInvalid(InvalidParts invalid, MaskState mask)
    {
        // The edges and mask-linear-* replace each other.
        string[] sides = mask.UsesEdges ? ["t", "r", "b", "l"] : ["linear"];

        return mask.Source == MaskSource.Gradients &&
            (invalid.ContainsAny("mask-radial-at", "mask-radial", "mask-conic") ||
                (!mask.UsesEdges && invalid.Contains("mask-linear")) ||
                sides.Concat(["radial", "conic"]).Any(side => invalid.ContainsAny(
                    $"mask-{side}-from", $"mask-{side}-to", $"mask-{side}-from-color", $"mask-{side}-to-color")));
    }

    /// <summary>
    /// Makes a part of the mask invalid. The class still puts the gradients in the place of an image or of the edges.
    /// </summary>
    private static MaskState UseMaskGradients(MaskState mask, string part)
    {
        mask.Source = MaskSource.Gradients;

        if (!part.StartsWith("mask-radial", StringComparison.Ordinal) && !part.StartsWith("mask-conic", StringComparison.Ordinal))
        {
            mask.UsesEdges = !part.StartsWith("mask-linear", StringComparison.Ordinal);
        }

        return mask;
    }
}
