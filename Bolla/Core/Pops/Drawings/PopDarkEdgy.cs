using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopDarkEdgy
{
    // A round limb along f(q), q from 0 to 1. tones from shade to light, the light comes from (lx, ly).
    private static void Limb(PopCanvas p, Func<double, (double, double)> f, int c, Func<double, double> wide, Tone[] tones, double lx = -0.5, double ly = -0.6, Tone soft = Tone.None)
    {
        for (var i = 0; i < tones.Length; i++)
        {
            var t = tones[i];
            var s = (double)i / tones.Length;
            for (var k = 0; k <= c; k++)
            {
                var q = (double)k / c;
                var r = wide(q);
                var (x, y) = f(q);
                var R = r * (1 - s * 0.92);
                if (i != 0 && r < 0.9) continue;
                if (R < 0.7) p.Put(x + lx * r * s * 0.9, y + ly * r * s * 0.9, t, soft);
                else p.Disc(x + lx * r * s * 0.9, y + ly * r * s * 0.9, R, t | soft);
            }
        }
    }

    // A flame on a wick at x, y. s is half its width. tones: outside, middle, core.
    private static void Flame(PopCanvas p, int n, double x, int y, double s, int i, (Tone, Tone, Tone) q)
    {
        var (outer, mid, core) = q;
        Form(p, x, y - s * 1.6, s * 2.6, 0, (u, v, _, _) =>
        {
            var up = (s * 1.6 - v) / (s * 4);
            var lean = Math.Sin(n / 4.3 + i * 2 - up * 2) * s * 0.7 * up * up * 2;
            var W = up < 0 || up > 1 ? -1 : s * (up < 0.28 ? Math.Sqrt(1 - Square((0.28 - up) / 0.32)) : Math.Pow(1 - (up - 0.28) / 0.72, 0.8)) * (1 + 0.1 * Math.Sin(n / 2.7 + i * 3));
            var d = Math.Abs(u - lean) / W;
            return W < 0 || d > 1 ? Tone.None : d < 0.5 && up < 0.52 && up > 0.08 ? core : d < 0.78 && up < 0.72 ? mid : outer;
        });
    }

    // A wax candle that stands on base. tones from shade to light.
    private static void Candle(PopCanvas p, int n, double x, double foot, int wide, int tall, int i, Tone[] tones, (Tone, Tone, Tone) fire, Tone[]? glow)
    {
        var top = Round(foot - tall);
        var l = Round(x - wide / 2.0);
        if (glow is not null)
        {
            Halo(p, x, top - 4, wide * 1.7 + 9 + Math.Sin(n / 3.1 + i * 2), glow);
            return;
        }
        for (var u = 0; u < wide; u++)
        {
            var f = (u + 0.5) / wide;
            var drip = Round(tall * (0.1 + 0.4 * Bits(u + i * 9, 3)));
            for (var v = 0; v < tall; v++)
            {
                var e = v < 5 ? 0.3 - v * 0.05 : 0;
                p.Put(l + u, top + v, Ramp(0.86 - Math.Abs(f - 0.36) * 1.1 + e - (v > drip ? 0.18 : 0), tones, l + u, top + v, 0.6));
            }
        }
        if (wide > 3) p.Put(l + 1, top, tones[^1]);
        for (var k = 0; k < 2; k++)
        {
            var m = Mod(n * 0.16 + i * 7 + k * 40, 80);
            var u = k != 0 ? wide : -1;
            if (m < tall * 0.7) p.Box(l + u, top + 1, 1, 2 + m, tones[k != 0 ? 0 : 1]);
            if (m < tall * 0.7) p.Put(l + u, top + 3 + m, tones[2]);
        }
        p.Box(x - 0.5, top - 2, 1, 2, tones[0]);
        Flame(p, n, x - 0.5, top - 2, Math.Max(1.3, wide * 0.36), i, fire);
    }

    // Like form, for something long and thin: only looks at the pixels near it. r is half its length, b half its width.
    private static void Slim(PopCanvas p, double cx, double cy, double r, double b, double a, Func<double, double, int, int, Tone> fn, Tone soft)
    {
        var c = Math.Cos(a);
        var s = Math.Sin(a);
        var rx = Math.Abs(c) * r + Math.Abs(s) * b;
        var ry = Math.Abs(s) * r + Math.Abs(c) * b;
        for (var y = Ceil(cy - ry); y <= cy + ry; y++)
        {
            for (var x = Ceil(cx - rx); x <= cx + rx; x++)
            {
                var X = x - cx;
                var Y = y - cy;
                var v = Y * c - X * s;
                if (v > b || v < -b) continue;
                var t = fn(X * c + Y * s, v, x, y);
                if (t != Tone.None) p.Put(x, y, t, soft);
            }
        }
    }

    // Pictures for the badges of Emo. The broken heart: a light, b colour, c shade, d deep, s shine, k the crack.
    private static readonly string[] HEART_L =
    [
        "...aaaaa.....aaaaa...",
        "..aaaaaaak..aaaabbb..",
        ".aassaaabkk.aabbbbbb.",
        "aassaaabbbkkabbbbbbbc",
        "aasaaabbbbbkkabbbbbbc",
        "aaaaabbbbbkkaabbbbbcc",
        "aaaabbbbbkkaabbbbbbcc",
        "aaabbbbbbbkkabbbbbccc",
        ".aabbbbbbbbkkabbbbcc.",
        "..abbbbbbbkkabbbbcc..",
        "...bbbbbbkkabbbccc...",
        "....bbbbbbkkabccc....",
        ".....bbbbbbkkccc.....",
        "......bbbbkkccc......",
        ".......cbbkccc.......",
        "........cckcc........",
        ".........ckc.........",
        "..........k..........",
    ];

    private static readonly string[] HEART_S =
    [
        "..aaaa.....aaaa..",
        ".aaaaaak.aaabbbb.",
        "aassaabkkaabbbbbc",
        "aasaabbbkkabbbbbc",
        "aaaabbbkkabbbbbcc",
        "aaabbbbbkkabbbccc",
        ".aabbbbbbkkabbcc.",
        "..abbbbbkkabbcc..",
        "...bbbbbbkkccc...",
        "....bbbbkkccc....",
        ".....cbbkccc.....",
        "......cckcc......",
        ".......ckc.......",
        "........k........",
    ];

    private static readonly string[] SAD_L =
    [
        "....k...k....",
        "..kk.....kk..",
        ".............",
        "...kk...kk...",
        "...kk...kk...",
        "...kk...kk...",
        "..........T..",
        ".....kkk..TT.",
        "....kkkkk.TT.",
        "...kk...kk...",
        "...k.....k...",
    ];

    private static readonly string[] SAD_S =
    [
        ".kk...kk.",
        ".kk...kk.",
        "......TT.",
        "..kkkkkT.",
        ".kk...kk.",
        ".k.....k.",
    ];

    // In the Dark: someone in a long coat on a roof, in front of the full moon. Something has torn the sky open.
    internal static void Rooftop(PopCanvas p, int n, int w, int h)
    {
        var mx = w - 31;
        var my = h * 0.53;
        var R = h < 60 ? 18 : 24;
        var K = h < 60 ? 0.84 : 1;
        var ridge = h - Round(15 * K);
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1.02 - Dist((x - mx + 12) / 96.0, (y - h * 1.02) / 52);
            return q > 0 ? Ramp(q * 0.72, [Tone.None, Tone.E8, Tone.E8, Tone.E7], x, y, 1) : Tone.None;
        });
        Halo(p, mx, my, R * 1.75, [Tone.E5, Tone.E4, Tone.E4, Tone.E3]);
        Twinkle(p, n, w, h * 0.7, 30, [Tone.E1, Tone.E2, Tone.E3], 33);
        (int, int, double)[] pits = [(-7, -10, 5.5), (-1, -5, 3), (-12, -3, 2.4), (8, -15, 2.4), (-15, 5, 2), (-3, 14, 3.4), (-9, 11, 1.8), (15, -3, 2.2), (3, 3, 1.8)];
        var M = Still<Tone>(p, "moon", 49, 49, (x, y) =>
        {
            var u = (x - 24) / 24.0 * 22;
            var v = (y - 24) / 24.0 * 22;
            var d = Dist(u, v);
            if (d > 22) return Tone.None;
            var l = 0.76 - u / 22 * 0.14 - v / 22 * 0.1 + (Noise(x / 8.0 + 3, y / 8.0) - 0.5) * 0.42 - (d > 19 ? 0.06 : 0);
            foreach (var (a, b, r) in pits)
            {
                var e = Dist(u - a, v - b) / r;
                if (e < 1) l += (u - a + v - b) / r * 0.18 - 0.24;
                else if (e < 1.35 && u - a + v - b > 0) l += 0.16;
            }
            return Ramp(Clamp(l), [Tone.E3, Tone.E2, Tone.E1, Tone.E0], x, y, 0.8);
        });
        Form(p, mx, my, R, 0, (u, v, _, _) => Dist(u, v) > R ? Tone.None : M[Round(v / R * 23.4 + 24) * 49 + Round(u / R * 23.4 + 24)]);
        for (var y = Round(h * 0.4); y < ridge; y++)
        {
            for (var x = 56; x < w; x++)
            {
                var b = ((double)y / h - 0.4) * (Dist(x - mx, y - my) < R ? 0.2 : 0.55);
                var c = Noise(x / 17.0 + n / 46.0, y / 2.6) + Noise(x / 7.0 + n / 38.0 + 20, y / 1.7) * 0.3;
                if (c > 0.94 - b) p.Put(x, y, Dist(x - mx, y - my) < R ? Or((c > 1.1 - b ? Tone.E3 : Tone.None), Tone.E2) : c > 1.04 - b ? Tone.E5 : Tone.E4);
            }
        }
        // Three claw marks: they glow, cool down and close.
        var q = Mod(n + 30, 150);
        var span = Clamp(q / 7);
        var heat = q < 78 ? 1 : 1 - (q - 78) / 34;
        if (heat > 0)
        {
            for (var i = 0; i < 3; i++)
            {
                for (var k = 0; k < 76 * span; k++)
                {
                    var t = k / 76.0;
                    var x = w - 26 - i * 11 - 40 * t - 3 * Math.Sin(t * 3);
                    var y = -2 + i * 3 + h * 0.8 * t;
                    var W2 = (3.4 - Math.Abs(i - 1) * 0.9) * Math.Sin(Math.PI * Math.Min(1, 0.05 + t * 0.95)) * (0.35 + 0.65 * heat);
                    var hot = heat > 0.75 && t > 0.12 && t < 0.86;
                    for (var u = -W2 - 1.2; u <= W2 + 1.2; u++)
                    {
                        var e = Math.Abs(u);
                        if (e > W2)
                        {
                            if (Grain(Round(x + u), Round(y)) < heat * 0.6) p.Put(x + u, y, Tone.E8);
                        }
                        else p.Put(x + u, y, e < W2 * 0.42 && hot ? Tone.E9 : heat > 0.45 ? (u > 0 ? Tone.E7 : Tone.E6) : u > 0 ? Tone.E8 : Tone.E7);
                    }
                }
            }
        }
        if (heat > 0.2)
        {
            for (var i = 0; i < 16; i++)
            {
                var m = Mod(n * (0.6 + Bits(i, 2) * 0.5) + i * 11, 60);
                var t = Bits(i, 1);
                var x = w - 28 - Bits(i, 3) * 24 - 40 * t - m * 0.35;
                var y = h * 0.84 * t + m * m * 0.008;
                p.Put(x, y, m < 22 ? Tone.E9 : m < 42 ? Tone.E6 : Tone.E7, Softly(p, x, y, 1));
            }
        }
        ReadOnlySpan<(int, int, int, int)> list = [(2, 9, 8, 6), (15, 7, 13, 9), (27, 11, 6, 3), (43, 6, 17, 12), (54, 9, 9, 6), (68, 8, 12, 9), (80, 13, 7, 3)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, W3, t, s) = list[i];
            var y = h - 3 - t * K;
            p.Box(x, y, W3, h - y, Tone.E5);
            p.Box(x + W3 - 1, y, 1, h - y, Tone.E4);
            for (var v = 0; v < s; v++)
            {
                var a = (1 - (double)v / s) * W3 / 2;
                p.Box(x + W3 / 2.0 - a, y - v, a * 2, 1, Tone.E5);
                p.Put(x + W3 / 2.0 + a - 1, y - v, Tone.E4);
            }
            if (i % 2 != 0) p.Box(x + W3 / 2.0 - 1, y + 3, 2, 3, Mod(n + i * 40, 160) < 120 ? Tone.E7 : Tone.E8);
        }
        // The roof in front: tiles in the moonlight, iron along the top.
        for (var x = w - 66; x < w; x++)
        {
            for (var y = ridge; y < h; y++)
            {
                var v = y - ridge;
                var l = w - 58 - v * 0.75;
                if (x < l) continue;
                var row = Floor(v / 3.0);
                var c = Mod(x + (row % 2) * 3, 6);
                p.Put(x, y, v < 1 ? Tone.E2 : v < 2 ? Tone.K : x < l + 1.5 ? Tone.E3 : v % 3 == 1 ? Tone.K : c < 1 ? Tone.K : v % 3 == 2 && c < 5 ? (x > w - 46 && x < w - 12 && row < 3 ? Tone.E3 : Tone.E4) : Tone.E5);
            }
        }
        for (var x = w - 54; x < w; x += 6)
        {
            p.Box(x, ridge - 3, 1, 3, Tone.K);
            p.Put(x - 1, ridge - 2, Tone.K);
            p.Put(x + 1, ridge - 2, Tone.K);
            p.Put(x, ridge - 4, Tone.E3);
        }
        // The coat and the scarf in the wind.
        var X = w - 25;
        var foot = ridge;
        var H = Round(27 * K);
        var neck = foot - H + 7;
        var gust = 0.6 + 0.4 * Math.Sin(n / 23.0);
        double W(double q, double o) => Math.Sin(n / 3.4 - q * 5 + o);
        foreach (var (o, d, t) in (ReadOnlySpan<(double, double, Tone)>)[(0, 0.5, Tone.E7), (1.4, 0, Tone.E6)])
        {
            for (var k = 0; k < 27; k++)
            {
                var f = k / 27.0;
                var x = X - 1 - k * (0.92 - d * 0.2);
                var y = neck + 1 + d * 5 * f + (1 + 3 * f) * W(f, o) * 0.8 - f * (9 + 7 * gust);
                p.Box(x, y, 1, f > 0.94 ? 1 : 3 - (k < 4 ? 1 : 0), t);
                p.Put(x, y, t == Tone.E6 && W(f, o + 1.2) > 0.1 ? Tone.E9 : t);
                p.Put(x, y + 2, Tone.E7);
            }
        }
        for (var v = 0; v < H - 9; v++)
        {
            var f = (double)v / (H - 9);
            var y = neck + 2 + v;
            var fly = f * f * (7 + 4 * gust) + f * 2 * W(f * 0.8, 1);
            var l = X - 4 - f * 1.5 - fly;
            var r = X + 4 + f * 1.4 - (f > 0.8 ? 1 : 0);
            p.Box(l, y, r - l, 1, Tone.K);
            p.Put(r - 1, y, Tone.E2);
            p.Put(l, y, Tone.E4);
            if (f > 0.35)
            {
                p.Put(X - 1 - fly * 0.4, y, Tone.E4);
                if (f > 0.6) p.Put(X - 3 - fly * 0.75, y, Tone.E5);
            }
        }
        p.Box(X - 3, foot - 5, 2, 5, Tone.K);
        p.Box(X + 1, foot - 5, 2, 5, Tone.K);
        p.Put(X + 2, foot - 4, Tone.E3);
        p.Box(X - 5, foot - 1, 4, 1, Tone.K);
        p.Box(X, foot - 1, 4, 1, Tone.K);
        p.Line(X + 6, neck - 5, X - 5, neck + 14, Tone.E3);
        p.Line(X + 7, neck - 5, X + 4, neck, Tone.E1);
        p.Box(X + 6, neck - 9, 2, 4, Tone.E7);
        p.Put(X + 8, neck - 10, Tone.E6);
        p.Box(X + 4, neck - 5, 5, 1, Tone.E1);
        p.Box(X - 3, neck - 1, 7, 3, Tone.E7);
        p.Box(X - 3, neck - 1, 4, 1, Tone.E6);
        Form(p, X, neck - 4, 6, 0, (u, v, _, _) =>
        {
            var d = Dist(u, v);
            var s = 3.7 + 1.5 * Math.Max(0, Math.Cos(Math.Atan2(v + 1, u) * 6 + 0.5 + 0.2 * Math.Sin(n / 5.0))) * (v < 1 ? 1 : 0);
            return d > s ? Tone.None : u > 1.6 && d > 2.8 ? Tone.E2 : Tone.K;
        });
        p.Box(X - 3, neck - 4, 2, 3, Tone.E2);
        p.Put(X - 3, neck - 2, Tone.E1);
        if (Mod(n, 70) > 3)
        {
            p.Put(X - 3, neck - 4, Tone.E9);
            var t = 3 + 3 * gust;
            for (var k = 1; k < t; k++) p.Put(X - 3 + k, neck - 4 - k * 0.25, k < 3 ? Tone.E6 : Tone.E7);
        }
        ReadOnlySpan<(int, double, double)> list2 = [(0, 0.62, 0.55), (55, 0.7, 0.48), (90, 0.16, 0.62)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (o, y, v) = list2[i];
            var x = w + 12 - Mod(n * v + o, w + 24);
            var Y = y * h + 3 * Math.Sin(n / 15.0 + i * 2);
            var f = Math.Sin(n / 2.4 + i * 2);
            var so = Softly(p, x, Y, 5);
            var t = i == 2 ? Tone.K : Tone.E4;
            for (var u = -5; u <= 5; u++)
            {
                var a = Math.Abs(u);
                p.Box(x + u, Y - f * a * 0.5 + (a > 3 ? 1 : 0), 1, a < 2 ? 2 : 1, t | so);
            }
            p.Put(x - 2, Y, t, so);
        }
    }

    // Goth Dinner: candles, black roses and a glass of red wine below a cobweb with dew on it.
    internal static void Boudoir(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.76 : 1;
        var wall = Still<Tone>(p, "wallpaper", w, h, (x, y) =>
        {
            var q = (double)y / h * 0.95 - 0.28 + 0.16 * Math.Cos((x - 60) / 34.0);
            var i = Floor(x / 17.0);
            var X = Math.Abs(Mod(x, 17) - 8);
            var Y = Math.Abs(Mod(y + (i % 2 != 0 ? 11 : 0), 22) - 11);
            var s = X / 6.4 + Y / 9.4;
            var orn = (s < 1 && s > 0.78) || (s < 0.5 && Math.Abs(X - 2.4) > 0.9) || (X < 1 && Y > 9);
            return orn ? (q > 0.4 + Grain(x, y) * 0.3 ? Tone.E3 : Tone.E4) : Ramp(Clamp(q * 0.62), [Tone.None, Tone.E4, Tone.E4, Tone.E7], x, y, 1);
        });
        Pixels(p, w, h, (x, y) => wall[y * w + x]);
        foreach (var (x, o) in (ReadOnlySpan<(int, double)>)[(20, 0), (63, 2.2), (w - 48, 4)])
        {
            for (var k = 0; k < h; k++)
            {
                var q = (double)k / h;
                var X = x + (2 + 9 * q) * Math.Sin(k / 9.0 - n / 11.0 + o);
                var Y = h - 26 * K - k;
                var s = 1 + q * 2.6;
                for (var u = -s; u <= s; u++)
                {
                    if (Grain(Round(X + u), Round(Y)) > 0.35 + q * 0.6) p.Put(X + u, Y, q < 0.4 ? Tone.E3 : Tone.E4);
                }
            }
        }
        // The web hangs from the corner. at: a point on spoke a, r away from it.
        var ox = w + 3;
        var oy = -3;
        var S = 7;
        int[] reach = [52, 50, 52, 50, 52, 54, 58];
        var sw = Math.Sin(n / 19.0);
        (double, double) At(int a, double r)
        {
            var g = Math.PI * (0.505 + (double)a / (S - 1) * 0.485);
            return (ox + Math.Cos(g) * r + sw * r / 60, oy + Math.Sin(g) * r * (h < 60 ? 0.8 : 1));
        }
        for (var a = 0; a < S; a++)
        {
            var (x, y) = At(a, reach[a] * 1.12);
            p.Line(ox, oy, x, y, Tone.E3);
            var (X, Y) = At(a, reach[a] * 0.7);
            p.Line(ox, oy, X, Y, Tone.E2);
        }
        for (var r = 1; r < 7; r++)
        {
            for (var a = 0; a < S - 1; a++)
            {
                var c = (r - 0.1) / 6.2;
                var A = At(a, reach[a] * c);
                var B2 = At(a + 1, reach[a + 1] * c);
                var l = Ceil(Dist(A.Item1 - B2.Item1, A.Item2 - B2.Item2));
                var sag = l * 0.17;
                for (var k = 0; k <= l; k++)
                {
                    var t = (double)k / l;
                    var s = Math.Sin(Math.PI * t) * sag;
                    var x = A.Item1 + (B2.Item1 - A.Item1) * t;
                    var y = A.Item2 + (B2.Item2 - A.Item2) * t;
                    var d = Dist(ox - x, oy - y) + 0.01;
                    var X = x + (ox - x) / d * s;
                    var Y = y + (oy - y) / d * s;
                    var lit = Mod(X + Y * 0.6 - n * 0.9, 90) < 9;
                    p.Put(X, Y, lit ? Tone.E0 : r < 5 ? Tone.E2 : Tone.E3, Softly(p, X, Y, 1));
                    if (k != 0 && k % 5 == 0 && (r + a) % 2 == 0) p.Put(X, Y + 1, Math.Sin(n / 7.0 + r * 3 + a * 2) > 0.2 ? Tone.E0 : Tone.E1, Softly(p, X, Y, 1));
                }
            }
        }
        // The spider lets itself down and climbs back.
        {
            var x = w - 35 + 1.5 * Math.Sin(n / 13.0);
            var y = h * (h < 60 ? 0.28 : 0.31 + 0.09 * Math.Sin(n / 31.0));
            Halo(p, x, y, 15, [Tone.E4, Tone.E3, Tone.E3]);
            p.Line(w - 35, 0, x, y - 6, Tone.E1);
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                for (var i = 0; i < 4; i++)
                {
                    var k = 0.8 * Math.Sin(n / 4.0 + i * 1.7 + m);
                    var kx = x + m * (5.4 + (i % 3 != 0 ? 1.4 : 0));
                    var ky = y - 7 + i * 3.1 + k;
                    var ex = x + m * (6.6 + (i % 3 != 0 ? 2.6 : 0));
                    var ey = y - 5.5 + i * 4.6 + k * 1.4 + (i > 1 ? 2 : -3);
                    p.Line(x + m * 1.5, y - 2.5 + i * 0.9, kx, ky, Tone.E9);
                    p.Line(kx, ky, ex, ey, Tone.E9);
                    p.Line(kx - m, ky, ex, ey, Tone.E2);
                    p.Put(kx, ky, Tone.E1);
                }
            }
            p.Disc(x, y - 3.4, 2.7, Tone.E9);
            p.Put(x - 1, y - 5, Tone.E2);
            p.Put(x - 2, y - 4, Tone.E2);
            Ball(p, x, y + 3, 4.6, 5.4, [Tone.E9, Tone.E9, Tone.E9, Tone.E4, Tone.E3, Tone.E2, Tone.E0], -0.55, -0.6);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-1, 1), (0, 1), (1, 1), (0, 2), (0, 3), (-1, 4), (0, 4), (1, 4)]) p.Put(x + u, y + v, Tone.E5);
            p.Put(x - 1, y - 2, Tone.E5);
            p.Put(x + 1, y - 2, Tone.E5);
        }
        var foot = h - 5;
        for (var x = 0; x < w; x++)
        {
            for (var y = foot; y < h; y++)
            {
                var v = y - foot;
                p.Put(x, y, v == 0 ? (Grain(x, y + 1) > 0.5 ? Tone.E2 : Tone.E3) : v == 1 ? Tone.E3 : v == 2 ? Tone.E9 : Mod(x, 8) < 4 != v > 3 ? Tone.E7 : Tone.E9);
            }
        }
        Tone[] wax = [Tone.E7, Tone.E6, Tone.E5, Tone.L5];
        Tone[] pale = [Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        (Tone, Tone, Tone) F = (Tone.E5, Tone.E8, Tone.E0);
        Tone[] G = [Tone.E4, Tone.E7, Tone.E6];
        (int, int, int, int, int)[] row = [(12, 6, 9, 0, 0), (22, 8, 16, 1, 1), (33, 6, 11, 2, 0), (63, 7, 15, 3, 1), (w - 48, 7, 13, 5, 0)];
        for (var k = 0; k < row.Length; k++)
        {
            var (x, W, t, i, c) = row[k];
            if (k == 0)
                foreach (var (x2, W2, t2, i2, _) in row) Candle(p, n, x2, foot + 1, W2, Round(t2 * K), i2, wax, F, G);
            Candle(p, n, x, foot + 1, W, Round(t * K), i, c != 0 ? wax : pale, F, null);
        }
        Tone[] L = [Tone.E9, Tone.E3, Tone.E2];
        double B(int i) => 0.05 * Math.Sin(n / 15.0 + i * 2);
        ReadOnlySpan<(int, int, int, double)> list = [(46, 4, 11, -2.6), (50, 4, 11, -0.5), (44, 2, 10, 3), (76, 3, 11, -0.6), (84, 3, 11, -2.7), (w - 27, 3, 10, -2.5), (w - 5, 6, 11, -2)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, l, a) = list[i];
            LeafAt(p, x, foot - y * K + 2, l, a + B(i), L);
        }
        ReadOnlySpan<(int, int, double, double)> list2 = [(48, 6, 8.5, 0.3), (80, 5, 7.5, 1.1), (w - 1, 7, 9, 0.6)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, y, r, a) = list2[i];
            Rose(p, x, foot - y * K, r * (K < 1 ? 0.86 : 1), a + B(i), (Tone.E7, Tone.E7, Tone.E6, Tone.E5, Tone.L5));
        }
        // The glass, with a kiss on its rim.
        {
            var x = w - 22;
            var t = Round(27 * K);
            var top = foot - t;
            var bowl = Round(t * 0.56);
            var wine = 0.36 + 0.03 * Math.Sin(n / 9.0);
            double Half(int v) => 8 * Math.Sqrt(Math.Max(0, 1 - Square(((double)v / bowl - 0.42) / 0.6)));
            Halo(p, x, top + bowl * 0.5, 17, [Tone.E4, Tone.E7]);
            for (var v = 0; v <= bowl; v++)
            {
                var q = Half(v);
                for (var u = -Round(q); u <= Round(q); u++)
                {
                    var e = q - Math.Abs(u);
                    var lv = bowl * wine + u * 0.1 * Math.Sin(n / 11.0);
                    Tone c = Tone.None;
                    if (e < 0.9) c = u < 0 ? Tone.E0 : Tone.E2;
                    else if (v < lv) c = v > lv - 1 ? Tone.None : Grain(x + u, v) > 0.8 ? Tone.E3 : Tone.None;
                    else c = v < lv + 1 ? Tone.L5 : Ramp(0.55 - u / 12.0 - (v - lv) / bowl * 0.4, [Tone.E7, Tone.E7, Tone.E6, Tone.E5], x + u, top + v);
                    if (u == -4 && v > 2 && v < bowl - 4) c = Tone.E0;
                    if (c != Tone.None) p.Put(x + u, top + v, c);
                }
            }
            for (var u = -5; u <= 5; u++) p.Put(x + u, top, u < 2 ? Tone.E0 : Tone.E1);
            p.Box(x, top + bowl, 1, t - bowl, Tone.E0);
            p.Box(x + 1, top + bowl, 1, t - bowl, Tone.E2);
            p.Box(x - 5, foot - 1, 12, 1, Tone.E1);
            p.Box(x - 3, foot - 2, 8, 1, Tone.E2);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(2, 1), (3, 1), (5, 1), (2, 2), (3, 2), (4, 2), (5, 2), (3, 3), (4, 3)]) p.Put(x + u, top + v, Tone.E5);
            if (Mod(n, 74) < 14) Glint(p, x - 4, top + 4, Mod(n, 74) < 4 || Mod(n, 74) > 10 ? 2 : 4, Tone.E0, Tone.E0);
        }
    }

    // Crimson Red: a hall with tall windows, a red moon over the castle outside, bats, and velvet curtains.
    internal static void Castlehall(PopCanvas p, int n, int w, int h)
    {
        var floor = Round(h * 0.76);
        var spring = Round(h * 0.36);
        var W = 12;
        var gap = 32;
        var mid = w - 28;
        var moonx = w - 31;
        var moony = h * 0.33;
        var sill = floor - 6;
        var T = Still<int>(p, "castlehall", w, h, (x, y) =>
        {
            if (y >= floor) return 0;
            var c = Mod(x - mid + gap / 2.0, gap) - gap / 2.0;
            bool Arch(double a) => y < sill + (a > W ? 2 : 0) && Math.Abs(c) < a && (y >= spring || (Dist(c - a, y - spring) < 2 * a && Dist(c + a, y - spring) < 2 * a));
            if (Arch(W))
            {
                var bar = Math.Abs(c) < 1 || (y > spring && (y - spring) % 9 < 1) || (y > spring - 1 && y < spring + 1);
                return bar ? 2 : 1;
            }
            if (Arch(W + 2.5)) return c < 0 ? 4 : 3;
            var row = Floor(y / 7.0);
            var bx = Mod(x + (row % 2) * 8, 16);
            return y % 7 == 0 || bx == 0 ? 6 : 5;
        });
        Pixels(p, w, floor, (x, y) =>
        {
            var t = T[y * w + x];
            if (t > 2) return t == 3 ? Tone.E4 : t == 4 ? Tone.K : t == 6 ? Tone.E5 : Grain(x, y) > 0.55 + 0.5 * y / floor ? Tone.E9 : Tone.E5;
            if (t == 2) return Tone.K;
            var d = Dist(x - moonx, y - moony);
            if (d < 9) return Dist(x - moonx + 3, y - moony - 1) < 2 || Dist(x - moonx - 3, y - moony + 3) < 1.6 ? Tone.E1 : d > 7.6 && x + y > moonx + moony ? Tone.E1 : Tone.E0;
            var cl = Noise(x / 13.0 + n / 34.0, y / 3.2);
            if (cl > 0.66 && y > h * 0.2) return cl > 0.78 ? Tone.E4 : Tone.E3;
            return Ramp(Clamp(1.02 - d / 62 + ((double)y / h - 0.4) * 0.2), [Tone.E9, Tone.E4, Tone.E3, Tone.E3, Tone.E2, Tone.E1], x, y, 1);
        });
        // The castle outside, only where there is glass.
        foreach (var (x, wide, t, s) in (ReadOnlySpan<(int, int, int, int)>)[(w - 24, 7, 13, 7), (w - 17, 5, 19, 9), (w - 34, 6, 9, 5), (w - 64, 6, 10, 6), (w - 57, 5, 15, 8), (w - 97, 6, 8, 5), (w - 90, 5, 12, 6), (8, 6, 11, 7), (16, 5, 7, 5)])
        {
            for (var u = 0; u < wide; u++)
            {
                for (var v = -s; v < t; v++)
                {
                    var X = x + u;
                    var Y = sill - t + v;
                    if (v < 0 && Math.Abs(u - wide / 2.0 + 0.5) > (double)(s + v) / s * wide / 2) continue;
                    if (Get(T, Y * w + X) != 0 && Get(T, Y * w + X) == 1) p.Put(X, Y, v > 3 && u == 2 && v % 5 == 4 ? Tone.E6 : Tone.K);
                }
            }
        }
        for (var x = 0; x < w; x++)
        {
            for (var y = sill - 3 - Round(2 * Noise(x / 6.0, 2)); y < sill; y++)
            {
                if (T[y * w + x] == 1) p.Put(x, y, Tone.K);
            }
        }
        // The floor: polished stone, with the windows lying on it.
        for (var y = floor; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - floor;
                var s = 1 + v * 0.055;
                var X = (x - mid + 4) / s + mid - v * 0.5;
                var c = Mod(X - mid + gap / 2.0, gap) - gap / 2.0;
                var lit = v > 1 && Math.Abs(c) < W - 1 && Math.Abs(c) > 1 && (v - 1) % 6 > 0;
                var d = Math.Abs(x - moonx + v) / 90.0;
                var shimmer = Math.Sin(n / 9.0 + x / 5.0 + v * 2) * 0.06;
                p.Put(x, y, v == 0 ? Tone.E4 : lit ? Ramp(Clamp(1 - d - v * 0.012 + shimmer), [Tone.E9, Tone.E4, Tone.E3, Tone.E2, Tone.E1], x, y, 1) : Mod(X + (Floor(v / 4.0) % 2) * 9, 18) < 1 || v % 5 == 4 ? Tone.E8 : Tone.E5);
            }
        }
        for (var i = 0; i < 26; i++)
        {
            var m = Mod(n * (0.15 + 0.2 * Bits(i, 3)) + Bits(i, 2) * h, h);
            var x = 30 + Bits(i, 1) * (w - 30) + 4 * Math.Sin(m / 9 + i);
            if (Mod(n + i * 11, 50) < 34) p.Put(x, m, i % 3 != 0 ? Tone.E2 : Tone.E1, Softly(p, x, m, 1));
        }
        // Bats: far ones outside, near ones in the hall.
        void Bat(double x, double y, double r, double f, (Tone, Tone) t, Tone eye, Tone so)
        {
            Form(p, x, y, r * 1.1, 0, (u, v, _, _) =>
            {
                var a = Math.Abs(u) / r;
                var lift = -f * a * r * 0.55 + a * a * r * 0.25;
                var V = v - lift;
                var top = -r * 0.16 - (a > 0.3 && a < 0.5 ? 0.6 : 0);
                var low = r * (0.3 - 0.18 * a) - Math.Abs(Math.Sin(a * 9.4)) * r * 0.13;
                if (a < 0.13) return v > -r * 0.34 - (a > 0.05 ? r * 0.12 : 0) && v < r * 0.3 ? t.Item1 : Tone.None;
                return a < 1 && V > top * (1 - a) && V < low * (1.1 - a * 0.5) ? (V < top * (1 - a) + 1 ? t.Item2 : t.Item1) : Tone.None;
            }, so);
            if (eye != Tone.None)
            {
                p.Put(x - 1, y - r * 0.12, eye, so);
                p.Put(x + 1, y - r * 0.12, eye, so);
            }
        }
        ReadOnlySpan<(int, double, double, double)> list = [(0, 0.34, 0.5, 4), (40, 0.24, 0.42, 3.4), (84, 0.46, 0.46, 3.4), (110, 0.18, 0.55, 3)];
        for (var i = 0; i < list.Length; i++)
        {
            var (o, y, v, r) = list[i];
            var x = Mod(n * v + o, w + 20) - 10;
            var Y = y * h + 3 * Math.Sin(n / 9.0 + i * 2);
            Bat(x, Y, r, Math.Sin(n / 1.9 + i), (Tone.K, Tone.K), Tone.None, Softly(p, x, Y, r));
        }
        ReadOnlySpan<(int, double, double, double)> list2 = [(0, 0.7, 0.8, 10), (95, 0.52, 0.66, 7.5), (150, 0.84, 0.9, 6)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (o, y, v, r) = list2[i];
            var all = w + 70;
            var x = w + 30 - Mod(n * v + o, all);
            var Y = y * h + 5 * Math.Sin(n / 13.0 + i * 2.2);
            Bat(x, Y, r, Math.Sin(n / 2.6 + i * 2), (Tone.K, Tone.E3), Tone.E6, Softly(p, x, Y, r));
        }
        // Velvet: hangs at both sides, and in two swags from above.
        Tone Fold(double q, int x, int y) => Ramp(Clamp(0.46 + 0.42 * Math.Sin(q)), [Tone.K, Tone.E4, Tone.E4, Tone.E3, Tone.E2], x, y, 0.7);
        for (var s = 0; s < 2; s++)
        {
            for (var y = 0; y < h; y++)
            {
                var tie = h * 0.58;
                var k = y < tie ? 1 - 0.62 * Smooth(Clamp(y / tie)) : 0.38 + 0.3 * Smooth(Clamp((y - tie) / (h - tie)));
                var wide = (s != 0 ? 20 : 17) * k + 0.8 * Math.Sin(n / 17.0 + y / 12.0);
                for (var u = 0; u < wide; u++)
                {
                    var x = s != 0 ? w - 1 - u : u;
                    var q = u / wide * 13 + 0.35 * Math.Sin(n / 17.0 + y / 14.0);
                    p.Put(x, y, wide - u < 1.4 ? (y % 3 != 0 ? Tone.E6 : Tone.E7) : Math.Abs(y - tie) < 1.6 ? (Math.Abs(y - tie) < 0.6 ? Tone.E0 : Tone.E6) : Fold(q, x, y));
                }
            }
        }
        for (var x = 0; x < w; x++)
        {
            var g = 46;
            var u = Mod(x + 4, g) / g;
            var D = 3 + (h < 60 ? 5 : 8) * Math.Sin(Math.PI * u) + 0.5 * Math.Sin(n / 15.0 + x / 9.0);
            for (var y = 0; y <= D; y++) p.Put(x, y, D - y < 1 ? (x % 3 != 0 ? Tone.E6 : Tone.E7) : D - y < 2 ? Tone.E7 : Fold(y * 1.5 - 7 * Math.Sin(Math.PI * u) + 1, x, y));
            if (D < 3.8) p.Box(x, 3, 1, 4 + (x % 2), Tone.E6);
        }
    }

    // Fallen Angel: a great wing with burnt tips lies in the last light. Its halo is broken, and feathers fall.
    internal static void Brokenwing(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.66 : 1;
        var br = Math.Sin(n / 9.0);
        double Beat(double t, double o) => (Math.Sin(n / 9.0 - t * 0.9 - o) + 0.28 * Math.Sin(n / 3.9 - t * 2.2 - o)) * (0.012 + 0.085 * t * t);
        var ray = Make<double>((w + h) * 2, i => Math.Max(0, Math.Sin(i / 26.0 + 1.2 + 0.25 * Math.Sin(n / 40.0))) * 0.5 + Math.Max(0, Math.Sin(i / 14.6 + 4 - n / 70.0)) * 0.22);
        Pixels(p, w, h, (x, y) =>
        {
            var a = ray[Round((x + y * 0.62) * 2)];
            var q = a * (1.1 - (double)y / h * 0.65) * Clamp((x + 34) / 90.0) + ((double)y / h > 0.8 ? ((double)y / h - 0.8) * 0.8 : 0);
            return Ramp(Clamp(q * 0.95), [Tone.None, Tone.E5, Tone.E4, Tone.E3], x, y, 1);
        });
        // One feather from its root. a: where it points. burn: how much of it is burnt.
        void Feather(double x, double y, double l, double wide, double a, Tone[] T, double burn, Tone so = Tone.None) => Slim(p, x + Math.Cos(a) * l / 2, y + Math.Sin(a) * l / 2, l / 2 + 1, wide * 1.2 + 1, a, (u, v, X, Y) =>
        {
            var q = u / l + 0.5;
            if (q < 0 || q > 1) return Tone.None;
            var W = wide * Math.Pow(Math.Min(1, q * 5 + 0.25), 0.7) * Math.Pow(Math.Min(1, (1 - q) * 3.6), 0.6);
            var V = v + 1.6 * Math.Sin(q * 2.4) * wide * 0.12;
            if (Math.Abs(V) > W) return Tone.None;
            if (burn != 0 && q > 1 - burn + (Grain(X, Y) - 0.5) * 0.22) return q > 1 - burn * 0.4 ? (Math.Sin(n / 6.0 + u) > 0.3 && Math.Abs(V) > W - 1.2 ? Tone.E6 : Tone.E8) : Tone.E7;
            if (Math.Abs(V) < 0.55 && q < 0.86) return T[3];
            if (V > W - 1.1 && wide > 2) return T[0];
            if (wide > 2.4 && Mod(u - Math.Abs(V) * 1.4, 9) < 0.8 && Math.Abs(V) > W * 0.45) return T[0];
            return Ramp(0.58 - V / W * 0.4 - q * 0.12, T, X, Y, 0.5);
        }, so);
        // The wing: long feathers first, then shorter rows over them.
        (int, double) root = (w + 6, h - 17 * K);
        (int, double) wrist = (w - 30, h - 51.5 * K + 0.9 * br);
        (double, double) Bow(double t) => (root.Item1 + (wrist.Item1 - root.Item1) * t + 4 * Math.Sin(Math.PI * t), root.Item2 + (wrist.Item2 - root.Item2) * t - 13 * K * Math.Sin(Math.PI * t * 0.9));
        Tone[] D = [Tone.E5, Tone.E4, Tone.E3, Tone.E2];
        Tone[] M = [Tone.E4, Tone.E3, Tone.E2, Tone.E1];
        Tone[] L = [Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        for (var i = 0; i < 11; i++)
        {
            var t = i / 10.0;
            var (x, y) = Bow(0.12 + t * 0.88);
            var a = 1.62 + t * t * 1.18 + Beat(t, 0.5);
            var l = (24 + 36 * t - (t > 0.9 ? 5 : 0)) * K;
            Feather(x, y + 3, l, 4.6, a, D, 0.16 + 0.14 * Bits(i, 3));
        }
        for (var i = 0; i < 10; i++)
        {
            var t = i / 9.0;
            var (x, y) = Bow(0.08 + t * 0.92);
            var a = 1.72 + t * t * 1.02 + Beat(t, 0.25) * 0.8;
            Feather(x, y + 1, (16 + 17 * t) * K, 4.2, a, M, 0);
        }
        for (var i = 0; i < 11; i++)
        {
            var t = i / 10.0;
            var (x, y) = Bow(0.05 + t * 0.95);
            var a = 1.86 + t * t * 0.9 + Beat(t, 0) * 0.6;
            Feather(x, y, (9 + 8 * t) * K, 3, a, L, 0);
        }
        Limb(p, Bow, 60, q => (3.4 - q * 0.9) * Math.Sqrt(Math.Min(1, (1.03 - q) * 4)), [Tone.E2, Tone.E1, Tone.E0], -0.4, -0.7);
        // Feathers that fall, far ones small and dim. A bare quill, soft down, and a tip that bends.
        void Plume(double x, double y, int l, double a, int m, Tone[] T, double burn, Tone so) => Form(p, x, y, l / 2.0 + 2, a, (u, v, X, Y) =>
        {
            var q = u / l + 0.5;
            var V = (v - Square(q - 0.5) * l * 0.3 + l * 0.03) * m;
            if (q < 0 || q > 1) return Tone.None;
            if (Math.Abs(V) < 0.6 && q < 0.92) return q < 0.2 ? T[3] : T[1];
            if (q < 0.16) return Tone.None;
            var t = (q - 0.16) / 0.84;
            var W = l * (V < 0 ? 0.12 : 0.19) * Math.Pow(Math.Sin(Math.PI * Math.Pow(t, 0.75)), 0.6);
            if (Math.Abs(V) > W || (q > 0.5 && q < 0.56 && V > W * 0.35)) return Tone.None;
            if (burn != 0 && q > 1 - burn + (Grain(X, Y) - 0.5) * 0.2) return q > 1 - burn * 0.5 ? Tone.E6 : Tone.E7;
            if (t < 0.2 && Grain(X, Y) > 0.6) return T[1];
            return V < 0 ? T[3] : Ramp(0.95 - V / W * 0.6, T, X, Y, 0.6);
        }, so);
        ReadOnlySpan<(int, double, int, double, int)> list = [(10, 0.1, 10, 0.26, 0), (40, 0.55, 17, 0.34, 1), (62, 0.18, 12, 0.28, 0), (70, 0.8, 17, 0.36, 2), (16, 0.72, 19, 0.36, 2), (w - 50, 0.4, 12, 0.32, 1), (36, 0.05, 12, 0.3, 1)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x0, o, l, v, near) = list[i];
            var span = h + 34;
            var q = Mod(n * v + o * span, span);
            var s = q / 11 + i * 2;
            var x = x0 + 9 * Math.Sin(s);
            var y = q - 16 + 2 * Math.Cos(s * 2);
            var a = 0.5 + 0.9 * Math.Cos(s) + (i % 2 != 0 ? 2 : 0);
            var so = Softly(p, x, y, l / 2.0);
            Plume(x, y, l, a, i % 2 != 0 ? 1 : -1, ((ReadOnlySpan<Tone[]>)[[Tone.E5, Tone.E4, Tone.E3, Tone.E2], [Tone.E4, Tone.E3, Tone.E2, Tone.E1], [Tone.E3, Tone.E2, Tone.E1, Tone.E0]])[near], near > 1 ? 0.22 : 0, so);
        }
        for (var i = 0; i < 22; i++)
        {
            var m = Mod(n * (0.3 + 0.4 * Bits(i, 3)) + Bits(i, 2) * h, h);
            var x = Bits(i, 1) * w + 4 * Math.Sin(m / 8 + i);
            if (Mod(n + i * 7, 30) < 20) p.Put(x, h - m, i % 3 != 0 ? Tone.E7 : Tone.E6, Softly(p, x, h - m, 1));
        }
    }

    // Dark Academia: old shelves by the light of one lamp. A page turns by itself.
    internal static void Library(PopCanvas p, int n, int w, int h)
    {
        var row = 17;
        var desk = h - 13;
        var lx = w - 41;
        var ly = desk - 16;
        var glow = 1 + 0.025 * Math.Sin(n / 2.9) + 0.025 * Math.Sin(n / 7.3);
        var off = h < 60 ? 6 : 1;
        // Per pixel: which cloth, and how light it is by itself.
        var T = Still<(int, double)>(p, "library", w, h, (x, y) =>
        {
            var r = Floor((double)(y + off) / row);
            var v = (y + off) % row;
            if (v > row - 3) return (4, v == row - 2 ? 0.95 : 0.42);
            var X = -Floor(Bits(r, 2) * 9);
            var i = 0;
            for (; ; )
            {
                var wide = 4 + Floor(Bits(i, r + 5) * 4);
                if (x < X + wide)
                {
                    var u = x - X;
                    var tall = 10 + Floor(Bits(i, r + 25) * 4);
                    var top = row - 2 - tall;
                    var k = Bits(i, r + 45);
                    var lean = k > 0.93 ? 1 : 0;
                    if (k < 0.055) return (5, 0);
                    if (v < top + lean) return (5, 0);
                    var c = Floor(Bits(i, r + 65) * 5) % 4;
                    var e = u == 0 ? 0.7 : u == wide - 1 ? 0.18 : u == 1 ? 1 : 0.62;
                    if (v == top + lean) return (c, e * 1.15);
                    var b = v - top;
                    if (wide > 4 && (b == 3 || b == tall - 3)) return (6, e);
                    if (wide > 5 && k > 0.5 && b > 4 && b < 7 && u > 1 && u < wide - 2) return (6, e * 0.8);
                    return (c, e * (0.86 + 0.2 * Bits(x, y >> 1)));
                }
                X += wide;
                i++;
            }
        });
        Tone[][] C = [[Tone.E5, Tone.E4, Tone.E3, Tone.E2], [Tone.E5, Tone.D6, Tone.E6, Tone.L6], [Tone.E5, Tone.D7, Tone.E7, Tone.L7], [Tone.E5, Tone.D8, Tone.E8, Tone.L8], [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1], [Tone.E5, Tone.E5, Tone.E4], [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0]];
        Pixels(p, w, desk, (x, y) =>
        {
            var (c, l) = T[y * w + x];
            var q = Clamp(1.16 * glow - Dist((x - lx) / 104.0, (y - ly) / 74.0));
            return Ramp(Clamp(l * (0.16 + q * 1.02) - 0.02), C[c], x, y, 0.8);
        });
        Halo(p, lx, ly, 22 * glow, [Tone.E4, Tone.E3, Tone.E2], 1.05);
        for (var y = desk; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - desk;
                var q = Clamp(1.1 * glow - Math.Abs(x - lx) / 92.0 - v * 0.03);
                var g = Noise(x / 15.0 + v * 3, v * 0.9);
                p.Put(x, y, v < 2 ? (q > 0.35 + v * 0.3 + Grain(x, y) * 0.2 ? Tone.E1 : q > 0.2 + v * 0.15 ? Tone.E2 : Tone.E3) : v == 5 ? Tone.E5 : Ramp(Clamp(q * 0.75 - 0.05 + g * 0.18), [Tone.E5, Tone.E4, Tone.E3, Tone.E2], x, y, 1));
            }
        }
        // Closed books that lie on the desk, from below.
        void Lie(int x, int y, int W, int t, int c, int i)
        {
            var T = C[c];
            for (var v = 0; v < t; v++)
            {
                for (var u = 0; u < W; u++)
                {
                    var f = (double)u / W;
                    var edge = v == 0 || v == t - 1;
                    var L = Clamp((double)(x + u - 0) / lx) * 0.5;
                    Tone k = Tone.None;
                    if (edge) k = T[v != 0 ? 1 : L > 0.25 ? 3 : 2];
                    else if (u < 2) k = T[2];
                    else if (u > W - 2) k = v % 2 != 0 ? Tone.E1 : Tone.E2;
                    else k = v % 2 != 0 ? Tone.E9 : f > 0.5 ? Tone.E1 : Tone.E2;
                    if (!edge && u < W * 0.62) k = u % 9 == 3 ? Tone.E1 : T[v == 1 ? 3 : v == t - 2 ? 1 : 2];
                    p.Put(x + u, y + v, k);
                }
            }
            p.Box(x, y + t, W + 1, 1, Tone.E5);
        }
        Lie(27, desk - 1, 27, 5, 1, 0);
        Lie(30, desk - 6, 22, 5, 3, 1);
        // Tea on top, with steam.
        {
            var x = 39;
            var y = desk - 12;
            p.Box(x - 5, y + 5, 11, 1, Tone.E1);
            p.Box(x - 4, y, 8, 5, Tone.E9);
            p.Box(x + 1, y, 3, 5, Tone.E1);
            p.Box(x - 4, y, 8, 1, Tone.E3);
            p.Box(x + 4, y + 1, 2, 1, Tone.E1);
            p.Put(x + 5, y + 2, Tone.E1);
            p.Put(x + 4, y + 3, Tone.E1);
            for (var k = 0; k < 13; k++)
            {
                var X = x + (0.6 + k * 0.17) * Math.Sin(k / 2.6 - n / 6.0);
                if (Grain(Round(X), y - k) > k / 15.0) p.Put(X, y - 1 - k, Tone.E1, Softly(p, X, y - k, 1));
            }
        }
        // The lamp: a glass over the flame, on a brass foot.
        {
            var x = lx;
            var y = desk + 1;
            p.Box(x - 7, y, 15, 2, Tone.E5);
            p.Box(x - 6, y - 1, 13, 2, Tone.E3);
            p.Box(x - 6, y - 1, 9, 1, Tone.E1);
            Ball(p, x, y - 5, 7, 4.4, [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E0], -0.5, -0.6);
            p.Box(x - 4, y - 10, 9, 2, Tone.E4);
            p.Box(x - 4, y - 10, 5, 1, Tone.E1);
            for (var v = 0; v < 19; v++)
            {
                var q = v < 11 ? 3.2 + 3.4 * Math.Sin((v + 0.5) / 11 * Math.PI) : 3;
                var Q = Round(q);
                var Y = y - 11 - v;
                for (var u = -Q; u <= Q; u++)
                    p.Put(x + u, Y, Math.Abs(u) == Q ? (u < 0 ? Tone.E9 : v < 11 ? Tone.E2 : Tone.E1) : v < 11 ? (u == -Q + 1 && v > 2 && v < 9 ? Tone.S : Grain(x + u, Y) > 0.3 + v * 0.05 ? Tone.E0 : Tone.E1) : u == -Q + 1 && v < 16 ? Tone.E1 : v > 14 ? Tone.E4 : Tone.E3);
            }
            p.Box(x - 3, y - 30, 7, 1, Tone.E9);
            Flame(p, n, x, y - 11, 2.6, 3, (Tone.E2, Tone.E1, Tone.S));
            p.Box(x + 7, y - 9, 3, 2, Tone.E1);
            p.Box(x + 9, y - 8, 1, 2, Tone.E4);
        }
        // The open book: two pages, and now and then one that turns.
        {
            var x = w - 19;
            var y = desk + 6;
            var q = Mod(n, 88);
            var t = q < 20 ? q / 20 : -1;
            for (var u = -17; u <= 17; u++)
            {
                var a = Math.Abs(u);
                var top = y - 5 * Math.Sin(Math.Min(1, a / 9.0) * Math.PI / 2) * (1 - a / 60.0) + a * 0.05;
                p.Box(x + u, top + 1, 1, y + 4 - top, Tone.E6);
                p.Box(x + u, top, 1, y + 2 - top, a < 1 ? Tone.E2 : u > 0 && a > 12 ? Tone.E1 : Tone.E9);
                if (a > 15) p.Put(x + u, top + 1, Tone.E1);
                if (a > 2 && a < 15)
                {
                    for (var l = 0; l < 3; l++)
                    {
                        if (Bits(u >> 1, l + (q < 10 ? 0 : 3) + Floor(n / 88.0) * 3) > 0.25) p.Put(x + u, top + 2 + l * 2, l < 2 ? Tone.E2 : Tone.E1);
                    }
                }
            }
            if (t >= 0)
            {
                var g = Math.PI * Smooth(t);
                for (var k = 0; k < 16; k++)
                {
                    var X = x + Math.Cos(g) * k;
                    var Y = y - 5 * Math.Sin(Math.Min(1, k / 9.0) * Math.PI / 2) - Math.Sin(g) * k * 0.72 * (0.7 + 0.3 * k / 16);
                    p.Box(X, Y, 1, 6, k > 14 ? Tone.E1 : Tone.E9);
                    p.Put(X, Y + 5, Tone.E2);
                }
            }
            p.Box(x, y, 1, 5, Tone.E3);
            p.Box(x + 5, y + 3, 2, 7, Tone.E6);
            p.Put(x + 5, y + 3, Tone.L6);
        }
        {
            var x = 72;
            var y = desk + 4;
            p.Box(x - 4, y - 5, 9, 7, Tone.E5);
            p.Box(x - 3, y - 6, 7, 1, Tone.E4);
            p.Box(x + 1, y - 4, 2, 4, Tone.E3);
            p.Put(x + 3, y - 4, Tone.E1);
            var s = 0.5 * Math.Sin(n / 18.0);
            for (var k = 0; k < 22; k++)
            {
                var f = k / 22.0;
                var X = x + f * (9 + s) + 3 * f * f;
                var Y = y - 6 - k * 0.62;
                var W = f < 0.25 ? 0 : 3.6 * Math.Sin((f - 0.25) / 0.75 * Math.PI * 0.86 + 0.3);
                var so = Softly(p, X, Y, 1);
                for (var u = -W * 0.5; u <= W; u++) p.Put(X + u, Y - Math.Abs(u) * 0.4, u < 0 ? Tone.E9 : Tone.E1, so);
                p.Put(X, Y, Tone.E2, so);
            }
        }
        // Dust that passes through the light.
        for (var i = 0; i < 30; i++)
        {
            var m = Mod(n * (0.12 + 0.2 * Bits(i, 3)) + Bits(i, 2) * h, h);
            var x = 22 + Bits(i, 1) * (w - 22) + 5 * Math.Sin(m / 9 + i);
            var y = h - m;
            if (Mod(n + i * 11, 44) < 30) p.Put(x, y, i % 4 != 0 ? Tone.E1 : Tone.E0, Softly(p, x, y, 1));
        }
    }

    // Occult: a circle in the floor wakes up, and lifts a goat's skull with it.
    internal static void Ritual(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.76 : 1;
        var cx = w - 40;
        var cy = h - 13.5 * K;
        var rx = 44;
        var ry = 12.4 * K;
        var wall = Round(h - 28 * K);
        var glow = 0.75 + 0.25 * Math.Sin(n / 8.0);
        // The hall: a back wall with arches, pillars before it.
        Pixels(p, w, wall, (x, y) =>
        {
            var c = Mod(x - cx + 14, 28) - 14;
            var a = 9;
            var spring = wall * 0.42;
            var open = Math.Abs(c) < a && (y >= spring || (Dist(c - a, y - spring) < 2 * a && Dist(c + a, y - spring) < 2 * a));
            var q = Clamp(1.05 * glow - Dist((x - cx) / 84.0, (y - wall) / 62.0));
            if (open) return Grain(x, y) < q * 0.7 - 0.34 ? Tone.E4 : Tone.E7;
            return Ramp(Clamp(0.16 + q * 0.7 + (y % 8 == 0 || Mod(x + (Floor(y / 8.0) % 2) * 9, 18) == 0 ? -0.24 : 0.05)), [Tone.None, Tone.E5, Tone.E9, Tone.E4], x, y, 0.9);
        });
        // Those who watch, in hoods.
        foreach (var (o, s, i) in (ReadOnlySpan<(int, double, double)>)[(-32, 0.9, 0), (33, 1, 1.5), (-54, 0.84, 3), (-76, 0.9, 4.4)])
        {
            var x = cx + o;
            var y = wall + 1;
            var H = Round(26 * K * s);
            var b = 0.6 * Math.Sin(n / 15.0 + i);
            for (var v = 0; v < H; v++)
            {
                var f = (double)v / H;
                var W = v < H * 0.3 ? 4.4 * Math.Sqrt(1 - Square((H * 0.3 - v) / (H * 0.31))) * 0.95 + 0.4 : 4 + 3.6 * Math.Sqrt((f - 0.3) / 0.7);
                var Y = y - H + v + b;
                for (var u = -Round(W); u <= W; u++)
                {
                    var e = W - Math.Abs(u);
                    var in_ = (u > 0) == (o < 0);
                    p.Put(x + u, Y, e < 1 && in_ ? Tone.E4 : Tone.K);
                }
            }
            p.Put(x - 1, y - H + 5 + b, Mod(n + i * 30, 70) > 4 ? Tone.E6 : Tone.K);
            p.Put(x + 2, y - H + 5 + b, Mod(n + i * 30, 70) > 4 ? Tone.E6 : Tone.K);
        }
        // The floor, lit by the circle.
        for (var y = wall; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - wall;
                var U = (double)(x - cx) / rx;
                var V = (y - cy) / ry;
                var d = Dist(U, V);
                var z = 1 + v * 0.06;
                var crack = v > 0 && (v == 2 || v == 6 || v == 12 || v == 19 || Mod((x - cx) / z + (v < 3 ? 0 : v < 7 ? 8 : v < 13 ? 0 : 8), 16) < 0.8);
                var q = 0.8 * glow - Math.Abs(d - 0.9) * (d < 1 ? 0.55 : 0.62);
                p.Put(x, y, v == 0 ? Tone.E9 : d > 1.04 && crack ? Tone.E7 : d < 1 ? (d > 0.8 ? (Grain(x, y) < 0.35 + glow * 0.3 ? Tone.E3 : Tone.E4) : Grain(x, y) < glow * 0.5 ? Tone.E4 : Tone.E7) : Ramp(Clamp(q), [Tone.E5, Tone.E5, Tone.E4, Tone.E3], x, y, 1));
            }
        }
        // Rings, signs between them, and a star that turns.
        (double, double) At(double g, double r) => (cx + Math.Cos(g) * r * rx, cy + Math.Sin(g) * r * ry);
        var turn = n / 80.0;
        var hot = glow > 0.72 ? Tone.E6 : Tone.E2;
        foreach (var r in (ReadOnlySpan<double>)[1, 0.78])
        {
            for (var k = 0; k < 330; k++)
            {
                var g = k / 330.0 * 6.2832;
                var (x, y) = At(g, r);
                p.Put(x, y, Mod(g * 2 - n / 9.0, 6.2832) < 1 ? Tone.E0 : hot);
                if (Math.Abs(Math.Cos(g)) > 0.94) p.Put(x + 1, y, hot);
            }
        }
        for (var i = 0; i < 5; i++)
        {
            var a = At(i / 5.0 * 6.2832 + turn, 0.77);
            var b = At((i + 2) / 5.0 * 6.2832 + turn, 0.77);
            p.Line(a.Item1, a.Item2, b.Item1, b.Item2, hot);
        }
        for (var i = 0; i < 20; i++)
        {
            var g = i / 20.0 * 6.2832 - turn;
            var (x, y) = At(g, 0.89);
            var t = Mod(i * 3 - (n >> 2), 20) < 6 ? Tone.E0 : Tone.E1;
            p.Put(x, y, t);
            if (i % 2 != 0) p.Put(x + 1, y, t);
        }
        for (var x = Round(cx - rx * 0.8); x < cx + rx * 0.8; x++)
        {
            var u = (double)(x - cx) / rx / 0.8;
            var foot = cy - ry * 0.8 * Math.Sqrt(1 - u * u) * 0.2;
            var tall = (10 + 30 * Noise(x / 2.6, n / 13.0)) * K * (1 - u * u * 0.6) * glow;
            for (var v = 4; v < tall; v++)
            {
                if (Grain(x, Round(foot - v)) > 0.55 + v / tall * 0.45) p.Put(x, foot - v, v < tall * 0.4 ? Tone.E2 : Tone.E3);
            }
        }
        {
            var x = cx + 4;
            var y = h * 0.4 + 2 * Math.Sin(n / 12.0);
            var s = 1.12 * (h < 60 ? 0.86 : 1);
            var a = 0.05 * Math.Sin(n / 17.0);
            Halo(p, x, y, 30 * s, [Tone.E4, Tone.E4, Tone.E3], 1);
            Tone[] S = [Tone.E4, Tone.E9, Tone.E8, Tone.E1, Tone.E0];
            // Horns sweep out, down and up again at the tips.
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                double[][] P = [[3.5, -8], [9, -13], [16, -12.5], [20.5, -6], [19, 1], [13.5, 2.6], [11, -1.5]];
                Limb(p, q =>
                {
                    var t = q * 5.999;
                    var k = Floor(t);
                    var f = t - k;
                    double[] b = P[k];
                    double[] c = P[k + 1];
                    var A = P[Math.Max(0, k - 1)];
                    var D = P[Math.Min(6, k + 2)];
                    double S_(int i) => 0.5 * (2 * b[i] + (c[i] - A[i]) * f + (2 * A[i] - 5 * b[i] + 4 * c[i] - D[i]) * f * f + (3 * b[i] - A[i] - 3 * c[i] + D[i]) * f * f * f);
                    var u = S_(0) * m * s;
                    var v = S_(1) * s;
                    return (x + u * Math.Cos(a) - v * Math.Sin(a), y + v * Math.Cos(a) + u * Math.Sin(a));
                }, 60, q => (3.7 - q * 2.9) * s, [Tone.E7, Tone.E9, Tone.E8, Tone.E1], -0.35, -0.7);
            }
            Form(p, x, y, 17 * s, a, (u, v, X, Y) =>
            {
                u /= s;
                v /= s;
                var U = Math.Abs(u);
                var W = v < -8 ? 5.4 * Math.Sqrt(Math.Max(0, 1 - Square((v + 8) / 3.4))) : v < -1 ? 5.4 + (v + 8) * 0.16 : v < 3 ? 6.5 - (v + 1) * 0.72 : v < 12 ? 3.6 - (v - 3) * 0.1 + (v > 9 ? 0.5 : 0) : v < 14 ? 3.2 - (v - 12) * 0.9 : 0;
                if (U > W) return Tone.None;
                var E = Square((U - 3.7) / 2.1) + Square((v + 2.6 - (U - 3.7) * 0.4) / 2);
                if (E < 1) return E < 0.3 + 0.25 * glow ? Tone.E6 : E < 0.6 + 0.2 * glow ? Tone.E2 : Tone.K;
                if (v > 7.4 && v < 11 && U > 0.6 && U < 2) return Tone.K;
                if (U < 0.6 && v > 5) return Tone.E9;
                if (Math.Abs(v + 7 - U * 0.5) < 0.6 && U > 1) return Tone.E8;
                return Ramp(0.88 - Math.Abs(u + 1.4) / 7 * 0.6 - (v > 0 ? v / 15 * 0.22 : 0) + (v > 11 ? 0.1 : 0), S, X, Y, 0.6);
            });
        }
        // Candles around it, the near ones larger.
        (Tone, Tone, Tone) F = (Tone.E2, Tone.E1, Tone.E0);
        Tone[] wax = [Tone.E9, Tone.E8, Tone.E0, Tone.E0];
        Tone[] red = [Tone.E4, Tone.E3, Tone.E2, Tone.E6];
        var all = Joined(Map<(double, double, int, int), (double, double, int, int)>([(-2.62, 1.06, 4, 9), (-0.52, 1.06, 4, 8), (2.62, 1.14, 5, 11), (0.62, 1.1, 6, 12)], (q2, _) =>
        {
            var (g, r, W, t) = q2;
            var (ax, ay) = At(g, r);
            return (ax, ay, W, t);
        }), [(12, h - 2, 6, 15), (21, h + 1, 6, 11)]);
        foreach (var glow2 in (ReadOnlySpan<Tone[]?>)[[Tone.E4, Tone.E3], null])
        {
            for (var i = 0; i < all.Length; i++)
            {
                var (x, y, W, t) = all[i];
                Candle(p, n, x, y + 1, W, Round(t * K), i, i % 4 == 1 ? red : wax, F, glow2);
            }
        }
        for (var i = 0; i < 26; i++)
        {
            var q = Mod(n * (0.5 + 0.5 * Bits(i, 3)) + i * 9, 66);
            var x = cx + (Bits(i, 1) - 0.5) * 92 + 4 * Math.Sin(q / 7 + i);
            var y = cy - q * 0.95;
            if (y > 0)
            {
                var so = Softly(p, x, y, 1);
                p.Put(x, y, q > 46 ? Tone.E3 : i % 3 != 0 ? Tone.E6 : Tone.E1, so);
                if (i % 5 == 0 && q < 40) p.Put(x + 1, y, Tone.E1, so);
            }
        }
    }

    // Void: a hole in space that bends its own light. A small world breaks up and falls into it.
    internal static void Eventhorizon(PopCanvas p, int n, int w, int h)
    {
        var cx = w - 37;
        var cy = h * 0.49;
        var K = h < 60 ? 0.8 : 1;
        var R = 12.5 * K;
        var a = -0.3;
        var C = Math.Cos(a);
        var S = Math.Sin(a);
        var N = Still<Tone>(p, "voidsky", w, h, (x, y) =>
        {
            var s = (x * 0.42 + y * 0.9) / 50;
            var b = 1 - Math.Abs(s - 1.15) * 1.5;
            var q = b * 0.5 + Noise(x / 14.0, y / 11.0) * 0.42 + Noise(x / 5.0 + 9, y / 5.0) * 0.16 - 0.36;
            return q > 0 ? Ramp(q * 0.95, [Tone.None, Tone.E7, Tone.E5, Tone.E4], x, y, 1) : Bits(x, y) > 0.992 ? Tone.E4 : Tone.None;
        });
        Pixels(p, w, h, (x, y) => N[y * w + x]);
        Twinkle(p, n, w, h, 44, [Tone.E0, Tone.E1, Tone.E2, Tone.E4], 27);
        // The world: cracked, its light side towards the disc. Pieces come loose.
        {
            var x0 = 27;
            var y0 = h + 1;
            var r = 16 * K;
            Form(p, x0, y0, r + 5, 0, (u, v, x, y) =>
            {
                var d = Dist(u, v);
                if (d > r) return d < r + 3 && u - v > 0 && Grain(x, y) > (d - r) / 3.4 ? Tone.E4 : Tone.None;
                var bite = Dist(u - r * 0.72, v + r * 0.62);
                if (bite < r * 0.4 + Noise(x / 2.4, y / 2.4) * 2.4) return Tone.None;
                if (bite < r * 0.4 + 3.6) return Grain(x, y) > 0.5 ? Tone.E6 : Tone.E2;
                var crack = Math.Abs(Noise(x / 5.5 + 4, y / 5.5) - 0.5) < 0.045 && bite < r * 1.35;
                if (crack) return Math.Sin(n / 7.0) > -0.3 ? Tone.E6 : Tone.E2;
                return Ramp(Clamp(0.3 + (u * 0.5 - v * 0.62) / r * 0.52 + (Noise(x / 3.4, y / 2.6) - 0.5) * 0.36), [Tone.K, Tone.E9, Tone.E9, Tone.E8, Tone.E1], x, y, 0.7);
            });
            for (var i = 0; i < 15; i++)
            {
                var q = Mod(n * 0.5 + i * 12.6, 189) / 189;
                var e = q * q;
                var sx = x0 + 11 * K;
                var sy = y0 - 11 * K;
                var x = sx + (cx - sx) * e + 10 * Math.Sin(q * 3.1 + i * 1.3) * (1 - q);
                var y = sy + (cy + 5 - sy) * e + (7 + 10 * Bits(i, 4)) * Math.Sin(q * Math.PI) * (i % 2 != 0 ? 0.9 : -0.6);
                var s = (1.2 + 2.6 * Bits(i, 2)) * (1 - e * 0.8);
                var so = Softly(p, x, y, s);
                if (q > 0.93) continue;
                Form(p, x, y, s + 1, q * 9 + i, (u, v, _, _) =>
                {
                    var d = Math.Abs(u) + Math.Abs(v) * 0.8 + Math.Max(0, u * v) * 0.12;
                    return d > s * 1.2 ? Tone.None : u - v > s * 0.35 ? Tone.E1 : u - v > -s * 0.4 ? Tone.E8 : Tone.E9;
                }, so);
            }
        }
        // The disc and the bent light. The left side comes towards you and is brighter.
        var spin = n / 6.5;
        Form(p, cx, cy, 74, a, (u, v, x, y) =>
        {
            if (Math.Abs(v) > 26) return Tone.None;
            var d = Dist(u, v);
            var V = v / 0.225;
            var D = Dist(u, V);
            var side = -u / (Math.Abs(u) + 22) * 0.24;
            if (v > 0 || d > R + 0.5)
            {
                if (D > R * 1.28 && D < 72)
                {
                    var f = (D - R * 1.28) / (72 - R * 1.28);
                    var g = Math.Atan2(V, u);
                    var st = Math.Sin(g * 2 + D * 0.42 - spin * (1.5 - f * 0.7)) * 0.1 + Math.Sin(g * 5 - D * 0.9 - spin * 0.8) * 0.07 + Math.Sin(D * 1.7) * 0.05;
                    var l = 1.02 - f * 1.12 + side + st;
                    if (v > 0 || d > R + 5.2)
                    {
                        var t = l > 0.1 ? Ramp(Clamp(l), [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0], x, y, 0.9) : l > -0.08 && Grain(x, y) > 0.55 ? Tone.E5 : Tone.None;
                        if (t != Tone.None) return f > 0.16 && f < 0.3 && st > 0.12 ? Tone.E6 : t;
                    }
                }
            }
            if (d < R) return Tone.K;
            var e = d - R;
            if (e < 1.2) return Tone.E0;
            if (e < 6.5 && v < R * 0.55) return Ramp(Clamp(1 - e / 7.5 + side + 0.08 * Math.Sin(Math.Atan2(v, u) * 7 - n / 5.0)), [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0], x, y, 0.9);
            if (e < 12 && Grain(x, y) > (e - 2) / 11) return e < 7 ? Tone.E4 : Tone.E5;
            return Tone.None;
        });
        for (var i = 0; i < 30; i++)
        {
            var q = Mod(n * 0.6 + i * 6.7, 100) / 100;
            var r = 66 * (1 - q) + 13;
            var g = Bits(i, 2) * 6.28 + 26 / (r + 6) * 4 + n / 60.0;
            var u = r * Math.Cos(g);
            var v = r * 0.225 * Math.Sin(g);
            if (v < 0 && Dist(u, v) < R + 2) continue;
            var x = cx + u * C - v * S;
            var y = cy + u * S + v * C;
            p.Put(x, y - 1, i % 4 != 0 ? Tone.E0 : Tone.E6, Softly(p, x, y, 1));
        }
    }

    // Graveyard: an old graveyard below a red sky. A hand comes out of the ground, and the ravens know.
    internal static void Graveyard(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.76 : 1;
        var far = h - 20 * K;
        double Near(double x) => h - 9 * K + 1.6 * Math.Sin(x / 13) + 1.2 * Math.Sin(x / 5.3);
        Pixels(p, w, Round(far + 4), (x, y) =>
        {
            var q = 0.96 - Dist((x - w * 0.62) / 78, (y - far - 4) / 64) + (Noise(x / 16.0 + n / 70.0, y / 4.0) - 0.5) * 0.34;
            return q > 0 ? Ramp(Clamp(q * 0.98), [Tone.None, Tone.E8, Tone.E8, Tone.E8, Tone.E7, Tone.E7, Tone.E6], x, y, 1) : Tone.None;
        });
        // Far: a chapel and rows of stones on the hill.
        for (var x = 0; x < w; x++) p.Col(x, far + 2.4 * Math.Sin(x / 21.0 + 1), Tone.E4);
        foreach (var (u, W, t) in (ReadOnlySpan<(int, int, int)>)[(0, 9, 9), (9, 5, 17)])
        {
            var x = 60 + u;
            for (var v = -6; v < t; v++)
            {
                var o = v < 0 ? (v + 6) / 6.0 * W / 2 : W / 2.0;
                p.Box(x + W / 2.0 - o, far + 2 - t * K + v, o * 2, 1, Tone.E4);
            }
        }
        p.Box(71, far - 17 * K - 6, 1, 5, Tone.E4);
        p.Box(70, far - 17 * K - 5, 3, 1, Tone.E4);
        p.Box(70, far - 8 * K, 2, 3, Tone.E6);
        p.Box(63, far - 3 * K, 2, 3, Mod(n, 130) < 100 ? Tone.E6 : Tone.E7);
        for (var i = 0; i < 15; i++)
        {
            var x = 4 + i * 9.4 + Bits(i, 1) * 3;
            var y = far + 4 + Bits(i, 2) * 3;
            if (Math.Abs(x - 67) < 9) continue;
            var t = 4 + Bits(i, 3) * 3;
            if (i % 3 != 0)
            {
                p.Box(x, y - t, 4, t, Tone.E5);
                p.Box(x + 1, y - t - 1, 2, 1, Tone.E5);
                p.Box(x, y - t, 1, t, Tone.E4);
            }
            else
            {
                p.Box(x + 1, y - t - 2, 1, t + 2, Tone.E5);
                p.Box(x, y - t, 3, 1, Tone.E5);
            }
        }
        void Fog(double y0, double tall, double v, int o, Tone t, Tone T)
        {
            for (var y = Round(y0); y < y0 + tall; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var f = Noise((x + n * v) / 22 + o, (y - y0) / 4.5) * (Math.Sin((y - y0 + 0.5) / tall * Math.PI) * 0.55 + 0.6);
                    if (f > 0.5 + Grain(x, y) * 0.46) p.Put(x, y, f > 0.98 && T != Tone.None ? T : t, Softly(p, x, y, 1));
                }
            }
        }
        Fog(far - 1, 10 * K, 0.25, 3, Tone.E3, Tone.None);
        // The dead tree, its branches over the top.
        var sw = Math.Sin(n / 24.0);
        (int, double)[][] limbs = [[(w - 10, h - 4), (w - 13, h * 0.62), (w - 9, h * 0.36), (w - 14, h * 0.12), (w - 11, -4)], [(w - 11, h * 0.48), (w - 24, h * 0.33), (w - 38, h * 0.3), (w - 50, h * 0.2)], [(w - 11, h * 0.3), (w - 1, h * 0.18), (w + 4, h * 0.05)], [(w - 14, h * 0.14), (w - 28, h * 0.08), (w - 42, h * 0.1), (w - 57, h * 0.02)], [(w - 34, h * 0.31), (w - 41, h * 0.4), (w - 47, h * 0.42)], [(w - 27, h * 0.08), (w - 33, -2)], [(w - 12, h * 0.58), (w - 3, h * 0.44), (w + 3, h * 0.4)], [(w - 24, h * 0.33), (w - 29, h * 0.22), (w - 32, h * 0.2)]];
        (double, double)[] R = [(9, 3), (3.4, 1), (3, 1), (3, 1), (1.6, 0.8), (1.4, 0.8), (2.6, 1), (1.4, 0.7)];
        foreach (var (t, o, k) in (ReadOnlySpan<(Tone, double, double)>)[(Tone.K, 0, 1), (Tone.E4, -0.9, 0.42), (Tone.E2, -1.5, 0.12)])
        {
            for (var i = 0; i < limbs.Length; i++)
            {
                var L = limbs[i];
                var list = L[1..];
                for (var j = 0; j < list.Length; j++)
                {
                    var (X, Y) = list[j];
                    var (x, y) = L[j];
                    var c = Ceil(Dist(X - x, Y - y));
                    for (var s = 0; s <= c; s++)
                    {
                        var q = (j + (double)s / c) / (L.Length - 1);
                        var r = R[i].Item1 + (R[i].Item2 - R[i].Item1) * Math.Pow(q, 0.6);
                        var a = x + (double)((X - x) * s) / c + sw * (i != 0 ? q * 1.2 : 0) + 0.8 * Math.Sin(s * 0.7 + i);
                        var b = y + (Y - y) * s / c;
                        var D = r * k;
                        if (k < 1 && r < 2.2)
                        {
                            if (k > 0.3 && s % 3 != 0) p.Put(a, b - 0.5, Tone.E3);
                            continue;
                        }
                        if (D < 1.3)
                        {
                            if (s % 4 != 0 || t != Tone.E2) p.Put(a + o * r / 3, b, t);
                        }
                        else p.Disc(a + o * r / 3.4, b, D / 2, t);
                    }
                }
            }
        }
        p.Disc(w - 12, h * 0.52, 2.2, Tone.K);
        foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-9, 3), (-6, 5), (4, 5), (7, 3)]) p.Line(w - 10 + u * 0.4, h - 12, w - 10 + u, h - 5 + v, Tone.K);
        // Ravens: they sit, look around, and one flies.
        void Raven(double x, double y, int m, int i)
        {
            var look = Mod(n + i * 37, 90) < 26 ? -m : m;
            var bob = Mod(n + i * 21, 50) < 4 ? 1 : 0;
            Form(p, x, y - 4, 7, m * 0.55, (u, v, _, _) => Square(u / 4.6) + Square(v / 2.8) < 1 ? (v < -1.4 ? Tone.E3 : Tone.K) : Tone.None);
            p.Disc(x + m * 2.5, y - 7 + bob, 2, Tone.K);
            p.Box(x + m * 2.5 + (look > 0 ? 2 : -4), y - 7 + bob, 2, 1, Tone.E3);
            p.Put(x + m * 2.5 + look, y - 8 + bob, Mod(n + i * 17, 60) < 3 ? Tone.K : Tone.E6);
            p.Line(x - m * 3, y - 3, x - m * 6, y, Tone.K);
            p.Put(x, y - 1, Tone.K);
            p.Put(x + 1, y - 1, Tone.K);
        }
        Raven(w - 40 + sw * 0.7, h * 0.3, 1, 0);
        Raven(w - 27 + sw * 0.5, h * 0.08 + 1, -1, 1);
        {
            var q = Mod(n * 0.7, 230);
            var x = w + 6 - q;
            var y = h * 0.62 - 9 * Math.Sin(q / 40);
            var f = Math.Sin(n / 2.2);
            var so = Softly(p, x, y, 5);
            if (q < 160)
            {
                for (var u = -6; u <= 6; u++)
                {
                    var g = Math.Abs(u);
                    p.Box(x + u, y - f * g * 0.55 + (g > 4 ? 1 : 0), 1, g < 2 ? 3 : g < 5 ? 2 : 1, Tone.K | so);
                }
                p.Put(x - 3, y, Tone.K, so);
            }
        }
        void Stone(double x, int W, double t, double a, int kind, int i)
        {
            var b = Near(x) + 3;
            Form(p, x, b - t / 2, Math.Max(W, t) * 0.72 + 2, a, (u, v, X, Y) =>
            {
                v = v / (t / 2);
                var U = u / (W / 2.0);
                bool ok = false;
                int e = 0;
                if (kind == 2)
                {
                    var c2 = v < -0.38 && v > -0.62;
                    ok = (Math.Abs(u) < 2.1 || (c2 && Math.Abs(u) < W / 2.0)) && v > -1 && v < 1;
                    e = Math.Abs(u) > 1.1 && !c2 ? 0 : 1;
                    if (!ok) return Tone.None;
                    return u < -1 || (c2 && v < -0.54) ? Tone.E1 : u > 1 ? Tone.E4 : Tone.E2;
                }
                var top = kind != 0 ? -1 + 0.1 * Floor(Bits(Floor(U * 4), i) * 4) : -1 + (1 - Math.Sqrt(Math.Max(0, 1 - U * U))) * W / t;
                if (Math.Abs(U) > 1 || v < top || v > 1) return Tone.None;
                if (U > 0.72) return U > 0.86 ? Tone.E5 : Tone.E4;
                if (1 + U < 2.4 / W || (v - top) * t / 2 < 1.2) return Tone.E1;
                var c = Math.Abs(Noise(X / 4.0 + i * 7, Y / 4.0) - 0.5) < 0.05;
                if (c) return Tone.E4;
                if (Math.Abs(v + 0.3) < 0.7 / t * 2 && Math.Abs(U) < 0.5) return Tone.E4;
                if (Math.Abs(v + 0.05) < 0.7 / t * 2 && Math.Abs(U + 0.1) < 0.36) return Tone.E4;
                return Ramp(Clamp(0.62 - U * 0.26 - v * 0.28), [Tone.E5, Tone.E4, Tone.E3, Tone.E2], X, Y, 0.9);
            });
        }
        ReadOnlySpan<(int, int, int, double, int)> list2 = [(9, 14, 18, -0.1, 0), (31, 11, 13, 0.14, 1), (54, 12, 20, -0.06, 2), (w - 61, 14, 19, 0.09, 0), (w - 1, 13, 16, -0.12, 1)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, W, t, a, k) = list2[i];
            Stone(x, W, t * K, a, k, i);
        }
        for (var x = 0; x < w; x++)
        {
            for (var y = Round(Near(x)); y < h; y++)
            {
                var v = y - Near(x);
                p.Put(x, y, v < 1 ? (Bits(x, 4) > 0.5 ? Tone.E4 : Tone.E3) : Ramp(Clamp(0.42 - v / 22 + (Noise(x / 4.0, y / 2.0) - 0.5) * 0.7), [Tone.E9, Tone.E5, Tone.E4], x, y, 0.8));
            }
        }
        for (var i = 0; i < 40; i++)
        {
            var x = Bits(i, 1) * w;
            var t = 2 + Bits(i, 2) * 3;
            var y = Near(x);
            p.Line(x, y + 1, x + 1.4 * Math.Sin(n / 11.0 + i) + (Bits(i, 3) - 0.5) * 3, y - t, i % 3 != 0 ? Tone.E4 : Tone.E3);
        }
        // The hand: rises, feels around, sinks.
        {
            var q = Mod(n + 40, 190);
            var up = q < 26 ? Smooth(q / 26) : q < 150 ? 1 : q < 176 ? 1 - Smooth((q - 150) / 26) : 0;
            var x = w - 38;
            var g = Near(x) + 3;
            var H = 26 * K * up;
            var y = g - H;
            var s = K;
            void B(double ax, double ay, double bx, double by, double r)
            {
                var c = Ceil(Dist(bx - ax, by - ay));
                for (var k = 0; k <= c; k++)
                {
                    var X = ax + (bx - ax) * k / c;
                    var YY = ay + (by - ay) * k / c;
                    if (YY > g - 1) continue;
                    p.Box(X - r / 2, YY, r, 1, Tone.E1);
                    p.Put(X - r / 2, YY, Tone.E0);
                    p.Put(X + r / 2, YY, Tone.E3);
                }
            }
            if (up > 0)
            {
                B(x - 1.5, y + 12 * s, x - 2, y + 26, 2);
                B(x + 2, y + 12 * s, x + 2.5, y + 26, 2);
                Form(p, x, y + 9 * s, 6 * s, 0, (u, v, _, Y) => Y > g - 1 ? Tone.None : Square(u / 4.8 / s) + Square(v / 4 / s) < 1 ? (Mod(u + 5, 2.6) < 0.8 && v < 1 ? Tone.E4 : u < -1 ? Tone.E0 : u > 2 ? Tone.E2 : Tone.E1) : Tone.None);
                ReadOnlySpan<(double, double, double, double)> list3 = [(-4, 6, -1, 7), (-2.4, 4.6, -0.4, 9.5), (0.3, 4.2, -0.04, 10.5), (3, 4.8, 0.34, 9.5), (4.4, 9, 1.05, 7)];
                for (var i = 0; i < list3.Length; i++)
                {
                    var (u, v, a, l) = list3[i];
                    var c = 0.5 + 0.5 * Math.Sin(n / 7.0 - i * 0.8);
                    var A = a - c * 0.25 * (a < 0 ? -1 : 1);
                    (double, double) m = (x + u * s + Math.Sin(A) * l * 0.55 * s, y + v * s - Math.Cos(A) * l * 0.55 * s);
                    var A2 = A + (0.05 + c * 0.5) * (a < 0.1 ? 0.8 : -0.8);
                    (double, double) e = (m.Item1 + Math.Sin(A2) * l * 0.5 * s, m.Item2 - Math.Cos(A2) * l * 0.5 * s);
                    B(x + u * s, y + v * s, m.Item1, m.Item2, 1.4);
                    B(m.Item1, m.Item2, e.Item1, e.Item2, 1.2);
                    p.Box(m.Item1 - 0.5, m.Item2, 2, 1, Tone.E3);
                }
            }
            for (var k = 0; k < 9; k++) p.Box(x - 8 + k * 2, g - 2 * Math.Sin((k + 0.5) / 9 * Math.PI) * (up > 0 ? 1.5 : 0.8), 2, 3, k % 2 != 0 ? Tone.E5 : Tone.E4);
            if (up > 0 && up < 1)
            {
                for (var k = 0; k < 7; k++)
                {
                    var m = Mod(q * 1.3 + k * 5, 14);
                    p.Put(x - 6 + k * 2 + (k - 3) * m * 0.3, g - 2 - m * 0.9 + m * m * 0.1, Tone.E3);
                }
            }
        }
        ReadOnlySpan<(int, int, double, int)> list4 = [(42, 0, 5.4, 1), (w - 22, 1, 6.6, -1), (70, 2, 5, -1)];
        for (var i = 0; i < list4.Length; i++)
        {
            var (x, d, r, m) = list4[i];
            var y = Near(x) - 2 + d;
            var on = Mod(n + i * 50, 150) < 60;
            r *= K;
            Form(p, x, y, r * 1.4, -0.12 * m, (u, v, X, Y) =>
            {
                u = u / r * m;
                v /= r;
                var c = u * u + Square((v + 0.15) / 0.9);
                var jaw = Math.Abs(u - 0.1) < 0.6 && v > 0.3 && v < 1.05;
                if (c > 1 && !jaw) return Tone.None;
                foreach (var (ex, er) in (ReadOnlySpan<(double, double)>)[(-0.28, 0.27), (0.5, 0.24)])
                {
                    if (Dist(u - ex, v - 0.08) < er) return on && Dist(u - ex, v - 0.08) < er * 0.6 ? Tone.E6 : Tone.E9;
                }
                if (Math.Abs(u - 0.14) < 0.12 && v > 0.34 && v < 0.56) return Tone.E9;
                if (v > 0.66 && Mod(u * r + 9, 2) < 0.8) return Tone.E3;
                return Ramp(Clamp(0.62 - u * m * 0.3 - v * 0.42), [Tone.E3, Tone.E2, Tone.E1, Tone.E0], X, Y, 0.6);
            });
        }
        Fog(h - 7 * K, 8 * K, -0.4, 11, Tone.E4, Tone.E3);
    }

    // It's Not a Phase: close to a striped jumper, with badges on it and a studded belt. A heart breaks and is mended again.
    internal static void Stripedknit(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        double Belt(double x) => h - 20 * K + 2.6 * Math.Sin(x / 38 + 0.9) + 0.5 * Math.Sin(n / 15.0 + x / 30);
        var B = Round(17 * K);
        // Wool: every stitch is a small v, the stripes follow the folds.
        var edge = Make<int>(w, x => Round(Belt(x)));
        Tone[] W1 = [Tone.E7, Tone.E2, Tone.E2, Tone.E1, Tone.E0];
        Tone[] W2 = [Tone.E7, Tone.E6, Tone.E5, Tone.E5, Tone.E4];
        Tone[] W3 = [Tone.E7, Tone.E7, Tone.E7, Tone.E7, Tone.E6];
        var bx = w - 25;
        var by = h * 0.27;
        var br = Square(13 * K);
        Pixels(p, w, h, (x, y) =>
        {
            if (y >= edge[x] && y < edge[x] + B + 2 || Square(x - bx) + Square(y - by) < br) return Tone.None;
            var f = x / 15.0 + y / 46.0 + n / 34.0;
            var f2 = x / 37.0 - y / 30.0 - n / 50.0;
            var d = 3 * Math.Sin(f) + 2.4 * Math.Sin(f2);
            var s = Mod(y + d + 60, 36);
            var i = Floor(s / 9);
            var l = Clamp(0.6 + 0.3 * Math.Cos(f + 0.5) + 0.12 * Math.Cos(f2 + 1) - (x % 4 == 3 ? 0.2 : 0) - (Round(y + d + 60 + (x % 4 == 1 ? 1 : 0)) % 3 == 0 ? 0.14 : 0));
            return Ramp(l, i == 1 ? W1 : i == 3 ? W2 : W3, x, y, 0.4);
        });
        // The belt: leather, a seam, and studs in two colours like a chessboard.
        for (var x = 0; x < w; x++)
        {
            var y = Round(Belt(x));
            p.Box(x, y - 1, 1, 1, Tone.K);
            for (var v = 0; v < B; v++) p.Put(x, y + v, v == 0 ? Tone.E5 : v == B - 1 ? Tone.K : (v == 1 || v == B - 2) ? (Mod(x, 4) < 2 ? Tone.E4 : Tone.E7) : v == 2 ? Tone.E6 : Tone.E7);
            p.Box(x, y + B, 1, 2, Tone.K);
        }
        var S = Round(6 * K);
        var glow = Mod(n * 1.7, w + 90) - 30;
        for (var c = 0; c * (S + 1) < w + 8; c++)
        {
            for (var r = 0; r < 2; r++)
            {
                var x = c * (S + 1);
                var y = Round(Belt(x + S / 2.0)) + 3 + r * S;
                var pink = (c + r) % 2;
                Tone[] T = pink != 0 ? [Tone.E0, Tone.E1, Tone.E2, Tone.E2] : [Tone.E3, Tone.E4, Tone.E5, Tone.E6];
                var q = Math.Abs(x + r * 5 - glow);
                for (var v = 0; v < S; v++)
                {
                    for (var u = 0; u < S; u++)
                    {
                        var a = u + 0.5 - S / 2.0;
                        var b = v + 0.5 - S / 2.0;
                        var side = Math.Abs(a) > Math.Abs(b) ? (a < 0 ? 1 : 2) : b < 0 ? 0 : 3;
                        p.Put(x + u, y + v, q < 5 && side < 2 ? (pink != 0 && side != 0 ? Tone.E0 : Tone.E3) : T[side]);
                    }
                }
                p.Put(x + S / 2.0 - 1, y + S / 2.0 - 1, Tone.E3);
                if (q < 2 && r == 0 && c % 3 == 0) Glint(p, x + 2, y + 2, 3, Tone.E3, Tone.S);
            }
        }
        void Chain(int x0, double y0, int x1, double y1, double deep, int o)
        {
            var c = Ceil(Dist(x1 - x0, y1 - y0) * 1.15 + deep * 0.8);
            (double, double) P(double t) => (x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + deep * 4 * t * (1 - t) + 0.7 * Math.Sin(n / 9.0 + t * 5 + o));
            for (var k = 0; k * 4.6 < c; k++)
            {
                var (x, y) = P(k * 4.6 / c);
                var (X, Y) = P(Math.Min(1, (k * 4.6 + 4) / c));
                var a = Math.Atan2(Y - y, X - x);
                var so = Softly(p, x, y, 2);
                if (k % 2 != 0)
                {
                    p.Line(x, y + 1, X, Y + 1, Tone.K | so);
                    p.Line(x, y, X, Y, Tone.E4 | so);
                }
                else
                {
                    Form(p, (x + X) / 2, (y + Y) / 2, 5, a, (u, v, _, _) =>
                    {
                        var d = Pill(u, v, 4.2, 2.6, 2.4);
                        return d > 0 ? Tone.None : d < -1.2 ? Tone.K : v < 0 ? Tone.E3 : Tone.E5;
                    }, so);
                }
            }
        }
        double Pill(double u, double v, double a, double b, double r) => Dist(Math.Max(0, Math.Abs(u) - a + r), Math.Max(0, Math.Abs(v) - b + r)) - r;
        Chain(w - 58, h - 19 * K, w + 5, h * 0.66, 9 * K, 0);
        Chain(-4, h - 17 * K, 44, h - 18 * K, 9 * K, 2);
        // Badges: tin with a glossy bow of light. The picture on each is its own.
        void Badge(int x, double y, double r, double a, (Tone, Tone, Tone) T, Func<double, double, int, int, Tone> draw, Tone so)
        {
            Form(p, x + 1.5, y + 2, r, 0, (u, v, _, _) => Dist(u, v) < r ? Tone.K : Tone.None, so);
            Form(p, x, y, r, a, (u, v, X, Y) =>
            {
                var d = Dist(u, v) / r;
                if (d > 1) return Tone.None;
                var U = X - x;
                var V = Y - y;
                var li = -(U * 0.6 + V * 0.75) / r;
                if (d > 1 - 1.3 / r) return li > 0.1 ? Tone.E4 : Tone.E5;
                var t = draw(u / r, v / r, X, Y);
                var sh = Dist((U + r * 0.12) / r, (V + r * 0.1) / r);
                if (sh > 0.6 && sh < 0.6 + 1.4 / r && li > 0.52) return Tone.E3;
                return t is var o2 && o2 != Tone.None ? o2 : (li < -0.45 + (Grain(X, Y) - 0.5) * 0.3 ? T.Item1 : li > 0.35 ? T.Item3 : T.Item2);
            }, so);
        }
        var k = h < 60 ? 0.82 : 1;
        (Tone, Tone, Tone) tin = (Tone.E7, Tone.E7, Tone.E6);
        var X = w - 25;
        var Y = Round(h * 0.27);
        var F = w - 39;
        var G = Round(h * 0.585);
        // The heart is broken for good: one crack from the notch to the tip. None of the badges move.
        Badge(X, Y, 14.7 * k, 0, tin, (_, _, _, _) => Tone.None, Tone.None);
        Paint(p, h < 60 ? HEART_S : HEART_L, X - (h < 60 ? 8 : 10), Y - (h < 60 ? 7 : 8), c2 => c2 switch { 'a' => Tone.L8, 'b' => Tone.E8, 'c' => Tone.E9, 'd' => Tone.D9, 's' => Tone.E3, 'k' => Tone.K, _ => Tone.None });
        Badge(w - 9, h * 0.59, 8.4 * k, 0, (Tone.E2, Tone.E1, Tone.E0), (u, v, _, _) => Dist(u, v) < 0.62 * (0.72 + 0.28 * Math.Cos(5 * Math.Atan2(u, -v))) + 0.1 ? Tone.K : Tone.None, Tone.None);
        // A sad face: two eyes, a mouth that turns down, a tear.
        Badge(F, G, h < 60 ? 7.4 : 9.2, 0, (Tone.E4, Tone.E3, Tone.E3), (_, _, _, _) => Tone.None, Softly(p, F, G, 5));
        string[] sad = h < 60 ? SAD_S : SAD_L;
        Paint(p, sad, F - (sad[0].Length >> 1), G - (sad.Length >> 1), c3 => c3 switch { 'k' => Tone.K, 't' => Tone.E9, 'T' => Tone.E8, _ => Tone.None });
    }

    // Grunge: a garage at night. An amp hums, a guitar leans on it, and a smile runs down the bricks.
    internal static void Garage(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.78 : 1;
        var floor = h - Round(5 * K);
        var swing = 0.16 * Math.Sin(n / 13.0);
        var bx = w - 17 + Math.Sin(swing) * 20;
        var by = 12 * K;
        var hum = Mod(n, 12) < 2 ? 1 : 0;
        var T = Still<double>(p, "garage", w, h, (x, y) =>
        {
            var r = Floor(y / 6.0);
            var o = Mod(x + (r % 2) * 7 + Bits(r, 1) * 2, 14);
            var c = Floor((x + (r % 2) * 7 + Bits(r, 1) * 2) / 14);
            var v = y % 6;
            var k = Bits(c, r + 9);
            if (v == 5 || o < 1) return -1 - (Noise(x / 3.0, y / 3.0) > 0.6 ? 1 : 0);
            var l = 0.38 + k * 0.34 + (v == 0 ? 0.2 : v == 4 ? -0.12 : 0) + (o < 2 ? 0.06 : 0) + (Noise(x / 2.3, y / 1.9) - 0.5) * 0.26;
            var plaster = Noise(x / 17.0 + 5, y / 13.0);
            return plaster > 0.73 ? 2 + l : k > 0.88 ? 4 + l : l;
        });
        // The bulb swings, and its light with it.
        Pixels(p, w, floor, (x, y) =>
        {
            var t = T[y * w + x];
            var d = Dist((x - bx) / 70, (y - by) / 58);
            var q = Clamp(1.12 - d);
            if (t < 0) return t < -1 || q < 0.3 + Grain(x, y) * 0.2 ? Tone.E6 : Tone.E5;
            var m = Floor(t / 2);
            var l = Clamp((t - m * 2) * (0.4 + q * 0.95));
            return Ramp(l, m == 1 ? [Tone.E6, Tone.E5, Tone.E9, Tone.E9, Tone.E8] : m == 2 ? [Tone.E6, Tone.E4, Tone.E4, Tone.E3] : [Tone.E6, Tone.E5, Tone.E5, Tone.E2, Tone.E1], x, y, 0.8);
        });
        // Old posters, one hangs loose.
        ReadOnlySpan<(int, double, int, int, double, int)> list = [(58, 0.02, 15, 13, 0.05, 1), (70, 0.68, 13, 15, -0.07, 0)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y0, W, t, a, c) = list[i];
            var y = y0 * h + t / 2.0;
            Form(p, x, y, 12, a, (u, v, X, Y) =>
            {
                if (Math.Abs(u) > W / 2.0 - (v > 0 ? Bits(Round(v), i) * 1.4 : 0) || Math.Abs(v) > t / 2.0) return Tone.None;
                var curl = v > t / 2.0 - 4 && u > W / 2.0 - 5 + 0.6 * Math.Sin(n / 8.0) && u - W / 2.0 + 5 > t / 2.0 - v;
                if (curl) return Tone.E9;
                if (Math.Abs(v + t * 0.3) < 1.1 && Math.Abs(u) < W / 2.0 - 2) return Mod(X, 4) < 3 ? Tone.E6 : Tone.E8;
                if (Dist(u, v - 1.6) < 3) return c != 0 ? Tone.E3 : Tone.E4;
                return v > t * 0.4 && Mod(X, 3) < 2 ? Tone.E5 : Grain(X, Y) > 0.8 ? Tone.E9 : Tone.E8;
            }, Softly(p, x, y, W / 2.0));
        }
        // The smile: sprayed paint that still runs.
        {
            var x = 30;
            var y = h - 17.5 * K;
            var r = 9.6 * K;
            Form(p, x, y, r + 3, 0, (u, v, X, Y) =>
            {
                var d = Dist(u * 0.96, v);
                var e = Math.Abs(d - r);
                if (e < 1.3) return Tone.E0;
                if (e < 2.6 && Grain(X, Y) > 0.62) return Tone.E1;
                if (d < r)
                {
                    var U = Math.Abs(u);
                    if (Square(Math.Abs(U - r * 0.36) / 1.3) + Square((v + r * 0.26) / (r * 0.24)) < 1) return Mod(n, 90) < 4 && v < -r * 0.26 ? Tone.None : Tone.E0;
                    var m = v - r * 0.44 + 0.34 * r * Square(u / r / 0.62) + (u > 0 ? -0.1 * u : 0);
                    if (Math.Abs(m) < 0.95 && U < r * 0.64) return Tone.E0;
                }
                return Tone.None;
            });
            ReadOnlySpan<(double, int)> list2 = [(-7, 3), (-3, 0), (2, 5), (6, 8), (8.4, 11)];
            for (var i = 0; i < list2.Length; i++)
            {
                var (u, o) = list2[i];
                var top = y + Math.Sqrt(Math.Max(0, r * r - u * u * K * K));
                var m = Mod(n * 0.1 + o * 4, 34);
                var l = Math.Min(m, 9 + 3 * (i % 2));
                for (var v = 0; v < l; v++) p.Put(x + u * K, top + v, v > l - 2 ? Tone.L0 : Tone.E0);
            }
        }
        for (var y = floor; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - floor;
                var q = 1 - Math.Abs(x - bx) / 80;
                p.Put(x, y, v == 0 ? Tone.E6 : Ramp(Clamp(q * 0.6 + (Noise(x / 5.0, y) - 0.5) * 0.3), [Tone.E7, Tone.E6, Tone.E5, Tone.E9], x, y, 1));
            }
        }
        p.Line(w - 17, -2, bx, by - 5, Tone.K);
        Halo(p, bx, by, 13, [Tone.E1, Tone.E0, Tone.E0]);
        p.Box(bx - 2, by - 6, 4, 3, Tone.E6);
        Ball(p, bx, by, 3.4, 3.8, [Tone.E0, Tone.S, Tone.S]);
        // The amp: cloth, a large cone that hums, knobs and a red light.
        {
            var x = w - 36;
            var W = 40;
            var t = Round(37 * K);
            var y = floor + 2 - t;
            p.Box(x - 1, y - 1, W, t + 1, Tone.K);
            p.Box(x, y, W, t, Tone.E6);
            p.Box(x, y, W, 1, Tone.E9);
            p.Box(x, y, 1, t, Tone.E5);
            p.Box(x + 2, y + 2, W, 7, Tone.E2);
            p.Box(x + 2, y + 2, W, 1, Tone.E1);
            for (var i = 0; i < 5; i++)
            {
                var X = x + 6 + i * 6;
                p.Disc(X, y + 5, 1.9, Tone.K);
                var g = i * 1.3 + (i == 2 ? n / 30.0 : 0);
                p.Put(X + Round(Math.Cos(g)), y + 5 + Round(Math.Sin(g)), Tone.E8);
            }
            for (var v = 11; v < t - 2; v++)
                for (var u = 2; u < W; u++) p.Put(x + u, y + v, (u + v) % 2 != 0 ? Tone.E6 : (u >> 1) % 2 != 0 ? Tone.E5 : Tone.K);
            var cx = x + 18;
            var cy = y + (t + 9) / 2.0;
            var r = 11.4 * K;
            Form(p, cx, cy, r + 1, 0, (u, v, X, Y) =>
            {
                var d = Dist(u, v);
                var l = (u + v) / r;
                if (d > r) return Tone.None;
                if (d > r - 1.4) return l < 0 ? Tone.E9 : Tone.K;
                if (d < r * 0.3 + hum) return Ramp(0.6 - (u + v) / r * 1.1, [Tone.E7, Tone.E6, Tone.E5, Tone.E9], X, Y);
                var g = Mod(d - hum * 0.8, 3.1) < 1;
                return g ? Tone.K : l > 0.35 ? Tone.E5 : l < -0.7 ? Tone.E7 : Tone.E6;
            });
            p.Put(x + 33, y + 4, Tone.E3);
            p.Box(x + 32, y + 4, 2, 2, Mod(n, 24) < 14 ? Tone.L3 : Tone.E4);
            if (Mod(n, 24) < 14)
            {
                p.Put(x + 31, y + 4, Tone.E3);
                p.Put(x + 33, y + 3, Tone.E3);
            }
            double Drape(int u) => 12 + 3 * Math.Sin(u / 5.0 + 1) + (u > 12 ? 4 : 0) + 0.5 * Math.Sin(n / 12.0 + u / 4.0);
            for (var u = 0; u < 19; u++)
            {
                var X = x + W - 21 + u;
                var D = Drape(u) * K;
                for (var v = -2; v < D; v++)
                {
                    var c = u + 1.3 * Math.Sin(v / 4.0);
                    var a = Mod(c, 8);
                    var b = Mod(v + 2 + 0.6 * Math.Sin(u / 3.0), 8);
                    var i = a < 3;
                    var j = b < 3;
                    var f = Math.Sin(u / 2.4 + v / 9.0);
                    p.Put(X, y + v, v > D - 1.2 ? Tone.K : a >= 5 && a < 6 ? Tone.E1 : b >= 5 && b < 6 ? Tone.E1 : i && j ? Tone.E7 : i || j ? (f > 0.2 ? Tone.E4 : Tone.E7) : f < -0.4 ? Tone.E4 : Tone.E3);
                }
            }
        }
        {
            var G = 1.08 * K;
            var a = 0.16;
            var x = w - 47;
            var y = floor - 10 * G;
            Form(p, x + 3.6 * G, y - 17 * G, 32 * G, a, (u, v, X, Y) =>
            {
                u /= G;
                var V = v / G - 17.4;
                var U = Math.Abs(u);
                var low = Square(u / 9.6) + Square(V / 7.8);
                var up = Square(u / 7.4) + Square((V + 10) / 6);
                var waist = U < 6 && V < -3 && V > -9;
                var horn = V < -12 && U < 2.6;
                var body = (low < 1 || up < 1 || waist) && !horn;
                if (V < -11 || (horn && V > -17))
                {
                    if (V > -42 && U < 1.7) return Mod(Round(V), 5) == 0 ? Tone.E8 : u < -0.7 ? Tone.E1 : u > 0.9 ? Tone.E7 : Tone.E2;
                    if (V <= -42 && V > -49 && U < 3) return u < -1.6 ? Tone.L1 : Tone.E1;
                    if (V <= -42 && V > -48 && U < 4.6 && Round(V) % 2 == 0) return Tone.E8;
                    if (!body) return Tone.None;
                }
                if (!body) return Tone.None;
                if (U < 1.7 && V < -7) return u > 0.9 ? Tone.E7 : Tone.E2;
                if (U < 3.4 && (Math.Abs(V + 5) < 1 || Math.Abs(V + 0.6) < 1)) return Round(u) % 2 != 0 ? Tone.E8 : Tone.E6;
                if (U < 3 && Math.Abs(V - 3.6) < 0.8) return Tone.E8;
                if (U < 0.6 && V < 3) return Tone.E8;
                if (Dist(u - 5.6, V - 2.6) < 1 || Dist(u - 4.6, V - 5) < 0.9) return Tone.E0;
                var rim = Math.Min(low, up);
                if (rim > 0.8 && !waist) return u + (V + 5) * 0.5 < 0 ? Tone.L3 : Tone.E7;
                return Ramp(0.98 - Dist(u + 2, (V + 4) * 0.7) / 11 * 0.95, [Tone.E7, Tone.E4, Tone.E3, Tone.E3, Tone.E1], X, Y, 0.7);
            });
        }
        // Dust in the light, and smoke.
        for (var i = 0; i < 26; i++)
        {
            var m = Mod(n * (0.12 + 0.2 * Bits(i, 3)) + Bits(i, 2) * h, h);
            var x = 40 + Bits(i, 1) * (w - 40) + 4 * Math.Sin(m / 9 + i);
            if (Mod(n + i * 11, 44) < 28) p.Put(x, m, i % 3 != 0 ? Tone.E1 : Tone.E8, Softly(p, x, m, 1));
        }
    }

    // Eldritch: something wakes on the ground of the sea. Its arms find their way up on all sides.
    internal static void Deepone(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.74 : 1;
        var cx = w * 0.53;
        var cy = h - 9 * K;
        var q = Mod(n + 10, 170);
        var open = q < 8 ? Smooth(q / 8) : q < 92 ? 1 : q < 96 ? 1 - (q - 92) / 4 : q < 100 ? (q - 96) / 4 : q < 156 ? 1 : 1 - Smooth((q - 156) / 14);
        var look = 5 * Math.Sin(n / 23.0) + 2 * Math.Sin(n / 9.0);
        var ray = Make<double>((w + h) * 2, i => Math.Sin((i / 2.0 - h) / 9 + n / 47.0) * 0.5 + Math.Sin((i / 2.0 - h) / 15 - n / 63.0) * 0.5);
        Pixels(p, w, h, (x, y) =>
        {
            var s = ray[Round((x - y * 0.35 + h) * 2)];
            var l = (1 - (double)y / h) * (0.36 + 0.28 * Math.Max(0, s)) * (0.4 + (double)x / w * 0.8);
            var deep = Math.Max(0, 0.62 - Dist((x - cx) / 74, (y - h) / 44.0)) * (0.55 + 0.45 * open);
            return deep > 0.05 && deep > l ? Ramp(Clamp(deep * 1.05), [Tone.None, Tone.E5, Tone.E5, Tone.E4], x, y, 1) : l > 0.1 ? Ramp(Clamp(l * 1.1), [Tone.None, Tone.E5, Tone.E5, Tone.E4], x, y, 1) : (double)y / h > 0.45 + Grain(x, y) * 0.6 ? Tone.E6 : Tone.None;
        });
        // Far arms, only shapes.
        Func<double, (double, double)> Arm(double x, double y, double l, double a, double turn, double wide, double o, double v = 1)
        {
            var c = 18;
            List<(double, double)> P = [(x, y)];
            for (var i = 0; i < c; i++)
            {
                var k = (double)i / c;
                var g = a + turn * k * k + (0.16 + 0.42 * k) * Math.Sin(n / 16.0 * v + o - k * 3.4);
                var (X, Y) = P[i];
                P.Add((X + Math.Cos(g) * l / c, Y + Math.Sin(g) * l / c));
            }
            return q =>
            {
                var t = Math.Min(c - 0.001, Math.Max(0, q * c));
                var i = Floor(t);
                var f = t - i;
                return (P[i].Item1 + (P[i + 1].Item1 - P[i].Item1) * f, P[i].Item2 + (P[i + 1].Item2 - P[i].Item2) * f);
            };
        }
        foreach (var (x, y, l, a, t, W, o) in (ReadOnlySpan<(int, int, int, double, double, double, double)>)[(14, h + 2, 46, -1.9, 0.9, 3.4, 1), (46, h + 2, 40, -1.4, -1.1, 3, 2.4), (w - 48, h + 2, 48, -1.8, 1.2, 3.4, 4), (w - 24, h + 2, 62, -1.5, -0.9, 3.6, 5.2)])
        {
            var f = Arm(x, y, l * K, a, t, W, o, 0.7);
            Limb(p, f, 40, q => W * (1 - q * 0.8), [Tone.E5, Tone.E4], -0.4, -0.5);
        }
        // The one who sleeps: a wet brow, folds, and one eye.
        var X0 = cx;
        var W0 = 36;
        var H0 = 21 * K;
        var rise = 1.2 * Math.Sin(n / 17.0);
        var skin = Still<double>(p, "skin", w, h, (x, y) => (Noise(x / 2.2, y / 2.2) - 0.5) * 0.3);
        var brow = Still<double>(p, "brow", w, 1, (x, _) => 1.3 * Noise(x / 4.0, 7));
        Form(p, X0, h + 4, W0 + 2, 0, (u, v, x, y) =>
        {
            if (y >= h) return Tone.None;
            var V = v - rise;
            var a = u / W0;
            var top = -H0 * Math.Pow(Math.Max(0, 1 - a * a), 0.62) - 5 * K + brow[x];
            if (Math.Abs(a) > 1 || V < top) return Tone.None;
            var E = Dist((x - cx) / 21, (y - cy - rise) / (10.5 * K));
            var fold = Math.Sin(E * 11 + 0.5 * Math.Sin(x / 6.0));
            if (E < 1) return Tone.E6;
            return Ramp(Clamp(0.7 - (V - top) / (H0 * 1.3) * 0.52 - a * 0.26 + (E < 2 ? fold * 0.16 : 0) + skin[y * w + x]), [Tone.E6, Tone.E5, Tone.E5, Tone.E4, Tone.E3, Tone.E2], x, y, 0.8);
        });
        {
            var ey = cy + rise;
            var rx = 19;
            var ry = 8.6 * K;
            if (open > 0.05) Halo(p, cx, ey, 30 * open, [Tone.E4, Tone.E3], 0.6);
            Form(p, cx, ey, rx + 3, 0, (u, v, x, y) =>
            {
                var e = 1 - Square(u / rx);
                if (e <= 0) return Tone.None;
                var up = -ry * Math.Pow(e, 0.72) * open;
                var low = ry * 0.86 * Math.Pow(e, 0.8) * (0.25 + 0.75 * open);
                if (v < up || v > low)
                    return v > -ry * Math.Pow(e, 0.72) - 2.4 && v < low + 2 ? (v < up && v > up - 1.2 ? Tone.E6 : v > low ? Tone.E3 : Ramp(0.55 - (v - up) / ry * 0.4 - u / rx * 0.2, [Tone.E5, Tone.E4, Tone.E3, Tone.E2], x, y)) : Tone.None;
                var U = u - look;
                var d = Dist(U, v * 1.05);
                var g = Math.Atan2(v, U);
                var slit = 1.1 + 1.3 * (0.5 + 0.5 * Math.Sin(n / 19.0));
                if (Math.Abs(U) < slit * (1 - Square(v / ry)) + 0.3) return Tone.K;
                if (d < 9.4 * K)
                    return d > 9.4 * K - 1.2 ? Tone.E7 : v < up + 1.6 ? Tone.E7 : Ramp(Clamp(1.04 - d / (10 * K) * 0.66 + 0.16 * Math.Sin(g * 9) + v * 0.02), [Tone.E7, Tone.E8, Tone.E8, Tone.E1, Tone.E0], x, y, 0.8);
                if (v < up + 1.5) return Tone.E3;
                return Math.Abs(Noise(x / 3.4, y / 1.7) - 0.5) < 0.07 && Math.Abs(u) > 9 ? Tone.E8 : u > rx * 0.6 || u < -rx * 0.75 ? Tone.E2 : Tone.E1;
            });
            if (open > 0.7)
            {
                p.Box(cx + look - 5, ey - 5 * K, 3, 2, Tone.S);
                p.Put(cx + look + 4, ey + 3 * K, Tone.E0);
            }
        }
        void Near(int x, int y, int l, double a, double t, double W, double o, int m)
        {
            var c = 64;
            var f = Arm(x, y, l * K, a, t, W, o);
            double R(double q) => W * (1 - q * 0.86);
            Limb(p, f, c, R, [Tone.E6, Tone.E5, Tone.E4, Tone.E3, Tone.E2], -0.45, -0.6);
            for (var k = 3; k < c - 4; k += k < 34 ? 5 : 4)
            {
                var (X, Y) = f((double)k / c);
                var (A, B) = f((double)(k + 2) / c);
                var g = Math.Atan2(B - Y, A - X) + m * Math.PI / 2;
                var R2 = R((double)k / c);
                var x1 = X + Math.Cos(g) * R2 * 0.62;
                var y1 = Y + Math.Sin(g) * R2 * 0.62;
                var s = R2 * 0.36;
                var so = Softly(p, x1, y1, 1);
                if (s > 0.9)
                {
                    p.Disc(x1, y1, s + 0.5, Tone.E2 | so);
                    p.Disc(x1, y1, Math.Max(0.5, s - 0.7), Tone.E5 | so);
                    p.Put(x1 - s * 0.7, y1 - s * 0.7, Tone.E9, so);
                    p.Put(x1, y1 - s, Tone.E9, so);
                }
                else p.Put(x1, y1, Tone.E2, so);
            }
        }
        Near(w - 1, h + 6, 104, -1.62, -3.7, 8, 0, -1);
        Near(w - 27, h + 5, 46, -1.7, 3.6, 5, 2.2, 1);
        Near(5, h + 6, 52, -1.75, 3.8, 6, 3.6, 1);
        Near(w + 6, 4, 46, 2.75, 2.6, 5, 5, -1);
        Near(36, h + 6, 32, -1.4, -3.4, 4.4, 1.2, -1);
        // Things that drift, and bubbles.
        for (var i = 0; i < 26; i++)
        {
            var m = Mod(n * (0.2 + 0.3 * Bits(i, 3)) + Bits(i, 2) * h, h);
            var x = Bits(i, 1) * w + 4 * Math.Sin(m / 9 + i);
            var so = Softly(p, x, h - m, 1);
            p.Put(x, h - m, i % 3 != 0 ? Tone.E3 : Tone.E1, so);
            if (i % 9 == 0)
            {
                p.Put(x + 1, h - m - 1, Tone.E9, so);
                p.Put(x - 1, h - m - 1, Tone.E9, so);
                p.Put(x, h - m - 2, Tone.E9, so);
                p.Put(x, h - m, Tone.E9, so);
            }
        }
    }
}
