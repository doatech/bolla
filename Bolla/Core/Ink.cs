using System.Collections.Generic;

namespace Bolla.Core;

// The one rule for a status and for the colours someone picked for their name and texts: the colour itself where it can be read, otherwise
// the same hue, only as much lighter or darker as it takes. All 0xRRGGBB.
public static class Ink
{
    private static readonly Dictionary<(uint Colour, uint Light, uint Dark), uint> known = [];

    public static uint On(uint colour, uint behind) => On(colour, behind, behind);

    // light, dark: the extremes of what is behind it. Only for drawing: each is worked out once and then remembered.
    public static uint On(uint colour, uint light, uint dark)
    {
        if (known.TryGetValue((colour, light, dark), out var ink)) return ink;
        // Someone trying out colours would fill it up.
        if (known.Count > 500) known.Clear();
        return known[(colour, light, dark)] = Find(colour, light, dark);
    }

    private static uint Find(uint colour, uint light, uint dark)
    {
        if (IsReadable(colour)) return colour;
        var darker = Palette.Contrast(0x000000, dark) >= Palette.Contrast(0xFFFFFF, light);
        // Mixed with black or white it would lose its hue.
        var (chroma, hue) = Oklch.Of(colour);
        var (good, bad) = darker ? (0.0, 1.0) : (1.0, 0.0);
        for (var step = 0; step < 10; step++)
        {
            var middle = (good + bad) / 2;
            if (IsReadable(Oklch.Colour(middle, chroma, hue))) good = middle;
            else bad = middle;
        }
        return Oklch.Colour(good, chroma, hue);

        bool IsReadable(uint ink) => Palette.Contrast(ink, light) >= Palette.MinContrast && Palette.Contrast(ink, dark) >= Palette.MinContrast;
    }
}
