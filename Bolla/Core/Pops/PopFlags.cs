using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using static Bolla.Core.PopDraw;

namespace Bolla.Core;

// Plain full flags in their exact colours, as satin that waves. No scenes, no objects, no outlines.
internal static class PopFlags
{
    // The two folds: how far the cloth is moved, and how much it faces the light. A fold rises slowly and drops fast.
    private const int Steps = 512;
    private const double Turn = Steps / (2 * Math.PI);
    private static readonly double[] firstMove = Make<double>(Steps, i => 2.6 * Math.Sin(Fold(i)));
    private static readonly double[] firstLight = Make<double>(Steps, i => -Math.Cos(Fold(i)) * (1 + 0.55 * Math.Cos(i / Turn)) * 0.74);
    private static readonly double[] secondMove = Make<double>(Steps, i => 2.2 * Math.Sin(i / Turn));
    private static readonly double[] secondLight = Make<double>(Steps, i => -0.55 * Math.Cos(i / Turn));

    private static double Fold(int i) => i / Turn + 0.55 * Math.Sin(i / Turn);

    // stripes: from top to bottom. One that is there twice is wider. ink: the colour of the writing.
    public static PopShape Of(uint[] stripes, uint ink)
    {
        var (first, isDark) = PopTones.Light(stripes, ink);
        Tone[] levels = [Tone.B0, Tone.D0, Tone.E0, Tone.L0, Tone.M0, Tone.H0];
        return (p, n, w, h) =>
        {
            var calm = Calm(p, w, h);
            for (int y = 0, at = 0; y < h; y++)
            {
                var (fast, slow) = (y / 26.0 - n / 8.0, -y / 40.0 - n / 19.0 + 1.3);
                for (var x = 0; x < w; x++, at++)
                {
                    var (a, b) = (Floor((fast + x / 11.5) * Turn) & Steps - 1, Floor((slow + x / 27.0) * Turn) & Steps - 1);
                    // It moves more the farther it is from its pole.
                    var far = 0.5 + 0.5 * x / w;
                    var stripe = Math.Clamp(Floor((y - far * (firstMove[a] + secondMove[b])) / h * stripes.Length), 0, stripes.Length - 1);
                    var light = firstLight[a] + secondLight[b];
                    var level = 2.45 + far * (light * 1.6 + (light > 0.62 ? (light - 0.62) * 3.4 : 0));
                    var readable = first[stripe] + 0.5;
                    if (calm[at] > 0 && (isDark ? level < readable : level > readable)) level += (readable - level) * calm[at];
                    p.Put(x, y, Nth(levels[Math.Clamp(Floor(level + (Grain(x, y) - 0.5) * 0.66), 0, 5)], stripe));
                }
            }
        };
    }

    // Where the writing is, a broad fold lies in the light and hardly moves. It is as slanted as the others and fades out softly.
    private static double[] Calm(PopCanvas p, int w, int h)
    {
        var parts = new List<PopText>();
        foreach (var text in p.Texts.OrderBy(text => text.Top)) parts.Add(new(Math.Max(0, Math.Floor(text.Left)), Math.Max(0, Math.Floor(text.Top)), Math.Min(w, Math.Ceiling(text.Right)), Math.Min(h, Math.Ceiling(text.Bottom))));
        // The gap between two lines belongs to it.
        for (var i = parts.Count - 1; i > 0; i--)
        {
            var (upper, lower) = (parts[i - 1], parts[i]);
            if (lower.Top - upper.Bottom < 14) parts.Add(new(Math.Max(upper.Left, lower.Left), upper.Bottom, Math.Min(upper.Right, lower.Right), lower.Top));
        }
        // Only for where the writing is now: every letter that is typed moves it.
        var kept = Once(p, "calm", () => new StrongBox<(string Where, double[] Calm)>());
        var where = string.Join(' ', parts);
        if (kept.Value.Where != where) kept.Value = (where, Make(w * h, i => At(i % w, i / w)));
        return kept.Value.Calm;

        double At(int x, int y)
        {
            var near = 99.0;
            foreach (var (left, top, right, bottom) in parts)
            {
                var slanted = x + (y - (top + bottom) / 2) * 0.44;
                var end = (bottom - top) * 0.22;
                near = Math.Min(near, Math.Max(Math.Max(left - end - slanted, Math.Max(0, slanted - right - end)), Math.Max(top - y, Math.Max(0, y - bottom + 1)) * 1.5));
            }
            return 1 - Smooth(Clamp((near - 1 + 5 * (Noise(x / 9.0 + 3, y / 9.0) - 0.5)) / 15));
        }
    }
}
