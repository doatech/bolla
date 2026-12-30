using System;

namespace Bolla.Core;

// The colours of one player's bubble, 0xRRGGBB. It is see-through, so what is written on it has to be readable whatever is behind it:
// down to Opacity by the colours themselves, below that with an outline.
// opacity: how solid the bubbles are on this screen, from 0 to 1. The player can change it.
public readonly record struct BubbleColours(uint Fill, uint Ink)
{
    public const float Opacity = 0.82f, CardOpacity = 0.9f;

    private const uint White = 0xFFFAF3;
    private const uint Dark = 0x1F1C26;

    // For whoever has picked neither a colour for the bubble nor an accent colour.
    public static readonly BubbleColours Default = new(0x674B41, White);

    // What a status is written on, in the bubble and on its card: the fill with something neither light nor dark behind it.
    public uint Surface => Palette.Mix(0x808080, Fill, Opacity);

    // The bubble's or the accent colour with a light or a dark name on it, whichever needs the colour changed least to be read by day and by night.
    public static BubbleColours For(uint? bubble, uint accent)
    {
        if (bubble is null && accent == Profile.DefaultColor) return Default;
        var picked = bubble ?? accent;
        for (var step = 0; ; step++)
        {
            if (With(White, picked, step) is { } light) return light;
            if (With(Dark, picked, step) is { } dark) return dark;
        }
    }

    // Around the opened bubble, and around one the mouse is on. Until the player picks a colour it goes with the bubble's, but as light as something that shines.
    public static uint GlowOf(uint? glow, uint fill)
    {
        if (glow is { } picked) return picked;
        var (chroma, hue) = Oklch.Of(fill);
        return Oklch.Colour(0.82, chroma, hue);
    }

    // For a background, whose drawing goes with the name that is easier to read on the colour as it is.
    public static BubbleColours ForBackground(uint fill)
    {
        var ink = Palette.Contrast(White, fill) >= Palette.Contrast(Dark, fill) ? White : Dark;
        for (var step = 0; ; step++)
        {
            if (With(ink, fill, step) is { } colours) return colours;
        }
    }

    // The colour so many steps darker or lighter, null when the name can't be read on it yet.
    private static BubbleColours? With(uint ink, uint fill, int step)
    {
        var changed = Palette.Mix(fill, ink == White ? 0x000000u : 0xFFFFFFu, step / 100.0);
        return IsReadable(ink, changed) ? new(changed, ink) : null;
    }

    // The card is a little more solid than the bubble, except at both ends.
    public static float OfCard(float opacity) => opacity <= Opacity ? opacity / Opacity * CardOpacity : 1f - (1f - opacity) / (1f - Opacity) * (1f - CardOpacity);

    // How visible the outline around everything written is.
    public static float Outline(float opacity) => Math.Clamp(2f * (1f - opacity / Opacity), 0f, 1f);

    // In front of black and of white: everything in between is easier. The card is less see-through, so it is fine too.
    private static bool IsReadable(uint ink, uint fill) =>
        Palette.Contrast(ink, Palette.Mix(0x000000, fill, Opacity)) >= Palette.MinContrast
        && Palette.Contrast(ink, Palette.Mix(0xFFFFFF, fill, Opacity)) >= Palette.MinContrast;
}
