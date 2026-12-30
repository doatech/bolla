using System;
using static Bolla.Core.Oklch;

namespace Bolla.Core;

// Themes in the colours of a picture. Its two strongest hues are taken from it, and how strong they are; how light the colours of a theme are is
// fixed, as in Surprise, so that text can be read on all of them.
public static class PictureThemes
{
    public const int Count = 4;
    // In steps of ten degrees around the colour wheel.
    private const int Hues = 36;
    // Below this a colour looks grey, and its hue is chance.
    private const double Grey = 0.025;

    // A light and a dark one led by the strongest hue, then the same two led by the other. Bytes for each pixel: blue, green, red and how solid it is.
    // Empty for a picture with nothing on it.
    public static Theme[] Of(int width, int height, int pitch, ReadOnlySpan<byte> bytes)
    {
        // Strong colours count for more: the grey of a wall is not what one remembers of a picture.
        Span<double> weights = stackalloc double[Hues];
        // As points on the wheel, because the middle of 350 and 10 degrees is 0 and not 180.
        Span<double> along = stackalloc double[Hues], across = stackalloc double[Hues];
        weights.Clear();
        along.Clear();
        across.Clear();
        var (solid, coloured) = (0, 0.0);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var at = y * pitch + x * 4;
                if (bytes[at + 3] < 128) continue;
                solid++;
                var (chroma, hue) = Oklch.Of((uint)(bytes[at + 2] << 16 | bytes[at + 1] << 8 | bytes[at]));
                if (chroma < Grey) continue;
                coloured += chroma;
                var (sin, cos) = Math.SinCos(hue * Math.PI / 180.0);
                var bin = (int)((hue + 360.0) % 360.0 / (360.0 / Hues)) % Hues;
                weights[bin] += chroma;
                along[bin] += chroma * chroma * cos;
                across[bin] += chroma * chroma * sin;
            }
        }
        if (solid == 0) return [];
        // Hardly any colour: greys with a hint of what there is.
        if (coloured / solid < 0.004) return [Light(0.0, 0.0, 0.0, 0.0), Dark(0.0, 0.0, 0.0, 0.0)];

        var first = Strongest(weights, -1);
        var (hue1, strength1) = Middle(weights, along, across, first);
        var second = Strongest(weights, first);
        var (hue2, strength2) = second >= 0 && Around(weights, second) >= 0.08 * Around(weights, first) ? Middle(weights, along, across, second) : (hue1 + 40.0, strength1 * 0.8);
        return [Light(hue1, strength1, hue2, strength2), Dark(hue1, strength1, hue2, strength2), Light(hue2, strength2, hue1, strength1), Dark(hue2, strength2, hue1, strength1)];
    }

    // The background in the first hue, the accent in the second. A fade only goes a little way towards it: right across the wheel it would pass through grey, and a dark one soon ends in mud.
    private static Theme Light(double hue, double strength, double other, double otherStrength) => new(
        Colour(0.48, Math.Min(otherStrength * 1.2, 0.16), other),
        Colour(0.93, Math.Min(strength * 0.4, 0.045), hue),
        Colour(0.985, Math.Min(strength * 0.1, 0.008), hue),
        Colour(0.86, Math.Min(strength * 0.7, 0.08), Towards(hue, other)));

    private static Theme Dark(double hue, double strength, double other, double otherStrength) => new(
        Colour(0.86, Math.Min(otherStrength * 1.1, 0.15), other),
        Colour(0.38, Math.Min(strength * 0.9, 0.13), hue),
        BackgroundEnd: Colour(0.22, Math.Min(strength * 0.7, 0.09), Towards(hue, other)));

    private static double Towards(double hue, double other) => hue + Math.Clamp(Apart(other, hue), -25.0, 25.0);

    // From -180 to 180.
    private static double Apart(double hue, double from) => ((hue - from) % 360.0 + 540.0) % 360.0 - 180.0;

    // Together with its neighbours, so that a colour on the border of two steps doesn't lose against one in the middle of its own.
    private static double Around(ReadOnlySpan<double> weights, int bin) => weights[(bin + Hues - 1) % Hues] + weights[bin] + weights[(bin + 1) % Hues];

    // other: at least 50 degrees away from this one, unless negative. Then -1 when there is none.
    private static int Strongest(ReadOnlySpan<double> weights, int other)
    {
        var (best, most) = (-1, 0.0);
        for (var bin = 0; bin < Hues; bin++)
        {
            var steps = Math.Abs(bin - other);
            if (other >= 0 && Math.Min(steps, Hues - steps) < 5) continue;
            if (Around(weights, bin) is var weight && weight > most) (best, most) = (bin, weight);
        }
        return best;
    }

    private static (double Hue, double Strength) Middle(ReadOnlySpan<double> weights, ReadOnlySpan<double> along, ReadOnlySpan<double> across, int bin)
    {
        var (a, b) = (Around(along, bin), Around(across, bin));
        return (Math.Atan2(b, a) * 180.0 / Math.PI, Math.Sqrt(a * a + b * b) / Around(weights, bin));
    }
}
