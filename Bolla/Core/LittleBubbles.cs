using System;
using System.Numerics;

namespace Bolla.Core;

// What pops out of a bubble when a click on it opens a profile: a few little bubbles, off its edge and a bit upwards, different with every click.
// Everything follows from the click's number and the time since, so nothing has to be kept for each of them.
public static class LittleBubbles
{
    public const int Fewest = 7, Most = 13;
    public const double Length = 0.5;

    // One of them at that time. click: any number, another one for each click. At: from the middle of what was clicked. size: how large that is.
    // All in the design's pixels. Radius 0: not there.
    public static (Vector2 At, float Radius, float Visible) Of(int click, int i, double time, Vector2 size)
    {
        var count = Fewest + (int)(Random(click, -1, 0) * (Most - Fewest + 1));
        if (i >= count) return default;

        var life = 0.28 + 0.14 * Random(click, i, 0);
        var t = (float)((time - Random(click, i, 1) * (Length - life)) / life);
        if (t is <= 0f or >= 1f) return default;

        // Each has a part of the edge to itself, so that they never all come out on one side.
        var (from, away) = Edge((i + Random(click, i, 2)) / count, size);
        // Not quite straight out.
        away = Vector2.Transform(away, Matrix3x2.CreateRotation(1.1f * (Random(click, i, 3) - 0.5f)));
        var at = from + away * (6f + 22f * Random(click, i, 4)) * (1f - (1f - t) * (1f - t)) - new Vector2(0f, (3f + 9f * Random(click, i, 5)) * t * t);
        // Most are small. Each one grows, and bursts at the end.
        var large = Random(click, i, 6);
        var radius = (2f + 5f * large * large) * (t < 0.3f ? Ease.InOut(t / 0.3f) : t > 0.8f ? 1f + 1.5f * (t - 0.8f) : 1f);
        return (at, radius, t > 0.8f ? (1f - t) / 0.2f : 1f);
    }

    // From 0 to 1, and always the same for the same three.
    private static float Random(int click, int i, int what)
    {
        var x = unchecked((uint)click * 0x9E3779B9u + (uint)i * 0x85EBCA6Bu + (uint)what * 0xC2B2AE35u);
        x = (x ^ x >> 16) * 0x7FEB352Du;
        x = (x ^ x >> 15) * 0x846CA68Bu;
        return ((x ^ x >> 16) >> 8) / (float)(1 << 24);
    }

    // A place on the edge, from the upper left corner once around, and the way out from there.
    private static (Vector2 At, Vector2 Away) Edge(float part, Vector2 size)
    {
        var (half, along) = (size / 2f, part * 2f * (size.X + size.Y));
        var at = along < size.X ? new Vector2(along - half.X, -half.Y)
            : (along -= size.X) < size.Y ? new Vector2(half.X, along - half.Y)
            : (along -= size.Y) < size.X ? new Vector2(half.X - along, half.Y)
            : new Vector2(-half.X, half.Y - (along - size.X));
        return (at, Vector2.Normalize(at / half));
    }
}
