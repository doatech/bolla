using System;

namespace Bolla.Core;

// A colour as a picker has it. Hue, Saturation and Value from 0 to 1.
public readonly record struct Hsv(float Hue, float Saturation, float Value)
{
    public static Hsv Of(uint rgb)
    {
        var (r, g, b) = ((rgb >> 16 & 0xFF) / 255f, (rgb >> 8 & 0xFF) / 255f, (rgb & 0xFF) / 255f);
        var (most, least) = (MathF.Max(r, MathF.Max(g, b)), MathF.Min(r, MathF.Min(g, b)));
        var range = most - least;
        if (range == 0f) return new(0f, 0f, most);
        var hue = most == r ? (g - b) / range : most == g ? 2f + (b - r) / range : 4f + (r - g) / range;
        return new((hue < 0f ? hue + 6f : hue) / 6f, range / most, most);
    }

    public uint ToRgb()
    {
        var (hue, saturation, value) = (Hue, Saturation, Value);
        return Channel(5f) << 16 | Channel(3f) << 8 | Channel(1f);

        uint Channel(float n)
        {
            var k = (n + hue * 6f) % 6f;
            return (uint)MathF.Round((value - value * saturation * Math.Clamp(MathF.Min(k, 4f - k), 0f, 1f)) * 255f);
        }
    }
}
