using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopXivThemed
{
    // A tone with some grain, for a value that may fall outside 0 to 1.
    private static Tone Shade(double v, Tone[] T, double x, double y, double k = 0.7) => Ramp(Clamp(v, 0, 0.999), T, x, y, k);

    // The distance from a line between two points, and how far along it the nearest place is.
    private static (double, double) Along(double x, double y, double x0, double y0, double x1, double y1)
    {
        var a = x1 - x0;
        var b = y1 - y0;
        var t = Clamp(((x - x0) * a + (y - y0) * b) / (a * a + b * b));
        return (Dist(x - x0 - a * t, y - y0 - b * t), t);
    }

    // Voidsent: the air is torn open from below left to above right. Behind the glowing edge it goes down step by step into the void.
    internal static void Voidtear(PopCanvas p, int n, int w, int h)
    {
        var breath = 1 + 0.1 * Math.Sin(n / 13.0);
        double Mid(int x) => h * (0.96 - 0.66 * Math.Pow(Clamp((double)(x - 14) / (w - 14)), 1.25)) + 3.4 * Math.Sin(x / 7.3) * (0.4 + 0.6 * Bits(x >> 3, 3)) + 2.2 * Math.Sin(x / 3.1 + 1);
        double Wide(int x)
        {
            var t = Clamp((double)(x - 16) / (w - 2));
            return h / 73.0 * breath * 17.5 * Math.Pow(Math.Sin(Math.PI * (0.02 + 0.8 * t)), 1.5) + 2.4 * (Bits(x >> 1, 7) - 0.4) * Clamp(t * 5) + 0.6 * Math.Sin(n / 5.0 + x / 4.0) - 1.4 * Clamp(1 - t * 7);
        }
        var M = new List<double>();
        var W = new List<double>();
        for (var x = 0; x < w; x++)
        {
            M.Add(Mid(x));
            W.Add(Wide(x));
        }
        // Two ledges further in, each darker and slower than the one before.
        var L1 = new List<double>();
        var L2 = new List<double>();
        for (var x = 0; x < w; x++)
        {
            L1.Add(W[x] * 0.66 + 2.2 * (NoiseWrapped(x / 3.2 - n / 60.0, 5) - 0.5) * 2);
            L2.Add(W[x] * 0.4 + 1.8 * (NoiseWrapped(x / 4.1 - n / 90.0, 9) - 0.5) * 2);
        }
        Pixels(p, w, h, (x, y) =>
        {
            var o = y - M[x];
            var d = Math.Abs(o) - W[x];
            if (d > 34) return Tone.None;
            if (d < 0)
            {
                var hot = Math.Sin(x / 9.0 - n / 14.0) + Math.Sin(x / 4.1 + n / 23.0 + (o > 0 ? 2 : 0)) * 0.7;
                if (d > -1.1) return hot > 0.35 ? Tone.E0 : Tone.E1;
                if (d > -2.3) return hot > -0.5 ? Tone.E1 : Tone.E2;
                if (d > -3.6) return Grain(x, y) > 0.5 ? Tone.E2 : Tone.E3;
                var a = Math.Abs(o - (o > 0 ? 0 : 1));
                if (a > L1[x]) return d > -4.6 && Grain(x, y) > 0.4 ? Tone.E3 : L1[x] > a - 1 ? Tone.E3 : Tone.E4;
                if (a > L2[x]) return L2[x] > a - 1 ? Tone.E4 : Tone.E5;
                var q = NoiseWrapped(x / 11.0 - n / 26.0, o / 4.5 + x / 19.0 + n / 60.0);
                return q > 0.8 ? Tone.E4 : q > 0.62 + Grain(x, y) * 0.1 ? Tone.E5 : q > 0.46 ? Tone.E6 : Tone.E7;
            }
            var s = 1 - d / (15 + W[x] * 1.1) - Clamp((26 - x) / 26.0) * 1.1;
            var l = s > 0 ? s * s * 0.9 + 0.12 * Math.Sin(x / 5.0 + y / 7.0 - n / 8.0) * s : 0;
            return l <= 0 ? Tone.None : Shade(l * 1.08, [Tone.None, Tone.E6, Tone.E5, Tone.E4, Tone.E3, Tone.E2], x, y, 1);
        });
        // Far away stars inside, they come and go.
        for (var i = 0; i < 22; i++)
        {
            var x = Math.Max(0, Math.Min(w - 1, Floor(44 + Bits(i, 11) * (w - 46))));
            var y = M[x] + (Bits(i, 12) - 0.5) * 1.5 * L2[x];
            var q = Math.Sin(n / 11.0 + i * 2.1);
            if (q > -0.35) p.Put(x, y, q > 0.6 ? (i % 4 != 0 ? Tone.E9 : Tone.E0) : Tone.E3);
            if (q > 0.86 && i % 5 == 0 && Softly(p, x, y, 2) == Tone.None) Glint(p, x, y, 1, Tone.E9, Tone.E0);
        }
        // Splinters of the world hang around the tear, with the light on the side that looks to it.
        void Splinter(double x, double y, double r, double a, int m, double span) => Form(p, x, y, r + 1, a, (u, v, _, _) =>
        {
            var q = Math.Abs(u) / r + Math.Abs(v + u * 0.25) / (r * span);
            if (q > 1) return Tone.None;
            var t = -(u * Math.Sin(a) + v * Math.Cos(a)) * m;
            Tone[] T = r > 2.6 ? [Tone.E1, Tone.E9, Tone.E4, Tone.E6] : [Tone.E1, Tone.E9, Tone.E5, Tone.E6];
            return T[t < -r * 0.3 ? 0 : t < -r * 0.06 ? 1 : t < r * 0.24 ? 2 : 3];
        }, Softly(p, x, y, r));
        for (var i = 0; i < 16; i++)
        {
            var x = 36 + Bits(i, 1) * (w - 40);
            var m = i % 2 != 0 ? 1 : -1;
            var X = Math.Min(w - 1, Floor(x));
            Splinter(x, M[X] + m * (W[X] + 5 + Bits(i, 2) * 12) + 1.4 * Math.Sin(n / 11.0 + i), 1 + Bits(i, 3) * 2.2, i + n / 40.0, m, 0.6);
        }
        ReadOnlySpan<(int, int, int, double, double)> list = [(w - 15, 1, 9, 5.4, 0.5), (w - 42, 1, 11, 4.6, 2.2), (w - 66, 1, 9, 3.6, 1.2), (w - 36, -1, 7, 4.2, 0.9), (w - 57, -1, 11, 3.2, 2.6), (30, 1, -10, 0, 0)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, m, far, r, a) = list[i];
            if (r == 0) continue;
            var X = Math.Max(0, Math.Min(w - 1, x));
            Splinter(x, M[X] + m * (W[X] + far * h / 73.0) + 1.8 * Math.Sin(n / 17.0 + i * 1.7), r * Math.Max(0.75, h / 73.0), a + 0.25 * Math.Sin(n / 31.0 + i), m, 0.62);
        }
        // Dust is drawn in from outside, and sparks rise from the upper edge.
        for (var i = 0; i < 26; i++)
        {
            var q = ModFast(n * (0.5 + 0.5 * Bits(i, 3)) + i * 11, 70);
            var x = 30 + Bits(i, 4) * (w - 30);
            var X = x - q * 0.2;
            var y = M[Math.Min(w - 1, Floor(x))] - W[Math.Min(w - 1, Floor(x))] - q * 0.8;
            if (ModFast(n + i * 7, 18) < 13) p.Put(X, y, q > 44 ? Tone.E3 : i % 3 != 0 ? Tone.E2 : Tone.E1);
        }
        for (var i = 0; i < 20; i++)
        {
            var q = ModFast(n * (0.3 + 0.25 * Bits(i, 6)) + i * 9, 40);
            var x = 34 + Bits(i, 7) * (w - 36);
            var X = Math.Max(0, Math.Min(w - 1, Floor(x)));
            var y = M[X] + W[X] + (40 - q) * 0.62;
            if (q < 38) p.Put(x + (40 - q) * 0.25, y, q < 14 ? Tone.E4 : q < 28 ? Tone.E3 : Tone.E1);
        }
    }

    // Amaurot: deep down between towers that end far above, with one great tower in the light. Stars fall over the empty street.
    internal static void Deepcity(PopCanvas p, int n, int w, int h)
    {
        var cx = w - 37;
        var foot = h - 7;
        var K = h / 73.0;
        // A tower: set back in steps, with ribs from bottom to top. T: shade, wall, rib, light edge. m: the side that is lit.
        void Tower(PopCanvas p, int x, int wide, int tall, int i, (Tone, Tone, Tone, Tone) T, int m, double lit, double crown = 1)
        {
            tall = Round(tall * K);
            var top = foot - tall;
            for (var v = 0; v < tall; v++)
            {
                var f = (double)v / tall;
                var cut = f < 0.07 * crown ? 0.42 : f < 0.17 * crown ? 0.62 : f < 0.32 * crown ? 0.82 : 1;
                var W = Round(wide / 2.0 * cut);
                var step = v > 1 && (f - 1.0 / tall < 0.07 * crown) != (f < 0.07 * crown) || (f - 1.0 / tall < 0.17 * crown) != (f < 0.17 * crown) || (f - 1.0 / tall < 0.32 * crown) != (f < 0.32 * crown);
                for (var u = -W; u <= W; u++)
                {
                    var X = x + u;
                    var Y = top + v;
                    if (X < 0 || X >= w || Y < 0) continue;
                    var lean = (double)(u * m) / W;
                    var rib = ModFast(u, 4) == 0;
                    var win = lit != 0 && !rib && ModFast(v, 5) > 1 && ModFast(v, 5) < 4 && cut > 0.7 && Math.Abs(u) < W - 1;
                    var t = u * m >= W - (wide > 12 ? 1 : 0) ? T.Item4 : step ? T.Item4 : v < 1 ? T.Item3 : rib ? (lean > -0.3 ? T.Item3 : T.Item2) : lean < -0.45 ? T.Item1 : T.Item2;
                    if (win)
                    {
                        var b = Bits(i * 37 + Floor((u + 40) / 4.0), Floor(v / 5.0) + i);
                        if (b > lit && ModFast(u, 4) == 2) t = b > 0.9 && ModFast(v, 5) == 3 ? Tone.E0 : ModFast(v, 5) == 2 && b < 0.7 ? Tone.E9 : Tone.E8;
                    }
                    p.Put(X, Y, t);
                }
            }
            if (crown != 0) p.Box(x, top - Round(3 + wide / 5.0), 1, Round(3 + wide / 5.0), T.Item3);
        }
        (Tone, Tone, Tone, Tone) far = (Tone.E3, Tone.E3, Tone.E2, Tone.E2);
        (Tone, Tone, Tone, Tone) mid = (Tone.E5, Tone.E4, Tone.E3, Tone.E2);
        (Tone, Tone, Tone, Tone) near = (Tone.E7, Tone.E6, Tone.E5, Tone.E4);
        // The great tower is almost lost in the light. Between the rows there is mist.
        var back = Plate(p, "amaurot far", w, h, q =>
        {
            ReadOnlySpan<(int, int, int)> list = [(34, 8, 18), (47, 9, 25), (60, 8, 21), (73, 9, 33), (w - 52, 8, 38), (w - 23, 8, 40), (w - 13, 9, 31)];
            for (var i = 0; i < list.Length; i++)
            {
                var (x, W, t) = list[i];
                Tower(q, x, W, t, i + 11, (Tone.E4, Tone.E4, Tone.E3, Tone.E3), x < cx ? 1 : -1, 0);
            }
            Tower(q, cx - 8, 7, 42, 3, far, 1, 0);
            Tower(q, cx + 8, 7, 45, 4, far, -1, 0);
            Tower(q, cx, 14, 62, 1, far, 1, 0.55, 1.2);
            q.Box(cx, 0, 1, 12 * K, Tone.E1);
        });
        var front = Plate(p, "amaurot near", w, h, q =>
        {
            Tower(q, 26, 11, 20, 21, mid, 1, 0.45);
            Tower(q, 53, 10, 17, 22, mid, 1, 0.45);
            Tower(q, w - 60, 12, 26, 23, mid, 1, 0.42);
            Tower(q, w - 20, 11, 36, 24, mid, -1, 0.4);
            Tower(q, 6, 18, 34, 31, near, 1, 0.35, 0.7);
            Tower(q, w - 2, 21, 86, 32, near, -1, 0.35, 0);
            Tower(q, w - 75, 9, 11, 33, near, 1, 0.3);
        });
        var glow = Still<double>(p, "amaurot glow", w, h, (x, y) => 1.12 - Dist((x - cx) / 60.0, (y - h * 0.3) / (h * 0.8)));
        var angle = Still<double>(p, "amaurot angle", w, h, (x, y) => Math.Atan2(y + 30, x - cx) * 9);
        Pixels(p, w, foot, (x, y) =>
        {
            var k = y * w + x;
            var t = Get(front, k);
            if (t != Tone.None) return t == Tone.E8 && ModFast(Floor(n / 30.0 + Bits(x, y) * 60), 13) < 1 ? Tone.E5 : t;
            var m = (y - foot + 14 * K) / (14 * K) * 0.8 - 0.42;
            if (m > -0.5 && m + 0.5 * NoiseWrapped(x / 13.0 + n / 45.0, y / 5.0) > Grain(x, y)) return Tone.E3;
            if (Get(back, k) != Tone.None) return back[k];
            var q = glow[k];
            if (q <= 0.05) return Tone.None;
            var g = angle[k];
            return Shade(q * 0.82 + (0.1 * Math.Sin(g + n / 34.0) + 0.07 * Math.Sin(g * 2.3 - n / 25.0)) * Clamp(q * 1.6), [Tone.None, Tone.None, Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1], x, y, 1);
        });
        // The street with its lamps, wet from the light.
        for (var y = foot; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - foot;
                var q = 1 - (double)Math.Abs(x - cx) / (26 + v * 6) + 0.35 * NoiseWrapped(x / 5.0, v * 2 + n / 30.0) - 0.2;
                p.Put(x, y, v < 1 ? (q > 0.2 ? Tone.E1 : Tone.E4) : Shade(q * 0.75, [Tone.E7, Tone.E6, Tone.E5, Tone.E4, Tone.E3, Tone.E2], x, y, 1));
            }
        }
        foreach (var (x, i) in (ReadOnlySpan<(int, int)>)[(16, 0), (42, 1), (68, 2), (w - 50, 3), (w - 24, 4)])
        {
            var y = foot - 10 * Math.Max(0.8, K);
            var b = ModFast(n + i * 31, 97) < 3 ? 0 : 1;
            if (b != 0) Halo(p, x, y, 6, [Tone.E4, Tone.E9]);
            p.Box(x, y, 1, foot - y + 1, Tone.E7);
            p.Box(x - 1, foot, 3, 1, Tone.E7);
            p.Box(x - 1, y - 1, 3, 2, b != 0 ? Tone.E8 : Tone.E4);
            p.Put(x, y - 1, b != 0 ? Tone.E0 : Tone.E3);
            p.Box(x, foot + 2, 1, 4, b != 0 ? Tone.E9 : Tone.E5);
        }
        // Falling stars, and dust in the light.
        foreach (var (o, v, x0, s) in (ReadOnlySpan<(int, double, int, double)>)[(0, 1.5, w + 14, 0.52), (70, 1.2, 66, 0.55), (130, 1.8, w - 24, 0.48)])
        {
            var q = ModFast(n * v + o, 190);
            var y = q - 14;
            var x = x0 - q * s;
            if (y < foot - 4)
            {
                var so = Softly(p, x, y, 2);
                for (var k = 13; k > 0; k--) p.Put(x + k * s, y - k, k < 4 ? Tone.E8 : k < 9 ? Tone.E9 : Tone.E4, so);
                p.Box(x, y, 2, 2, Tone.E0 | so);
            }
            else if (y < foot + 4) Glint(p, x + 3, foot, 2, Tone.E9, Tone.E8);
        }
        for (var i = 0; i < 26; i++)
        {
            var q = ModFast(n * (0.12 + 0.14 * Bits(i, 3)) + Bits(i, 2) * h, h);
            var x = 40 + Bits(i, 1) * (w - 40) + 3 * Math.Sin(n / 21.0 + i);
            if (Math.Sin(n / 8.0 + i * 2) > -0.2) p.Put(x, h - q, i % 4 != 0 ? Tone.E2 : Tone.E0);
        }
    }

    // Elpis: gardens that float over a sea of cloud, with water falling from them. In front the flowers glow, and change their colour.
    internal static void Skyislands(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        Pixels(p, w, h, (x, y) =>
        {
            var q = (1 - (double)y / h) * 0.55 + ((double)x / w - 0.5) * 0.5 + 0.09 * NoiseWrapped(x / 15.0 + n / 60.0, y / 6.0);
            return Shade(q, [Tone.None, Tone.None, Tone.None, Tone.E3, Tone.E3], x, y, 1);
        });
        // Long thin clouds, far away.
        ReadOnlySpan<(int, double, int, double)> list = [(0, 0.09, 30, 0.1), (74, 0.44, 24, 0.07), (112, 0.7, 34, 0.12), (40, 0.62, 22, 0.09)];
        for (var at = 0; at < list.Length; at++)
        {
            var (o, y, q2, v) = list[at];
            double l = q2;
            var x = ModFast(o + n * v, w + 60) - 40;
            foreach (var (a, b, c) in (ReadOnlySpan<(int, int, double)>)[(0, 0, l), (5, -1, l * 0.5), (-5, 1, l * 0.8)]) p.Box(x + a, y * h + b, c, 1, b < 0 ? Tone.E0 : Tone.E1);
        }
        // An island: grass on top, rock below that ends in points. fade: 0 near, 1 far away.
        double Island(int x, double y, double R, int i, int fade, (double, double)[] falls)
        {
            y += 1.6 * Math.Sin(n / 24.0 + i * 2.1);
            Tone[] G = fade != 0 ? [Tone.F6, Tone.F5, Tone.F5, Tone.F4] : [Tone.E6, Tone.E5, Tone.E5, Tone.E4];
            Tone[] S = fade != 0 ? [Tone.F8, Tone.F8, Tone.F7] : [Tone.E8, Tone.E8, Tone.D7, Tone.E7, Tone.L7];
            void Water()
            {
                foreach (var (u, l) in falls)
                {
                    var X = Round(x + u * R);
                    var Y = Round(y);
                    for (var v = 0; v < l; v++)
                    {
                        for (var k = 0; k < (fade != 0 ? 1 : 3); k++)
                        {
                            if (v < l * 0.6 || Grain(X + k, Y + v - Floor(n * 1.4)) > (v / l - 0.6) * 2.2) p.Put(X + k, Y + v, ModFast(v * 0.8 - n * 1.3 + k * 2.3, 6) < 2 ? Tone.E3 : k == 1 ? Tone.E0 : Tone.E1);
                        }
                    }
                    if (fade == 0)
                        for (var k = 0; k < 5; k++) p.Put(X + 1 + 3 * Math.Sin(k * 2.4 + n / 5.0), Y + l * 0.85 + k % 3, Tone.E0);
                }
            }
            for (var u = -Floor(R); u <= R; u++)
            {
                var q = Math.Abs(u) / R;
                var X = x + u;
                var d = R * 0.88 * Math.Pow(1 - q, 0.75) * (0.62 + 0.62 * NoiseWrapped(u / 2.6 + i * 9, i)) + 1;
                var up = R * 0.17 * Math.Sqrt(1 - q * q) + 0.8 * NoiseWrapped(u / 2.0 + i, 3);
                var g = 1.6 + 2.2 * NoiseWrapped(u / 1.7 + i * 5, 8) * (fade != 0 ? 0.6 : 1);
                for (var v = -Round(up); v <= d; v++)
                {
                    var Y = Round(y) + v;
                    if (v <= g)
                    {
                        p.Put(X, Y, v > g - 1.2 ? G[0] : Shade(0.62 - u / R * 0.35 - (v + up) / (up + g) * 0.45, G, X, Y));
                        continue;
                    }
                    var strip = NoiseWrapped(u / 1.5 + i * 3, v / 7.0 + u / 9.0);
                    p.Put(X, Y, Shade(0.6 - u / R * 0.4 - v / d * 0.22 + (strip - 0.5) * 0.85 - (v < g + 2 ? 0.25 : 0), S, X, Y));
                }
            }
            Water();
            return y - R * 0.17;
        }
        void Tree(int x, double y, double r, Tone[] T, int i)
        {
            var s = 0.6 * Math.Sin(n / 13.0 + i);
            p.Box(x, y - r, 1, r + 1, T[0]);
            Ball(p, x + s, y - r * 1.5, r, r * 0.95, T, -0.5, -0.7);
        }
        Tone[] F = [Tone.F6, Tone.F5, Tone.F4];
        Tone[] N = [Tone.E6, Tone.E5, Tone.E5, Tone.E4];
        {
            var y = Island(w - 80, h * 0.1, 8, 3, 1, [(0.4, 14)]);
            Tree(w - 82, y, 2.4, F, 1);
            y = Island(w - 48, h * 0.72, 6, 4, 1, [(-0.3, 9)]);
            Tree(w - 49, y, 2, F, 2);
            y = Island(w - 5, h * 0.76, 7, 8, 1, [(-0.4, 10)]);
            Tree(w - 7, y, 2.2, F, 3);
            y = Island(w - 5, h * 0.13, 7, 5, 1, []);
            Tree(w - 4, y, 2, F, 4);
            Island(18, h * 0.6, 5, 6, 1, []);
        }
        {
            var y = Island(68, h * 0.79, 13 * Math.Max(0.8, K), 7, 0, [(0.42, 15 * K)]);
            Tree(62, y + 2, 3, N, 9);
            Tree(75, y + 2, 2.4, N, 10);
            p.Box(66, y - 5, 1, 7, Tone.E0);
            p.Box(71, y - 5, 1, 7, Tone.E2);
            p.Box(65, y - 6, 8, 1, Tone.E9);
            p.Box(66, y - 7, 6, 1, Tone.E1);
        }
        {
            var X = w - 24;
            var y = Island(X, h * 0.38, 19 * Math.Max(0.8, K), 1, 0, [(-0.52, 34 * K), (0.4, 26 * K)]);
            void Hall(int x, double b, int wide, double tall, int i)
            {
                p.Box(x, b - tall, wide, tall, Tone.E1);
                p.Box(x, b - tall, Math.Max(1, wide * 0.4), tall, Tone.E0);
                p.Box(x + wide - 1, b - tall, 1, tall, Tone.E2);
                p.Box(x - 1, b - tall, wide + 2, 1, Tone.E9);
                for (var v = 3; v < tall - 1; v += 4) p.Box(x + wide / 2.0, b - tall + v, 1, 2, Tone.E3);
                if (i != 0)
                    for (var k = 0; k <= wide / 2.0; k++) p.Box(x + k, b - tall - 1 - k * 1.4, wide - 2 * k, 2, k != 0 ? Tone.E9 : Tone.E1);
            }
            Tree(X - 13, y + 2, 3.2, N, 5);
            Hall(X - 7, y + 1, 4, 8 * K, 1);
            Hall(X + 3, y + 1, 5, 10 * K, 1);
            Hall(X - 3, y + 2, 6, 15 * K, 1);
            Hall(X - 10, y + 3, 20, 3, 0);
            for (var u = -8; u < 9; u += 3) p.Box(X + u, y + 1, 1, 2, Tone.E3);
            Tree(X + 13, y + 2, 3.8, N, 6);
            Tree(X - 11, y + 4, 2.4, N, 7);
            Tree(X + 10, y + 4, 2.2, N, 8);
        }
        double B(int i) => 1.5 * Math.Sin(n / 29.0 + i * 1.8);
        Puffs(p, Map<(int, int, int), (double, double, double)>([(44, 2, 8), (58, 4, 9), (74, 0, 9), (90, 3, 9), (104, -1, 9), (120, 5, 10), (136, 9, 11)], (q3, i) =>
        {
            var (x, y, r) = q3;
            return (x + B(i), h - y * K + B(i + 2) * 0.3, r);
        }), [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E0], -0.35, -0.85);
        Puffs(p, Map<(int, int, int), (double, double, double)>([(70, -4, 8), (86, -4, 8), (116, -4, 9), (131, 0, 10), (102, -5, 8)], (q4, i) =>
        {
            var (x, y, r) = q4;
            return (x + B(i + 5), h - y * K, r);
        }), [Tone.E2, Tone.E1, Tone.E0, Tone.E0], -0.35, -0.85);
        double Gy(double x) => h - (13 - 0.2 * x + 1.6 * Math.Sin(x / 9)) * Math.Max(0.8, K);
        for (var x = 0; x < 66; x++)
        {
            var g = Gy(x);
            for (var y = Round(g); y < h; y++) p.Put(x, y, Shade(0.75 - (y - g) / 15 - 0.1 + 0.3 * (NoiseWrapped(x / 4.0, y / 3.0) - 0.5), N, x, y));
        }
        for (var i = 0; i < 44; i++)
        {
            var x = i * 1.5;
            var l = 3 + Bits(i, 1) * 4;
            var a = (Bits(i, 2) - 0.4) * 0.9 + 0.16 * Math.Sin(n / 9.0 + x / 12);
            for (var k = 0; k <= l; k++) p.Put(x + a * k * k / l, Gy(x) + 1 - k, k > l * 0.6 ? Tone.E4 : Tone.E5);
        }
        ReadOnlySpan<(int, int, double)> list2 = [(5, 9, 4.6), (17, 5, 3.6), (27, 10, 5), (39, 4, 3.8), (50, 6, 4.4), (60, 2, 3), (11, 2, 3.4), (33, 0, 3.6), (22, -2, 3), (46, -2, 3)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, up, r) = list2[i];
            var s = 1.1 * Math.Sin(n / 13.0 + x / 14.0);
            var y = Gy(x) - up * K * 0.8 + 1;
            var X = x + s;
            var c = Floor(ModFast(n / 46.0 + x / 40.0, 3));
            var T = ((ReadOnlySpan<(Tone, Tone, Tone, Tone)>)[(Tone.E2, Tone.E1, Tone.E0, Tone.E9), (Tone.Z, Tone.L2, Tone.E0, Tone.E9), (Tone.E3, Tone.E1, Tone.E0, Tone.E9)])[c];
            var so = Softly(p, X, y, r);
            p.Line(x, Gy(x) + 4, X, y, Tone.E6);
            Form(p, X, y, r + 1, 0.3 * i + 0.1 * Math.Sin(n / 17.0 + i), (u, v, _, _) =>
            {
                var d = Dist(u, v);
                var q = Math.Atan2(v, u);
                var R = r * (0.42 + 0.6 * Math.Pow(Five(q), 0.8));
                return d < r * 0.26 ? T.Item4 : d > R ? Tone.None : Five(q) < 0.45 || u + v > r * 0.55 ? T.Item1 : d > r * 0.6 ? T.Item2 : T.Item3;
            }, so);
        }
        for (var i = 0; i < 18; i++)
        {
            var q = ModFast(n * (0.35 + 0.3 * Bits(i, 3)) + i * 11, h * 0.8);
            var x = Bits(i, 1) * w * 0.8 + 5 * Math.Sin(q / 11 + i) + q * 0.4;
            var y = h - 6 - q;
            if (ModFast(n + i * 7, 22) < 16) p.Put(x, y, i % 3 != 0 ? Tone.E0 : Tone.Z);
        }
    }

    // Red Moon: it stands huge over burning clouds and glows, with banners on the hill below.
    internal static void Redmoon(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var mx = w - 34;
        var my = h * 0.36 + 0.8 * Math.Sin(n / 26.0);
        var R = 21 * Math.Max(0.78, K);
        var glow = 0.5 + 0.5 * Math.Sin(n / 15.0);
        double Smoke(int x, int y)
        {
            var v = (y - h + 25 * K) / (25 * K);
            return v < 0 ? 0 : v * 1.15 + (NoiseWrapped(x / 14.0 - n / 34.0, y / 3.4) - 0.5) * 0.9 + (NoiseWrapped(x / 5.0 - n / 20.0, y / 2.0) - 0.5) * 0.3 - 0.12;
        }
        var S = p.Keep("redmoon smoke", w, h, () => new List<double>(w * h));
        S.Clear();
        var sky = Still<Tone>(p, "redmoon sky", w, h, (x, y) =>
        {
            var d = Dist((x - mx) / 84.0, (y - h * 0.36) / 60);
            var s = NoiseWrapped(x / 15.0, y / 5.0 + 3) * 0.34 - 0.17;
            return Shade((1.05 - d) * 0.82 + s, [Tone.None, Tone.None, Tone.E6, Tone.E5, Tone.E5, Tone.E4], x, y, 1);
        });
        Pixels(p, w, h, (x, y) =>
        {
            var q = Smoke(x, y);
            if (q > 0.16)
            {
                S.Add(x); S.Add(y); S.Add(q);
                return Tone.None;
            }
            return sky[y * w + x];
        });
        Halo(p, mx, my, R + 6 + glow * 3, [Tone.E5, Tone.E4, Tone.E3, Tone.E3]);
        // The moon itself: dark plains and craters, lit from above left.
        {
            var m = Math.Max(23, Ceil(R) + 1);
            var D = 2 * m;
            var moon = Still<Tone>(p, "redmoon", D, D, (x, y) =>
            {
                var (u, v) = ((x - m) / R, (y - m) / R);
                var d = Dist(u, v);
                if (d > 1) return Tone.None;
                var l = 0.6 - u * 0.34 - v * 0.38 + Math.Sqrt(1 - d * d) * 0.12;
                var plain = NoiseWrapped(u * 2.1 + 5, v * 2.1 + 9) * 0.7 + NoiseWrapped(u * 5 + 3, v * 5 + 1) * 0.3;
                if (plain > 0.52) l -= 0.2;
                foreach (var (a, b, r) in (ReadOnlySpan<(double, double, double)>)[(-0.36, -0.3, 0.2), (0.3, -0.52, 0.13), (0.12, 0.2, 0.25), (-0.5, 0.34, 0.14), (0.62, 0.05, 0.12), (-0.08, 0.68, 0.12), (-0.1, -0.7, 0.1), (0.46, 0.56, 0.1), (-0.72, -0.08, 0.08)])
                {
                    var c = Dist(u - a, v - b) / r;
                    // Its near wall is in the shade, the far one catches the light.
                    if (c < 1) l += (u - a + v - b) / r * 0.2 - 0.12;
                    else if (c < 1.28) l -= (u - a + v - b) / r * 0.12;
                }
                return d > 0.955 && l > 0.6 ? Tone.E0 : Shade(l, [Tone.E5, Tone.E4, Tone.E4, Tone.E3, Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E1], x, y, 0.8);
            });
            var Y = Round(my);
            for (var i = 0; i < moon.Length; i++)
            {
                if (moon[i] != Tone.None) p.Put(mx - m + i % D, Y - m + i / D, moon[i]);
            }
        }
        // Clouds, lit from above by the moon.
        double B(int i) => 2 * Math.Sin(n / 24.0 + i * 1.7);
        void P((int, int, int)[] L, Tone[] T, int k) => Puffs(p, Map<(int, int, int), (double, double, double)>(L, (q2, i) =>
        {
            var (x, y, r) = q2;
            return (x + B(i + k), h - y * K + B(i) * 0.3, r);
        }), T, 0.3, -0.9);
        P([(-4, 22, 11), (14, 18, 9), (w - 8, 20, 10), (w + 4, 27, 11), (w - 24, 14, 9)], [Tone.E5, Tone.E5, Tone.E4, Tone.E4, Tone.E3], 0);
        for (var i = 0; i < S.Count; i += 3) p.Put(S[i], S[i + 1], Shade(S[i + 2] * 0.8, [Tone.E5, Tone.E4, Tone.E4, Tone.E3, Tone.E2, Tone.E1], S[i], S[i + 1], 0.9));
        // Banners and lances on the hill.
        for (var x = 0; x < w; x++) p.Col(x, h - (5 + 2.4 * Math.Sin(x / 17.0 + 1) + 1.4 * NoiseWrapped(x / 2.4, 5)) * Math.Max(0.8, K), Tone.E7);
        ReadOnlySpan<(int, int, int, double)> list2 = [(12, 17, 1, 0), (24, 12, 0, 0.12), (31, 14, 0, -0.18), (46, 20, 1, 0.05), (58, 11, 0, -0.1), (66, 13, 0, 0.2), (w - 60, 16, 1, -0.06), (w - 47, 10, 0, 0.14), (w - 9, 15, 1, 0.05), (w - 22, 11, 0, -0.16)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, l, flag, a) = list2[i];
            var y0 = h - 5;
            var L = l * Math.Max(0.8, K);
            var X = x + a * L;
            p.Line(x, y0, X, y0 - L, Tone.E7);
            p.Put(X, y0 - L - 1, Tone.E1);
            p.Put(X + 1, y0 - L, Tone.E3);
            if (flag != 0)
            {
                for (var u = 1; u < 9; u++)
                {
                    var wob = 1.3 * Math.Sin(n / 4.0 - u / 2.0 + i);
                    var H = 6 - (u > 5 ? Bits(u, i) * 4 : 0);
                    for (var v = 0; v < H; v++) p.Put(X + u, y0 - L + 1 + v + wob * u / 8, v < 1 ? Tone.E3 : Math.Sin(n / 4.0 - u / 2.0 + i) > 0.3 ? Tone.E5 : Tone.E6);
                }
            }
        }
        // Stones fall with a tail of fire, and ash drifts up.
        foreach (var (o, x0, v) in (ReadOnlySpan<(int, int, double)>)[(0, w - 18, 1.7), (58, w - 58, 1.4), (104, w + 6, 2), (150, 62, 1.6)])
        {
            var q = ModFast(n * v + o * 1.3, 200);
            var x = x0 - q * 0.75;
            var y = q * 0.85 - 8;
            if (y < h - 6 && y > my * 0.6)
            {
                var so = Softly(p, x, y, 2);
                for (var k = 12; k > 0; k--)
                {
                    if (k < 7 || k % 2 != 0) p.Put(x + k * 0.75, y - k * 0.85, k < 3 ? Tone.E0 : k < 7 ? Tone.E1 : Tone.E2, so);
                }
                p.Box(x - 1, y, 3, 2, Tone.E7 | so);
                p.Put(x, y + 1, Tone.E2 | so);
            }
        }
        for (var i = 0; i < 30; i++)
        {
            var q = ModFast(n * (0.5 + 0.7 * Bits(i, 3)) + i * 9, 80);
            var x = Bits(i, 1) * w + 4 * Math.Sin(q / 9 + i);
            var y = h - 4 - q * 0.8;
            p.Put(x, y, q > 54 ? Tone.E4 : i % 4 != 0 ? Tone.E2 : Tone.E0);
        }
    }

    // Ishgardian Gothic: a holy city on a crag above the clouds. A long bridge leads to it through the snow.
    internal static void Holysee(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var cx = w - 27;
        // Peaks far away, snow on the side of the light.
        double B(int i) => 1.6 * Math.Sin(n / 30.0 + i * 1.7);
        void P((int, int, int)[] L, Tone[] T, int k) => Puffs(p, Map<(int, int, int), (double, double, double)>(L, (q, i) =>
        {
            var (x, y, r) = q;
            return (x + B(i + k), h - y * K + B(i) * 0.3, r);
        }), T, 0.35, -0.85);
        // A spire: walls with long windows, a steep roof, a gold tip. Lit from the left. T: shade, wall, light, roof shade, roof, roof light.
        void Spire(PopCanvas p, int x, double foot, int wide, int tall, int roof, (Tone, Tone, Tone, Tone, Tone, Tone) T, int win, int i)
        {
            foot = Round(foot);
            tall = Round(tall * K);
            roof = Round(roof * K);
            var W = wide / 2.0;
            var top = foot - tall;
            for (var y = top; y < foot; y++)
            {
                for (var u = -W; u < W; u++)
                {
                    var f = (u + W) / wide;
                    var X = x + u;
                    var t = f < 0.2 ? T.Item3 : f > 0.68 ? T.Item1 : T.Item2;
                    if (y == top || (y - top) % 13 == 12) t = Tone.E1;
                    else if (win != 0 && wide > 5 && Math.Abs(u + 0.5) < (wide > 8 ? 1.4 : 0.9) && (y - top) % 13 > 3 && (y - top) % 13 < 11)
                        t = (y - top) % 13 == 4 && Math.Abs(u + 0.5) > 0.6 ? t : (y - top) % 13 < 7 ? Tone.E0 : Tone.E8;
                    p.Put(X, y, t);
                }
            }
            for (var v = 0; v < roof; v++)
            {
                var q = 1 - (double)v / roof;
                var H = (W + 0.8) * Math.Pow(q, 1.12);
                var y = top - 1 - v;
                for (var u = -H; u <= H; u++) p.Put(x + u - 0.5, y, u < -H * 0.25 ? T.Item6 : u > H * 0.35 ? T.Item4 : T.Item5);
                if (wide > 5 && v % 4 == 1 && q > 0.2)
                {
                    p.Put(x - H - 1.5, y, Tone.E1);
                    p.Put(x + H + 0.5, y, T.Item5);
                }
            }
            p.Box(x - 1, top - roof - 3, 1, 4, Tone.E8);
            if (wide > 5) p.Box(x - 2, top - roof - 1, 3, 1, Tone.E8);
            if (wide > 5)
                foreach (var m in (ReadOnlySpan<int>)[-1, 1]) p.Box(x + m * W - (m > 0 ? 1 : 0), top - 5, 1, 5, m < 0 ? Tone.E1 : T.Item5);
        }
        (Tone, Tone, Tone, Tone, Tone, Tone) F = (Tone.E4, Tone.E3, Tone.E2, Tone.E5, Tone.E4, Tone.E3);
        (Tone, Tone, Tone, Tone, Tone, Tone) M = (Tone.E6, Tone.E5, Tone.E4, Tone.E7, Tone.E6, Tone.E3);
        (Tone, Tone, Tone, Tone, Tone, Tone) N = (Tone.E6, Tone.E5, Tone.E3, Tone.E7, Tone.E6, Tone.E4);
        var g = h - 9 * K;
        // The peaks, the city and the bridge stand still.
        var far = Plate(p, "holysee far", w, h, p =>
        {
            Pixels(p, w, h, (x, y) =>
            {
                var q = 1 - Dist((x - cx) / 88.0, (y - h * 0.42) / (h * 0.85)) + 0.12 * NoiseWrapped(x / 18.0, y / 5.0);
                return Shade(q * 0.92, [Tone.None, Tone.None, Tone.E5, Tone.E4, Tone.E4, Tone.E3, Tone.E2], x, y, 1);
            });
            {
                var top = Still<double>(p, "holysee top", w, 2, (x, y) => y != 0 ? 0 : Math.Min(Math.Min(Math.Min(h * 0.6 + Math.Abs(x - 14) * 1.05 + 2.4 * NoiseWrapped(x / 2.2, 14), h * 0.66 + Math.Abs(x - 38) * 0.9 + 2.4 * NoiseWrapped(x / 2.2, 38)), h * 0.57 + Math.Abs(x - 61) * 1 + 2.4 * NoiseWrapped(x / 2.2, 61)), h * 0.65 + Math.Abs(x - 84) * 0.95 + 2.4 * NoiseWrapped(x / 2.2, 84)));
                int[] ridge = [14, 38, 61, 84];
                for (var x = 0; x < w - 40; x++)
                {
                    for (var y = Round(top[x]); y < h - 6; y++)
                    {
                        var a = Reduce<int, int>(ridge, 99, (q, r) => Math.Abs(r - x) < Math.Abs(q - x) ? r : q);
                        var d = y - top[x];
                        var lit = x > a + 2.4 * Math.Sin(y / 3.0);
                        p.Put(x, y, d < 5 + 4 * NoiseWrapped(x / 2.0, y / 3.0) ? (lit ? Tone.E2 : Tone.E3) : lit ? Tone.E4 : Tone.E5);
                    }
                }
            }
        });
        var city = Plate(p, "holysee city", w, h, p =>
        {
            for (var x = w - 58; x < w; x++)
            {
                var d = Math.Abs(x - cx) / 30.0;
                var y0 = g - 4 + d * d * 8;
                for (var y = Round(y0); y < h; y++)
                    p.Put(x, y, y < y0 + 1.5 ? Tone.E1 : Shade(0.62 - (x - cx) / 60.0 - (y - y0) / 40 + (NoiseWrapped(x / 2.2, y / 7.0) - 0.5) * 0.6, [Tone.E7, Tone.E6, Tone.E5, Tone.E4], x, y));
            }
            Spire(p, cx - 13, g, 5, 30, 13, F, 0, 1);
            Spire(p, cx + 13, g, 5, 33, 14, F, 0, 2);
            Spire(p, cx + 6, g, 5, 40, 16, F, 0, 3);
            Spire(p, cx - 6, g, 5, 38, 15, F, 0, 4);
            Spire(p, cx + 21, g + 1, 8, 20, 17, M, 1, 5);
            Spire(p, cx - 20, g + 1, 7, 16, 15, M, 1, 6);
            Spire(p, cx, g, 9, 38, 21, N, 0, 7);
            Spire(p, cx - 12, g + 1, 7, 25, 17, N, 1, 8);
            Spire(p, cx + 12, g + 1, 7, 27, 18, N, 1, 9);
            // The front of the cathedral, with its round window.
            {
                var y0 = g - 16 * K;
                for (var v = 0; v < 17 * K; v++)
                {
                    var W = Math.Min(7, 1 + v * 0.9);
                    for (var u = -W; u <= W; u++) p.Put(cx + u, y0 + v, Math.Abs(u) > W - 1 ? Tone.E1 : u < -2 ? Tone.E4 : u > 3 ? Tone.E6 : Tone.E5);
                }
                p.Box(cx - 1, y0 - 3, 1, 4, Tone.E8);
                var d = Round(7 * K);
                for (var v = 0; v < d; v++) p.Box(cx - 2 + (v < 2 ? 1 - v * 0.5 : 0), g - d + v + 1, v < 2 ? 2 + v : 4, 1, v < 2 ? Tone.E0 : Tone.E8);
            }
            {
                var by = Round(h - 19 * K);
                var X1 = w - 50;
                var a = 13;
                for (var x = 0; x <= X1; x++)
                {
                    var y = by + Round(1.2 * Math.Sin(x / 40.0));
                    var u = ModFast(x + 4, a) - a / 2.0 + 0.5;
                    var pier = Math.Abs(u) > a / 2.0 - 2;
                    var arch = pier ? 99 : 3 + 3.2 * (1 - Math.Sqrt(Math.Max(0, 1 - Square(u / 4.7)))) * 1.6;
                    p.Put(x, y - 1, Tone.E0);
                    p.Put(x, y, Tone.E2);
                    for (var v = 1; v < 24 * K; v++)
                    {
                        if (!pier && v > arch) break;
                        if (pier && v > 12 * K && Grain(x, y + v) < (v - 12 * K) / (12 * K)) continue;
                        p.Put(x, y + v, pier ? (u > 0 ? Tone.E4 : Tone.E6) : v > arch - 1 ? Tone.E6 : Tone.E5);
                    }
                    if (ModFast(x + 4, a) == 0)
                    {
                        p.Box(x, y - 5, 1, 4, Tone.E6);
                        p.Put(x, y - 6, Tone.E0);
                        p.Put(x, y - 5, Tone.E8);
                        p.Put(x - 1, y - 5, Tone.E9);
                        p.Put(x + 1, y - 5, Tone.E9);
                    }
                }
                Spire(p, 26, by + 2, 8, 8, 11, M, 0, 12);
                p.Box(24, by - 3, 3, 4, Tone.E8);
                Spire(p, X1 - 2, by + 6, 7, 14, 13, N, 0, 13);
            }
        });
        Pixels(p, w, h, (x, y) =>
        {
            var k = y * w + x;
            return Get(city, k) != Tone.None ? Tone.None : far[k];
        });
        P([(2, 9, 8), (18, 6, 9), (34, 9, 8), (50, 5, 9), (66, 9, 8), (80, 7, 9), (w - 44, 10, 8), (w - 4, 12, 9)], [Tone.E5, Tone.E4, Tone.E3, Tone.E2], 0);
        Lay(p, city, w, h);
        {
            var ry = g - 20 * K;
            var r = 4;
            Halo(p, cx - 0.5, ry, 8, [Tone.E9, Tone.E8]);
            Form(p, cx - 0.5, ry, r + 1, n / 200.0, (u, v, _, _) =>
            {
                var d = Dist(u, v);
                return d > r + 0.4 ? Tone.None : d > r - 0.7 ? Tone.E1 : d < 1 ? Tone.E0 : Math.Abs(Math.Sin(Math.Atan2(v, u) * 3)) < 0.35 ? Tone.E9 : Tone.E8;
            });
        }
        {
            var by = Round(h - 19 * K);
            var X1 = w - 50;
            var q = ModFast(n * 0.16, X1 + 30) - 10;
            if (q < X1)
            {
                p.Box(q, by - 4, 4, 2, Tone.E7);
                p.Put(q + 5, by - 3, Tone.E7);
                p.Box(q + 4, by - 3, 2, 2, Tone.E7);
                p.Put(q + 6, by - 3, Tone.E8);
                p.Put(q, by - 2, Tone.E6);
            }
        }
        P([(-2, 1, 9), (14, -2, 8), (30, 1, 8), (46, -3, 9), (62, 1, 8), (78, -2, 9), (94, 0, 8), (w - 28, -3, 8), (w - 14, -1, 9), (w + 2, 4, 9)], [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0], 7);
        for (var i = 0; i < 64; i++)
        {
            var z = i % 7 == 0 ? 2 : i % 3 == 0 ? 1 : 0;
            var v = ((ReadOnlySpan<double>)[0.35, 0.6, 1])[z];
            var y = ModFast(Bits(i, 1) * h + n * v, h + 4) - 2;
            var x = ModFast(Bits(i, 2) * w - n * v * 0.45 + 3 * Math.Sin(n / 13.0 + i), w);
            var so = Softly(p, x, y, 1);
            if (z == 2) p.Box(x, y, 2, 2, Tone.E0 | so);
            else p.Put(x, y, z != 0 ? Tone.E0 : Tone.E2, so);
        }
    }

    // Kugane Nights: tea houses at the harbour, a red bridge, lanterns, and now and then a firework.
    internal static void Harbour(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var sea = h - Round(13 * K);
        Pixels(p, w, sea, (x, y) => Shade((double)y / sea * 0.8 - 0.05 + ((double)x / w - 0.5) * 0.18, [Tone.None, Tone.None, Tone.E6, Tone.E5, Tone.E4], x, y, 1));
        Twinkle(p, n, w, sea * 0.6, 26, [Tone.E0, Tone.E4, Tone.E5], 61);
        // Fireworks: one goes up, opens and falls.
        var lights = new List<(int, Tone)>();
        ReadOnlySpan<(int, double, int, Tone, int)> list = [(w - 40, 0.2, 0, Tone.E9, 15), (w - 12, 0.13, 74, Tone.E8, 12), (w - 66, 0.05, 130, Tone.E1, 11)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y0, o, t, R) = list[i];
            var q = ModFast(n + o, 190);
            var y = y0 * h;
            if (q < 14)
            {
                p.Box(x, sea - (sea - y) * q / 14, 1, 3, Tone.E1);
                continue;
            }
            if (q > 50) continue;
            var f = (q - 14) / 36;
            var r = R * Math.Pow(f, 0.45);
            if (f < 0.5) lights.Add((x, t));
            Halo(p, x, y, r * 1.3 * (1 - f), [Tone.E5, Tone.E4]);
            for (var k = 0; k < 30; k++)
            {
                var g = (double)k / (k % 3 != 0 ? 20 : 10) * 6.283 + i;
                var d = r * (k % 3 != 0 ? 1 : 0.55);
                var fall = f * f * 9;
                for (var j = 0; j < 3; j++)
                {
                    var D = d * (1 - j * 0.13);
                    if (f < 0.55 || Bits(k, j + (n >> 1)) > f - 0.2)
                        p.Put(x + D * Math.Cos(g), y + D * Math.Sin(g) * 0.9 + fall * (1 - j * 0.1), f < 0.35 && j < 1 ? Tone.E0 : k % 3 != 0 ? t : Tone.E0, Softly(p, x + D * Math.Cos(g), y, 1));
                }
            }
        }
        // A house: floors that get smaller, each below a roof with turned up corners. T: wall shade, wall, roof shade, roof, roof light.
        int House(int x, int foot, double wide, int floors, int tall, (Tone, Tone, Tone, Tone, Tone) T, int i, bool far)
        {
            var W = wide;
            var y = foot;
            for (var k = 0; k < floors; k++)
            {
                var H = Math.Max(3, Round((k != 0 ? tall * 0.8 : tall) * K));
                var top = y - H;
                for (var v = 0; v < H; v++)
                {
                    for (var u = 0; u < W; u++)
                    {
                        var X = Round(x - W / 2) + u;
                        var t = u < W * 0.3 ? T.Item2 : T.Item1;
                        if (!far && v > 0 && v < H - 1 && u > 0 && u < W - 1 && ModFast(u, 4) != 0)
                        {
                            var b = Bits(i * 9 + k, Floor(u / 4.0));
                            if (b > 0.3 && ModFast(Floor(n / 34.0 + b * 50), 12) > 0) t = v == 1 || b > 0.7 ? Tone.E0 : Tone.E1;
                        }
                        else if (far && v == 1 && ModFast(u, 3) == 1 && Bits(i + k, u) > 0.4) t = Tone.E2;
                        p.Put(X, top + v, t);
                    }
                }
                var R = W / 2 + (far ? 2 : 3);
                var rh = far ? 2 : 3;
                for (var u = -R; u <= R; u++)
                {
                    var q = Math.Abs(u) / R;
                    var up = Round(2.6 * Math.Pow(q, 3));
                    for (var v = 0; v < rh; v++)
                    {
                        if (Math.Abs(u) <= R - (rh - 1 - v) * 1.3 || v == rh - 1) p.Put(x + u, top - rh + v + 1 - up, v == 0 ? T.Item5 : v == rh - 1 ? T.Item3 : ModFast(u, 2) != 0 ? T.Item4 : T.Item3);
                    }
                }
                if (!far)
                    foreach (var m in (ReadOnlySpan<int>)[-1, 1]) p.Put(x + m * R, top - 3, Tone.E1);
                y = top - rh + 1;
                W = Math.Max(4, W * 0.76);
            }
            p.Box(x, y - (far ? 2 : 5), 1, far ? 3 : 6, far ? T.Item4 : Tone.E1);
            if (!far)
            {
                p.Box(x - 1, y - 2, 3, 1, Tone.E1);
                p.Box(x - 1, y - 4, 3, 1, Tone.E1);
            }
            return y;
        }
        (Tone, Tone, Tone, Tone, Tone) F = (Tone.E6, Tone.E6, Tone.E5, Tone.E5, Tone.E4);
        (Tone, Tone, Tone, Tone, Tone) G = (Tone.E7, Tone.E6, Tone.D8, Tone.D8, Tone.E8);
        (Tone, Tone, Tone, Tone, Tone) O = (Tone.E7, Tone.E6, Tone.E3, Tone.E3, Tone.E2);
        ReadOnlySpan<(int, int, int)> list2 = [(9, 14, 2), (27, 11, 3), (46, 16, 2), (64, 13, 4), (82, 16, 3), (98, 12, 4), (114, 14, 3), (131, 13, 4)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, q, f) = list2[i];
            House(x, sea, q, f, 6, F, i, true);
        }
        for (var x = 0; x < w; x++)
        {
            for (var y = sea - 9; y < sea; y++)
            {
                if ((y - sea + 9) / 11.0 > Grain(x, y)) p.Put(x, y, Tone.E5);
            }
        }
        House(10, sea, 17, 2, 6, O, 1, false);
        House(33, sea, 13, 1, 6, G, 2, false);
        House(w - 36, sea, 15, 3, 6, O, 3, false);
        House(w - 13, sea, 21, 4, 7, G, 4, false);
        // Water: light runs down from every window.
        var warm = Still<double>(p, "harbour", w, 1, (x, _) => (x < 18 ? 0.5 : x < 40 ? 0.42 : x > w - 24 ? 0.62 : x > w - 44 ? 0.5 : 0.08));
        for (var y = sea; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - sea;
                var X = Round(x + 1.6 * Math.Sin(y * 1.5 + n / 6.0));
                var q = NoiseWrapped(X / 2.1, 4) * 0.75 + warm[(int)Clamp(X, 0, w - 1)] - v * 0.024 + 0.13 * Math.Sin(y * 2.2 - n / 5.0 + x / 9.0);
                var s = NoiseWrapped(x / 8.0 + n / 30.0 * (y % 2 != 0 ? 1 : -1), y);
                p.Put(x, y, v < 1 ? Tone.E4 : q > 1.02 ? Tone.E1 : q > 0.86 ? Tone.E2 : q > 0.76 ? Tone.E3 : s > 0.78 ? Tone.E4 : s > 0.42 ? Tone.E6 : Tone.E7);
            }
        }
        foreach (var (x, t) in lights)
            for (var v = 2; v < h - sea; v += 2) p.Box(x - 3 + 2 * Math.Sin(v + n / 4.0), sea + v, 6, 1, t);
        // The bridge, with its picture in the water.
        {
            var a = 43;
            var c = w - 50;
            var m = (a + c) / 2.0;
            var half = (c - a) / 2.0;
            var up = 8 * K;
            double Y(int x) => sea - 1 - up * (1 - Square((x - m) / half));
            for (var x = a; x <= c; x++)
            {
                var y = Round(Y(x));
                var r = Round(sea + 2 + (sea - 1 - y) * 0.7);
                if ((x + (n >> 2)) % 3 != 0) p.Box(x + Round(Math.Sin(n / 5.0 + r)), r + 1, 1, 2, Tone.E3);
                p.Box(x, y, 1, 3, Tone.E3);
                p.Put(x, y, Tone.E2);
                p.Put(x, y - 4, Tone.E2);
                if ((x - a) % 5 == 0)
                {
                    p.Box(x, y - 5, 1, 5, Tone.E2);
                    p.Put(x, y - 6, Tone.E1);
                }
                else if (y + 3 < sea) p.Put(x, y + 3, Tone.E7);
            }
            foreach (var x in (ReadOnlySpan<int>)[a + 9, c - 9]) p.Box(x, Y(x) + 3, 2, sea + 2 - Y(x) - 1, Tone.E3);
        }
        // Boats, and lanterns that float on the water.
        {
            var x = ModFast(n * 0.1 + 20, w + 40) - 20;
            var y = h - 4 + 0.6 * Math.Sin(n / 8.0);
            for (var u = -8; u <= 8; u++)
            {
                var q = Math.Abs(u) / 8.0;
                var t = Round(y - 2 * Math.Pow(q, 3));
                p.Box(x + u, t, 1, Math.Max(1, 3 - 2 * q), Tone.E7);
                p.Put(x + u, t, Tone.E3);
            }
            p.Box(x - 3, y - 4, 6, 4, Tone.E3);
            p.Box(x - 2, y - 3, 4, 2, Tone.E0);
            p.Box(x - 4, y - 5, 8, 1, Tone.E2);
            Halo(p, x + 7, y - 5, 4, [Tone.E3]);
            p.Box(x + 6, y - 6, 2, 3, Tone.E1);
            p.Put(x + 6, y - 5, Tone.E0);
        }
        for (var i = 0; i < 5; i++)
        {
            var x = ModFast(n * (0.05 + 0.02 * i) + i * 31, w + 8) - 4;
            var y = sea + 4 + (i * 3) % 6 + 0.5 * Math.Sin(n / 7.0 + i);
            p.Box(x, y - 2, 2, 2, Tone.E1);
            p.Put(x, y - 2, Tone.E0);
            p.Box(x - 1, y, 4, 1, Tone.E2);
        }
        void Lamp(double x, double y, double r, double a, int i)
        {
            var so = Softly(p, x, y, r + 1);
            if (so == Tone.None) Halo(p, x, y, r * 2.6, [Tone.E3, Tone.E2]);
            Form(p, x, y, r + 1.5, a, (u, v, X, Y) =>
            {
                var d = Square(u / r) + Square(v / (r * 1.12));
                if (Math.Abs(v) > r * 0.95 && Math.Abs(v) < r * 1.35 && Math.Abs(u) < r * 0.5) return Tone.E7;
                if (d > 1) return Tone.None;
                return ModFast(v + 20, 2) < 0.9 && d > 0.25 ? Tone.E2 : Shade(1.1 - d * 0.75 - u / r * 0.15 + 0.08 * Math.Sin(n / 6.0 + i), [Tone.E3, Tone.E2, Tone.E1, Tone.E0], X, Y);
            }, so);
        }
        ReadOnlySpan<(int, int, int, int, int)> list3 = [(76, w + 6, -3, 11, 4), (-8, 84, -2, 8, 4)];
        for (var j = 0; j < list3.Length; j++)
        {
            var (a, b, y0, deep, c) = list3[j];
            double Y(double x) => y0 + deep * Math.Sin(Math.PI * (x - a) / (b - a)) + 0.6 * Math.Sin(n / 12.0 + x / 22);
            for (var x = Math.Max(0, a); x < Math.Min(w, b); x++) p.Put(x, Y(x), Tone.E7);
            for (var i = 1; i <= c; i++)
            {
                var x = a + (double)((b - a) * i) / (c + 1);
                var s = 0.16 * Math.Sin(n / 10.0 + i * 1.6);
                var r = i % 2 != 0 ? 3.4 : 2.7;
                Lamp(x + s * 4, Y(x) + r + 2, r, -s, i + j * 5);
            }
        }
    }

    // Fat Cat: a very round cat sits before the window with its back to us. It breathes, and only the tip of its tail moves.
    internal static void Catnap(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var fy = h - Round(20 * K);
        var wx = w - 25;
        var wy = Round(4 * K);
        var wb = h < 60 ? 17 : 33;
        var T = Still<Tone>(p, "catnap", w, h, (x, y) =>
        {
            if (y < fy - 4) return y < fy - 5 ? (x % 9 == 4 ? Tone.U : Tone.None) : Tone.U2;
            if (y < fy) return y == fy - 4 ? Tone.F0 : y == fy - 1 ? Tone.Z : Tone.U2;
            // Tiles that get smaller towards the wall.
            var v = y - fy;
            var row = FirstIndex<int>([2, 5, 10, 18, 40], (q, _) => v < q * K);
            var top = ((ReadOnlySpan<int>)[0, 2, 5, 10, 18])[row] * K;
            var z = 0.66 + (v / K) * 0.05;
            var X = (x - w * 0.52) / z / 19 + 40;
            return ModFast(Floor(X) + row, 2) != 0 ? (v - top < 1 ? Tone.U3 : Tone.X) : v - top < 1 ? Tone.X : Tone.Z;
        });
        // Sun falls in, over the wall and the floor.
        Tone Sun(int x, int y)
        {
            var t = T[y * w + x];
            var wall = y < fy;
            var g = 0;
            var s = wall ? ModFast(x + y * 0.8 - g - 4, 54) : x + (y - fy) * 1.1 - g - (w - 62);
            var edge = wall ? Math.Min(Math.Min(s - 6, 38 - s), Math.Abs(s - 22) - 1.2) : Math.Min(Math.Min(Math.Min(s, 54 - s), Math.Abs(s - 27) - 1), y - fy - 1);
            var lit = edge > 0 && (edge > 2.2 || Grain(x, y) < edge / 2.2);
            return !lit ? t : wall ? (t == Tone.None ? Tone.F0 : t == Tone.U ? Tone.F1 : t == Tone.U2 ? Tone.U : Tone.E0) : t == Tone.Z ? Tone.U3 : t == Tone.X ? Tone.U2 : Tone.F0;
        }
        Lay(p, Plate(p, "catnap lit", w, h, p =>
        {
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++) p.Put(x, y, Sun(x, y));
            {
                var x = 27;
                var y = h - 9 * K;
                Oval(p, x + 1, y + 6, 20, 2.6, Tone.Z);
                Form(p, x, y, 20, 0, (u, v, X, Y) =>
                {
                    var a = u / 18.5;
                    var b = v / 7;
                    if (Math.Pow(Math.Abs(a), 2.4) + Math.Pow(Math.Abs(b), 2.1) * (1 + 0.2 * a * a) > 1) return Tone.None;
                    var d = Dist(u * 0.9, (v + 2) * 2.2);
                    var g = Math.Atan2((v + 2) * 2.2, u * 0.9);
                    if (d < 1.6) return Tone.D8;
                    if (Math.Abs(v - 1.6 - 1.2 * (1 - a * a)) < 0.55) return Tone.D8;
                    return Shade(0.66 - a * 0.2 - b * 0.34 - (d < 11 && Math.Abs(Math.Sin(g * 3)) < 0.22 ? 0.2 : 0) + (v > 2.5 ? -0.05 : 0.06), [Tone.D8, Tone.D8, Tone.E8, Tone.E8, Tone.L8, Tone.E1], X, Y);
                });
            }
            {
                var x = 60;
                var y = h - 7 * K;
                Oval(p, x + 1, y + 4, 9, 2, Tone.Z);
                foreach (var (u, v, a) in (ReadOnlySpan<(int, int, double)>)[(-3, -2, -0.5), (2, -3, -1), (4, -1, 0.1)])
                {
                    Form(p, x + u, y + v - 1, 5, a, (s, t, _, _) =>
                    {
                        var q = Square(s / 3.6) + Square(t / 1.7);
                        return q < 1 ? (t < 0 ? Tone.E2 : Tone.E3) : s > 3 && s < 5 && Math.Abs(t) < s - 2.4 ? Tone.E3 : Tone.None;
                    });
                }
                for (var v = 0; v < 5; v++)
                {
                    var W = 7.4 - v * 0.6;
                    for (var u = -W; u <= W; u++) p.Put(x + u, y + v, v < 1 ? Tone.E0 : u < -W * 0.4 ? Tone.E1 : u > W * 0.45 ? Tone.E3 : Tone.E2);
                }
                p.Box(x - 2, y + 2, 1, 1, Tone.E8);
                p.Box(x, y + 2, 1, 1, Tone.E8);
                p.Box(x - 1, y + 3, 1, 1, Tone.E8);
            }
        }), w, h);
        // The window, a cloud outside, and a plant on the sill.
        {
            var W = 17;
            for (var y = wy; y <= wb; y++)
            {
                for (var x = wx - W; x <= wx + W; x++)
                {
                    var u = x - wx;
                    var a = Math.Abs(u);
                    var arc = y < wy + 9 ? 17 - Math.Pow((wy + 9 - y) / 9.0, 2) * 9 : 17;
                    if (a > arc || x >= w) continue;
                    var fr = a > arc - 2.2 || y < wy + 2 || a < 1 || Math.Abs(y - (wy + 13 * K)) < 1 || y > wb - 2;
                    if (fr) p.Put(x, y, u > arc - 1.2 || (a < 1 && u > -0.5) ? Tone.E2 : a > arc - 1.1 || a < 1 ? Tone.E0 : Tone.E1);
                    else
                    {
                        var c = NoiseWrapped((x + n * 0.09) / 9, y / 4.5 + 2) + (y - wy) / 60.0;
                        p.Put(x, y, c > 0.72 + Grain(x, y) * 0.08 ? Tone.E0 : c > 0.6 ? Tone.F0 : y > wb - 9 * K + 2 * Math.Sin(x / 4.0) ? Tone.U3 : Tone.U);
                    }
                }
            }
            var q = ModFast(n + 40, 260);
            if (q < 90)
            {
                var X = w - q * 0.45;
                var Y = wy + 12 + 5 * Math.Sin(q / 9);
                if (X > wx + 2 && X < wx + 15)
                {
                    p.Box(X, Y, 2, n % 4 < 2 ? 2 : 1, Tone.E8);
                    p.Put(X - 1, Y - (n % 4 < 2 ? 1 : 0), Tone.E8);
                }
            }
            p.Box(wx - W - 2, wb + 1, W * 2 + 5, 2, Tone.E0);
            p.Box(wx - W - 2, wb + 3, W * 2 + 5, 1, Tone.E3);
            var px = wx + 9;
            var sw = 0.12 * Math.Sin(n / 13.0);
            ReadOnlySpan<(double, int)> list = [(-2.5, 9), (-2, 11), (-1.57, 12), (-1.1, 11), (-0.6, 9), (-2.9, 7), (-0.2, 7)];
            for (var i = 0; i < list.Length; i++)
            {
                var (a, l) = list[i];
                LeafAt(p, px, wb - 5, l * Math.Max(0.8, K), a + sw * (i % 2 != 0 ? 1 : 0.6), i % 2 != 0 ? [Tone.Z, Tone.X, Tone.U2] : [Tone.E7, Tone.Z, Tone.X]);
            }
            for (var v = 0; v < 6; v++)
            {
                var P = 3.6 - v * 0.3;
                p.Box(px - P, wb - 5 + v, P * 2 + 1, 1, v < 1 ? Tone.L4 : Tone.E4);
                p.Box(px + P * 0.4, wb - 5 + v, P * 0.6 + 1, 1, Tone.E5);
            }
        }
        // The cat lies on its side and shows us its back. It never turns: only its body rises and sinks, and the tail stirs.
        var low = h - 5;
        const double r = 8.6;
        const double bl = 11;
        var br = 9.8 + 0.5 * Math.Sin(n / 10.0);
        var hx = w - 42;
        var hy = low - r;
        var by = low - br;
        Tone[] FUR = [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E0, Tone.E0, Tone.E0];
        Tone[] GOLD = [Tone.D5, Tone.E5, Tone.E4, Tone.E4, Tone.L4];
        Tone[] GREY = [Tone.E7, Tone.E7, Tone.E6, Tone.E6, Tone.L6];
        Oval(p, hx + 12, low + 1, 21, 2.6, Tone.Z);
        // On its own first, so that its lower and right edge can get a soft shade.
        const int GW = 60;
        const int GH = 34;
        var ox = hx - 18;
        var oy = low - 30;
        var own = Once(p, "fat cat", () => new Tone[GW * GH]);
        Array.Clear(own);
        void At(double x, double y, Tone t)
        {
            var (X, Y) = (Round(x), Round(y));
            if (Y <= low && X >= ox && X < ox + GW && Y > oy) own[(Y - oy) * GW + X - ox] = t;
        }
        var sway = Math.Sin(n / 9.0) * 0.9;
        for (double k = 0; k < 9; k += 0.7)
        {
            var (x, y) = (hx + 13 + bl - 1.5 + k * 0.95, low - 4 - Math.Sin(sway) * k * 0.5 - Math.Sin(k / 3 + n / 9.0) * 0.8);
            for (var v = -2; v <= 2; v++)
            {
                for (var u = -2; u <= 2; u++)
                    if (u * u + v * v <= 3.61) At(x + u, y + v, k > 6.5 ? (v > 0 ? Tone.E7 : Tone.E6) : v > 0 ? Tone.E5 : v < 0 ? Tone.L4 : Tone.E4);
            }
        }
        foreach (var m in (ReadOnlySpan<int>)[-1, 1])
        {
            for (double k = 0; k <= 6.4; k += 0.5)
            {
                var half = (6.4 - k) * 0.52;
                for (var v = -half; v <= half; v += 0.5) At(hx - 5.5 - k, hy - (4.6 + k * 0.35) * m + v, m < 0 ? (v > half * 0.5 ? Tone.E5 : Tone.E4) : v > half * 0.5 ? Tone.E7 : Tone.E6);
            }
        }
        for (var y = -10; y <= 10; y++)
        {
            for (var x = -9; x <= 25; x++)
            {
                var Y = y + hy - by;
                var hz = r * r - x * x - y * y;
                var bz = 1 - Square((x - 13) / bl) - Square(Y / br);
                if (hz <= 0 && bz <= 0) continue;
                var zh = hz > 0 ? Math.Sqrt(hz) : -1;
                var zb = bz > 0 ? Math.Sqrt(bz) * br : -1;
                var (X, YY) = (Round(hx + x), Round(hy + y));
                // The light comes from above and a little from the left. Head and body each cast a soft shade where they meet.
                if (zh >= zb)
                {
                    var l = 0.53 - x / r * 0.16 - y / r * 0.46 + zh / r * 0.24;
                    var spot = Dist(x + 7.5, Math.Abs(y) - 5) < 5.4;
                    At(X, YY, Shade(l, spot ? (y > 0 ? GOLD : GREY) : FUR, X, YY, spot ? 0.7 : 0.6));
                }
                else
                {
                    var l = 0.53 - (x - 13) / bl * 0.20 - Y / br * 0.46 + zb / br * 0.24 - (x < 10 ? (10 - x) * 0.05 : 0);
                    var t = Dist(x - 9, Y - 3.5) < 5 ? GOLD : Dist(x - 17, Y + 2.5) < 4.4 ? GREY : FUR;
                    At(X, YY, Shade(l, t, X, YY, t == FUR ? 0.6 : 0.7));
                }
            }
        }
        for (var y = 1; y < 32; y++)
        {
            for (var x = 0; x < GW; x++)
            {
                var t = own[y * GW + x];
                if (t == Tone.None) continue;
                var under = own[(y + 1) * GW + x] == Tone.None || (x < GW - 1 && own[y * GW + x + 1] == Tone.None);
                p.Put(ox + x, oy + y, !under ? t : t is Tone.E0 or Tone.E1 ? Tone.E2 : t == Tone.E2 ? Tone.E3 : t);
            }
        }
        for (var i = 0; i < 3; i++)
        {
            var l = ModFast(n * 0.28 + i * 11, 33);
            p.Art(l < 12 ? "zed" : "zbig", hx - (h < 60 ? 10 : 5) + 2 * Math.Sin(l / 5) - l * 0.1, hy - r - 7 - l * 0.8, l > 27 ? Tone.E3 : Tone.E7);
        }
        for (var i = 0; i < 20; i++)
        {
            var x = ModFast(Bits(i, 1) * w + n * 0.12 + 4 * Math.Sin(n / 30.0 + i), w);
            var y = ModFast(Bits(i, 2) * h + n * 0.05, h - 16);
            if (ModFast(x + y * 0.8, 46) > 9 && ModFast(x + y * 0.8, 46) < 33 && Math.Sin(n / 9.0 + i * 2) > -0.3) p.Put(x, y, Tone.E0);
        }
    }

    // Gridania: a town in the woods. A house around a giant tree, a mill on the stream, and lanterns between the trunks.
    internal static void Foresttown(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.78 : 1;
        var X = w - 23;
        var water = h - Round(8 * K);
        // Morning light through the mist, and trunks that get fainter the further they are away.
        var T = Still<Tone>(p, "woods", w, h, (x, y) =>
        {
            var glow = 1.05 - Dist((x - 82) / 74.0, (y - h * 0.34) / (h * 0.8));
            var t = Ramp(Clamp(glow), [Tone.E5, Tone.None, Tone.E4, Tone.E3, Tone.E2, Tone.E1], x, y, 1);
            foreach (var (at, wide, far) in (ReadOnlySpan<(double, double, int)>)[(12, 3, 1), (29, 2.4, 1), (71, 2.6, 1), (91, 3, 1), (50, 5.5, 0), (3, 6, 0)])
            {
                var foot = Clamp((y - water + 22) / 22.0);
                var u = (x - at - 1.2 * Math.Sin(y / 17.0 + at)) / (wide * (1 + foot * foot * (far != 0 ? 0.3 : 0.7)));
                if (Math.Abs(u) > 1) continue;
                t = far != 0 ? (glow > 0.62 ? Tone.E2 : glow > 0.36 ? Tone.E3 : Tone.E4)
                    : Ramp(Clamp(0.3 + u * 0.4 + (Noise(x / 1.6 + at, y / 8.0) - 0.5) * 0.5 + glow * 0.2), [Tone.D8, Tone.E8, Tone.E8, Tone.E7], x, y, 0.8);
            }
            return t;
        });
        Pixels(p, w, h, (x, y) =>
        {
            var t = T[y * w + x];
            // Shafts of light move slowly between the trunks.
            var ray = Math.Sin((x + y * 0.6) / 8.0 + 0.8 * Math.Sin(n / 60.0)) + 0.5 * Math.Sin((x + y * 0.6) / 17.0 + n / 45.0) - Math.Abs(x + y * 0.6 - 102) / 34;
            return ray > 0.25 + Grain(x, y) * 0.8 ? t switch { Tone.None or Tone.E5 => Tone.E4, Tone.E4 => Tone.E3, Tone.E3 => Tone.E2, Tone.E2 => Tone.E1, _ => t } : t;
        });
        void Lantern(PopCanvas p, double x, double y, double r, int i)
        {
            var light = 0.5 + 0.5 * Math.Sin(n / 7.0 + i * 2.3);
            Halo(p, x, y, (6 + light) * r, [Tone.D9, Tone.E9]);
            p.Box(x - 1, y - 2 * r, 3, 4 * r, Tone.E9);
            p.Box(x, y - r, 1, 2 * r, Tone.E0);
            p.Box(x - 2, y - 2 * r - 1, 5, 1, Tone.E8);
            p.Box(x - 1, y + 2 * r, 3, 1, Tone.E8);
        }
        // A hanging bridge from the old tree to the house, where there is room for it.
        if (!low)
        {
            var y0 = h - 47;
            for (var x = 54; x < X - 6; x++)
            {
                var t = (x - 54) / (X - 60.0);
                var sag = 7 * 4 * t * (1 - t) + 0.6 * Math.Sin(n / 14.0) * Math.Sin(t * Math.PI);
                var soft = Softly(p, x, y0 + sag, 2);
                p.Put(x, y0 + sag, x % 4 == 0 ? Tone.E8 : Tone.E7, soft);
                p.Put(x, y0 + sag + 1, Tone.E8, soft);
                p.Put(x, y0 - 6 + sag * 0.8, Tone.E7, soft);
                if (x % 7 == 3) for (var v = y0 - 5 + sag * 0.8; v < y0 + sag; v++) p.Put(x, v, Tone.E7, soft);
            }
            Lantern(p, 88, y0 + 11 + 0.5 * Math.Sin(n / 14.0), 1, 4);
        }
        // Shingles in rows. Each roof is wide at its edge and leans on the trunk.
        void Roof(PopCanvas p, double cx, double y0, double y1, double r0, double r1)
        {
            for (var y = Round(y0); y <= y1; y++)
            {
                var t = (y - y0) / (y1 - y0);
                var half = r0 + (r1 - r0) * Math.Pow(t, 1.35);
                var row = Mod(y - Round(y0), 3);
                for (var x = Round(cx - half); x <= cx + half; x++)
                {
                    var u = (x - cx) / half;
                    var light = 0.62 - u * 0.44 + (row < 1 ? 0.16 : row > 1 ? -0.14 : 0) - (Mod(x + Floor((y - y0) / 3) * 3, 5) < 1 ? 0.16 : 0);
                    // Moss grows on it.
                    var moss = Noise(x / 4.0 + cx, y / 2.6) > 0.63;
                    p.Put(x, y, y >= y1 - 0.5 ? Tone.D8 : Ramp(Clamp(light), moss ? [Tone.E5, Tone.E4, Tone.E3, Tone.E2] : [Tone.D8, Tone.E8, Tone.E7, Tone.E6, Tone.L6], x, y, 0.7));
                }
            }
        }
        void Window(PopCanvas p, double x, double y, int tall)
        {
            p.Box(x - 2, y - 1, 5, tall + 2, Tone.E8);
            p.Box(x - 1, y, 3, tall, Tone.E9);
            p.Put(x, y - 2, Tone.E8);
            p.Box(x - 1, y, 2, 1, Tone.E0);
            p.Box(x, y + 1, 1, tall - 1, Tone.D9);
        }
        Frozen("house", p, w, h, p =>
        {
            // The bank of the stream.
            for (var x = 0; x < w; x++)
            {
                var y0 = water - (3 + 2.5 * Math.Sin(x / 12.0 + 1) + 5 * Clamp((x - 74) / 26.0)) * K;
                for (var y = Round(y0); y < h; y++) p.Put(x, y, Ramp(Clamp(1 - (y - y0) / 8 - Math.Abs(x - 84) / 130.0), [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1], x, y, 1));
            }
            // The giant tree. Its trunk goes up through the roofs.
            for (var y = 0; y < water; y++)
            {
                var foot = Clamp((y - water + 14) / 14.0);
                for (var x = X - 22; x < w; x++)
                {
                    var u = (x - X - 1.5 * Math.Sin(y / 21.0)) / (9.5 * K + 7 * foot * foot);
                    if (Math.Abs(u) <= 1) p.Put(x, y, Ramp(Clamp(0.56 - u * 0.42 + (Noise((x + y * 0.15) / 1.7, y / 9.0) - 0.5) * 0.6), [Tone.D8, Tone.E8, Tone.E8, Tone.E7, Tone.E6], x, y, 0.8));
                }
            }
            var foot2 = water - 5 * K;
            // Round walls of plaster and beams, with a door.
            for (var x = Round(X - 19 * K); x <= X + 19 * K; x++)
            {
                var u = (x - X) / 19.0 / K;
                for (var y = Round(foot2 - 15 * K); y < foot2 + 2 * Math.Sqrt(1 - u * u); y++)
                    p.Put(x, y, Mod(Math.Asin(u) * 4.2 + 0.1, 1) < 0.13 || y < foot2 - 13 * K ? Tone.E8 : y > foot2 - 3 ? (x % 3 != 0 ? Tone.E7 : Tone.E8) : Ramp(Clamp(0.68 - u * 0.5), [Tone.E7, Tone.E6, Tone.L6, Tone.E0], x, y, 0.8));
            }
            p.Box(X - 2, foot2 - 9 * K, 6, 10 * K + 1, Tone.E8);
            p.Box(X - 1, foot2 - 8 * K, 4, 9 * K + 1, Tone.E7);
            p.Put(X + 1, foot2 - 4 * K, Tone.E9);
            Window(p, X - 11 * K, foot2 - 9 * K, 4);
            Window(p, X + 12 * K, foot2 - 9 * K, 4);
            Roof(p, X, foot2 - 30 * K, foot2 - 12 * K, 8 * K, 25 * K);
            // A second one, higher up in the tree.
            if (h > 84)
            {
                for (var x = X - 14; x <= X + 14; x++)
                    for (var y = h - 56; y < h - 46; y++) p.Put(x, y, y > h - 48 ? Tone.E8 : Mod(x - X, 9) < 1 ? Tone.E8 : Ramp(Clamp(0.7 - (x - X) / 30.0), [Tone.E7, Tone.E6, Tone.L6, Tone.E0], x, y, 0.8));
                Window(p, X - 7, h - 53, 3);
                Window(p, X + 6, h - 53, 3);
                Roof(p, X, h - 74, h - 55, 7, 20);
            }
            // The mill's foundation.
            p.Box(X - 25 * K, water - 13 * K, 7 * K, 14 * K, Tone.E8);
        });
        // The stream flows to the left.
        for (var y = water; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var wave = Noise((x + n * 0.7) / 6.0, y * 1.3 + 9) + 0.25 * Math.Sin((x + n * 0.7) / 3.0 + y * 2);
                p.Put(x, y, y == water ? Tone.E5 : wave > 0.9 ? Tone.Y : wave > 0.66 ? Tone.X : wave < 0.24 ? Tone.E4 : Tone.U3);
            }
        }
        // The water wheel turns with it, and drips.
        {
            var (mx, my, r) = (X - 30 * K, water - 9 * K, 12.5 * K);
            var turn = -n / 14.0;
            Form(p, mx, my, r + 1, 0, (u, v, x, y) =>
            {
                var d = Dist(u, v);
                if (d > r) return Tone.None;
                var spoke = Mod((Math.Atan2(v, u) - turn) / Math.PI * 4, 1);
                spoke = Math.Min(spoke, 1 - spoke) * Math.PI / 4 * d;
                var lit = u + v < 0;
                if (d > r - 2.6) return spoke < 1 ? Tone.E8 : d > r - 1.2 ? (lit ? Tone.L6 : Tone.E7) : lit ? Tone.E6 : Tone.E7;
                if (d > r * 0.5 && d < r * 0.5 + 1.2) return lit ? Tone.E6 : Tone.E7;
                return d < 2 ? Tone.L6 : spoke < 0.75 ? (lit ? Tone.E6 : Tone.E7) : Tone.D8;
            });
            for (var i = 0; i < 9; i++)
            {
                var q = Mod(n * 0.9 + i * 5, 14 * K);
                p.Put(mx + r - 1 - Bits(i, 2) * 5 - q * 0.1, my + r * 0.3 + q, i % 3 != 0 ? Tone.X : Tone.Y);
            }
            for (var u = -11; u < 12; u++) if (Mod(u * 3 + n, 7) < 4) p.Put(mx + u, water + 1, Tone.Y);
        }
        // Leaves hang in from above, and lanterns in them.
        double Sway(int i) => 0.8 * Math.Sin(n / 16.0 + i * 1.7);
        void Leaves(ReadOnlySpan<(int, int, double)> list, Tone[] tones) => Puffs(p, Map<(int, int, double), (double, double, double)>(list, (q, i) => (q.Item1 + Sway(i), q.Item2 * K, q.Item3 * K)), tones, -0.5, -0.7);
        Leaves([(w - 2, 10, 9), (w - 14, 2, 10), (w - 30, -4, 9), (w - 46, -6, 8), (4, 4, 9), (18, -4, 9), (34, -6, 7)], [Tone.E5, Tone.E5, Tone.E4, Tone.E3, Tone.E2]);
        for (var i = 0; i < 54; i++)
        {
            var right = i % 5 < 3;
            var u = Bits(i, 1) * (right ? 52 : 40);
            var x = (right ? w - u : u) + Sway(i % 7);
            var y = Bits(i, 2) * (right ? 17 - u * 0.25 : 13 - u * 0.24) * K;
            p.Box(x, y, 2, 1, i % 3 == 0 ? Tone.E1 : i % 3 == 1 ? Tone.E2 : Tone.E3);
            p.Put(x + 1, y + 1, i % 3 == 0 ? Tone.E2 : Tone.E4);
        }
        Lantern(p, w - 5, (low ? 18 : 30) + Sway(3), K, 0);
        Lantern(p, X - 20 * K, water - 17 * K, K, 1);
        // Leaves sail down, and small lights fly over the stream.
        for (var i = 0; i < 9; i++)
        {
            var q = Mod(n * 0.55 + i * 19, h + 20);
            var (x, y) = (w - 4 - Bits(i, 5) * 100 - q * 0.35 + 5 * Math.Sin(q / 9 + i), q - 8);
            if (y > water) continue;
            var soft = Softly(p, x, y, 2);
            p.Put(x, y, Tone.E1, soft);
            p.Put(x + 1, y + (Mod(q, 14) < 7 ? 0 : 1), Tone.E2, soft);
        }
        for (var i = 0; i < 8; i++)
        {
            if (Math.Sin(n / 9.0 + i * 2.1) < -0.1) continue;
            var (x, y) = (10 + i * 15 + 5 * Math.Sin(n / 29.0 + i * 2), water - 4 - Bits(i, 7) * 24 * K + 3 * Math.Sin(n / 21.0 + i));
            p.Put(x, y, Tone.E0, Softly(p, x, y, 1));
        }
    }

    // Quicksand: a city in the desert at noon, seen from the shade of a gate: domes, towers and awnings, and sand in the wind.
    internal static void Deserttown(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.78 : Math.Min(1.25, 1 + (h - 73) * 0.005);
        var X = w - 41;
        var sun = (X: (double)w - 22, Y: h - 50 * K);
        Pixels(p, w, h, (x, y) =>
        {
            var glow = 1.02 - Dist((x - sun.X) / 92.0, (y - sun.Y) / 70);
            return Ramp(Clamp(glow + 0.04 * Sine(x / 11.0 + y / 6.0 + n / 30.0)), [Tone.F3, Tone.E2, Tone.None, Tone.None, Tone.E1, Tone.E0], x, y, 1);
        });
        p.Disc(sun.X, sun.Y, 11 * K, Tone.S);
        // A dome like an onion with ribs, and a gold point.
        void Dome(PopCanvas p, double cx, double foot, double r, Tone[] tones, int ribs)
        {
            var tall = r * 1.35;
            for (var v = 0.0; v <= tall; v++)
            {
                var t = v / tall;
                var half = r * (t < 0.3 ? 0.86 + 0.14 * Math.Sin(t / 0.3 * Math.PI / 2) : Math.Pow(Math.Cos((t - 0.3) / 0.7 * Math.PI / 2), 0.85));
                for (var x = Round(cx - half); x <= cx + half; x++)
                {
                    var u = half < 1 ? 0 : Clamp((x - cx) / half, -1);
                    var rib = Mod(Math.Asin(u) / Math.PI * ribs + 0.5, 1);
                    p.Put(x, foot - v, Ramp(Clamp(0.44 + u * 0.36 + t * 0.12 - (ribs > 0 && rib < 0.2 ? 0.26 : 0)), tones, x, Round(foot - v), 0.7));
                }
            }
            for (var v = 0; v < Math.Max(3, r * 0.4); v++) p.Put(cx, foot - tall - v, Tone.E1);
            if (r > 6) p.Disc(cx, foot - tall - 1.5, 1.2, Tone.E1);
        }
        // A wall of sandstone, lit from the right, with a cornice.
        void Wall(PopCanvas p, double x0, double x1, double top, Tone[] tones)
        {
            for (var x = Round(x0); x <= x1; x++)
            {
                var u = (x - x0) / Math.Max(1, x1 - x0);
                for (var y = Round(top); y < h; y++)
                    p.Put(x, y, y < top + 1 ? tones[^1] : y < top + 2.5 ? tones[0] : Ramp(Clamp(0.14 + u * 0.72 - (y - top) / 110 - (Mod(y - Round(top), 5) == 4 && Hash(x >> 2, y) > 0.55 ? 0.2 : 0)), tones, x, y, 0.8));
            }
        }
        void Arch(PopCanvas p, double cx, double foot, double half, double tall, Tone dark, Tone light)
        {
            for (var x = Round(cx - half); x <= cx + half; x++)
            {
                var u = (x - cx) / (half + 0.4);
                var top = foot - tall + half * 1.3 * (1 - Math.Sqrt(Math.Max(0, 1 - u * u)));
                for (var y = Round(top); y < foot; y++) p.Put(x, y, y - top < 1 ? light : dark);
            }
        }
        Tone[] far = [Tone.F4, Tone.F3, Tone.F3, Tone.E2], stone = [Tone.E4, Tone.E3, Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        Tone[] gold = [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        Frozen("city", p, w, h, p =>
        {
            // Dunes and the far part of the city, pale in the dust.
            for (var x = 0; x < w; x++)
            {
                var y0 = h - (25 + 5 * Math.Sin(x / 24.0 + 0.6) + 3 * Math.Sin(x / 11.0)) * K;
                for (var y = Round(y0); y < h; y++) p.Put(x, y, Ramp(Clamp(0.8 - (y - y0) / 26), [Tone.F3, Tone.F3, Tone.E2, Tone.E1], x, y, 1));
            }
            foreach (var (x, tall, r) in (ReadOnlySpan<(double, double, double)>)[(14, 22, 4), (25, 27, 3), (37, 23, 5.5), (50, 31, 3.4), (60, 25, 4.4)])
            {
                Wall(p, x - r - 1, x + r + 1, h - tall * K, far);
                Dome(p, x, h - tall * K, r, [Tone.F4, Tone.F3, Tone.F3, Tone.E2], 0);
            }
            // The palace: a high hall between two towers.
            Wall(p, X - 19 * K, X + 25 * K, h - 27 * K, stone);
            for (var u = -14.0; u < 16; u += 5.5) Wall(p, X + u * K, X + (u + 2.6) * K, h - 38 * K, stone);
            Wall(p, X - 14 * K, X + 16 * K, h - 35 * K, stone);
            foreach (var (x, tall, r) in (ReadOnlySpan<(double, double, double)>)[(X - 19 * K, 41, 4), (X + 26 * K, 47, 4.6)])
            {
                Wall(p, x - r + 1, x + r - 1, h - tall * K, stone);
                Wall(p, x - r - 0.4, x + r + 0.4, h - (tall - 5) * K, [Tone.E4, Tone.E3, Tone.E1]);
                Wall(p, x - r + 1, x + r - 1, h - (tall - 8) * K, stone);
                Dome(p, x, h - tall * K, r * K, gold, 0);
                p.Box(x, h - (tall - 2) * K, 1, 2, Tone.E5);
                p.Box(x, h - (tall - 13) * K, 1, 3, Tone.E5);
            }
            Arch(p, X + 1, h - 8 * K, 5.4 * K, 17 * K, Tone.E5, Tone.E1);
            foreach (var u in (ReadOnlySpan<double>)[-10, 12, 18.5]) Arch(p, X + u * K, h - 13 * K, 2 * K, 9 * K, Tone.E5, Tone.E1);
            // Houses with flat roofs in front.
            Wall(p, 30, 52, h - 15 * K, stone);
            Wall(p, 46, 66, h - 11 * K, stone);
            Wall(p, 8, 33, h - 11 * K, stone);
            foreach (var (x, y) in (ReadOnlySpan<(int, int)>)[(36, 10), (42, 10), (16, 6), (25, 6), (58, 6)]) Arch(p, x, h - (y - 5) * K, 1.4, 5 * K, Tone.E5, Tone.E3);
            // Palms.
            foreach (var (x, tall) in (ReadOnlySpan<(double, double)>)[(70, 24), (6, 21)])
            {
                for (var v = 0.0; v < tall * K; v++) p.Box(x + 1.6 * Math.Sin(v / 12), h - v, v % 3 < 1 ? 3 : 2, 1, v % 3 < 1 ? Tone.E4 : Tone.E5);
            }
        });
        foreach (var (x, tall, i) in (ReadOnlySpan<(double, double, int)>)[(70, 24, 0), (6, 21, 1)])
        {
            var (cx, cy) = (x + 1 + 1.6 * Math.Sin(tall * K / 12), h - tall * K);
            for (var k = 0; k < 7; k++)
            {
                var g = -Math.PI * (0.02 + k / 6.0 * 0.96) + 0.07 * Math.Sin(n / 12.0 + k + i);
                for (var q = 0.0; q < 10 * K; q++)
                {
                    var (u, v) = (cx + Math.Cos(g) * q, cy + Math.Sin(g) * q * 0.8 + q * q * 0.075 / K);
                    p.Put(u, v, k > 3 ? Tone.D7 : Tone.E7);
                    p.Put(u, v + 1, q % 2 < 1 ? Tone.D7 : Tone.E5);
                }
            }
        }
        // Flags on the towers, always in the wind.
        foreach (var (x, tall) in (ReadOnlySpan<(double, double)>)[(X - 19 * K, 50), (X + 26 * K, 57)])
        {
            for (var u = 1; u < 8 * K; u++)
            {
                var y = h - tall * K + 0.9 * Math.Sin(u / 1.8 - n / 2.6) * u / 5;
                for (var v = 0; v < (4 - u * 0.4) * K; v++) p.Put(x - u, y + v, Mod(u - n / 2.0, 6) < 3 ? Tone.E9 : Tone.D9);
            }
        }
        // The market: striped awnings that billow, over the street.
        ReadOnlySpan<(double, double, int)> awnings = [(74, 19, 0), (w - 42, 20, 1), (w - 19, 17, 2)];
        foreach (var (x0, wide, i) in awnings)
        {
            for (var x = 0.0; x < wide; x++)
            {
                var red = Mod(x, 6) < 3;
                var y0 = h - 9.5 * K + 0.5 * Math.Sin(x / 4 - n / 9.0 + i);
                for (var v = 0.0; v < 5 * K; v++)
                    p.Put(x0 + x - (wide / 2 - x) * v * 0.03, y0 + v, v < 1 ? (red ? Tone.L9 : Tone.S) : v > 5 * K - 1.6 ? (red ? Tone.D9 : Tone.E1) : red ? (i == 1 ? Tone.E7 : Tone.E9) : Tone.E0);
                for (var v = 5 * K; v < 11 * K; v++) p.Put(x0 + x, y0 + v, x < 1 || x >= wide - 1 ? Tone.E3 : v > 7.5 * K && Hash(Floor(x / 3), i + 4) > 0.3 ? (Hash(Floor(x / 3), i) > 0.6 ? Tone.E2 : Hash(Floor(x / 3), i) > 0.3 ? Tone.E9 : Tone.E8) : Tone.E5);
            }
        }
        // Sand in the wind.
        for (var i = 0; i < 26; i++)
        {
            var q = Mod(n * (0.9 + Bits(i, 3)) + i * 23, w + 40);
            var (x, y) = (w + 10 - q, h - Bits(i, 2) * h * 0.55 + 3 * Math.Sin(q / 13 + i));
            for (var k = 0; k < 2 + i % 3; k++) p.Put(x + k, y, i % 3 != 0 ? Tone.E1 : Tone.S, Softly(p, x, y, 2));
        }
        // The gate: a dark arch around it, its edge in the sun, with a lamp and a red cloth.
        Frozen("gate", p, w, h, p => Pixels(p, w, h, (x, y) =>
        {
            var u = Math.Abs(x - 69.5) / 66.5;
            var top = (low ? 9 : 17) * K * Math.Pow(u, 5);
            if (u < 1 && y > top) return Tone.None;
            var edge = u >= 1 ? (u - 1) * 66.5 : top - y;
            return edge < 1 ? (x < 69 ? Tone.E2 : Tone.E4) : Ramp(Clamp(0.5 - edge / 16 + (Noise(x / 3.0, y / 3.0) - 0.5) * 0.4), [Tone.E6, Tone.E6, Tone.E5, Tone.E4], x, y, 1);
        }));
        for (var x = w - 30; x < w; x++)
        {
            var t = (x - w + 30) / 30.0;
            var long0 = (4 + 22 * t * t * t) * K + 1.2 * Math.Sin(n / 13.0 + x / 6.0) * t;
            for (var y = 0; y < long0; y++)
                p.Put(x, y, y > long0 - 1.6 ? Tone.E1 : Ramp(Clamp(0.5 + 0.42 * Math.Sin(x * 1.05 + y * 0.12 * (1 - t) + Math.Sin(n / 13.0)) - y / 70.0), [Tone.D9, Tone.D9, Tone.E9, Tone.L9], x, y, 0.8));
        }
        var gleam = Mod(n, 80);
        if (gleam < 16) Glint(p, X + 27 * K, h - 53 * K, 4 * Math.Sin(gleam / 16 * Math.PI), Tone.E1, Tone.S);
    }

    // Solution 9: a street in a city of the future. Neon on tall houses, a tower of light at its end, a train in the air, and a roof of plates over all of it.
    internal static void Skycity(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.78 : 1;
        // Everything runs towards this point.
        var (X, Y) = (w - 38, Round(h * (low ? 0.68 : 0.64)));
        // How fast the street gets wider.
        var slope = (h - Y) / 66.0;
        ReadOnlySpan<double> ends = [6, 11, 18, 28, 42, 60, 84, 200], tops = [2.6, 2.1, 1.9, 1.25, 1.5, 0.86, 1.12, 0.74];
        var (corners, heights) = (ends.ToArray(), tops.ToArray());
        var city = Still<Tone>(p, "city", w, h, (x, y) =>
        {
            var (side, away) = (x < X ? 0 : 1, Math.Abs(x - X) + 0.5);
            var glow = 1 - Dist((x - X) / 88.0, (y - Y) / (h * 0.95));
            var i = 0;
            while (away > corners[i]) i++;
            var up = (Y - y) / away;
            var tall = heights[side == 0 ? i : (i + 3) % 5] * (0.8 + h / 400.0);
            if (up < -slope) return Tone.K;
            if (up > tall)
            {
                // The plates of the roof.
                var row = Floor(y / 7.0);
                var (a, b) = (Mod(x + (row & 1) * 6, 12) - 6, Mod(y, 7) - 3.5);
                var line = Math.Abs(Math.Abs(a) - 5.6) < 0.6 && Math.Abs(b) < 2.4 || Math.Abs(b) >= 2.4 && Math.Abs(Math.Abs(b) - 2.4 - (5.6 - Math.Abs(a)) * 0.2) < 0.5;
                return line && glow > 0.34 ? (glow > 0.66 ? Tone.E3 : Tone.E4) : Ramp(Clamp(glow * 0.9), [Tone.None, Tone.None, Tone.E5, Tone.E4, Tone.E3], x, y, 1);
            }
            // The edge of its roof, and a light along the street over the shops.
            if (up > tall - 1.4 / away) return i % 2 == side ? (glow > 0.45 ? Tone.E7 : Tone.E8) : glow > 0.45 ? Tone.E1 : Tone.E2;
            if (Math.Abs(up - 0.13) < 0.8 / away) return glow > 0.5 ? Tone.E1 : Tone.E2;
            var start = i == 0 ? 0 : corners[i - 1];
            if (away - start < 1) return glow > 0.4 ? Tone.E3 : Tone.E4;
            // Shops at the bottom, and rows of windows that get smaller into the distance.
            var column = (away - start) / (corners[i] - start) * (3 + i % 3);
            if (up < 0.13)
            {
                var down = (0.13 - up) / (0.05 + slope);
                var shop = Hash(Floor(column / 2) + i * 7, side + 5);
                if (down > 0.94 || Mod(column / 2, 1) < 0.08 || shop < 0.2) return Tone.E5;
                // A lit board over each shop, and its window, brighter at the top.
                if (down < 0.17) return away > 66 ? Tone.E8 : shop > 0.6 ? Tone.E7 : shop > 0.4 ? Tone.E1 : Tone.E8;
                if (down < 0.22 || Mod(column * 1.5, 1) < 0.1) return Tone.E6;
                return Ramp(Clamp(1.3 - down * 1.1 - away / 260), shop > 0.6 ? [Tone.E5, Tone.E5, Tone.D8, Tone.E8, Tone.E7] : [Tone.E5, Tone.E5, Tone.E4, Tone.E3, Tone.E2], x, y, 1);
            }
            var level = up / 0.115;
            var kind = Hash(Floor(column) + i * 9, Floor(level) + side * 40);
            if (away > 9 && Mod(level, 1) is > 0.3 and < 0.78 && Mod(column, 1) is > 0.22 and < 0.86 && kind > 0.36)
                return kind > 0.93 ? (glow > 0.3 ? Tone.E7 : Tone.E8) : kind > 0.8 ? (glow > 0.3 ? Tone.E1 : Tone.E2) : kind > 0.62 ? Tone.E3 : Tone.E4;
            return Ramp(Clamp(glow * 1.05 - 0.12 - (i % 2) * 0.12), [Tone.E6, Tone.E6, Tone.E5, Tone.E5, Tone.E4, Tone.E3], x, y, 1);
        });
        Pixels(p, w, h, (x, y) =>
        {
            var t = city[y * w + x];
            if (t != Tone.K) return t;
            // The street is wet, and all lights run down in it.
            var (away, near) = (x - X, (double)(y - Y) / (h - Y));
            var lane = away / (near + 0.04) / 66;
            var streak = Noise(lane * 9 + 40, near * 2.2 + 3) + 0.22 * Math.Sin(y * 1.7 + n / 5.0 + lane * 9);
            if (Math.Abs(lane) > 0.93) return Tone.E2;
            return streak > 0.86 ? (lane < 0 ? Tone.E7 : Tone.E1) : streak > 0.7 ? (lane < 0 ? Tone.E8 : Tone.E2) : streak > 0.55 ? Tone.E4 : near < 0.3 ? Tone.E4 : Tone.E5;
        });
        Twinkle(p, n, w, h * 0.6, 14, [Tone.E1, Tone.E2, Tone.E3], 41, 50);
        // Cars without wheels come along the street, and go away on its other side.
        for (var i = 0; i < 6; i++)
        {
            var q = Mod(n / 70.0 + i / 6.0, 1);
            var toUs = i % 2 == 0;
            var near = Math.Pow(toUs ? q : 1 - q, 2.2);
            var (x, y, r) = (X + (toUs ? -0.42 : 0.42) * 66 * near, Y + 1 + near * (h - Y), 1 + near * 5);
            if (near < 0.01) continue;
            p.Box(x - r, y - r * 0.7, r * 2, Math.Max(1, r * 0.7), Tone.E9);
            p.Box(x - r * 0.7, y - r * 1.2, r * 1.4, Math.Max(1, r * 0.5), Tone.E4);
            p.Box(x - r, y - r * 0.2, Math.Max(1, r * 0.6), 1, toUs ? Tone.S : Tone.E7);
            p.Box(x + r * 0.5, y - r * 0.2, Math.Max(1, r * 0.6), 1, toUs ? Tone.S : Tone.E7);
            p.Box(x - r, y + r * 0.5, r * 2, 1, toUs ? Tone.E1 : Tone.E8);
        }
        // A ring around the tower. front: its near half.
        void Ring(double y, double r, int way, bool front, Tone bright, Tone dim)
        {
            for (var i = 0; i < r * 6.4; i++)
            {
                var g = i / (r * 6.4) * 2 * Math.PI;
                if (Math.Sin(g) > 0 != front) continue;
                var on = Mod(g / Math.PI * 6 - way * n / 16.0, 2) < 1.35;
                p.Put(X + r * Math.Cos(g), y + r * 0.24 * Math.Sin(g), on == front ? bright : dim);
                if (front && on) p.Put(X + r * Math.Cos(g), y + r * 0.24 * Math.Sin(g) + 1, dim);
            }
        }
        // The tower: silver, with a core of light that pulses upwards, and a round deck in every ring.
        Halo(p, X, Y - 2, 15 * K, [Tone.E3, Tone.E2, Tone.E1]);
        ReadOnlySpan<double> rings = h > 100 ? [0.16, 0.36, 0.56] : [0.2, 0.52];
        for (var i = 0; i < rings.Length; i++)
        {
            var (y, r) = (rings[i] * Y + Math.Sin(n / 17.0 + i * 2), (8 + i * 3.5) * K);
            Ring(y, r * 1.8, i % 2 != 0 ? -1 : 1, false, i % 2 != 0 ? Tone.E8 : Tone.E2, Tone.E4);
        }
        for (var y = Round(Y * 0.06); y < Y + 2; y++)
        {
            var half = (1.6 + 2.6 * Math.Pow((double)y / Y, 4)) * K;
            for (var x = Round(X - half); x <= X + half; x++)
                p.Put(x, y, x == X ? (Mod(y + n * 1.2, 26) < 8 ? Tone.S : Tone.E1) : Mod(y, 9) == 0 ? Tone.E4 : x < X ? (x < X - half * 0.6 ? Tone.E0 : Tone.E9) : x > X + half * 0.6 ? Tone.E3 : Tone.D9);
        }
        for (var i = 0; i < rings.Length; i++)
        {
            var (y, r) = (rings[i] * Y + Math.Sin(n / 17.0 + i * 2), (8 + i * 3.5) * K);
            var deck = r * 0.72;
            for (var v = 3; v > 0; v--) Oval(p, X, y + v, deck - v, deck * 0.22, Tone.E4);
            Oval(p, X, y, deck, deck * 0.26, Tone.E9);
            Oval(p, X - 0.5, y - 0.6, deck - 1.6, deck * 0.16, Tone.E0);
            for (var u = -deck + 2; u < deck - 1; u += 2.6) p.Put(X + u, y + 2, i % 2 != 0 ? Tone.E7 : Tone.E1);
            p.Box(X - 1, y - 4, 2, 4, Tone.E9);
            p.Box(X, y - 4, 1, 4, Tone.S);
            Ring(y, r * 1.8, i % 2 != 0 ? -1 : 1, true, i % 2 != 0 ? Tone.E7 : Tone.E1, i % 2 != 0 ? Tone.E8 : Tone.E2);
        }
        // A rail hangs across the street, and a train comes by with light behind it.
        double Rail(double x) => Y - (low ? 9 : 15) + 3 * Math.Sin(x / 44) - x * 0.03;
        for (var x = 0; x < w; x++)
        {
            p.Put(x, Rail(x) + 2, x % 9 < 7 ? Tone.E3 : Tone.E1);
            p.Put(x, Rail(x) + 3, Tone.E6);
        }
        var front = Mod(n * 1.1, 260) - 10;
        for (var k = 0; k < 74; k++)
        {
            var x = front - k;
            if (x < 0 || x >= w) continue;
            var y = Rail(x);
            if (k < 32)
            {
                if (k % 11 == 10) p.Put(x, y + 1, Tone.E4);
                else for (var v = -3; v < 2; v++) p.Put(x, y + v, v == -3 ? (k == 0 ? Tone.None : Tone.E0) : v is -2 or -1 ? (k < 2 ? Tone.E1 : k % 11 % 3 == 1 ? Tone.E9 : Tone.E1) : v == 0 ? Tone.E9 : Tone.E7);
            }
            else if (Grain(k, 1) > (k - 32) / 44.0) p.Put(x, y + k % 2, k < 48 ? Tone.E7 : Tone.E8);
        }
        // Signs on the houses, with patterns instead of letters.
        void Sign(double x, double y, int wide, int tall, Tone bright, Tone dim, int i)
        {
            var on = Mod(n + i * 31, 120) > 3;
            Halo(p, x + wide / 2.0, y + tall / 2.0, tall * 0.75, [Tone.E4]);
            for (var v = 0; v < tall; v++)
            {
                for (var u = 0; u < wide; u++)
                {
                    var edge = u == 0 || v == 0 || u == wide - 1 || v == tall - 1;
                    p.Put(x + u, y + v, edge ? (on ? bright : dim) : on && v % 4 != 1 && Hash(u * 3 + i, v / 4 * 5 + v % 4) > 0.42 ? (Mod(v - n / 3.0, tall * 2) < 3 ? Tone.S : bright) : Tone.E6);
                }
            }
        }
        Sign(X + 22, Y - 36 * K, 7, Round(21 * K), Tone.E7, Tone.E8, 0);
        Sign(X - 27, Y - 33 * K, 5, Round(14 * K), Tone.E1, Tone.E3, 1);
        if (!low) Sign(X - 53, Y - 44, 6, 20, Tone.E7, Tone.E8, 2);
        // Small lights fly up.
        for (var i = 0; i < 12; i++)
        {
            var q = Mod(n * (0.3 + 0.4 * Bits(i, 3)) + i * 13, h);
            p.Put(X - 44 + Bits(i, 1) * 80 + 2 * Math.Sin(q / 8 + i), h - q, i % 3 != 0 ? Tone.E1 : Tone.E7);
        }
    }
}
