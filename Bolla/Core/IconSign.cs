using System;
using System.Collections.Generic;
using System.Numerics;

namespace Bolla.Core;

// The game's icons have a soft shadow below the sign, and often more room on one side of it than on the other.
public static class IconSign
{
    // The shadow is darker than this.
    private const int Visible = 90;

    // The middle of the sign as the eye sees it: of the area a string around it would hold. In shares of the icon's width and height, null when nothing in it is bright enough.
    // pixels: 4 bytes each, blue, green, red, alpha.
    public static Vector2? Middle(ReadOnlySpan<byte> pixels, int width, int height)
    {
        List<Vector2> left = [], right = [];
        for (var y = 0; y < height; y++)
        {
            var (first, last) = (width, -1);
            for (var x = 0; x < width; x++)
            {
                var pixel = pixels.Slice((y * width + x) * 4, 4);
                if (Math.Max(pixel[0], Math.Max(pixel[1], pixel[2])) * pixel[3] <= Visible * 255) continue;
                (first, last) = (Math.Min(first, x), x);
            }
            if (last < 0) continue;
            Pull(left, new Vector2(first, y), -1f);
            Pull(left, new Vector2(first, y + 1), -1f);
            Pull(right, new Vector2(last + 1, y), 1f);
            Pull(right, new Vector2(last + 1, y + 1), 1f);
        }
        if (left.Count == 0) return null;

        right.Reverse();
        List<Vector2> around = [.. left, .. right];
        var (sum, area) = (Vector2.Zero, 0f);
        for (var i = 0; i < around.Count; i++)
        {
            var (a, b) = (around[i], around[(i + 1) % around.Count]);
            var part = a.X * b.Y - a.Y * b.X;
            (sum, area) = (sum + (a + b) * part, area + part);
        }
        return sum / (3f * area) / new Vector2(width, height);
    }

    // The next point of the string on one side, from top to bottom. Those before it that it no longer touches go.
    private static void Pull(List<Vector2> side, Vector2 to, float turn)
    {
        while (side.Count > 1)
        {
            var (a, b) = (side[^1] - side[^2], to - side[^2]);
            if ((a.X * b.Y - a.Y * b.X) * turn > 0f) break;
            side.RemoveAt(side.Count - 1);
        }
        side.Add(to);
    }
}
