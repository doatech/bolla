using System;
using System.Collections.Generic;
using System.Numerics;

namespace Bolla.Core;

// Screen rectangles of the parts of the game's UI a bubble must not be drawn over. Refilled every frame; the list is reused.
// drawn: for a part that can be larger than what it shows, or show nothing at all, the box around what it really draws.
// Looking that up takes a while, so it is only done for what a bubble touches.
public sealed class Occluders(Func<nint, (Vector2 Min, Vector2 Max)>? drawn = null)
{
    // A layer this close to the full screen in both directions is an overlay (nameplates, fades), not a window.
    // Both, not either: a tall window like the map can reach 90% of a small game window's height. Full-width text
    // bands are excluded by name instead.
    public const float ScreenFraction = 0.9f;

    // Part: what to look up, 0 once that is done or for a window that fills its whole box.
    private readonly List<(Vector2 Min, Vector2 Max, nint Part)> rects = [];

    public void Clear() => rects.Clear();

    public void Add(Vector2 min, Vector2 size, Vector2 screen, nint part = 0)
    {
        // Negated so NaN is rejected too.
        if (!(size.X > 0f && size.Y > 0f) || !float.IsFinite(min.X + min.Y + size.X + size.Y)) return;
        if (size.X >= screen.X * ScreenFraction && size.Y >= screen.Y * ScreenFraction) return;
        rects.Add((min, min + size, part));
    }

    // Touching edges don't count.
    public bool Covers(Vector2 min, Vector2 size)
    {
        var max = min + size;
        for (var i = 0; i < rects.Count; i++)
        {
            if (!Overlaps(rects[i].Min, rects[i].Max)) continue;
            if (rects[i].Part == 0 || drawn is null) return true;
            var inside = drawn(rects[i].Part);
            rects[i] = (Vector2.Max(rects[i].Min, inside.Min), Vector2.Min(rects[i].Max, inside.Max), 0);
            if (Overlaps(rects[i].Min, rects[i].Max)) return true;
        }
        return false;

        // An empty one has its corners the wrong way round, and overlaps nothing.
        bool Overlaps(Vector2 rMin, Vector2 rMax) =>
            rMin.X < rMax.X && rMin.Y < rMax.Y && min.X < rMax.X && rMin.X < max.X && min.Y < rMax.Y && rMin.Y < max.Y;
    }
}
