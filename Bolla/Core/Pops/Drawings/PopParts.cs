using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;

namespace Bolla.Core.Drawings;

internal static class PopParts
{
    internal static double Five(double q) => Math.Abs(Math.Cos(2.5 * q));

    // A rose from above: petals in rings, each with a bright lip. tones from dark to light.
    internal static void Rose(PopCanvas p, double cx, double cy, double r, double a, (Tone, Tone, Tone, Tone, Tone) q, Tone soft = Tone.None)
    {
        var (k, dark, mid, lite, lip) = q;
        ReadOnlySpan<(double, int, double, double)> list = [(1, 5, 0.6, 0), (0.62, 4, 0.5, 0.7), (0.3, 3, 0.32, 0.2)];
        for (var l = 0; l < list.Length; l++)
        {
            var (q2, c, s, o) = list[l];
            for (var i = 0; i < c; i++)
            {
                var g = a + o + (double)i / c * 2 * Math.PI;
                var d = r * q2 * 0.52;
                var x = cx + d * Math.Cos(g);
                var y = cy + d * Math.Sin(g) * 0.92;
                var R = r * s * (l != 0 ? 1 : 0.94);
                Form(p, x, y, R + 1, 0, (u, v, _, _) =>
                {
                    var e = Dist(u, v);
                    if (e > R) return Tone.None;
                    var outer = (u * Math.Cos(g) + v * Math.Sin(g)) / R;
                    var li = 0.5 - (u + v * 1.4) / R * 0.22 - (Math.Cos(g) * 0.5 + Math.Sin(g) * 0.7) * 0.14;
                    if (e > R - 1.1) return outer > 0.55 ? (l == 0 ? k : lip) : outer > 0 ? (l == 0 ? k : dark) : dark;
                    if (l == 0 && e > R - 2.3 && outer > 0.3 && li > 0.5) return lip;
                    return outer < -0.35 ? dark : li > 0.6 ? lite : li < 0.42 ? dark : mid;
                }, soft);
            }
        }
        p.Put(cx, cy, k, soft);
        p.Put(cx + 1, cy, lip, soft);
    }

    internal static void Bokeh(PopCanvas p, int n, int w, int h, int c, (Tone, Tone) tones, int seed = 60, int x0 = 30)
    {
        for (var i = 0; i < c; i++)
        {
            var r = 3 + Bits(i, seed) * 8;
            var q = Math.Sin(n / 22.0 + i * 2.3);
            var x = x0 + Bits(i, seed + 1) * (w - x0) + 3 * Math.Sin(n / 40.0 + i);
            var y = Bits(i, seed + 2) * h + 2 * Math.Cos(n / 37.0 + i);
            if (q > -0.55 && Softly(p, x, y, r) == Tone.None)
            {
                Form(p, x, y, r, 0, (u, v, X, Y) =>
                {
                    var d = Dist(u, v);
                    return d > r ? Tone.None : q < 0 && (X + Y) % 2 != 0 ? Tone.None : d > r - 1.1 ? tones.Item2 is var o && o != Tone.None ? o : tones.Item1 : tones.Item1;
                });
            }
        }
    }

    internal static void BigFly(PopCanvas p, int n, int cx, double cy, int r, int o, Tone[] T, Tone[] G)
    {
        var q = n / 27.0 + o;
        var x = cx + 9 * Math.Sin(q);
        var y = cy + 6 * Math.Sin(q * 2) + Math.Sin(n / 3.0);
        var beat = 0.4 + 0.6 * Math.Abs(Math.Sin(n / 5.5 + o));
        Halo(p, x, y, r * 1.8, G);
        Butterfly(p, x, y, r, 0.3 * Math.Cos(q), beat, T);
        for (var k = 1; k < 13; k++)
        {
            var Q = q - k * 0.09;
            if ((k + n) % 3 != 0) p.Put(cx + 9 * Math.Sin(Q) + 3 * Math.Sin(k * 2), cy + 6 * Math.Sin(Q * 2) + r * 0.5 + k * 1.3, k > 7 ? G[0] : T[1]);
        }
    }

    // A heart from an old game: 11 wide, 10 high. o edge, r colour, l light, d shade.
    internal static readonly string[] GAMEHEART =
    [
        "..ooo.ooo..",
        ".orrrorrdo.",
        "orllrrrrrdo",
        "orlrrrrrrdo",
        "orrrrrrrrdo",
        ".orrrrrrdo.",
        "..orrrrdo..",
        "...orrdo...",
        "....odo....",
        ".....o.....",
    ];

    internal static void Ladybird(PopCanvas p, double cx, double cy, double r, double a, int n, Tone soft = Tone.None) => Form(p, cx, cy, r * 1.8, a, (u, v, _, _) =>
    {
        u /= r;
        v /= r;
        var V = Math.Abs(v);
        var B = u * u + Square(v / 0.88);
        var e = 1.3 / r;
        if (B > 1)
        {
            var H = Square((u - 0.95) / 0.5) + Square(v / 0.58);
            if (H < 1) return Dist(u - 1.08, V - 0.3) < 0.2 ? Tone.E7 : Tone.E3;
            return (Math.Abs(u - (-0.45) - 0.12 * Math.Sin(n / 1.6 + 0 * 2 + (v > 0 ? 3 : 0)) - (V - 0.9) * 0.3) < 0.7 / r && V < 1.12 || Math.Abs(u - 0.4 - 0.12 * Math.Sin(n / 1.6 + 1 * 2 + (v > 0 ? 3 : 0)) - (V - 0.9) * 0.3) < 0.7 / r && V < 1.12) ? Tone.E3 : Tone.None;
        }
        if (B > 1 - e * 1.4) return Tone.E3;
        if (V < 0.55 / r) return Tone.E3;
        if (Dist(u + 0.42, V - 0.44) < 0.23 || Dist(u - 0.34, V - 0.42) < 0.21) return Tone.E3;
        var c = Math.Cos(a);
        var s = Math.Sin(a);
        var X = u * c - v * s;
        var Y = u * s + v * c;
        var l = -X * 0.5 - Y * 0.7;
        return l > 0.4 ? Tone.L1 : l > 0.12 ? Tone.E1 : l < -0.4 ? Tone.E2 : Tone.E0;
    }, soft);

    internal static readonly (Func<double, double, bool> One, Func<double, double, bool> Two) NOTE = ((u, v) => Square(((u + 0.28) * 0.95 + (v - 0.62) * 0.3) / 0.36) + Square(((v - 0.62) - (u + 0.28) * 0.3) / 0.27) < 1 || (u > -0.06 && u < 0.12 && v > -0.95 && v < 0.62) || (u >= 0.06 && u < 0.62 && Math.Abs(v + 0.72 - (u - 0.06) * 0.85 + (u > 0.4 ? 0.12 : 0)) < 0.18 - (u - 0.06) * 0.1), (u, v) => (Square(((u - (-0.6)) + (v - 0.62) * 0.3) / 0.33) + Square(((v - 0.62) - (u - (-0.6)) * 0.3) / 0.25) < 1 || Square(((u - 0.42) + (v - 0.46) * 0.3) / 0.33) + Square(((v - 0.46) - (u - 0.42) * 0.3) / 0.25) < 1) || (u > -0.45 && u < -0.27 && v > -0.62 && v < 0.62) || (u > 0.57 && u < 0.75 && v > -0.8 && v < 0.46) || (u > -0.45 && u < 0.75 && Math.Abs(v + 0.68 + (u - 0.15) * 0.16) < 0.17));

    internal static void NoteAt(PopCanvas p, double x, double y, double r, double a, bool two, (Tone, Tone, Tone) q, Tone soft = Tone.None)
    {
        var (edge, mid, lite) = q;
        Form(p, x, y, r * 1.1, a, (u, v, _, _) =>
        {
            u /= r;
            v /= r;
            Func<double, double, bool> f = two ? NOTE.Two : NOTE.One;
            if (!f(u, v)) return Tone.None;
            var e = 1.1 / r;
            return !f(u - e, v - e) ? lite : !f(u + e, v + e) ? edge : mid;
        }, soft);
    }

    // Things that float up over and over: [x, offset, size, speed]. Calls draw(x, y, size, i, part of the way).
    internal static void Risers(int n, int h, (int, double, double, double)[] list, Action<double, double, double, int, double> draw)
    {
        for (var i = 0; i < list.Length; i++)
        {
            var (x, o, r, v) = list[i];
            var span = h + r * 3 + 8;
            var q = Mod(n * v + o * span, span);
            draw(x + (3 + r * 0.25) * Math.Sin(q / 15 + i * 1.7), h + r * 1.5 + 2 - q, r, i, q / span);
        }
    }
}
