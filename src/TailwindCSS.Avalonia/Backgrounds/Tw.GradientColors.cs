using Avalonia.Media;
using TailwindCSS.Avalonia.Colors;

namespace TailwindCSS.Avalonia;

public partial class Tw
{
    /// <summary>
    /// How many straight pieces stand in for the colors between two stops. Avalonia only mixes in sRGB, and with this many
    /// pieces the difference is less than one step of a color channel, or about two for a whole turn of the hue.
    /// </summary>
    private const int PiecesPerBlend = 16;

    /// <summary>
    /// A color with less chroma or saturation than this is a gray, which has no hue of its own.
    /// </summary>
    private const double SmallestChroma = 1e-4;

    private enum BlendSpace
    {
        Srgb,
        Oklab,
        Oklch,
        Hsl,
    }

    private enum HuePath
    {
        Shorter,
        Longer,
        Increasing,
        Decreasing,
    }

    /// <summary>
    /// The color space that a gradient mixes its colors in, and which way around the color wheel.
    /// </summary>
    private readonly record struct GradientBlend(BlendSpace Space, HuePath Hue = HuePath.Shorter)
    {
        public bool IsPolar => Space is BlendSpace.Oklch or BlendSpace.Hsl;
    }

    /// <summary>
    /// Parses the modifier in bg-linear-to-r/oklch. A direction around the color wheel is one in Oklch.
    /// </summary>
    private static bool TryParseBlendModifier(string modifier, out GradientBlend blend)
    {
        if (TryUnwrapArbitrary(modifier, out var content))
        {
            var words = content.Split('_', StringSplitOptions.RemoveEmptyEntries).ToList();
            var isValid = TryTakeBlend(words, out var parsed) && parsed is not null && words.Count == 0;
            blend = parsed ?? default;
            return isValid;
        }

        if (TryParseHuePath(modifier, out var hue))
        {
            blend = new GradientBlend(BlendSpace.Oklch, hue);
            return true;
        }

        var isSpace = TryParseBlendSpace(modifier, out var space);
        blend = new GradientBlend(space);
        return isSpace;
    }

    /// <summary>
    /// Takes "in oklch longer hue" out of the words in front of the colors. Returns false when that part is not valid.
    /// </summary>
    private static bool TryTakeBlend(List<string> words, out GradientBlend? blend)
    {
        blend = null;
        var start = words.IndexOf("in");

        if (start < 0)
        {
            return true;
        }

        if (start + 1 >= words.Count || !TryParseBlendSpace(words[start + 1], out var space))
        {
            return false;
        }

        var length = 2;
        var hue = HuePath.Shorter;

        if (start + 3 < words.Count && words[start + 3] == "hue")
        {
            if (!TryParseHuePath(words[start + 2], out hue) || !new GradientBlend(space).IsPolar)
            {
                return false;
            }

            length = 4;
        }

        words.RemoveRange(start, length);
        blend = new GradientBlend(space, hue);
        return true;
    }

    private static bool TryParseBlendSpace(string name, out BlendSpace space)
    {
        BlendSpace? parsed = name switch
        {
            "srgb" => BlendSpace.Srgb,
            "oklab" => BlendSpace.Oklab,
            "oklch" => BlendSpace.Oklch,
            "hsl" => BlendSpace.Hsl,
            _ => null,
        };

        space = parsed ?? default;
        return parsed is not null;
    }

    private static bool TryParseHuePath(string name, out HuePath hue)
    {
        HuePath? parsed = name switch
        {
            "shorter" => HuePath.Shorter,
            "longer" => HuePath.Longer,
            "increasing" => HuePath.Increasing,
            "decreasing" => HuePath.Decreasing,
            _ => null,
        };

        hue = parsed ?? default;
        return parsed is not null;
    }

    // CSS ignores the hue of a fully transparent stop, but Avalonia mixes it in (its Transparent is white), which would
    // tint the fade. Giving the stop its neighbor's hue makes the color fade out unchanged.
    private static Color FadeInto(Color stop, Color neighbor) =>
        stop.A == 0 ? Color.FromArgb(0, neighbor.R, neighbor.G, neighbor.B) : stop;

    /// <summary>
    /// Whether Avalonia mixes two colors the way the gradient asks for, so that no stops are needed between them.
    /// </summary>
    private static bool IsMixedByAvalonia(Color from, Color to, GradientBlend blend) =>
        (from.R, from.G, from.B) == (to.R, to.G, to.B)
            ? !blend.IsPolar || blend.Hue != HuePath.Longer
            : blend.Space == BlendSpace.Srgb && from.A == to.A;

    /// <summary>
    /// Mixes two colors as CSS does: in a color space of choice, and each color weighed by its opacity.
    /// </summary>
    private static Color Blend(Color from, Color to, double progress, GradientBlend blend)
    {
        var alpha = Lerp(from.A / 255d, to.A / 255d, progress);

        if (alpha == 0)
        {
            return from;
        }

        var weight = to.A / 255d * progress / alpha;

        switch (blend.Space)
        {
            case BlendSpace.Oklab:
                var (light1, a1, b1) = ColorSpaces.ToOklab(from);
                var (light2, a2, b2) = ColorSpaces.ToOklab(to);
                return TailwindCssColorParser.FromOklab(alpha, Mix(light1, light2), Mix(a1, a2), Mix(b1, b2));

            case BlendSpace.Oklch:
                var first = ColorSpaces.ToOklch(from);
                var second = ColorSpaces.ToOklch(to);
                return TailwindCssColorParser.FromOklch(
                    alpha,
                    Mix(first.Lightness, second.Lightness),
                    Mix(first.Chroma, second.Chroma),
                    MixHues(first.Hue, first.Chroma, second.Hue, second.Chroma));

            case BlendSpace.Hsl:
                var start = ColorSpaces.ToHsl(from);
                var end = ColorSpaces.ToHsl(to);
                return TailwindCssColorParser.FromHsl(
                    alpha,
                    MixHues(start.Hue, start.Saturation, end.Hue, end.Saturation),
                    Mix(start.Saturation, end.Saturation),
                    Mix(start.Lightness, end.Lightness));

            default:
                return Color.FromArgb(ToByte(alpha * 255), ToByte(Mix(from.R, to.R)), ToByte(Mix(from.G, to.G)), ToByte(Mix(from.B, to.B)));
        }

        double Mix(double one, double other) => Lerp(one, other, weight);

        // An angle is not weighed by the opacity.
        double MixHues(double hue1, double chroma1, double hue2, double chroma2)
        {
            (hue1, hue2) = (chroma1 < SmallestChroma ? hue2 : hue1, chroma2 < SmallestChroma ? hue1 : hue2);
            var turned = hue2 - hue1;

            turned += blend.Hue switch
            {
                HuePath.Shorter => turned > 180 ? -360 : turned < -180 ? 360 : 0,
                HuePath.Longer => turned is > 0 and < 180 ? -360 : turned is > -180 and <= 0 ? 360 : 0,
                HuePath.Increasing => turned < 0 ? 360 : 0,
                _ => turned > 0 ? -360 : 0,
            };

            return (hue1 + (turned * progress) + 720) % 360;
        }

        static double Lerp(double one, double other, double progress) => one + ((other - one) * progress);

        static byte ToByte(double value) => (byte)Math.Round(value);
    }
}
