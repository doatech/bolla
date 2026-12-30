using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopCozyDreamy
{
    // Blades of grass from a ground line gy. T: tip, middle, foot.
    private static void Grass(PopCanvas p, int n, int w, Func<double, double> gy, int from, int up, Tone[] T, int k, int seed, double wind = 0.16)
    {
        for (var i = 0; i < k; i++)
        {
            var x = (double)(i * w) / k + Bits(i, seed) * 3;
            var y = gy(x) + from;
            var l = up * (0.6 + 0.8 * Bits(i, seed + 1));
            var a = (Bits(i, seed + 2) - 0.45) * 1.1 + wind * Math.Sin(n / 9.0 + x / 12);
            for (var q = 0; q <= l; q++)
            {
                var t = q / l;
                p.Box(x + a * l * t * t, y - q, t < 0.4 ? 2 : 1, 1, T[t > 0.7 ? 0 : t > 0.35 ? 1 : 2]);
            }
        }
    }

    // A flower from above with k petals. T: shade, petal, light, heart.
    private static void Petals(PopCanvas p, double x, double y, double r, int a, int k, (Tone, Tone, Tone, Tone) q, Tone soft = Tone.None, int sq = 1)
    {
        var (dark, mid, lite, core) = q;
        Form(p, x, y, r + 1, a, (u, v, _, _) =>
        {
            v /= sq;
            var d = Dist(u, v);
            if (d > r) return Tone.None;
            var c = Math.Abs(Math.Cos(Math.Atan2(v, u) * k / 2));
            if (d > r * (0.55 + 0.45 * Math.Pow(c, 0.6))) return Tone.None;
            if (d < r * 0.28) return core;
            return c < 0.34 ? dark : u + v < -r * 0.1 && d > r * 0.45 ? lite : u + v > r * 0.7 ? dark : mid;
        }, soft);
    }

    // The shared leafAt, the same picture, but it passes over the empty corners faster.
    private static void Leaf(PopCanvas p, double x, double y, double l, double a, (Tone, Tone, Tone) q, Tone soft = Tone.None)
    {
        var (dark, mid, lite) = q;
        Form(p, x + Math.Cos(a) * l / 2, y + Math.Sin(a) * l / 2, l / 2 + 1, a, (u, v, _, _) =>
        {
            if (Math.Abs(v) > l * 0.24) return Tone.None;
            var q = Clamp(u / l + 0.5);
            var W = l * 0.42 * Math.Pow(q, 0.7) * Math.Pow(1 - q, 0.95) * 1.6;
            return Math.Abs(v) > W ? Tone.None : Math.Abs(v) < 0.5 ? dark : v < 0 ? lite : W - Math.Abs(v) < 1 ? dark : mid;
        }, soft);
    }

    // Cottagecore: washing dries in the wind in front of a thatched cottage with roses at the door.
    internal static void Cottagewash(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        var cx = w - 37;
        var by = h - 12;
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1 - Dist((x - cx + 10) / 92.0, (y - h * 0.62) / 50);
            return q > 0 ? Ramp(Clamp(q), [Tone.None, Tone.F1, Tone.E1, Tone.E0], x, y, 1) : Tone.None;
        });
        foreach (var (o, y0, l, v) in (ReadOnlySpan<(int, double, int, double)>)[(10, 0.03, 30, 0.05), (84, 0.1, 24, 0.07), (120, 0.24, 20, 0.04)])
        {
            var x = Mod(o + n * v, w + 50) - 36;
            var y = y0 * h;
            p.Box(x, y, l, 2, Tone.E0);
            p.Box(x + l * 0.2, y - 2, l * 0.5, 2, Tone.E0);
            p.Box(x + l * 0.1, y + 2, l * 0.6, 1, Tone.F1);
        }
        // Hills with fields, hedges and small round trees.
        double H1(double x) => h - 27 * K + 5 * Math.Sin(x / 21 + 1) + 2 * Math.Sin(x / 9);
        double H2(int x) => h - 20 * K + 4 * Math.Sin(x / 17.0 + 3.4);
        double Gy(double x) => h - 11 + 1.5 * Math.Sin(x / 19);
        for (var x = 0; x < w; x++)
        {
            for (var y = Round(H1(x)); y < h; y++)
            {
                var b = H2(x);
                if (y < b)
                {
                    var v = y - H1(x);
                    p.Put(x, y, v < 1 ? Tone.L2 : Mod(Floor((x + v * 1.6) / 23), 2) != 0 ? (Mod(x + v * 1.6, 4) < 1.4 ? Tone.F3 : Tone.F2) : Ramp(Clamp(0.7 - v / 16), [Tone.F3, Tone.F2], x, y));
                }
                else if (y < Gy(x))
                {
                    var v = y - b;
                    p.Put(x, y, v < 1 ? Tone.L2 : Ramp(Clamp(0.95 - v / 11), [Tone.F4, Tone.E2, Tone.E2, Tone.L2], x, y, 1));
                }
            }
        }
        for (var i = 0; i < 16; i++)
        {
            var x = i * 9.3 + Bits(i, 3) * 6;
            var y = H1(x) + 1 + Bits(i, 4) * 3;
            var r = 2 + Bits(i, 5) * 1.8;
            Ball(p, x, y - r * 0.6, r, r, [Tone.F4, Tone.F3, Tone.E2]);
        }
        Puffs(p, Map<(int, int, int), (double, double, double)>([(w - 2, 38, 9), (w - 14, 40, 8), (w - 8, 47, 8), (w + 2, 29, 9), (w - 13, 31, 7)], (q2, i) =>
        {
            var (x, y, r) = q2;
            return (x + 0.7 * Math.Sin(n / 16.0 + i), h - y * K, r);
        }), [Tone.E4, Tone.E3, Tone.E3, Tone.E2, Tone.L2], -0.6, -0.75);
        for (var i = 0; i < 46; i++)
        {
            var a = Bits(i, 21) * 6.3;
            var d = Math.Sqrt(Bits(i, 22));
            var x = w - 6 + 14 * d * Math.Cos(a) + 0.7 * Math.Sin(n / 16.0 + i);
            var y = h - 39 * K + 15 * d * Math.Sin(a);
            var l = -Math.Cos(a) - Math.Sin(a) + Bits(i, 23) - 0.5;
            p.Box(x, y, 2, 1, l > 0.5 ? Tone.L2 : l > -0.3 ? Tone.E2 : Tone.E4);
            if (i % 9 == 0)
            {
                p.Box(x, y + 1, 2, 2, Tone.E7);
                p.Put(x, y + 1, Tone.L7);
            }
        }
        // Smoke, slow and round.
        for (var i = 0; i < 7; i++)
        {
            var q = Mod(n * 0.5 + i * 13, 91);
            var x = cx + 8 + q * 0.16 + 2.4 * Math.Sin(q / 11);
            var y = by - 31 * K - q * 0.36;
            var r = 1.6 + q / 16;
            Form(p, x, y, r, 0, (u, v, X, Y) => Dist(u, v) < r && Grain(X, Y) > (q - 40) / 46 ? (u + v > r * 0.45 ? Tone.E8 : Tone.E0) : Tone.None);
        }
        // The cottage: wall, thatch, chimney.
        var W = 13;
        var rh = 16;
        var T = by - 9 * K - rh;
        p.Box(cx + 6, T - 4, 5, 9, Tone.E5);
        p.Box(cx + 9, T - 4, 2, 9, Tone.E6);
        p.Box(cx + 5, T - 5, 7, 2, Tone.L5);
        for (var v = Round(by - 11 * K); v <= by + 1; v++)
        {
            for (var u = -W; u <= W; u++)
                p.Put(cx + u, v, v > by - 1 ? ((u + v) % 3 != 0 ? Tone.F6 : Tone.E5) : v < by - 8 * K ? Tone.E8 : Ramp(0.85 - (double)(u + W) / (2 * W) * 0.62, [Tone.D8, Tone.E8, Tone.E0, Tone.E0], cx + u, v));
        }
        for (var v = 0; v <= rh; v++)
        {
            var half = 8.5 + 8.5 * Math.Pow((double)v / rh, 0.85) - (v < 2 ? 2 - v : 0);
            for (var u = Round(-half); u <= half; u++)
            {
                var hem = v > rh - 1 && Mod(u, 5) > 2;
                if (hem) continue;
                var s = Bits(u + Floor(v / 4.0) * 7, 9);
                p.Put(cx + u, T + v, v < 2 ? (Mod(u, 3) != 0 ? Tone.L5 : Tone.E1) : v > rh - 2 ? Tone.E6 : Ramp(Clamp(0.86 - (u / half + 1) * 0.28 - (double)v / rh * 0.2 + (s - 0.5) * 0.34), [Tone.E6, Tone.E5, Tone.E5, Tone.L5, Tone.E1], cx + u, T + v, 0.4));
            }
        }
        void Pane(int x, double y, int a, int b)
        {
            p.Box(x - 1, y - 1, a + 2, b + 2, Tone.E6);
            p.Box(x, y, a, b, Mod(n, 170) < 120 ? Tone.E1 : Tone.L1);
            p.Box(x + (a >> 1), y, 1, b, Tone.E5);
            p.Put(x, y, Tone.E0);
        }
        p.Disc(cx - 5, T + 8, 4.2, Tone.L5);
        Pane(cx - 6, T + 7, 3, 4);
        Pane(cx - 9, by - 7, 5, 4);
        p.Box(cx - 10, by - 2, 7, 1, Tone.E6);
        for (var i = 0; i < 7; i++) p.Put(cx - 10 + i, by - 3, i % 2 != 0 ? Tone.E7 : Tone.E3);
        p.Box(cx + 3, by - 8, 6, 9, Tone.E6);
        p.Box(cx + 4, by - 7, 4, 8, Tone.E9);
        p.Box(cx + 4, by - 7, 1, 8, Tone.L9);
        p.Put(cx + 7, by - 3, Tone.E1);
        for (var i = 0; i < 20; i++)
        {
            var t = i / 19.0;
            var a = Math.PI * (1 - t);
            var x = cx + 6 + 5.4 * Math.Cos(a) + Bits(i, 1) * 1.6;
            var y = by - 5 - 6.5 * Math.Sin(a) + (Bits(i, 2) - 0.5) * 2;
            p.Put(x, y, Tone.E4);
            p.Put(x + 1, y, i % 3 != 0 ? Tone.E3 : Tone.E7);
            if (i % 3 == 0) p.Put(x, y - 1, Tone.L7);
        }
        for (var i = 0; i < 14; i++)
        {
            var y = by + 1 - i;
            var x = cx + W - 1 + (Bits(i, 5) - 0.5) * 3;
            p.Box(x, y, 2, 1, i % 2 != 0 ? Tone.E3 : Tone.E4);
            if (i % 3 == 1) p.Put(x, y, Tone.E7);
        }
        // Meadow in front, a trodden path to the door.
        for (var x = 0; x < w; x++)
        {
            for (var y = Round(Gy(x)); y < h; y++)
            {
                var v = y - Gy(x);
                var pa = Math.Abs(x - cx - 6 + v * 1.6 + Math.Sin(v / 2)) < 2 + v * 0.5;
                p.Put(x, y, pa ? ((x + y) % 5 != 0 ? Tone.F8 : Tone.E8) : Ramp(Clamp(0.8 - v / 14), [Tone.E4, Tone.E3, Tone.E3, Tone.E2], x, y, 1));
            }
        }
        // The washing line and what hangs on it.
        var L0 = 7;
        var L1 = 76;
        double Top(int x) => h - 26 * K + 3.4 * Math.Sin(Math.PI * Clamp((double)(x - L0) / (L1 - L0))) + 0.5 * Math.Sin(n / 7.0);
        foreach (var x in (ReadOnlySpan<int>)[L0, L1])
        {
            p.Box(x, h - 27 * K, 2, 27 * K - 6, Tone.E5);
            p.Box(x + 1, h - 27 * K, 1, 27 * K - 6, Tone.E6);
            p.Box(x - 2, h - 26 * K, 6, 1, Tone.E6);
        }
        for (var x = L0; x <= L1; x++) p.Put(x, Top(x), Tone.E6);
        void Hang(int x0, int wide, int len, int i, Func<int, int, int, Tone> fn)
        {
            len = Round(len * K);
            for (var v = 0; v <= len; v++)
            {
                var t = (double)v / len;
                var s = (2.2 * Math.Sin(n / 7.0 - t * 1.6 + i * 1.1) + 1.4) * t;
                for (var u = 0; u < wide; u++)
                {
                    var f = Math.Sin(u / 2.6 - n / 6.0 + t * 2 + i);
                    var y = Top(x0 + u) + v + (t > 0.8 ? 0.8 * f : 0);
                    var k = fn(u, v, len);
                    if (k != Tone.None)
                        p.Put(x0 + u + s, y, f > 0.55 ? k switch { Tone.E0 => Tone.E8, Tone.E7 => Tone.D7, Tone.E9 => Tone.D9, Tone.E1 => Tone.D1, Tone.E2 => Tone.E3, _ => Tone.None } : f < -0.72 ? k switch { Tone.E0 => Tone.E0, Tone.E7 => Tone.L7, Tone.E9 => Tone.L9, Tone.E1 => Tone.L1, Tone.E2 => Tone.L2, _ => Tone.None } : k);
                }
            }
            p.Box(x0 + 1, Top(x0 + 1) - 1, 1, 2, Tone.E5);
            p.Box(x0 + wide - 2, Top(x0 + wide - 2) - 1, 1, 2, Tone.E5);
        }
        Hang(10, 13, 14, 0, (_, v, l) => v > l - 3 && v < l - 1 ? Tone.E9 : Tone.E0);
        Hang(25, 17, 15, 1, (u, v, _) =>
        {
            var a = Floor(u / 4.3);
            var b = Floor(v / 4.0);
            var U = Mod(u, 4.3);
            var V = v % 4;
            return U < 1 || V < 1 ? Tone.E0 : ((ReadOnlySpan<Tone>)[Tone.E7, Tone.E9, Tone.E1, Tone.E2])[(int)Mod(a * 3 + b, 4)];
        });
        Hang(44, 12, 12, 2, (u, v, _) => v < 4 || (u > 2 && u < 9) ? (v < 2 && u > 4 && u < 7 ? Tone.None : v < 1 && u > 3 && u < 8 ? Tone.None : Tone.E7) : Tone.None);
        Hang(59, 14, 13, 3, (u, v, _) => u % 4 < 2 == v % 4 < 2 ? (u % 4 < 2 ? Tone.E9 : Tone.E0) : Tone.E0);
        Grass(p, n, w, Gy, 5, 6, [Tone.E2, Tone.E3, Tone.E4], 60, 1);
        // A hen that pecks between the grass.
        {
            var q = Mod(n, 88);
            var x = w - 63 + (q > 44 ? 1 : 0);
            var y = h - 11;
            var peck = q % 44 > 26 && q % 6 < 3;
            Form(p, x, y, 5, 0, (u, v, X, Y) => Square(u / 4.4) + Square((v + (u > 0 ? u * 0.5 : 0)) / 3) < 1 ? Ramp(0.8 - v / 6 + u / 14, [Tone.E8, Tone.E8, Tone.E0], X, Y) : Tone.None);
            var hx = x - 4;
            var hy = y - (peck ? -1 : 4);
            p.Box(hx, hy, 2, 3, Tone.E0);
            p.Box(hx, hy - 1, 2, 1, Tone.E7);
            p.Put(hx - 1, hy + 1, Tone.E5);
            p.Put(hx, hy, Tone.E6);
            p.Box(x - 1, y + 3, 1, 2, Tone.E5);
            p.Box(x + 1, y + 3, 1, 2, Tone.E5);
        }
        Grass(p, n, w, _ => h, 1, 7, [Tone.L2, Tone.E2, Tone.E3], 46, 5);
        for (var i = 0; i < 26; i++)
        {
            var x = i * 5.4 + Bits(i, 6) * 4;
            var y = h - 3 - Bits(i, 7) * 7;
            var X = x + 0.9 * Math.Sin(n / 9.0 + x / 12);
            var k = i % 4;
            p.Line(x, h, X, y, Tone.E3);
            if (k == 0) Petals(p, X, y, 2.9, i, 5, (Tone.E8, Tone.E0, Tone.E0, Tone.E1));
            else if (k == 2) Petals(p, X, y, 2.6, i, 4, (Tone.D7, Tone.E7, Tone.L7, Tone.E1));
            else p.Box(X, y - 1, 1, 2, k == 1 ? Tone.E9 : Tone.E1);
        }
        foreach (var (i, a, b) in (ReadOnlySpan<(int, Tone, Tone)>)[(0, Tone.E7, Tone.L7), (1, Tone.E0, Tone.E1), (2, Tone.E9, Tone.L9)])
        {
            var q = n / 31.0 + i * 2.1;
            var x = ((ReadOnlySpan<int>)[w - 24, 96, 40])[i] + 18 * Math.Sin(q);
            var y = h * ((ReadOnlySpan<double>)[0.22, 0.62, 0.1])[i] + 7 * Math.Sin(q * 2.3) + Math.Sin(n / 3.0);
            var s = Softly(p, x, y, 4);
            Butterfly(p, x, y, 4.4, 0.4 * Math.Cos(q), 0.35 + 0.65 * Math.Abs(Math.Sin(n / 3.4 + i)), [Tone.E5, a, b, Tone.E6], s);
        }
    }

    // In the Clouds: whales made of cloud swim through a sea of cloud, a mother and her calf.
    internal static void Cloudwhales(PopCanvas p, int n, int w, int h)
    {
        var K = Math.Min(1, h / 66.0);
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 1.15 - 0.05 + 0.05 * Math.Sin(x / 21.0 + n / 50.0);
            return Ramp(Clamp(q), [Tone.E8, Tone.None, Tone.None, Tone.None, Tone.E2, Tone.E5], x, y, 1);
        });
        for (var i = 0; i < 3; i++)
        {
            for (var x = 0; x < w; x++)
            {
                var y = h * ((ReadOnlySpan<double>)[0.08, 0.2, 0.5])[i] + 3 * Math.Sin(x / 23.0 + i * 2);
                var q = Noise((x + n * 0.05 * (i + 1)) / 14 + i * 9, i * 3);
                if (q > 0.52)
                {
                    for (var v = 0; v < (q - 0.5) * 9; v++)
                    {
                        if (Grain(x, Round(y) + v) < 0.75) p.Put(x, y + v, Tone.E2);
                    }
                }
            }
        }
        double B(int i) => 1.6 * Math.Sin(n / 27.0 + i * 1.7);
        void P((int, int, int)[] L, Tone[] T, int k, double lx, int drift = 0) => Puffs(p, Map<(int, int, int), (double, double, double)>(L, (q2, i) =>
        {
            var (x, y, r) = q2;
            return (drift != 0 ? Mod(x + n * drift, w + 40) - 20 : x + B(i + k), h - y * K + B(i + 2) * 0.4, r);
        }), T, lx, -0.8);
        Tone[] C0 = [Tone.E3, Tone.E2, Tone.E2, Tone.E1];
        Tone[] C1 = [Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0];
        Tone[] C2 = [Tone.E2, Tone.E1, Tone.E5, Tone.E0, Tone.E0];
        P([(6, 21, 8), (16, 17, 9), (30, 12, 9), (46, 9, 8), (w - 3, 26, 9), (w - 14, 19, 9), (w - 28, 14, 10), (w - 44, 10, 9), (w - 60, 8, 8)], C0, 0, -0.4);
        foreach (var (o, y, r) in (ReadOnlySpan<(int, double, int)>)[(0, 0.05, 6), (70, 0.12, 5), (118, 0.02, 7)])
        {
            var x = Mod(o + n * 0.11, w + 40) - 20;
            var Y = y * h;
            Puffs(p, [(x - r, Y + 1, r * 0.6), (x + r, Y + 1, r * 0.7), (x, Y, r * 0.8)], [Tone.E2, Tone.E1, Tone.E0, Tone.E0], -0.4, -0.8);
        }
        // A whale of length L: head to the left, tail up. Its edge is soft and round like a cloud.
        void Whale(double cx, double cy, int L, double a, int i)
        {
            var wag = 0.1 * Math.Sin(n / 11.0 + i);
            double Arc(double q) => -0.3 * Math.Pow(Math.Max(0, q - 0.42), 1.6) * (1 + wag * 4) + wag * 0.4 * q * q;
            Form(p, cx, cy, L * 0.64, a, (u, v, x, y) =>
            {
                var q = u / L + 0.5;
                var V = v / L - Arc(q);
                var e = 1.0 / L;
                if (q < 0 || q > 1.12) return Tone.None;
                if (q > 0.84)
                {
                    var U = q - 0.93;
                    var F = v / L - Arc(0.9) + 0.02;
                    var side = U < 0 ? -1 : 1;
                    var A = Math.Abs(U);
                    var o = -0.02 - A * 0.9 + A * A * 1.6;
                    if (A < 0.18 && F > o - 0.075 * (1 - Square(A / 0.18)) - 0.012 && F < o + 0.05 * (1 - A / 0.18) + 0.012) return F < o - 0.02 ? Tone.E0 : side > 0 ? Tone.E2 : Tone.E1;
                    if (q > 0.94) return Tone.None;
                }
                var s = 0.012 * Math.Abs(Math.Sin(q * 21 + i));
                var up = (q < 0.32 ? 0.165 * Math.Sqrt(1 - Square((0.32 - q) / 0.32)) : 0.165 * Math.Pow(Math.Max(0, Math.Cos((q - 0.32) / 0.7 * Math.PI / 2)), 0.9)) + s;
                var down = q < 0.3 ? 0.17 * Math.Pow(1 - Square((0.3 - q) / 0.3), 0.45) : 0.17 * Math.Pow(Math.Max(0, Math.Cos((q - 0.3) / 0.66 * Math.PI / 2)), 1.1);
                // The flipper, in front of the body.
                var g = 0.9 + 0.22 * Math.Sin(n / 9.0 + i);
                var fu = (q - 0.4) * Math.Cos(g) + (V - 0.09) * Math.Sin(g);
                var fv = (V - 0.09) * Math.Cos(g) - (q - 0.4) * Math.Sin(g);
                if (fu > 0 && fu < 0.21)
                {
                    var W = 0.055 * Math.Sqrt(Math.Sin(Math.PI * Math.Min(1, 0.18 + fu / 0.21 * 0.82)));
                    if (Math.Abs(fv) < W) return fv > W - 1.3 * e ? Tone.E3 : fv < -W * 0.2 ? Tone.E1 : Tone.E2;
                }
                if (V < -up || V > down) return Tone.None;
                var mouth = 0.055 + 0.1 * (q - 0.02) - (q < 0.06 ? 0.02 : 0);
                if (q < 0.27 && Math.Abs(V - mouth) < 0.55 * e) return Tone.E4;
                // A blush on the cheek.
                {
                    var c = Dist((q - 0.235) * L / 1.45, (V - 0.026) * L);
                    var R = L > 30 ? 2.1 : 1.05;
                    if (c < R) return c > R - 0.7 && L > 30 && Grain(x, y) > 0.5 ? Tone.E5 : Tone.E6;
                }
                if (V > mouth && q < 0.62)
                {
                    if (V > down - 1.2 * e) return Tone.E3;
                    return Mod((V - mouth) * L, 3) < 0.9 && L > 30 ? Tone.E3 : Tone.E2;
                }
                if (V < -up + 1.2 * e) return Tone.E0;
                return Ramp(Clamp(0.52 - V / 0.17 * 0.42 - (q - 0.3) * 0.16), [Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0], x, y, 0.9);
            });
            // A round, friendly eye with a light in it. It closes for a moment now and then.
            var (sin, cos) = Math.SinCos(a);
            var (eu, ev) = (-0.34 * L, -0.02 * L);
            var (ex, ey) = (Round(cx + eu * cos - ev * sin), Round(cy + eu * sin + ev * cos));
            var shut = Mod(n + i * 40, 104) < 4;
            string[] eye = L > 30 ? shut ? ["....", "....", "k..k", ".kk."] : [".kk.", "kskk", "kkkk", ".bb."] : shut ? ["..", "kk"] : ["sk", "kk"];
            Paint(p, eye, ex - eye[0].Length / 2, ey - eye.Length / 2, c => c switch { 'k' => Tone.D7, 's' => Tone.S, 'b' => Tone.E7, _ => Tone.None });
        }
        var t = n / 23.0;
        var wx = w - 32 + 3 * Math.Sin(t * 0.7);
        var wy = h * 0.46 + 2.4 * Math.Sin(t);
        var L = h < 60 ? 40 : 52;
        var tilt = 0.05 * Math.Cos(t);
        {
            var q = Mod(n, 120);
            if (q < 44)
            {
                for (var i = 0; i < 9; i++)
                {
                    var s = i % 2 != 0 ? 1 : -1;
                    var m = q - i * 1.6;
                    if (m > 0 && m < 32)
                    {
                        var X = wx - L * 0.23 + s * (m * 0.16 + i * 0.3);
                        var Y = wy - L * 0.18 - 10 * Math.Sin(Math.Min(1, m / 22) * Math.PI * 0.6);
                        var r = 2 + m * 0.07;
                        Form(p, X, Y, r, 0, (u, v, x, y) => Dist(u, v) < r && Grain(x, y) > (m - 16) / 18 ? (v > r * 0.3 ? Tone.E2 : Tone.E0) : Tone.None);
                    }
                }
            }
        }
        Whale(wx, wy, L, tilt, 0);
        P([(w - 2, 17, 8), (w - 12, 12, 9), (w - 27, 8, 9), (w - 43, 5, 9), (w - 58, 3, 8), (4, 11, 9), (18, 6, 8)], C1, 4, -0.5);
        var cx = 47 + 5 * Math.Sin(n / 41.0);
        var cy = h - 14 * K + 3 * Math.Sin(n / 19.0 + 1);
        Whale(cx, cy, 25, 0.12 * Math.Cos(n / 19.0 + 1), 2);
        P([(-3, 3, 9), (12, 0, 9), (28, -1, 8), (43, -3, 9), (60, -2, 9), (76, 0, 9), (92, -2, 10), (110, 0, 10), (127, 2, 10), (w + 2, 5, 10)], C2, 8, -0.4);
        for (var i = 0; i < 14; i++)
        {
            var q = Mod(n * (0.3 + 0.3 * Bits(i, 3)) + i * 9, 70);
            var x = Bits(i, 1) * w + 3 * Math.Sin(q / 9 + i);
            var y = h - q;
            if (Mod(n + i * 7, 22) < 15) p.Put(x, y, Tone.E0);
        }
        // Birds, far away.
        for (var i = 0; i < 4; i++)
        {
            var x = Mod(n * 0.28 + i * 7 + (i % 2) * 2, w + 60) - 20;
            var y = h * 0.16 + (i % 2 != 0 ? 4 : 0) + i + 2 * Math.Sin(n / 20.0);
            var f = Math.Sin(n / 2.6 + i * 1.4) > 0 ? -1 : 1;
            var s = Softly(p, x, y, 2);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-2, f), (-1, 0), (0, 0), (1, 0), (2, f)])
            {
                if ((u != 0 || f < 0)) p.Put(x + u, y + v, Tone.E4, s);
            }
        }
    }

    // Counting Sheep: sheep hop over a fence, on hills that are a patchwork quilt. A big moon goes down behind them.
    internal static void Quiltsheep(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        var mx = w - 34;
        var my = h - 29 * K;
        var R = 19 * K;
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1.02 - Dist((x - mx) / 88.0, (y - my) / 58);
            return q > 0 ? Ramp(q * 0.8, [Tone.None, Tone.F6, Tone.E6, Tone.E5], x, y, 1) : Tone.None;
        });
        Twinkle(p, n, w, h * 0.7, 44, [Tone.E0, Tone.E4, Tone.E5], 7);
        {
            var s = Mod(n + 60, 210);
            if (s < 15)
                for (var k = 0; k < 14; k++) p.Put(w - 6 - s * 5 + k, 2 + s * 1.3 - k * 0.26, k < 2 ? Tone.E0 : k < 7 ? Tone.E4 : Tone.E5);
        }
        Halo(p, mx, my, R * 1.55, [Tone.E5, Tone.E5, Tone.E2]);
        Form(p, mx, my, R + 1, 0, (u, v, x, y) =>
        {
            var d = Dist(u, v);
            if (d > R) return Tone.None;
            foreach (var (a, b, r) in (ReadOnlySpan<(double, double, double)>)[(-0.42, -0.36, 0.2), (0.3, -0.5, 0.15), (0.42, 0, 0.22), (-0.05, -0.05, 0.12), (-0.66, 0.1, 0.1)])
            {
                var e = Dist(u / R - a, v / R - b);
                if (e < r) return e > r - 0.08 && u / R - a + v / R - b > 0 ? Tone.E0 : Tone.E2;
            }
            return Ramp(0.7 - (u + v) / R * 0.26, [Tone.E2, Tone.E1, Tone.E1, Tone.E0], x, y, 0.8);
        });
        foreach (var (o, y, l, v) in (ReadOnlySpan<(int, double, int, double)>)[(0, 0.52, 26, 0.05), (80, 0.7, 30, 0.08), (40, 0.1, 22, 0.04)])
        {
            var x = Mod(o + n * v, w + 50) - 36;
            p.Box(x, y * h, l, 1, Tone.E5);
            p.Box(x + 5, y * h - 1, l * 0.5, 1, Tone.E4);
            p.Box(x - 4, y * h + 1, l * 0.7, 1, Tone.E6);
        }
        // The quilt: patches that follow the hills, sewn with a light thread.
        void Quilt(Func<double, double> top, int a, int b, (Tone, Tone, Tone, Tone)[] T, Tone thread, int seed, double o)
        {
            for (var x = 0; x < w; x++)
            {
                var g = top(x);
                var sl = top(x + 1.5) - top(x - 1.5);
                for (var y = Round(g); y < h; y++)
                {
                    var v = y - g;
                    var U = x + v * o;
                    var i = Floor(U / a);
                    var j = Floor(v / b);
                    var fu = Mod(U, a);
                    var fv = Mod(v, b);
                    var c = Bits(i * 3 + j * 7, seed);
                    var l = Clamp(0.62 + sl * 0.22 - v / 60 + 0.16 * Math.Sin(fu / a * Math.PI) * Math.Sin(fv / b * Math.PI) + (Mod(n / 26.0 + i + j, 9) < 0.5 ? 0.1 : 0));
                    var S = T[Floor(c * T.Length)];
                    if (v < 1)
                    {
                        p.Put(x, y, S.Item3);
                        continue;
                    }
                    if (fu < 1 || fv < 1)
                    {
                        p.Put(x, y, S.Item1);
                        continue;
                    }
                    if ((fu < 2 || fv < 2) && (x + y) % 3 == 0)
                    {
                        p.Put(x, y, thread);
                        continue;
                    }
                    var m = Floor(c * 97) % 4;
                    var pat = m == 1 ? Floor(fu) % 4 == 3 && Floor(fv) % 4 == 3 : m == 2 ? Floor(fu + fv) % 5 < 1 : false;
                    p.Put(x, y, pat ? S.Item4 : Ramp(l, [S.Item1, S.Item2, S.Item2, S.Item3], x, y, 0.8));
                }
            }
        }
        double Far(double x) => h - 18 * K + 5 * Math.Sin(x / 22 + 0.6);
        double Near(double x) => h - 10 * K + 3 * Math.Sin(x / 19 + 4.4) - 4 * Clamp((40 - x) / 40);
        Quilt(Far, 13, 8, [(Tone.E7, Tone.D6, Tone.E6, Tone.E6), (Tone.E7, Tone.E7, Tone.D6, Tone.D6), (Tone.E7, Tone.D6, Tone.E6, Tone.D5)], Tone.E6, 3, 0.3);
        // Far away a small house still has a light on.
        {
            var x = 26;
            var y = Far(26) - 1;
            foreach (var (u, t) in (ReadOnlySpan<(int, int)>)[(8, 7), (-12, 9), (14, 5), (52, 7), (60, 9), (w - 34, 6)])
            {
                var X = x + u;
                var Y = Far(X) + 1;
                for (var v = 0; v <= t; v++) p.Box(X - v * 0.36, Y - t + v, 1 + v * 0.72, 1, v % 3 == 2 ? Tone.E7 : Tone.D6);
            }
            p.Box(x - 5, y - 6, 10, 7, Tone.D6);
            p.Box(x + 2, y - 6, 3, 7, Tone.E6);
            for (var v = 0; v < 5; v++) p.Box(x - 2 - v, y - 11 + v, 6 + v * 1.6, 1, v != 0 ? Tone.E7 : Tone.E5);
            p.Box(x - 3, y - 4, 3, 3, Tone.E1);
            p.Put(x - 2, y - 4, Tone.E2);
            if (Mod(n, 90) < 70) p.Put(x - 4, y - 3, Tone.E2);
        }
        // The hurdle they hop over, seen at an angle.
        var X0 = w - 34;
        var Y0 = Near(X0) - 1;
        ReadOnlySpan<(int, int)> list = [(10, -3), (1, 0), (-8, 3)];
        for (var i = 0; i < list.Length; i++)
        {
            var (u, v) = list[i];
            var x = X0 + u;
            var y = Y0 + v;
            if (i < 2)
            {
                foreach (var k in (ReadOnlySpan<int>)[3, 7])
                {
                    p.Line(x - 8, y + 3 - k * K, x, y - k * K, Tone.E4);
                    p.Line(x - 8, y + 4 - k * K, x, y + 1 - k * K, Tone.E6);
                }
            }
            p.Box(x, y - 10 * K, 3, 11 * K, Tone.E5);
            p.Box(x, y - 10 * K, 1, 11 * K, Tone.E3);
            p.Box(x + 2, y - 10 * K, 1, 11 * K, Tone.E7);
            p.Put(x + 1, y - 10 * K - 1, Tone.E3);
        }
        // A sheep: wool in curls, a dark face, short legs. leap 0 to 1: how far it stretches.
        void Sheep(double x, double y, double r, double a, double leap, int i, bool blink)
        {
            var C = Math.Cos(a);
            var S = Math.Sin(a);
            (double, double) At(double u, double v) => (x + (u * C - v * S) * r, y + (u * S + v * C) * r);
            var step = Math.Sin(n / 2.4 + i);
            ReadOnlySpan<(double, double)> list2 = [(-0.62, -0.5), (0.42, 0.5), (-0.4, -0.35), (0.66, 0.4)];
            for (var k = 0; k < list2.Length; k++)
            {
                var (u, d) = list2[k];
                var (a1, b1) = At(u, 0.5);
                var (a2, b2) = At(u + (leap != 0 ? d * leap * 1.1 : 0.12 * step * (k % 2 != 0 ? 1 : -1)), leap != 0 ? 1.05 - leap * 0.15 : 1.12);
                p.Line(a1, b1, a2, b2, k < 2 ? Tone.E8 : Tone.E7);
                p.Line(a1 + 1, b1, a2 + 1, b2, Tone.E8);
            }
            Form(p, x, y, r * 1.35, a, (u, v, X, Y) =>
            {
                u /= r;
                v /= r;
                var g = Math.Atan2(v / 0.74, u);
                var d = Dist(u, v / 0.74);
                var rim = 1.02 + 0.09 * Math.Cos(g * 9);
                if (d > rim) return Tone.None;
                var curl = Math.Sin(u * 7 + i) * Math.Cos(v * 8 + u * 2);
                return Ramp(Clamp(0.6 - u * 0.12 - v * 0.52 + curl * 0.16), [Tone.E5, Tone.E4, Tone.E3, Tone.E0, Tone.E0], X, Y, 0.6);
            });
            {
                var (X, Y) = At(-1.02, -0.02);
                Ball(p, X, Y, r * 0.24, r * 0.2, [Tone.E4, Tone.E3, Tone.E0]);
            }
            var (hx, hy) = At(1.02, -0.22);
            var hr = r * 0.44;
            Form(p, hx, hy, hr * 1.6, a + 0.35, (u, v, _, _) =>
            {
                var d = Square(u / hr / 1.15) + Square(v / hr / 0.84);
                return d > 1 ? Tone.None : u < 0 && v < -hr * 0.2 ? Tone.E6 : Tone.E7;
            });
            {
                var (ex, ey) = At(0.72, -0.3);
                p.Box(ex - 1, ey, 3, 1, Tone.E6);
                p.Box(ex - 1, ey + 1, 2, 1, Tone.E7);
            }
            {
                var (X, Y) = At(0.92, -0.62);
                Ball(p, X, Y, r * 0.32, r * 0.22, [Tone.E4, Tone.E3, Tone.E0]);
            }
            p.Put(hx + 1, hy, blink ? Tone.E5 : Tone.E0);
            if (blink) p.Put(hx, hy, Tone.E5);
            p.Put(hx - 0.4, hy + 2, Tone.E9);
        }
        // They come one after another, hop over the fence and trot on.
        var span = w + 40;
        var gap = 59.5;
        var hop = w - 49;
        for (var i = 0; i < 3; i++)
        {
            var x = Mod(n * 0.62 + i * gap, span) - 20;
            var q = (x - hop) / 30;
            var up = q > 0 && q < 1 ? Math.Sin(q * Math.PI) : 0;
            var foot = Near(x) + (Far(x) - Near(x)) * Clamp(0.15);
            var bob = up != 0 ? 0 : Math.Abs(Math.Sin(n / 2.4 + i)) * 1.1;
            var r = 7.4 * K;
            Sheep(x, foot - r * 1.15 - up * 21 * K - bob, r, up != 0 ? -0.42 * Math.Cos(q * Math.PI) : 0, up != 0 ? Math.Min(1, up * 1.4) : 0, i, up > 0.4 || Mod(n + i * 30, 50) < 4);
            if (q > 1 && q < 1.5)
            {
                for (var k = 0; k < 6; k++)
                {
                    var m = (q - 1) * 18;
                    var s = k % 2 != 0 ? 1 : -1;
                    p.Put(x + s * (4 + m * 0.6 + k), foot - 1 - m * 0.3 * (k % 3), k % 3 != 0 ? Tone.E3 : Tone.E1);
                }
            }
        }
        Quilt(Near, 15, 9, [(Tone.E7, Tone.E6, Tone.E5, Tone.E4), (Tone.E7, Tone.D6, Tone.E6, Tone.E5), (Tone.D6, Tone.E5, Tone.E4, Tone.E3), (Tone.D6, Tone.D9, Tone.E9, Tone.E3), (Tone.E7, Tone.E6, Tone.E5, Tone.E1)], Tone.E3, 8, -0.4);
    }

    // Green Life: a clearing deep in the forest. Light falls in, a deer listens, ferns stand close to you.
    internal static void Deepforest(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        var lx = w - 37;
        var T = Still<Tone>(p, "forest", w, h, (x, y) =>
        {
            // In a high bubble the light reaches further down, to the ground, so that the deer stands out from the trees.
            var glow = 1.12 - Dist((x - lx) / 66.0, (y - h * 0.42 - Math.Max(0, h - 60) * 0.3) / Math.Max(58, h * 0.6));
            var t = Ramp(Clamp(glow * 0.92), [Tone.None, Tone.E4, Tone.E3, Tone.E2, Tone.E1], x, y, 1);
            int Trunk(int g, int o, int l, double wide)
            {
                var X = x + o + 1.3 * Math.Sin(y / 23.0 + l);
                var i = Floor(X / g);
                var c = (Bits(i, l) * 0.6 + 0.2) * g;
                var r = wide * (0.6 + 0.8 * Bits(i, l + 1)) * (1 + Clamp((y - h * 0.6) / h) * 0.6);
                var d = Mod(X, g) - c;
                return Math.Abs(d) < r ? (d < -r * 0.4 ? 1 : 2) : 0;
            }
            var a = Trunk(9, 2, 31, 1);
            var b = Trunk(17, 5, 41, 1.9);
            if (a != 0) t = glow > 0.62 ? Tone.E2 : glow > 0.3 ? Tone.E3 : Tone.E4;
            if (b != 0) t = b == 1 && glow > 0.4 ? Tone.E3 : glow > 0.2 ? Tone.E4 : Tone.E5;
            return t;
        });
        // Light in slanted shafts that slowly change.
        var S = new List<double>();
        for (var s = 0; s < w + h; s++) S.Add(0.62 * Math.Sin(s / 8.5 + 0.7 * Math.Sin(n / 60.0)) + 0.5 * Math.Sin(s / 19.0 + n / 47.0) - Math.Abs(s - lx - 28) / 70.0);
        Func<Tone, Tone> U = c2 => c2 switch { Tone.None or Tone.E5 => Tone.E4, Tone.E4 => Tone.E3, Tone.E3 => Tone.E2, Tone.E2 => Tone.E1, Tone.E1 or Tone.E0 => Tone.E0, _ => Tone.None };
        Pixels(p, w, h, (x, y) =>
        {
            var t = T[y * w + x];
            var q = S[x + Round(y * 0.72)] - (double)y / h * 0.35;
            return q > Grain(x, y) * 0.55 + 0.05 ? U(t) : t;
        });
        double Gy(double x) => h - 13 * K + 2 * Math.Sin(x / 11) - 4 * Clamp((Math.Abs(x - lx) - 26) / 40);
        for (var x = 0; x < w; x++)
        {
            for (var y = Round(Gy(x)); y < h; y++)
            {
                var v = y - Gy(x);
                var l = 0.95 - Math.Abs(x - lx) / 62.0 - v / 15;
                p.Put(x, y, Ramp(Clamp(l), [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1], x, y, 1));
            }
        }
        Grass(p, n, w, Gy, 1, 4, [Tone.E2, Tone.E3, Tone.E4], 40, 3, 0.1);
        // The deer stands still and listens, with light on its edges.
        string[] deer = ["..n..n..........", "..n.nn.n........", ".nnn.nnn........", "...nnn..........", ".e.dn.e.........", "..dDDd..........", ".dDkDd..........", "kdDDd...........", "..ddDd..........", "....DDd.........", "....DDDddddddd..", "....DDDDDDDDDDd.", "....lDDDoDoDDDdl", "....lDDDDDDDDdd.", ".....lDDDDDDddd.", "......dl...dld..", "......d.d..d.d..", "......d.d..d.d..", "......d.d..d.d..", "......k.k..k.k.."];
        var X = lx - 6;
        var Y = Round(Gy(lx) - 17 + (h < 60 ? 1 : 0));
        Paint(p, deer, X, Y, c3 => c3 switch { 'n' => Tone.E8, 'e' or 'D' => Tone.E9, 'd' => Tone.L9, 'k' => Tone.E6, 'l' or 'o' => Tone.E0, _ => Tone.None });
        Grass(p, n, w, x => Gy(x) + 5, 1, 5, [Tone.E1, Tone.E2, Tone.E3], 34, 6, 0.12);
        // Two old trunks frame it, mossy on the side of the light.
        var B = Still<Tone>(p, "bark", w, h, (x, y) =>
        {
            foreach (var (cx, r, side, s) in (ReadOnlySpan<(int, int, int, int)>)[(w - 1, 10, -1, 2), (-1, 9, 1, 1)])
            {
                var R = r + 7 * Square(Clamp((y - h + 20) / 20.0)) + 0.8 * Math.Sin(y / 7.0 + s);
                var c = cx + 1.6 * Math.Sin(y / 19.0 + s);
                if (Math.Abs(x - c) > R) continue;
                var u = (x - c) / R * side;
                var l = Clamp(0.34 + u * 0.4 + (Noise((x + s * 40) / 1.7, y / 9.0) - 0.5) * 0.5);
                return u > 0.35 && Noise(x / 3.0 + s, y / 5.0) > 0.55 ? Ramp(l, [Tone.E4, Tone.E3, Tone.E2, Tone.E1], x, y) : Ramp(l, [Tone.E6, Tone.E6, Tone.E5, Tone.E8, Tone.E7], x, y);
            }
            return Tone.None;
        });
        Pixels(p, w, h, (x, y) => B[y * w + x]);
        foreach (var (x, y, r) in (ReadOnlySpan<(int, double, int)>)[(w - 13, 0.5, 5), (w - 11, 0.6, 4), (10, 0.72, 5), (w - 12, 0.2, 4)])
            Form(p, x, y * h, r, 0, (u, v, _, _) => v > 0.5 || Square(u / r) + Square(v / r / 0.6) > 1 ? Tone.None : v > -0.6 ? Tone.E0 : u < 0 ? Tone.L9 : Tone.E9);
        // Ferns: a bent stalk with leaves on both sides that get smaller.
        void Fern(double x, double y, double l, double a, double bend, int i, Tone[] T)
        {
            var s = 0.07 * Math.Sin(n / 13.0 + i * 1.7);
            var X = x;
            var Y = y;
            var g = a + s;
            for (var k = 0; k < l; k++)
            {
                var t = k / l;
                X += Math.Cos(g);
                Y += Math.Sin(g);
                g += (bend + s) / l * (0.5 + t);
                p.Put(X, Y, T[1]);
                if (k > 2 && k % 2 == 0)
                {
                    var L = l * 0.36 * Math.Sin(Math.PI * (0.18 + t * 0.8));
                    foreach (var m in (ReadOnlySpan<int>)[-1, 1])
                    {
                        var A = g + m * 1.05;
                        for (var c = 1; c <= L; c++) p.Put(X + Math.Cos(A) * c, Y + Math.Sin(A) * c + c * c * 0.02, T[m * Math.Cos(g) > 0 ? 1 : c > L * 0.6 ? 2 : 1 - (m > 0 ? 1 : 0)]);
                    }
                }
            }
        }
        Tone[] F0 = [Tone.E5, Tone.E4, Tone.E3];
        Tone[] F1 = [Tone.E5, Tone.E3, Tone.E2];
        Tone[] F2 = [Tone.E4, Tone.E3, Tone.E1];
        ReadOnlySpan<(int, int, double, double)> list = [(22, 24, -1.3, 1.1), (38, 20, -1.9, -0.9), (58, 17, -1.2, 1), (w - 26, 20, -1.8, -1), (w - 60, 14, -1.6, 0.8)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, l, a, b) = list[i];
            Fern(x, h + 2, l * K, a, b, i, F0);
        }
        ReadOnlySpan<(int, int, double, double)> list2 = [(8, 28, -1.2, 1.3), (16, 22, -1, 1), (30, 21, -1.7, -1.2), (48, 18, -1.3, 1.2), (w - 8, 28, -1.9, -1.2), (w - 18, 22, -2.1, -1), (w - 38, 15, -1.4, 1)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, l, a, b) = list2[i];
            Fern(x, h + 3, l * K, a, b, i + 6, i % 2 != 0 ? F1 : F2);
        }
        // Dust in the light and fireflies in the shade.
        for (var i = 0; i < 22; i++)
        {
            var m = Mod(n * (0.12 + 0.2 * Bits(i, 3)) + i * 9, h);
            var x = lx - 30 + Bits(i, 1) * 60 + 4 * Math.Sin(m / 9 + i);
            if (Mod(n + i * 7, 26) < 18) p.Put(x, m, i % 3 != 0 ? Tone.E1 : Tone.E0);
        }
        ReadOnlySpan<(int, double)> list3 = [(24, 0.72), (52, 0.8), (84, 0.62), (w - 14, 0.3), (w - 24, 0.8), (68, 0.9), (96, 0.1)];
        for (var i = 0; i < list3.Length; i++)
        {
            var (x0, y0) = list3[i];
            var l = Math.Sin(n / 10.0 + i * 2.1);
            var x = x0 + 5 * Math.Sin(n / 31.0 + i * 2);
            var y = y0 * h + 4 * Math.Sin(n / 23.0 + i);
            if (l > -0.2)
            {
                if (l > 0.35 && Softly(p, x, y, 4) == Tone.None) Halo(p, x, y, 4.5, [Tone.E2, Tone.E1]);
                p.Put(x, y, Tone.E0);
                if (l > 0.6) p.Put(x + 1, y, Tone.E0);
            }
        }
    }

    // Bloom: a bank of flowers that open and close in slow waves. Fat bees go from one to the next.
    internal static void Bloomwall(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 0.95 - 0.12 + 0.35 * Clamp((x - 70) / 68.0) + 0.06 * Math.Sin(x / 15.0 + n / 40.0);
            return Ramp(Clamp(q), [Tone.E5, Tone.None, Tone.None, Tone.F1, Tone.F1, Tone.E1], x, y, 1);
        });
        // k petals round a warm heart. open 0 to 1.
        void Bloom(double x, double y, double r0, double a, int k, Tone[] T, double open, Tone so = Tone.None, Tone[]? heart = null)
        {
            heart ??= [Tone.E9, Tone.E4, Tone.E3, Tone.E3, Tone.E5];
            var r = r0 * (0.72 + 0.28 * open);
            var H = r * (k > 9 ? 0.34 : 0.26);
            Form(p, x, y, r + 1, a, (u, v, X, Y) =>
            {
                var d = Dist(u, v);
                if (d > r) return Tone.None;
                var g = Math.Atan2(v, u);
                var c = Math.Abs(Math.Cos(g * k / 2));
                var R = r * (0.62 + 0.38 * Math.Pow(c, 0.55));
                if (d > R) return Tone.None;
                var lu = u * Math.Cos(a) - v * Math.Sin(a);
                var lv = v * Math.Cos(a) + u * Math.Sin(a);
                var li = -(lu * 0.5 + lv * 0.75) / r;
                if (d < H) return k > 9 || r > 6 ? Ramp(Clamp(0.5 + li * 1.5), heart, X, Y, 0.9) : heart[2];
                var r2 = r * (0.44 + 0.3 * (1 - open * 0.5));
                var c2 = Math.Abs(Math.Sin(g * k / 2));
                if (r > 6 && k < 10 && d < r2 * (0.7 + 0.3 * Math.Sqrt(c2))) return d > r2 * (0.7 + 0.3 * Math.Sqrt(c2)) - 1.1 ? T[li > -0.1 ? 3 : 2] : c2 < 0.3 ? T[0] : T[1];
                if (c < 0.27 && d > r * 0.4) return T[0];
                return Ramp(Clamp(0.42 + li * 0.45 + (d / R - 0.6) * 0.55), T, X, Y, 0.6);
            }, so);
        }
        Tone[] PINK = [Tone.E2, Tone.E0, Tone.E1, Tone.E5];
        Tone[] WHITE = [Tone.F8, Tone.E1, Tone.E5, Tone.E5];
        Tone[] GOLD = [Tone.D4, Tone.E4, Tone.E3, Tone.L3];
        Tone[] LILAC = [Tone.D8, Tone.E8, Tone.L8, Tone.E5];
        Tone[] RED = [Tone.D2, Tone.E2, Tone.E0, Tone.E1];
        Tone[] dark = [Tone.E9, Tone.E9, Tone.E9, Tone.E4, Tone.E3];
        double Op(int x, int i) => Clamp(0.62 + 0.6 * Math.Sin(n / 24.0 - x / 26.0 + i * 0.4));
        double Sw(int i) => 1.1 * Math.Sin(n / 15.0 + i * 1.3);
        // Far flowers, pale in the light.
        for (var i = 0; i < 17; i++)
        {
            var x = i * 8.6 + Bits(i, 1) * 4;
            var y = h - (17 + Bits(i, 2) * 8) * K - 17 * K * Math.Pow(Clamp((x - 88) / 50), 1.5);
            p.Line(x, h, x + Sw(i) * 0.6, y, Tone.F6);
            if (i % 2 != 0) Leaf(p, x, y + 7, 7, -0.6, (Tone.F7, Tone.F6, Tone.E6));
            Petals(p, x + Sw(i) * 0.6, y, 3 + Bits(i, 3) * 1.4, i, 5 + i % 3, ((ReadOnlySpan<(Tone, Tone, Tone, Tone)>)[(Tone.F0, Tone.E1, Tone.E5, Tone.E3), (Tone.F8, Tone.E5, Tone.E5, Tone.E3), (Tone.F8, Tone.F8, Tone.L8, Tone.E3), (Tone.F4, Tone.F3, Tone.L3, Tone.E4)])[i % 4], Softly(p, x, y, 3));
        }
        (int, int, double, int, int)[] F = [(w + 1, 45, 8, 4, 2), (w - 14, 36, 8, 1, 6), (w - 29, 26, 6.5, 2, 5), (52, 17, 6, 3, 6), (92, 20, 6.5, 0, 6), (20, 17, 6, 2, 5), (71, 14, 6.5, 4, 5), (w - 2, 27, 8.5, 0, 6), (6, 10, 9, 0, 6), (36, 10, 8, 1, 13), (w - 16, 17, 10, 1, 14), (60, 5, 8.5, 0, 6), (83, 7, 8.5, 3, 7), (104, 9, 9.5, 4, 5), (23, 1, 7, 4, 5), (w - 3, 5, 9, 2, 6), (45, -2, 6, 2, 5), (w - 22, 0, 7, 3, 7)];
        for (var i = 0; i < 26; i++)
        {
            var x = i * 5.6 - 2;
            var y = h + 2 - Bits(i, 5) * 8 - 22 * K * Clamp((x - 92) / 46);
            Leaf(p, x, y, 11 + Bits(i, 6) * 6, -Math.PI / 2 + (Bits(i, 7) - 0.5) * 2.4 + 0.05 * Sw(i), i % 3 != 0 ? (Tone.D7, Tone.E7, Tone.E6) : (Tone.E7, Tone.E6, Tone.L6));
        }
        for (var i = 0; i < F.Length; i++)
        {
            var (x, y, r, c, k) = F[i];
            var X = x + Sw(i);
            var Y = h - y * K;
            if (y > 20) p.Line(x, h, X, Y, Tone.E7);
            Form(p, X + 1, Y + 2, r * K, 0, (u, v, _, _) => Dist(u, v) < r * K * 0.82 ? Tone.D7 : Tone.None);
            if (i % 2 == 0) Leaf(p, X, Y + 2, r * 1.5, i * 1.9, (Tone.D7, Tone.E7, Tone.E6));
            Bloom(X, Y, r * K, i * 1.1 + 0.05 * Sw(i + 3), k, ((ReadOnlySpan<Tone[]>)[PINK, WHITE, LILAC, GOLD, RED])[c], Op(x, i), Softly(p, X, Y, r * K), c == 3 || c == 4 ? dark : null);
        }
        ReadOnlySpan<(int, int, int)> list = [(43, 21, 0), (97, 30, 2), (12, 22, 1)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, c) = list[i];
            var X = x + Sw(i + 5) * 1.5;
            var Y = h - y * K;
            var so = Softly(p, X, Y, 3);
            p.Line(x + 1, h - 8, X, Y, Tone.E7);
            Form(p, X, Y, 3.4, 0, (u, v, _, _) => Square(u / 2) + Square(v / 3) < 1 ? (v > 1.2 ? Tone.E7 : u < 0 ? ((ReadOnlySpan<Tone[]>)[PINK, LILAC, GOLD])[c][2] : ((ReadOnlySpan<Tone[]>)[PINK, LILAC, GOLD])[c][1]) : Tone.None, so);
        }
        // The bees: round, striped, with wings that blur.
        foreach (var (x0, y0, r, ax, ay, o) in (ReadOnlySpan<(int, double, double, int, int, int)>)[(w - 38, 0.2, 5, 17, 9, 0), (58, 0.66, 4.2, 30, 5, 2), (w - 12, 0.32, 3.6, 13, 13, 4)])
        {
            (double, double) At(int m)
            {
                var q = m / 29.0 + o;
                return (x0 + ax * Math.Sin(q), y0 * h + ay * Math.Sin(q * 2.2) + 0.9 * Math.Sin(m / 2.2));
            }
            var (x, y) = At(n);
            var x1 = At(n + 2).Item1;
            var f = x1 > x ? 1 : -1;
            var so = Softly(p, x, y, r + 1);
            var wing = n % 2;
            foreach (var (u, l) in (ReadOnlySpan<(double, int)>)[(0.15, 0), (-0.45, 1)])
                Form(p, x + f * u * r, y - r * 1.05, r, f * (l != 0 ? -0.6 : 0.2) + wing * 0.25 * f, (a, b, _, _) => Square(a / r / 0.42) + Square(b / r / 0.72) < 1 ? (l != 0 ? Tone.E5 : a * f < 0 ? Tone.E5 : Tone.F8) : Tone.None, so);
            Form(p, x, y, r * 1.3, f * 0.12, (u, v, X, Y) =>
            {
                var U = u * f / r;
                var d = Square(U / 1.18) + Square(v / r / 0.86);
                if (d > 1) return U < -1.05 && Math.Abs(v) < 0.8 && U > -1.45 ? Tone.E9 : Tone.None;
                if (U > 0.62)
                {
                    if (Math.Abs(U - 0.86) < 0.16 && Math.Abs(v + r * 0.12) < 0.7) return Tone.S;
                    return Tone.E9;
                }
                if (Mod(U + 1.2, 0.68) < 0.27) return Tone.E9;
                return Ramp(Clamp(0.6 - v / r * 0.5), [Tone.E4, Tone.E4, Tone.E3, Tone.L3], X, Y);
            }, so);
            p.Put(x + f * r * 1.1, y - r * 0.95, Tone.E9, so);
            p.Put(x + f * r * 0.9, y - r * 0.75, Tone.E9, so);
        }
        for (var i = 0; i < 26; i++)
        {
            var q = Mod(n * (0.2 + 0.25 * Bits(i, 3)) + i * 9, h);
            var x = Bits(i, 1) * w + 5 * Math.Sin(q / 11 + i);
            if (Mod(n + i * 7, 24) < 16) p.Put(x, h - q, i % 3 != 0 ? Tone.E3 : Tone.E5);
        }
    }

    // Sakura Bridge: a weeping cherry over a lake, with a red bridge and its picture in the water.
    internal static void Weepingcherry(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.78 : 1;
        var sea = h - Round(17 * K);
        Pixels(p, w, sea, (x, y) => Ramp(Clamp((double)y / sea * 1.05 - 0.1 + 0.06 * Math.Sin(x / 19.0 + n / 60.0)), [Tone.F2, Tone.None, Tone.None, Tone.E9, Tone.E0], x, y, 1));
        {
            var sx = 92;
            var sy = h * 0.4;
            Form(p, sx, sy, 11 * K, 0, (u, v, x, y) => Dist(u, v) < 11 * K ? Ramp(Clamp(0.75 - v / 26), [Tone.E1, Tone.E9, Tone.E0], x, y, 1) : Tone.None);
        }
        // Mountains in three pale tones, the tallest with snow.
        for (var x = 0; x < w; x++)
        {
            var a = sea - 33 * K + Math.Abs(x - 112) * 0.62 + 1.5 * Noise(x / 3.0, 4);
            var b = sea - 7 * K - 9 * K * Noise(x / 15.0, 9) - 2 * Noise(x / 4.0, 2);
            var snow = 8 * K + 3 * Math.Sin(x * 1.3) + 2 * Math.Sin(x * 0.7);
            for (var y = Round(a); y < sea; y++)
                p.Put(x, y, y < a + snow - Math.Abs(x - 112) * 0.3 ? (x > 113 ? Tone.E6 : Tone.E0) : Ramp(Clamp(1 - (y - a) / 34 - (x > 112 ? 0.35 : 0)), [Tone.F6, Tone.E6, Tone.E5, Tone.E5], x, y, 1));
            for (var y = Round(b); y < sea; y++) p.Put(x, y, Ramp(Clamp((y - b) / 13 + 0.1), [Tone.E5, Tone.E6, Tone.F1], x, y, 1));
        }
        for (var i = 0; i < 3; i++)
        {
            var x = Mod(i * 60 + n * 0.05, w + 60) - 40;
            p.Box(x, sea - 6 - i * 3, 34, 1, Tone.E0);
            p.Box(x + 7, sea - 7 - i * 3, 18, 1, Tone.E0);
        }
        void Tree((int, double, int)[] L, Tone[] T, int k) => Puffs(p, Map<(int, double, int), (double, double, double)>(L, (q, i) =>
        {
            var (x, y, r) = q;
            return (x + 0.6 * Math.Sin(n / 19.0 + i + k), sea - y * K, r * K);
        }), T, -0.5, -0.8);
        Tree([(3, 7, 8), (15, 4, 7), (25, 2, 5), (w - 4, 7, 8), (w - 15, 4, 7), (w - 25, 2, 5)], [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E0], 0);
        for (var i = 0; i < 40; i++)
        {
            var e = i % 2;
            var x = (e != 0 ? w - 28 : 0) + Bits(i, 1) * 28;
            var t = e != 0 ? (x - w + 28) / 28 : 1 - x / 28;
            p.Put(x, sea - 1 - Bits(i, 2) * 14 * t * K, i % 3 != 0 ? Tone.E0 : Tone.E3);
        }
        Tone[] T = [Tone.E8, Tone.E6, Tone.E1, Tone.E0];
        for (var y = sea; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var z = (double)(y - sea) / (h - sea);
                var q = Noise((x + n * 0.13 * (y % 2 != 0 ? 1 : -1)) / 10, y * 0.9 + n / 45.0);
                var side = Clamp(Math.Abs(x - w / 2.0) / (w / 2.0) * 1.5 - 0.65 - z);
                p.Put(x, y, q > 0.86 ? Tone.E0 : side > Grain(x, y) * 0.7 + 0.1 ? Tone.E2 : q < 0.17 ? Tone.D8 : T[z + q * 0.6 > 0.95 ? 0 : z + q * 0.6 > 0.45 ? 1 : q > 0.4 ? 1 : 2]);
            }
        }
        p.Box(0, sea, w, 1, Tone.E0);
        // The bridge, and below it the same once more, broken by the water.
        var c = 73;
        var half = 40;
        double Up(int x) => 10.5 * K * (1 - Square((double)(x - c) / half));
        for (var x = c - half; x <= c + half; x++)
        {
            var y = sea - Up(x);
            var u = x - c + half;
            var post = u % 8 < 2;
            var rail = 4;
            int Wob(int v) => Round(1.2 * Math.Sin(n / 5.0 + v * 1.1));
            for (var v = 1; v < Up(x) + rail + 1 && sea + v < h; v++)
            {
                var e = Up(x) - v;
                if (e < rail && (Math.Abs(e) < 1.5 || post || e < -rail + 1.5) && v % 3 != 0 && Noise(x / 5.0 + n / 30.0, v) > 0.36) p.Put(x + Wob(v), sea + v, v % 3 == 1 ? Tone.F7 : Tone.E3);
            }
            p.Put(x, y - rail, Tone.L7);
            p.Put(x, y - rail + 1, Tone.E7);
            if (post)
            {
                p.Box(x, y - rail - 1, 1, rail + 1, u % 8 != 0 ? Tone.D7 : Tone.E7);
                if (u % 8 == 0) p.Put(x, y - rail - 2, Tone.E4);
            }
            else p.Put(x, y - 2.4, Tone.E7);
            p.Put(x, y, Tone.E1);
            p.Put(x, y + 1, Tone.E7);
            p.Put(x, y + 2, Tone.D7);
        }
        foreach (var x in (ReadOnlySpan<int>)[c - 20, c + 19])
        {
            p.Box(x, sea - Up(x) + 2, 2, Up(x), Tone.D7);
            p.Put(x, sea - Up(x) + 4, Tone.E7);
        }
        for (var i = 0; i < 24; i++)
        {
            var x = Mod(Bits(i, 11) * w + n * (0.06 + 0.06 * Bits(i, 12)), w + 6) - 3;
            var y = sea + 3 + Bits(i, 13) * (h - sea - 4);
            p.Box(x, y, 2, 1, i % 3 != 0 ? Tone.E2 : Tone.E0);
            if (i % 3 == 0) p.Put(x + 1, y + 1, Tone.E3);
        }
        // Long twigs that hang down and swing, far ones first. Blossoms sit close at the top and thin out below.
        void Twig(int x, double len, int i, bool near)
        {
            len *= h;
            for (var k = 0; k < len; k++)
            {
                var t = k / len;
                var X = x + 3.2 * Math.Pow(t, 1.4) * Math.Sin(n / 14.0 + x / 17.0 - t * 1.4) + 1.5 * Math.Sin(k / 9.0 + i);
                var s = Softly(p, X, k, 1);
                p.Put(X, k, near ? Tone.E4 : Tone.F4, s);
                if (Bits(k, i) < 0.4 + (near ? 0.06 : 0))
                {
                    var r = (near ? 3 : 2) * (1.05 - t * 0.55);
                    var u = X + (Bits(k, i + 20) - 0.5) * 3.4;
                    var a = Softly(p, u, k, r);
                    if (near)
                    {
                        Form(p, u, k, r, 0, (g, v, _, _) =>
                        {
                            var d = Dist(g, v);
                            return d > r ? Tone.None : d < 0.7 ? (k % 2 != 0 ? Tone.E3 : Tone.E9) : g + v > r * 0.45 ? (g > 0.5 * r ? Tone.E3 : Tone.E2) : g + v < -r * 0.45 ? Tone.E0 : k % 3 != 0 ? Tone.E2 : Tone.E1;
                        }, a);
                    }
                    else Form(p, u, k, r, 0, (g, v, _, _) => Dist(g, v) > r ? Tone.None : g + v > 0.6 ? Tone.F3 : Tone.F2, a);
                }
            }
        }
        ReadOnlySpan<(int, double)> list = [(w - 52, 0.3), (w - 36, 0.44), (w - 22, 0.36), (w - 8, 0.66), (76, 0.16), (58, 0.1), (8, 0.42), (22, 0.2)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, l) = list[i];
            Twig(x, l, i, false);
        }
        Tree([(w - 34, sea / K, 9), (w - 52, sea / K + 3, 9), (w - 14, sea / K - 1, 10), (w + 2, sea / K - 5, 11), (w - 24, sea / K + 5, 9), (w - 66, sea / K + 6, 9), (3, sea / K - 1, 11), (18, sea / K + 5, 9)], [Tone.E2, Tone.E2, Tone.E2, Tone.E1, Tone.E0], 3);
        for (var i = 0; i < 60; i++)
        {
            var x = i % 4 != 0 ? w - 70 + Bits(i, 51) * 72 : Bits(i, 51) * 26;
            var y = Bits(i, 52) * (5 + 6 * Clamp((x - w + 50) / 50));
            if (i % 3 != 0) p.Box(x, y, 2, 1, i % 3 == 1 ? Tone.E0 : Tone.E3);
            else Petals(p, x, y, 2.4, i, 5, (Tone.E3, Tone.E1, Tone.E0, Tone.E3));
        }
        ReadOnlySpan<(int, double)> list2 = [(w - 45, 0.22), (w - 31, 0.52), (w - 15, 0.42), (w - 2, 0.78), (2, 0.6), (15, 0.16), (w - 66, 0.08)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, l) = list2[i];
            Twig(x, l, i + 40, true);
        }
        for (var i = 0; i < 20; i++)
        {
            var q = Mod(n * (0.7 + 0.4 * Bits(i, 6)) + i * 17, 150);
            var x = w + 6 - Bits(i, 7) * 60 - q * 0.75 + 5 * Math.Sin(q / 9 + i);
            var y = -4 + q * 0.55 + 3 * Math.Sin(q / 7 + i);
            var s = Softly(p, x, y, 2);
            var f = Mod(q, 14) < 7;
            p.Put(x, y, Tone.E2, s);
            p.Put(x + 1, y, f ? Tone.E0 : Tone.E2, s);
            p.Put(x + (f ? 1 : 0), y + (f ? 1 : -1), Tone.E3, s);
        }
    }

    // Boba: close up on a glass of milk tea. Milk sinks through the tea in slow veils, pearls bounce, some go up the straw.
    internal static void Bobaglass(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.85 : 1;
        var V = new List<double>();
        var W4 = Ceil(w / 4.0) + 1;
        for (var y = 0; y < h + 4; y += 4)
        {
            for (var i = 0; i < W4; i++)
            {
                var x = i * 4;
                var a = Noise(x / 21.0 + 3, y / 27.0 - n / 70.0);
                var b = Noise(x / 13.0 + a * 3.4, y / 24.0 - n / 46.0 + a * 2.2);
                V.Add(1.06 - (double)y / h * 0.95 + (b - 0.5) * 1.25 + (Math.Abs(b - 0.5) < 0.05 ? 0.16 : 0));
            }
        }
        Pixels(p, w, h, (x, y) =>
        {
            var i = (y >> 2) * W4 + (x >> 2);
            var f = (x & 3) / 4.0;
            var g = (y & 3) / 4.0;
            var v = (V[i] * (1 - f) + V[i + 1] * f) * (1 - g) + (V[i + W4] * (1 - f) + V[i + W4 + 1] * f) * g;
            return Ramp(Clamp(v * 0.8), [Tone.E4, Tone.E3, Tone.E2, Tone.E2, Tone.None, Tone.E1, Tone.E0], x, y, 0.9);
        });
        // Foam at the top with small bubbles.
        for (var x = 0; x < w; x++)
        {
            var d = 3.5 + 2.2 * Math.Sin(x / 11.0 + n / 33.0) + 1.6 * Math.Sin(x / 5.3 - n / 27.0);
            for (var y = 0; y < d; y++) p.Put(x, y, y > d - 1.3 ? Tone.E1 : Tone.E0);
        }
        for (var i = 0; i < 26; i++)
        {
            var x = Bits(i, 1) * w;
            var y = Bits(i, 2) * 4;
            var r = 1 + Bits(i, 3) * 1.4;
            if (Mod(n + i * 17, 120) < 100)
            {
                Form(p, x, y, r + 0.6, 0, (u, v, _, _) =>
                {
                    var d = Dist(u, v);
                    return d > r + 0.4 ? Tone.None : d > r - 0.6 ? Tone.E2 : Tone.E0;
                });
                p.Put(x - r * 0.3, y - r * 0.3, Tone.S);
            }
        }
        // Ice: clear blocks that turn a little.
        void Ice(int x, double y, double r, double a, int i)
        {
            var Y = y + 1.4 * Math.Sin(n / 17.0 + i);
            var g = a + 0.09 * Math.Sin(n / 23.0 + i);
            var so = Softly(p, x, Y, r);
            Form(p, x, Y, r * 1.5, g, (u, v, X, Yy) =>
            {
                var m = Math.Max(Math.Abs(u), Math.Abs(v));
                var k = Dist(Math.Max(0, Math.Abs(u) - r + 3), Math.Max(0, Math.Abs(v) - r + 3));
                if (k > 3) return Tone.None;
                if (m > r - 1.3 || k > 2) return u + v < 0 ? Tone.S : Tone.E1;
                if (Math.Abs(u + v + r * 0.7) < 1 && u < r * 0.2 && v < r * 0.2) return Tone.S;
                if (m > r - 3.2 && u + v > r * 0.6) return Tone.E2;
                return Ramp(Clamp(0.45 - (u - v * 0.4) / r * 0.4), [Tone.None, Tone.E1, Tone.E0], X, Yy, 0.9);
            }, so);
        }
        Ice(w - 52, h * 0.17, 8 * K, 0.4, 0);
        Ice(w - 66, h * 0.06, 7 * K, -0.3, 3);
        Ice(w - 4, h * 0.26, 8.5 * K, 0.25, 5);
        Ice(8, h * 0.6, 7 * K, 0.6, 7);
        // A pearl: dark, chewy, with a shine on top and a warm rim from below.
        void Pearl(double x, double y, double r, Tone so = Tone.None)
        {
            Form(p, x, y, r, 0, (u, v, X, Y) =>
            {
                var d = Dist(u, v) / r;
                if (d > 1) return Tone.None;
                if (Math.Max(Math.Abs(u + r * 0.36), Math.Abs(v + r * 0.44) * 1.3) < r * 0.21) return r > 4 ? Tone.E1 : Tone.E7;
                if (d > 0.72 && u + v > r * 0.5) return Tone.E7;
                return Ramp(Clamp(0.44 - (u * 0.45 + v * 0.62) / r * 0.42), [Tone.E6, Tone.E6, Tone.E5, Tone.E5, Tone.E4], X, Y, 0.8);
            }, so);
        }
        // Pearls that rise, turn over and sink again.
        ReadOnlySpan<(int, int, double)> list = [(22, 0, 4.6), (50, 50, 5), (70, 96, 4.4), (w - 13, 30, 5), (94, 130, 5.4), (w - 47, 76, 4.4)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, o, r) = list[i];
            var q = Mod(n * 0.62 + o, 170) / 170;
            var up = Math.Pow(Math.Sin(Math.PI * q), 1.3) * (0.44 + 0.16 * (i % 3));
            var X = x + 4 * Math.Sin(q * 9 + i);
            var Y = h - 8 - up * h;
            Pearl(X, Y, r * K, Softly(p, X, Y, r));
            if (Softly(p, X, Y + 6, 2) == Tone.None && q < 0.5 && up > 0.08)
                for (var k = 1; k < 5; k++) p.Put(X + Math.Sin(k * 2 + n / 3.0) * 2, Y + r + k * 2, Tone.E1);
        }
        // The heap at the bottom, back row first.
        (double, int, double)[] heap = [(4, 13, 6), (17, 12, 6), (31, 11, 5.6), (44, 13, 6), (58, 11, 5.6), (71, 12, 6), (84, 13, 5.6), (97, 12, 6), (110, 13, 5.8), (124, 14, 6), (136, 13, 6), (-1, 4, 6.6), (11, 3, 7), (25, 4, 6.8), (38, 3, 7), (51.5, 4, 6.6), (65, 3, 7), (78, 4, 6.8), (91, 3, 7), (104, 4, 7), (118, 4, 7.2), (132, 3, 7)];
        for (var i = 0; i < heap.Length; i++)
        {
            var (x, y, r) = heap[i];
            var hop = Mod(n + i * 37, 150);
            var j = hop < 12 ? Math.Sin(hop / 12 * Math.PI) * 2.4 : 0;
            if (i < 11) Form(p, x, h - y * K, r * K + 1.2, 0, (u, v, X, Y) => v < 0 && Dist(u, v) > r * K && Grain(X, Y) < 0.6 ? Tone.E4 : Tone.None);
            Pearl(x + 0.5 * Math.Sin(n / 19.0 + i), h - y * K - j, r * K);
        }
        // The straw, clear, with pearls inside on their way up.
        double Sx(double y) => w - 24 - (y - h * 0.5) * 0.24;
        var S = 7 * K;
        for (var y = 0; y < h - 5; y++)
        {
            var c = Sx(y);
            for (var u = -S; u <= S; u++)
            {
                var x = Round(c + u);
                var e = S - Math.Abs(u);
                p.Put(x, y, e < 1 ? (u < 0 ? Tone.E0 : Tone.E3) : e < 2.1 ? (u < 0 ? Tone.E8 : Tone.D8) : u < -S * 0.45 && u > -S * 0.7 ? Tone.S : u > S * 0.62 ? Tone.F8 : Grain(x, y) < 0.5 - (double)y / h * 0.3 ? Tone.E0 : Tone.E1);
            }
        }
        for (var i = 0; i < 4; i++)
        {
            var q = Mod(n * 0.9 + i * 27, 108);
            var y = h - 2 - q * 0.9;
            if (y > -8) Pearl(Sx(y) + 0.8 * Math.Sin(q / 5), y, 4.6 * K);
        }
        for (var y = 0; y < h - 5; y++)
        {
            if (Mod(y + n, 40) > 6) p.Put(Sx(y) - S * 0.58, y, Tone.S);
        }
        // The straw stands in the heap: a few pearls lie in front of its end.
        ReadOnlySpan<(double, double, double)> list2 = [(7.5, 14, 5.2), (-7.5, 11.5, 5.4), (-0.5, 9, 5.2), (5.5, 4.5, 6.4), (-5.5, 2, 6.8)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (u, v, r) = list2[i];
            var y = h - v * K;
            var x = Sx(y) + u * K + 0.5 * Math.Sin(n / 19.0 + i * 1.3);
            Pearl(x, y, r * K);
        }
        for (var i = 0; i < 22; i++)
        {
            var q = Mod(n * (0.4 + 0.4 * Bits(i, 3)) + i * 9, h);
            var x = Bits(i, 1) * w + 2 * Math.Sin(q / 5 + i);
            var y = h - q;
            p.Put(x, y, Tone.E0, Softly(p, x, y, 1));
            if (i % 4 == 0) p.Put(x + 1, y + 1, Tone.E2, Softly(p, x, y, 1));
        }
    }

    // Rainy Night: rain runs down the window, the lights of the street are out of focus. Inside a cat sleeps next to a hot cup.
    internal static void Rainsill(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.85 : 1;
        var sill = h - 7;
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 0.62 + 0.42 * Clamp((x - 40) / 98.0) - 0.16 + 0.06 * Math.Sin(x / 13.0 + n / 50.0);
            return q > 0 ? Ramp(Clamp(q), [Tone.None, Tone.E7, Tone.E7, Tone.E6], x, y, 1) : Tone.None;
        });
        // Lights out of focus: round and soft, they fade out at the edge. They breathe, and one changes like a traffic light.
        ReadOnlySpan<(int, double, int, int)> list = [(w - 30, 0.3, 11, 1), (w - 9, 0.14, 8, 0), (w - 47, 0.1, 7, 0), (w - 8, 0.46, 9, 1), (w - 47, 0.56, 8, 0), (70, 0.7, 8, 1), (18, 0.66, 9, 0), (60, 0.2, 5, 1), (6, 0.4, 6, 1), (w - 22, 0.62, 7, 0), (88, 0.84, 7, 0)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y0, r, warm) = list[i];
            var y = y0 * h;
            var l = 0.5 + 0.5 * Math.Sin(n / 21.0 + i * 2.1);
            var so = Softly(p, x, y, r);
            Tone[] A = warm != 0 ? [Tone.None, Tone.F3, Tone.E3, Tone.D2, Tone.E2] : [Tone.None, Tone.E7, Tone.F6, Tone.F6, Tone.E6];
            Form(p, x, y, r + 1, 0, (u, v, X, Y) =>
            {
                var d = Dist(u + r * 0.12, v + r * 0.12) / (r + 1);
                return d > 1 ? Tone.None : Ramp(Clamp((1 - Math.Pow(d, 1.35)) * (0.98 + l * 0.22)), A, X, Y, 1.7);
            }, so);
        }
        // Small drops sit on the glass, one or two pixels with the light in them.
        for (var i = 0; i < 74; i++)
        {
            var x = Bits(i, 31) * w;
            var y = Bits(i, 32) * (sill - 2);
            var r = Bits(i, 33);
            var c = Mod(n + i * 29, 400);
            var s = Softly(p, x, y, 1);
            if (c > 340) continue;
            p.Put(x, y, r > 0.86 ? Tone.E9 : r > 0.4 ? Tone.E4 : Tone.E5, s);
            if (r > 0.55) p.Put(x, y + 1, Tone.E5, s);
        }
        // A few run: they stop, gather, and go on. The wet trail shows behind them.
        for (var i = 0; i < 9; i++)
        {
            var span = 150;
            var m = n * (0.8 + 0.3 * Bits(i, 42)) + i * 41;
            var c = Floor(m / span);
            var q = Mod(m, span);
            var x0 = (i * 0.618034 + Bits(i, c + 43) * 0.2) % 1 * w;
            var y = ((q + 9 * Math.Sin(q / 8.5)) * 0.62) - 6;
            double X(double v) => x0 + 1.6 * Math.Sin(v / 9 + i);
            for (var v = Math.Max(0, Round(y) - 26); v < y; v++)
            {
                var f = (y - v) / 26;
                if (Grain(Round(X(v)), v) > f) p.Put(X(v), v, f < 0.3 ? Tone.E5 : Tone.E6, Softly(p, X(v), v, 1));
            }
            if (y < sill)
            {
                var s = Softly(p, X(y), y, 1);
                p.Put(X(y), y - 1, Tone.E5, s);
                p.Put(X(y), y, Tone.E4, s);
                p.Put(X(y), y + 1, Tone.E9, s);
            }
        }
        // The window: a bar on the right, the sill below, warm from the candle.
        var cx = w - 15;
        double Warm(int x, int y) => Clamp(1 - Dist((x - cx) / 74.0, (y - h + 16) / 30.0) + 0.05 * Math.Sin(n / 3.0) * Math.Sin(n / 7.3));
        Halo(p, cx, sill - 10 * K, 27 + Math.Sin(n / 3.0), [Tone.F3, Tone.F2, Tone.E2], 0.95);
        for (var y = sill; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - sill;
                p.Put(x, y, v < 1 ? (Warm(x, y) > 0.35 ? Tone.E0 : Warm(x, y) > 0.1 ? Tone.E1 : Tone.E2) : v == 3 ? Tone.E8 : Ramp(Clamp(0.22 + Warm(x, y) * 0.9 - v * 0.03 + (Noise(x / 9.0, y) - 0.5) * 0.3), [Tone.E8, Tone.E3, Tone.E3, Tone.E2, Tone.E1], x, y, 0.8));
            }
        }
        // The cat, asleep. Its side goes up and down, an ear twitches, the tail tip moves.
        {
            var X = 45;
            var br = 0.5 * Math.Sin(n / 11.0);
            var rx = 17 * K;
            var ry = (11.5 + br) * K;
            var tw = Mod(n, 97) < 4 ? 1 : 0;
            Tone[] T = [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E0];
            Form(p, X, sill, 20, 0, (u, v, x, y) =>
            {
                if (v > 0.4) return Tone.None;
                var U = u / rx;
                var d = U * U + Square(v / ry);
                if (d > 1) return Tone.None;
                var st = Math.Sin(u * 0.62 + v * 0.18) > 0.62 && v < -ry * 0.42 && v > -ry * 0.98;
                return Ramp(Clamp(0.52 + U * 0.22 - v / ry * 0.34 - (st ? 0.26 : 0) - (Math.Abs(Dist(u - 8 * K, v + 1) - 6.5 * K) < 0.9 && u < 9 * K && v > -6 * K ? 0.22 : 0)), T, x, y, 0.8);
            });
            var hx = X - 12 * K;
            var hy = sill - 5.4 * K;
            var r = 6.6 * K;
            foreach (var (u, v, a2) in (ReadOnlySpan<(double, double, double)>)[(-4.2, -5.2, -0.35), (3.2, -5.8, 0.25 + tw * 0.3)])
                Form(p, hx + u * K, hy + v * K, 5, a2, (s, t, _, _) => t > -3 * K && t < 3 && Math.Abs(s) < (t + 3 * K) * 0.55 ? (Math.Abs(s) < (t + 1 * K) * 0.3 ? Tone.E3 : Tone.E1) : Tone.None);
            Form(p, hx, hy, r + 2, 0, (u, v, x, y) =>
            {
                var d = Square(u / (r * 1.12)) + Square(v / (r * 0.86));
                if (d > 1) return Tone.None;
                if (v < -r * 0.35 && Math.Abs(Mod(u + 1, 3) - 1) < 0.5 && Math.Abs(u) < 4) return Tone.E2;
                return Ramp(Clamp(0.6 + u / r * 0.12 - v / r * 0.3 - (d > 0.8 && u > 0 ? 0.3 : 0)), [Tone.E2, Tone.E1, Tone.E1, Tone.E0], x, y, 0.7);
            });
            var a = Round(hx);
            var b = Round(hy);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-4, 0), (-3, 1), (-2, 0), (2, 0), (3, 1), (4, 0)]) p.Put(a + u, b + v, Tone.E8);
            p.Put(a, b + 1, Tone.E3);
            p.Put(a - 1, b + 2, Tone.E3);
            p.Put(a + 1, b + 2, Tone.E3);
            p.Box(a - 6, b + 2, 2, 1, Tone.E0);
            p.Box(a + 5, b + 2, 2, 1, Tone.E0);
            for (var k = 0; k < 24; k++)
            {
                var t = k / 23.0;
                var x = X + 16 * K - t * 21 * K;
                var y = sill - 1.6 - 1.4 * Math.Sin(t * Math.PI) - (t > 0.8 ? (t - 0.8) * 9 * (1 + 0.6 * Math.Sin(n / 7.0)) : 0);
                Ball(p, x, y, 1.9, 1.9, t > 0.84 ? [Tone.E0, Tone.E0] : Floor(k / 3.0) % 3 == 2 ? [Tone.E3, Tone.E2] : [Tone.E2, Tone.E1, Tone.E1]);
            }
        }
        // Books, a cup with steam, and a candle in a glass.
        ReadOnlySpan<(int, int, int, (Tone, Tone, Tone))> list2 = [(w - 57, 24, 4, (Tone.D5, Tone.E5, Tone.E4)), (w - 55, 21, 4, (Tone.E3, Tone.E2, Tone.E1))];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, l, t, T) = list2[i];
            var y = sill - 4 * (i + 1);
            p.Box(x, y, l, t, T.Item2);
            p.Box(x, y, l, 1, T.Item3);
            p.Box(x, y + 3, l, 1, T.Item1);
            p.Box(x + l - 3, y + 1, 3, 2, Tone.E0);
            p.Box(x + 3, y, 1, 4, T.Item1);
        }
        var mx = w - 46;
        var my = sill - 8;
        Form(p, mx + 5, my - 4, 4, 0, (u, v, _, _) =>
        {
            var d = Dist(u, v);
            return d < 3.6 && d > 1.9 ? Tone.E4 : Tone.None;
        });
        for (var v = 0; v < 9; v++)
        {
            for (var u = -5; u <= 5; u++)
            {
                if (v < 8 || Math.Abs(u) < 4) p.Put(mx + u, my - 8 + v - 1, v < 1 ? (Math.Abs(u) < 4 ? Tone.E3 : Tone.E9) : Ramp(Clamp(0.35 + u / 12.0), [Tone.E5, Tone.E4, Tone.E9], mx + u, my + v));
            }
        }
        foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-1, -5), (1, -5), (-2, -4), (-1, -4), (0, -4), (1, -4), (2, -4), (-1, -3), (0, -3), (1, -3), (0, -2)]) p.Put(mx - 1 + u, my + v, Tone.E1);
        for (var k = 0; k < 26; k++)
        {
            var t = k / 26.0;
            foreach (var s in (ReadOnlySpan<int>)[0, 1])
            {
                var x = mx - 2 + s * 4 + (1 + t * 3) * Math.Sin(k / 4.2 - n / 6.0 + s * 2);
                var y = my - 11 - k;
                if (Grain(Round(x), y) > t * 0.9 && Mod(k - n + s * 9, 22) < 17)
                {
                    p.Put(x, y, t < 0.4 ? Tone.E9 : Tone.E4, Softly(p, x, y, 1));
                    p.Put(x + 1, y, Tone.E4, Softly(p, x, y, 1));
                }
            }
        }
        {
            var f = Math.Sin(n / 2.3) * 0.6 + Math.Sin(n / 5.0);
            var y = sill - 8 * K;
            for (var v = -4; v < 9 * K; v++)
            {
                for (var u = -5; u <= 5; u++)
                    p.Put(cx + u, y + v - 1, Math.Abs(u) > 4 ? (u < 0 ? Tone.E9 : Tone.L1) : v < 1 ? Or((Math.Abs(u) > 3 || v < -3 ? Tone.E2 : Tone.None), Tone.E2) : Ramp(Clamp(0.95 - v / 12.0), [Tone.E2, Tone.E1, Tone.E0], cx + u, y + v));
            }
            Form(p, cx + f * 0.4, y - 4, 6, f * 0.12, (u, v, _, _) =>
            {
                var W = v > 1 ? 2.3 - (v - 1) * 0.5 : 2.3 * (1 + (v - 1) / 6.5);
                return v > 4 || Math.Abs(u) > W || W < 0 ? Tone.None : Math.Abs(u) < W - 1 && v > -1.5 ? Tone.S : Tone.E0;
            });
        }
    }

    // Celestial: an old star chart. A golden sun dreams, and planets go around it on lines with marks, lit from its side.
    internal static void Sunchart(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.82 : 1;
        var sx = 21;
        var sy = h - 16 * K;
        var Q = 0.6;
        var T = Still<Tone>(p, "sunchart", w, h, (x, y) =>
        {
            var d = (x - 74) * 0.52 + (y - h * 0.42) * 0.85 - 10 * Noise(x / 17.0, y / 15.0);
            var m = 1 - Math.Abs(d) / 25 + 0.7 * (Noise(x / 8.0, y / 7.0) - 0.5) + 0.3 * (Noise(x / 3.0, y / 3.0) - 0.5);
            var g = 0.95 - Dist(x - sx, (y - sy) / 0.8) / 46;
            return m > 0 && m * 0.8 > g ? Ramp(Clamp(m * 0.8), [Tone.None, Tone.E7, Tone.E7, Tone.E6], x, y, 1) : g > 0 ? Ramp(Clamp(g), [Tone.None, Tone.E7, Tone.E6, Tone.E6], x, y, 1) : Tone.None;
        });
        Pixels(p, w, h, (x, y) => T[y * w + x]);
        for (var i = 0; i < 90; i++)
        {
            var a = Bits(i, 1);
            var x = i % 3 != 0 ? Bits(i, 2) * w : 74 + (a - 0.5) * 120;
            var y = i % 3 != 0 ? Bits(i, 3) * h : h * 0.42 - (a - 0.5) * 73 + (Bits(i, 4) - 0.5) * 26;
            var b = Math.Sin(n / 10.0 + i * 1.9);
            if (b > -0.4) p.Put(x, y, b > 0.6 ? Tone.E0 : i % 4 != 0 ? Tone.E5 : Tone.E4);
            if (i % 17 == 0 && b > 0.6) Glint(p, x, y, b > 0.9 ? 3 : 2, Tone.E4, Tone.E0);
        }
        // Star signs that draw themselves, line after line.
        foreach (var (P, o) in (ReadOnlySpan<((int, int)[], int)>)[([(w - 40, 5), (w - 29, 12), (w - 20, 7), (w - 8, 15), (w - 12, 26), (w - 24, 23), (w - 29, 12)], 0), ([(64, h - 6), (73, h - 13), (84, h - 9), (93, h - 15), (104, h - 5)], 90)])
        {
            var q = Mod(n + o, 200);
            var l = q < 70 ? q / 70 : q < 170 ? 1 : 1 - (q - 170) / 30;
            var m = l * (P.Length - 1);
            var list = P[1..];
            for (var i = 0; i < list.Length; i++)
            {
                var (X, Y) = list[i];
                var (x, y) = P[i];
                var t = Clamp(m - i);
                var c = Round(Dist(X - x, Y - y) * t);
                for (var k = 2; k < c - 1; k++)
                {
                    if (k % 3 != 0) p.Put(x + (X - x) / Dist(X - x, Y - y) * k, y + (Y - y) / Dist(X - x, Y - y) * k, Tone.E5);
                }
            }
            for (var i = 0; i < P.Length; i++)
            {
                var (x, y) = P[i];
                var on = m >= i;
                p.Put(x, y, on ? Tone.E0 : Tone.E5);
                if (on) Glint(p, x, y, i % 2 != 0 ? 1 : m - i < 0.4 && q < 70 ? 3 : 2, Tone.E4, Tone.E0);
            }
        }
        {
            var q = Mod(n + 40, 230);
            if (q < 18)
                for (var k = 0; k < 20; k++) p.Put(w + 4 - q * 5 + k, 28 + q * 0.9 - k * 0.18, k < 2 ? Tone.E0 : k < 9 ? Tone.E1 : Tone.E2);
        }
        // Orbits with small marks, brighter near the planets.
        int[] R = [30, 49, 71, 96, 121];
        for (var i = 0; i < R.Length; i++)
        {
            var r = R[i];
            var c = r * 5;
            for (var k = 0; k < c; k++)
            {
                var a = (double)k / c * 2 * Math.PI;
                var x = sx + r * Math.Cos(a);
                var y = sy + r * Q * Math.Sin(a);
                if (x > -1 && x < w + 1 && y > -1 && y < h + 1) p.Put(x, y, i % 2 != 0 ? Or((k % 5 < 3 ? Tone.E6 : Tone.None), Tone.E7) : Tone.E6);
            }
            for (var k = 0; k < 48; k++)
            {
                var a = k / 48.0 * 2 * Math.PI + n * 0.0011 * (i % 2 != 0 ? 1 : -1);
                var x = sx + r * Math.Cos(a);
                var y = sy + r * Q * Math.Sin(a);
                if (k % 6 == 0)
                {
                    p.Put(x, y, Tone.E1);
                    p.Put(x + 1, y, Tone.E2);
                    p.Put(x - 1, y, Tone.E2);
                    p.Put(x, y - 1, Tone.E2);
                    p.Put(x, y + 1, Tone.E2);
                }
                else p.Put(x, y, Tone.E2);
            }
        }
        // Planets. The side to the sun is light.
        void Planet(double x, double y, double r, Tone[] T, int kind, int i)
        {
            var d = Or(Dist(x - sx, y - sy), 1);
            var lx = (sx - x) / d;
            var ly = (sy - y) / d;
            var so = Softly(p, x, y, r + 1);
            if (so == Tone.None && r > 5) Halo(p, x, y, r * 1.7, [Tone.E7, Tone.E6]);
            void Ring(bool front)
            {
                for (var k = 0; k < 90; k++)
                {
                    var a = k / 90.0 * 2 * Math.PI;
                    if (Math.Sin(a) > 0 != front) continue;
                    ReadOnlySpan<double> list2 = [1.55, 1.8];
                    for (var m = 0; m < list2.Length; m++)
                    {
                        var q = list2[m];
                        var u = r * q * Math.Cos(a);
                        var v = r * q * 0.3 * Math.Sin(a);
                        p.Put(x + u * 0.96 - v * 0.28, y + v * 0.96 + u * 0.28, m != 0 ? Tone.E2 : Tone.E0, so);
                    }
                }
            }
            if (kind == 1) Ring(false);
            Form(p, x, y, r, 0, (u, v, X, Y) =>
            {
                var e = Dist(u, v) / r;
                if (e > 1) return Tone.None;
                var l = 0.5 + 0.55 * (u * lx + v * ly) / r + 0.1 * (1 - e);
                var b = v * 0.94 - u * 0.3;
                if (kind == 0) l += 0.13 * Math.Sin(b * 6.3 / r + 0.8 * Math.Sin(u / r * 2 + n / 40.0));
                if (kind == 1) l += 0.09 * Math.Sin(b * 9 / r);
                if (kind == 2) l -= Noise((u + n * 0.05) / 2.2 + i * 9, v / 2.2) > 0.62 ? 0.18 : 0;
                return Ramp(Clamp(l), T, X, Y, 0.7);
            }, so);
            if (kind == 1) Ring(true);
            if (kind == 3)
            {
                var a = n / 13.0 + i;
                var X = x + r * 2 * Math.Cos(a);
                var Y = y + r * 0.8 * Math.Sin(a);
                if (Math.Sin(a) > 0 || Math.Abs(Math.Cos(a)) > 0.5) Ball(p, X, Y, 1.6, 1.6, [Tone.E6, Tone.E4, Tone.E0], lx, ly, so);
            }
        }
        Tone[] BLUE = [Tone.E9, Tone.E7, Tone.E6, Tone.E5, Tone.E4, Tone.E0];
        Tone[] GOLD = [Tone.E9, Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        Tone[] ROSE = [Tone.E9, Tone.E3, Tone.D8, Tone.E8, Tone.L8];
        Tone[] PALE = [Tone.E9, Tone.E6, Tone.E5, Tone.E4, Tone.E0];
        ReadOnlySpan<(int, double, Tone[], int, double, double)> list3 = [(3, 6, PALE, 3, 0.0075, 2.8), (3, 7, BLUE, 1, 0.0075, 4.72), (4, 8, GOLD, 1, 0.0048, 4.7), (4, 6, PALE, 2, 0.0048, 3.05), (1, 3.6, PALE, 2, 0.021, 0.1), (1, 2.8, ROSE, 2, 0.021, 3.2), (2, 5.2, ROSE, 3, 0.0125, 5.4), (2, 4.2, PALE, 2, 0.0125, 1.9), (3, 8, GOLD, 1, 0.0075, 5.72), (3, 6.5, BLUE, 0, 0.0075, 1.6), (3, 5.5, ROSE, 2, 0.0075, 3.7), (4, 9, BLUE, 0, 0.0048, 0.13), (4, 5, PALE, 3, 0.0048, 5.55), (4, 7, GOLD, 0, 0.0048, 2.2), (4, 7, ROSE, 1, 0.0048, 3.9)];
        for (var i = 0; i < list3.Length; i++)
        {
            var (o, r, T2, k, v, a0) = list3[i];
            var a = a0 + n * v;
            var x = sx + R[o] * Math.Cos(a);
            var y = sy + R[o] * Q * Math.Sin(a);
            if (x > -20 && x < w + 20 && y > -20 && y < h + 20) Planet(x, y, r * K, T2, k, i);
        }
        // The sun: straight and curly rays in turn, a sleeping face.
        var S = 10.5 * K;
        var turn = n / 70.0;
        Halo(p, sx, sy, 25 * K, [Tone.E6, Tone.E3, Tone.E2]);
        Form(p, sx, sy, S * 1.75, 0, (u, v, X, Y) =>
        {
            var d = Dist(u, v);
            var g = Math.Atan2(v, u);
            if (d < S) return Ramp(Clamp(0.66 - (u * 0.5 + v * 0.6) / S * 0.42), [Tone.E2, Tone.E1, Tone.E1, Tone.E0], X, Y, 0.8);
            if (d < S + 1.3) return Tone.E2;
            var k = (g + turn + (d - S) * 0.022) / (Math.PI / 8);
            var i = Round(k);
            var f = Math.Abs(k - i);
            var span = (i & 1) != 0 ? 1.42 : 1.7 + 0.05 * Math.Sin(n / 6.0 + i);
            var W = 0.5 * (1 - (d - S) / (S * (span - 1)));
            return f < W ? (k > i ? Tone.E2 : (i & 1) != 0 ? Tone.E1 : Tone.E0) : Tone.None;
        });
        {
            var a = sx;
            var b = Round(sy);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-6, 0), (-5, 1), (-4, 1), (-3, 0), (3, 0), (4, 1), (5, 1), (6, 0)]) p.Put(a + u, b + v - 1, Tone.E3);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(0, 0), (0, 1), (1, 2), (0, 2)]) p.Put(a + u, b + v, Tone.E2);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-2, 4), (-1, 5), (0, 5), (1, 5), (2, 4)]) p.Put(a + u, b + v, Tone.E3);
            p.Box(a - 7, b + 2, 3, 2, Tone.E8);
            p.Box(a + 5, b + 2, 3, 2, Tone.E8);
        }
    }

    // Moon Rabbit: the ground of the moon rises over the whole bubble. All its phases walk along the sky above it, and a rabbit watches them.
    internal static void Moonrise(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        var R = 104;
        var cx = w - 32;
        var cy = h + R - 29 * K;
        var C = new List<(double, double, double, double)>();
        for (var i = 0; i < 40; i++)
        {
            var lon = Bits(i, 1) * 2 * Math.PI + n * 0.0011;
            var lat = (Bits(i, 2) - 0.28) * 1.7;
            var r = 0.045 + 0.13 * Math.Pow(Bits(i, 3), 2.4);
            var x = Math.Cos(lat) * Math.Sin(lon);
            var z = Math.Cos(lat) * Math.Cos(lon);
            var y = Math.Sin(lat);
            if (z > -0.2 && y > 0.45 && Math.Abs(x) < 0.99) C.Add((x, y, z, r));
        }
        var foot = Still<Tone>(p, "moonrise", w, h, (x, y) =>
        {
            var d = Dist(x - cx, y - cy);
            if (d <= R) return Tone.None;
            var q = 1 - (d - R) / 46;
            return q > 0 ? Ramp(q * q * 0.95, [Tone.None, Tone.None, Tone.E5, Tone.E5, Tone.E4, Tone.E3], x, y, 1) : Tone.None;
        });
        Pixels(p, w, h, (x, y) =>
        {
            if (Dist(x - cx, y - cy) > R) return foot[y * w + x];
            var X = (double)(x - cx) / R;
            var Y = (cy - y) / R;
            var Z = Math.Sqrt(Math.Max(0, 1 - X * X - Y * Y));
            var l = 0.8 - (1 - Y) * 1.15 - X * 0.32 - (Z < 0.16 ? -0.25 : 0) + 0.34 * (Noise((x + n * 0.1) / 7, (y - Y * 9) / 3.4) - 0.5);
            foreach (var (a, c, e, r) in C)
            {
                var q = Math.Max(Math.Abs(X - a) * 0.7, 0) + 0;
                if (q > r) continue;
                var g = Dist(Dist(X - a, Y - c), Z - e) / r;
                if (g < 1)
                {
                    var s = ((X - a) * 0.75 - (Y - c) * 1.2) / r;
                    l = g > 0.72 ? (s > 0.1 ? 0.98 : s < -0.2 ? 0.24 : l) : 0.34 + s * 0.22;
                    break;
                }
                if (g < 1.22) l += (X - a) * 0.6 - (Y - c) < 0 ? 0.14 : -0.12;
            }
            return Ramp(Clamp(l), [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0], x, y, 0.8);
        });
        for (var i = 0; i < 70; i++)
        {
            var x = Bits(i, 5) * w;
            var y = Bits(i, 6) * h * 0.85;
            var b = Math.Sin(n / 11.0 + i * 1.7);
            if (b > -0.4 && Dist(x - cx, y - cy) > R + 4)
            {
                p.Put(x, y, b > 0.55 ? Tone.E0 : i % 3 != 0 ? Tone.E3 : Tone.E2);
                if (i % 12 == 0 && b > 0.6) Glint(p, x, y, b > 0.9 ? 3 : 2, Tone.E2, Tone.E0);
            }
        }
        {
            var s = Mod(n + 30, 190);
            if (s < 15)
            {
                for (var k = 0; k < 15; k++)
                {
                    var x = 40 + s * 6 - k;
                    var y = 1 + s * 1.1 - k * 0.2;
                    p.Put(x, y, k < 2 ? Tone.E0 : k < 7 ? Tone.E2 : Tone.E4);
                }
            }
        }
        // The phases, on a thin line, from new to full and back.
        var A = R + 21 * K;
        var step = 0.158;
        var m = n * 0.0016 / step;
        var first = Floor(m);
        for (var a = -1.1; a < 0.5; a += 0.018) p.Put(cx + A * Math.Sin(a), cy - A * Math.Cos(a), Tone.E5);
        for (var k = -7; k < 4; k++)
        {
            var i = k - first;
            var a = (k + m - first) * step;
            var x = cx + A * Math.Sin(a);
            var y = cy - A * Math.Cos(a);
            var near = Clamp(1 - Math.Abs(a + 0.02) / 0.5);
            var r = (4.4 + 2.6 * near) * K;
            var f = Mod(i + 4, 8) / 8;
            var so = Softly(p, x, y, r);
            var full = 1 - Math.Abs(f - 0.5) * 2;
            if (so == Tone.None && full > 0.2) Halo(p, x, y, r + 2 + full * 6, full > 0.4 ? [Tone.E5, Tone.E4, Tone.E3] : [Tone.E5, Tone.E5]);
            Form(p, x, y, r, 0.25, (u, v, X, Y) =>
            {
                var d = Dist(u, v);
                if (d > r) return Tone.None;
                var edge = Math.Sqrt(Math.Max(0, r * r - v * v));
                var c = Math.Cos(f * 2 * Math.PI) * edge;
                var on = f <= 0.5 ? u > c : u < -c;
                if (!on) return d > r - 1 && u + v < 0 ? Tone.E4 : Grain(X, Y) < 0.3 ? Tone.E5 : Tone.E6;
                foreach (var (q, s, t) in (ReadOnlySpan<(double, double, double)>)[(-0.3, -0.3, 0.28), (0.36, 0.1, 0.24), (-0.1, 0.5, 0.22)])
                {
                    if (Dist(u / r - q, v / r - s) < t) return Tone.E2;
                }
                return Ramp(Clamp(0.7 - (u + v) / r * 0.3), [Tone.E2, Tone.E1, Tone.E0, Tone.E0], X, Y, 0.7);
            }, so);
        }
        // The rabbit. It looks up, now and then an ear turns or it hops.
        {
            var q = Mod(n, 140);
            var hop = q > 118 && q < 126 ? Math.Sin((q - 118) / 8 * Math.PI) * 3 : 0;
            var x = w - 47;
            var y = Round(cy - Math.Sqrt(R * R - Square(x + 5 - cx))) - 12 - hop;
            var ear = Mod(n, 53) < 4;
            Paint(p, ["..w..w.......", "..ws.ws......", ear ? ".wws.ws......" : "..ws.ws......", "..ws.ws......", "..wwwww......", ".wwwwwws.....", ".wkwwwws.....", ".pwwwwssww...", "..wwwsswwwww.", "..sssswwwwwws", "...wwwwwswwsw", "...wwwwswwwsw", "...ww.wwwwss."], x, y, c2 => c2 switch { 'w' => Tone.E0, 's' => Tone.E2, 'k' => Tone.E6, 'p' => Tone.E7, _ => Tone.None });
            if (hop == 0) p.Box(x + 3, y + 13, 10, 1, Tone.E4);
        }
        for (var i = 0; i < 18; i++)
        {
            var q = Mod(n * (0.14 + 0.2 * Bits(i, 13)) + i * 11, 50);
            var x = Bits(i, 11) * w + 4 * Math.Sin(q / 9 + i);
            var y = h - q;
            if (Mod(n + i * 7, 26) < 17) p.Put(x, y, i % 4 != 0 ? Tone.E0 : Tone.E7);
        }
    }

    // Picnic: a picnic under the apple tree. It is small and round, and one of its apples falls and rolls away.
    internal static void Ribbonorchard(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        Tone[] SKY = [Tone.V, Tone.None, Tone.None, Tone.E0, Tone.E0];
        Pixels(p, w, Round(h - 24 * K), (x, y) => Ramp(Clamp((double)y / h * 1.3 - 0.12 + 0.05 * Math.Sin(x / 19.0 + n / 50.0)), SKY, x, y, 1));
        foreach (var (o, y, r, v) in (ReadOnlySpan<(int, double, int, double)>)[(0, 0.09, 8, 0.07), (56, 0.52, 7, 0.1), (100, 0.16, 7, 0.06)])
        {
            var x = Mod(o + n * v, w + 50) - 25;
            var Y = y * h;
            Puffs(p, [(x - r * 1.1, Y + 2, r * 0.6), (x + r * 1.1, Y + 2, r * 0.7), (x, Y, r * 0.85)], [Tone.V, Tone.None, Tone.E0, Tone.E0], -0.5, -0.8);
        }
        // Hills, with rows of small apple trees.
        double G1(double x) => h - 27 * K + 2.5 * Math.Sin(x / 19 + 2);
        double G2(int x) => h - 19 * K + 2 * Math.Sin(x / 15.0);
        var top = h - Round(11 * K);
        for (var x = 0; x < w; x++)
        {
            for (var y = Round(G1(x)); y < top; y++)
            {
                var v = y - G1(x);
                var b = y - G2(x);
                p.Put(x, y, b < 0 ? (v < 1 ? Tone.F1 : Ramp(Clamp(0.8 - v / 11), [Tone.F3, Tone.F2, Tone.F2, Tone.F1], x, y, 1)) : b < 1 ? Tone.E1 : Ramp(Clamp(0.92 - b / 9 - (x > w - 52 && b > 2 ? 0.5 : 0)), [Tone.E3, Tone.E2, Tone.E2, Tone.E1], x, y, 1));
            }
        }
        for (var i = 0; i < 12; i++)
        {
            var x = i * 12.4 + Bits(i, 1) * 4;
            var y = G1(x) - 1 + (i % 2) * 3;
            var r = 4 + Bits(i, 2);
            p.Box(x, y, 1, 4, Tone.F6);
            Ball(p, x + 0.3 * Math.Sin(n / 14.0 + i), y - 3, r, r * 0.9, [Tone.F4, Tone.F3, Tone.F2, Tone.F1]);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-2, -2), (1, -4), (2, -1), (-1, -5)]) p.Put(x + u, y + v, Tone.U2);
        }
        var X = w - 19;
        // How far up the crown is: a small round tree, and in a low bubble its top is above the edge.
        var cy = top - (h < 60 ? 30 : 43);
        // The trunk: short and thick, with bark, wide at its foot, and a shadow on the grass.
        Oval(p, X - 4, top - 1, 25, 2.6 * K, Tone.E3);
        for (var y = cy; y < top + 1; y++)
        {
            var t = Clamp((y - top + 8) / 8.0);
            var l = X - 5.4 - t * t * 4;
            var r = X + 5.6 + t * t * 4;
            for (var x = Round(l); x <= r; x++)
                p.Put(x, y, Ramp(Clamp(0.92 - (x - l) / (r - l) * 0.95 + (Noise(x / 1.6, y / 6.0) - 0.5) * 0.5 - (y < cy + 24 * K ? 0.3 : 0)), [Tone.D6, Tone.E6, Tone.E6, Tone.E5, Tone.L5], x, y, 0.6));
        }
        // The crown: one fluffy ball, then single leaves on top.
        Tone[] L = [Tone.E4, Tone.E3, Tone.E2, Tone.E2, Tone.E1];
        double B(int i) => 0.7 * Math.Sin(n / 15.0 + i * 1.7);
        Puffs(p, Map<(int, int, double), (double, double, double)>([(0, -16, 10), (-14, -11, 9.5), (14, -10, 9.5), (-19, 1, 9.5), (18, 2, 10), (-12, 12, 9), (12, 12, 9), (0, 13, 9.5), (6, 2, 12), (-7, -2, 13)], (q, i) =>
        {
            var (u, v, r) = q;
            return (X + u * K + B(i), cy + v * K, r * K);
        }), L, -0.65, -0.7);
        for (var i = 0; i < 80; i++)
        {
            var u = -27 + Bits(i, 1) * 54;
            var v = -25 + Bits(i, 2) * 46;
            if (Dist(u / 26, (v + 1) / 22) > 1) continue;
            var x = X + u * K + B(i % 7);
            var y = cy + v * K;
            var l = -u / 40 - v / 34 + Bits(i, 3) * 0.9 - 0.25;
            p.Box(x, y, 2, 1, l > 0.35 ? Tone.E1 : l > 0 ? Tone.E2 : Tone.E4);
            p.Put(x + 1, y + 1, l > 0.35 ? Tone.E2 : Tone.E4);
        }
        void Apple(double x, double y, double r, double a, Tone so = Tone.None)
        {
            Form(p, x, y, r * 1.25, a, (u, v, X, Y) =>
            {
                var U = u / r;
                var V = v / r;
                var W = 1 - 0.16 * Square(Math.Max(0, V));
                var d = Dist(U / W, (V + (V < 0 ? 0.2 * Math.Exp(-U * U * 9) * -1 : 0)) * 1.06);
                if (d > 1 || (V < -0.7 && Math.Abs(U) < 0.22)) return Tone.None;
                if (r > 2.5 && Dist(U + 0.4, (V + 0.3) * 0.8) < 0.22) return r > 4 ? Tone.E0 : Tone.E7;
                return Ramp(Clamp(0.62 - U * 0.3 - V * 0.34), [Tone.E8, Tone.X, Tone.X, Tone.E7], X, Y, 0.7);
            }, so);
            var (s, c) = (Math.Sin(a), Math.Cos(a));
            p.Line(x + s * r * 0.7, y - c * r * 0.7, x + s * r * 1.3 + 1, y - c * r * 1.35, Tone.E6);
            if (r > 3)
            {
                p.Box(x + s * r + 2, y - c * r * 1.2, 2, 1, Tone.E2);
                p.Put(x + s * r + 3, y - c * r * 1.2 + 1, Tone.E3);
            }
        }
        ReadOnlySpan<(int, int, double)> list = [(-19, 4, 4.4), (-7, 13, 4.6), (4, 1, 4.6), (15, 11, 4.6), (-10, -9, 4.2), (9, -14, 4), (20, -3, 3.8)];
        for (var i = 0; i < list.Length; i++)
        {
            var (u, v, r) = list[i];
            var a = 0.13 * Math.Sin(n / 11.0 + i * 1.9);
            var x = X + u * K + a * 7;
            var y = cy + v * K;
            p.Line(X + u * K, y - r - 3, x, y - r, Tone.E6);
            Form(p, x + 1, y + 1, r + 1, 0, (s, t, _, _) => Dist(s, t) < r + 0.5 ? Tone.E4 : Tone.None);
            Apple(x, y, r * (0.4 + 0.6 * K), a, Softly(p, x, y, r));
        }
        // The cloth: checks that shrink into the distance, with soft folds and a lace edge.
        for (var y = top; y < h; y++)
        {
            var z = 0.7 + (y - top) * 0.06;
            for (var x = 0; x < w; x++)
            {
                var i = Mod(Floor((x - w * 0.6) / (8 * z)), 2);
                var d = y - top;
                var j = (d < 2 ? 0 : d < 5 ? 1 : d < 9 ? 2 : 3) % 2;
                var f = Math.Sin((x - w * 0.6) / z / 9 + Math.Sin(y / 5.0) + n / 90.0);
                p.Put(x, y, i != 0 && j != 0 ? (f < -0.6 && Grain(x, y) < 0.5 ? Tone.Y : Tone.Y) : i != 0 || j != 0 ? (f > 0.75 ? Tone.V2 : Tone.V3) : f < -0.75 ? Tone.V : Tone.E0);
            }
        }
        for (var x = 0; x < w; x++)
        {
            p.Put(x, top - (Mod(x, 6) < 4 ? 1 : 0), Tone.E0);
            if (Mod(x, 6) == 1) p.Put(x, top, Tone.V3);
        }
        Grass(p, n, w, _ => top, -1, 3, [Tone.E1, Tone.E2, Tone.E3], 34, 8, 0.1);
        // The basket: woven, filled, with a cloth over the edge.
        {
            var bx = w - 63;
            var by = h - 3;
            var W = 12;
            var H = 8;
            Oval(p, bx + 2, by, W + 2, 2, Tone.Y);
            for (var a = 0; a <= 40; a++)
            {
                var g = Math.PI * a / 40;
                var x = bx - 11 * Math.Cos(g);
                var y = by - H - 9 * K * Math.Sin(g);
                p.Put(x, y, a % 4 < 2 ? Tone.E9 : Tone.E5);
                p.Put(x, y + 1, Tone.E6);
            }
            ReadOnlySpan<(double, double, double)> list2 = [(-7, -9, 3.2), (7, -9, 3.2), (-2.5, -11, 3.4), (3, -10.5, 3.4)];
            for (var i = 0; i < list2.Length; i++)
            {
                var (u, v, r) = list2[i];
                p.Disc(bx + u + 0.6, by + v + 0.6, r + 0.4, Tone.E8);
                Apple(bx + u, by + v, r, 0.3 * (i - 1.5));
            }
            for (var v = 0; v < H; v++)
            {
                for (var u = -W + Floor(v * 0.35); u <= W - Floor(v * 0.35); u++)
                {
                    var wv = (Floor(u / 3.0) + Floor(v / 2.0)) % 2;
                    p.Put(bx + u, by - H + v, v < 1 ? Tone.L9 : v > H - 2 ? Tone.E6 : Ramp(Clamp(0.72 - (double)(u + W) / W / 2 * 0.45 + (wv != 0 ? 0.18 : -0.12)), [Tone.E6, Tone.E5, Tone.E9, Tone.L9], bx + u, by + v, 0.4));
                }
            }
            for (var u = -5; u < 6; u++)
                for (var v = 0; v < 5 - Math.Abs(u) * 0.8; v++) p.Put(bx + 5 + u, by - H + v, (u + v) % 2 != 0 ? Tone.X : Tone.E0);
        }
        // One apple lets go, bounces on the cloth and rolls away.
        {
            var t = Mod(n, 150);
            var y0 = cy + 12 * K;
            var yb = h - 7;
            if (t < 120)
            {
                var f = t < 12 ? 0 : t - 12;
                var land = Math.Sqrt((yb - y0) / 0.16);
                var y = f < land ? y0 + 0.16 * f * f : yb - ((ReadOnlySpan<double>)[9, 4, 1.5])[Math.Min(2, Floor((f - land) / 10))] * Math.Sin(Math.PI * Mod(f - land, 10) / 10) * (f - land < 30 ? 1 : 0);
                var x = X - 25 * K - (f < land ? 0 : (f - land) * 1.5);
                if (x > -10)
                {
                    if (f >= land) Oval(p, x + 1, yb + 4, 4, 1, Tone.Y);
                    Apple(x, y, 4, f < land ? 0.2 * Math.Sin(f / 4) : -(f - land) * 0.3, Softly(p, x, y, 4));
                }
            }
        }
        for (var i = 0; i < 9; i++)
        {
            var q = Mod(n * 0.6 + i * 17, 120);
            var x = w - 8 - Bits(i, 5) * 40 - q * 0.5 + 4 * Math.Sin(q / 8 + i);
            var y = cy + q * 0.5;
            var s = Softly(p, x, y, 2);
            if (y < top + 6)
            {
                p.Put(x, y, Tone.E2, s);
                p.Put(x + 1, y, Mod(q, 12) < 6 ? Tone.E1 : Tone.E3, s);
            }
        }
    }

    // Rainy Pond, seen from above: fish in the depth, lily pads with their shadow, and rings where the rain falls.
    internal static void Lilypond(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.84 : 1;
        var QY = new List<double>();
        var QX = new List<double>();
        for (var y = 0; y < h; y++) QY.Add(n / 30.0 + 1.4 * Math.Sin(y / 9.0 + n / 41.0));
        for (var x = 0; x < w; x++) QX.Add(1.2 * Math.Sin(x / 17.0) - n / 36.0);
        Pixels(p, w, h, (x, y) =>
        {
            var a = Math.Sin(x / 13.0 + QY[y]) + Math.Sin(y / 7.0 + QX[x]);
            var deep = Clamp(1.05 - Dist((x - 66) / 90.0, (y - h * 0.5) / 60)) * 0.2;
            if (a > 0.86 && a < 0.98 && Noise(x / 7.0 + 5, y / 5.0 - n / 40.0) > 0.4) return a > 0.92 ? Tone.V3 : Tone.V;
            return Ramp(Clamp(0.6 + a * 0.19 - (1 - deep * 5) * 0.26), [Tone.E9, Tone.E8, Tone.None, Tone.None, Tone.V], x, y, 1);
        });
        for (var i = 0; i < 14; i++)
        {
            var x = Bits(i, 21) * w;
            var y = Bits(i, 22) * h;
            var so = Softly(p, x, y, 3);
            if (so == Tone.None) Form(p, x, y, 4, Bits(i, 23) * 3, (u, v, X, Y) => Square(u / 3.6) + Square(v / 2.2) < 1 && Grain(X, Y) < 0.6 ? Tone.E8 : Tone.None);
        }
        // Two koi, seen from above: a slim body along a bent line, red patches on white, side fins, and a tail fin that flows behind.
        void Koi(int cx, double cy, int rx, double ry, int way, double o, int i, double Z)
        {
            var N = 14;
            var D = 2.5 * Z;
            var P = new List<(double, double)>();
            var q = way * (n / 62.0) + o;
            for (var k = 0; k < N; k++)
            {
                var dx = -rx * Math.Sin(q) * way;
                var dy = ry * Math.Cos(q) * way;
                var l = Dist(dx, dy);
                var s = (double)k / (N - 1);
                var a = 2.6 * Z * s * (0.25 + s) * Math.Sin(n / 4.2 - k / 2.1 + i * 2);
                P.Add((cx + rx * Math.Cos(q) - dy / l * a, cy + ry * Math.Sin(q) + dx / l * a));
                q -= way * D / l;
            }
            var xs = Map<(double, double), double>(P.ToArray(), (a, _) => a.Item1);
            var ys = Map<(double, double), double>(P.ToArray(), (a, _) => a.Item2);
            var so = Map<(double, double), Tone>(P.ToArray(), (q2, _) =>
            {
                var (x, y) = q2;
                return Softly(p, x, y, 3);
            });
            var (fx, fy) = P[3];
            var F = Math.Atan2(P[2].Item2 - P[4].Item2, P[2].Item1 - P[4].Item1);
            var fl = 0.22 * Math.Sin(n / 6.0 + i);
            double Wide(double s) => s < 7 ? 3.3 * Math.Sqrt(Math.Max(0, 1 - Square((7 - s) / 7.6))) : 3.3 - 2.3 * Math.Pow(Math.Min(1, (s - 7) / 14), 1.25);
            // The tone at a point. s: how far from the nose, u: how far to the side, l: light.
            Tone Skin(double s, double u, double l)
            {
                if (s > 21 || Math.Abs(u) > Wide(s))
                {
                    if (s < 19.5) return Tone.None;
                    var f = s - 19.5;
                    var U = Math.Abs(u);
                    var W = 0.9 + 4.4 * Math.Sin(Math.Min(1, f / 11) * 1.7);
                    if (U > W || (f > 5 && U < (f - 5) * 0.42) || f > 12.4 - U * 0.25) return Tone.None;
                    return f > 3 && Mod(U + 0.3, 2) < 0.9 ? Tone.V3 : Tone.Y;
                }
                if (s > 2.2 && s < 3.6 && Math.Abs(u) > Wide(s) - 1.05) return Tone.K;
                var e = 0.9 * Math.Sin(u * 1.3 + i);
                var red = i != 0 ? (s > 1.6 && s < 6.4 + e) || (s > 9 + e && s < 12.6 - e && u > -1.6) || (s > 15.4 && s < 18 + e) : (s > 2.4 && s < 5.6 + e) || (s > 7.6 - e && s < 14 + e && u < 1.7) || (s > 16.6 + e && s < 19);
                return red ? (l > 0.45 ? Tone.L7 : l < -0.45 ? Tone.D7 : Tone.E7) : l < -0.5 ? Tone.V3 : Tone.Y;
            }
            var x0 = Floor(Least(xs) - 7);
            var x1 = Most(xs) + 7;
            var y0 = Floor(Least(ys) - 7);
            var y1 = Most(ys) + 7;
            var outer = new List<(int, int, Tone, Tone)>();
            for (var y = y0; y <= y1; y++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    if (x < -4 || y < -5 || x > w || y > h) continue;
                    double best = 60;
                    double s = 0;
                    double u = 0;
                    var K1 = 0;
                    double l = 0;
                    for (var k = 0; k < N - 1; k++)
                    {
                        var (ax, ay) = P[k];
                        if (Math.Abs(x - ax) > 9 || Math.Abs(y - ay) > 9) continue;
                        var X = P[k + 1].Item1 - ax;
                        var Y = P[k + 1].Item2 - ay;
                        var m = X * X + Y * Y;
                        var t2 = Clamp(((x - ax) * X + (y - ay) * Y) / m);
                        var U = x - ax - X * t2;
                        var V = y - ay - Y * t2;
                        var d = U * U + V * V;
                        if (d < best)
                        {
                            best = d;
                            s = (k + t2) * D;
                            K1 = k;
                            u = Math.Sqrt(d) * (X * V - Y * U < 0 ? -1 : 1);
                            l = -(U * 0.6 + V * 0.8);
                        }
                    }
                    var t = best < 60 ? Skin(s / Z, u / Z, l / Z / 3) : Tone.None;
                    if (t == Tone.None)
                    {
                        foreach (var m in (ReadOnlySpan<int>)[-1, 1])
                        {
                            var A = F + m * (2.25 + fl);
                            var X = x - fx + Math.Sin(F) * m * 2.4 * Z;
                            var Y = y - fy - Math.Cos(F) * m * 2.4 * Z;
                            var a = (X * Math.Cos(A) + Y * Math.Sin(A)) / Z;
                            var b = Math.Abs(Y * Math.Cos(A) - X * Math.Sin(A)) / Z;
                            if (a > 0 && a < 6 && b < 0.7 + 1.7 * Math.Sin(Math.Min(1, a / 5.2) * 2.1))
                            {
                                t = a > 3.4 ? Tone.V3 : Tone.Y;
                                K1 = 3;
                            }
                        }
                    }
                    if (t != Tone.None) outer.Add((x, y, t, so[K1]));
                }
            }
            foreach (var (x, y, _, c) in outer) p.Put(x + 3, y + 4, Tone.E9, c);
            foreach (var (x, y, t, c) in outer) p.Put(x, y, t, c);
        }
        Koi(41, h * 0.65, 25, h * 0.18, 1, 0.5, 0, h < 60 ? 0.85 : 1);
        Koi(w - 36, h * 0.48, 25, h * 0.27, -1, -0.5, 1, h < 60 ? 0.8 : 0.95);
        // Lily pads: a turned-up edge, veins, light from the upper left, drops that roll on them.
        (int, double, double, double, int)[] pads = [(w - 20, 0.24, 15, 0.7, 1), (w - 43, 0.8, 12.5, 2.4, 0), (w - 3, 0.72, 11.5, 3.9, 0), (w - 47, 0.17, 7.5, 5.2, 0), (18, 0.88, 11, 1.2, 0), (w - 82, 0.95, 7.5, 4.4, 0), (w - 21, 1, 7.5, 0.2, 0), (2, 0.14, 9, 5.6, 0), (w - 95, 0.7, 4.5, 2.1, 0)];
        var P = Map<(int, double, double, double, int), (double, double, double, double, int)>(pads, (q3, i) =>
        {
            var (x, y, r, a, l) = q3;
            return (x + 1.4 * Math.Sin(n / 31.0 + i * 2), h * y + 1.1 * Math.Cos(n / 27.0 + i), r * K, a + 0.09 * Math.Sin(n / 23.0 + i), l);
        });
        foreach (var (x, y, r, _, _) in P)
        {
            Form(p, x + 2, y + 3.5, r + 1, 0, (u, v, X, Y) =>
            {
                var d = Dist(u, v / 0.9);
                return d < r || (d < r + 1 && Grain(X, Y) < 0.5) ? Tone.E9 : Tone.None;
            });
        }
        for (var i = 0; i < P.Length; i++)
        {
            var (x, y, r, g, _) = P[i];
            Form(p, x, y, r + 1, 0, (u, v, X, Y) =>
            {
                var d = Dist(u, v / 0.9);
                if (d > r + 0.5) return Tone.None;
                var q = Mod(Math.Atan2(v, u) - g + Math.PI, 2 * Math.PI) - Math.PI;
                var rr = r + 0.4 * Math.Sin(q * 5 + i);
                if (d > rr) return Tone.None;
                if (Math.Abs(q) < 0.25 && d > 1.5) return Tone.None;
                var li = -(u * 0.6 + v * 0.75) / r;
                if (d > rr - 1.2) return li > 0.2 ? Tone.E3 : li < -0.35 ? Tone.E0 : Tone.E1;
                var c = Math.Abs(Mod(q, 0.785) - 0.39) * d;
                if (r > 5 && d > 2 && c < 0.55) return li > 0.1 ? Tone.E3 : Tone.E2;
                return Ramp(Clamp(0.5 + li * 0.34 + (c < 1.6 ? 0.08 : -0.08) - (d > rr - 3 ? 0.1 : 0)), [Tone.E0, Tone.E1, i % 3 == 1 ? Tone.E1 : Tone.E2, Tone.E2, Tone.E3], X, Y, 0.8);
            });
            if (r > 7)
            {
                for (var k = 0; k < 3; k++)
                {
                    var a = i * 2.3 + k * 2.1 + 0.1 * Math.Sin(n / 9.0 + k);
                    var d = r * (0.42 + 0.12 * k);
                    var X = x + d * Math.Cos(a);
                    var Y = y + d * 0.9 * Math.Sin(a);
                    p.Put(X, Y, Tone.Y);
                    p.Put(X + 1, Y, Tone.V3);
                    p.Put(X + 1, Y + 1, Tone.E0);
                    p.Put(X, Y + 1, Tone.E0);
                }
            }
        }
        // Water lilies: pointed petals in two rings around a golden heart. They open a little and close.
        void Lily(double x, double y, double r, Tone[] T, int i)
        {
            var o = 0.9 + 0.1 * Math.Sin(n / 17.0 + i);
            Form(p, x + 1.5, y + 2, r, 0, (u, v, _, _) => Dist(u, v) < r * 0.8 ? Tone.E0 : Tone.None);
            ReadOnlySpan<(double, int, double)> list = [(1, 9, 0), (0.68, 7, 0.4)];
            for (var l = 0; l < list.Length; l++)
            {
                var (q, k, s) = list[l];
                Form(p, x, y - l * 0.8, r + 1, 0, (u, v, X, Y) =>
                {
                    var d = Dist(u, v / 0.86);
                    if (d > r) return Tone.None;
                    var g = Math.Atan2(v, u) + s;
                    var f = Math.Abs(Mod(g * k / 2 / Math.PI + 0.5, 1) - 0.5) * 2;
                    var R = r * q * o * (1 - 0.42 * Math.Pow(f, 1.4));
                    if (d > R) return Tone.None;
                    if (f > 0.78 && d > r * 0.3) return T[0];
                    return Ramp(Clamp(0.3 + d / R * 0.45 - (u * 0.4 + v * 0.5) / r * 0.4), T, X, Y, 0.6);
                });
            }
            Ball(p, x, y - 1, r * 0.27, r * 0.24, [Tone.D6, Tone.E6, Tone.E6, Tone.Y]);
        }
        Lily(P[0].Item1 - 1, P[0].Item2, 7.5 * K, [Tone.D4, Tone.E4, Tone.E5, Tone.Y], 0);
        Lily(w - 64 + Math.Sin(n / 29.0), h * 0.73 + Math.Cos(n / 24.0), 6.4 * K, [Tone.E8, Tone.V3, Tone.Y, Tone.Y], 2);
        // A small frog sits on a pad. It blinks, and its throat goes up and down.
        {
            var x = P[4].Item1 + 2;
            var y = P[4].Item2 - 1;
            var br = 0.35 * Math.Sin(n / 3.0);
            var bl = Mod(n, 61) < 3;
            Form(p, x + 1, y + 1.5, 5, 0, (u, v, _, _) => Square(u / 5.4) + Square(v / 4.6) < 1 ? Tone.E0 : Tone.None);
            ReadOnlySpan<(double, double)> list2 = [(-4, 1), (4, 1), (-3.4, -2.4), (3.4, -2.4)];
            for (var k = 0; k < list2.Length; k++)
            {
                var (u, v) = list2[k];
                Ball(p, x + u, y + v, k < 2 ? 1.9 : 1.2, k < 2 ? 1.6 : 1, [Tone.E1, Tone.E3, Tone.E6]);
            }
            Ball(p, x, y, 3.8 + br, 3.6, [Tone.E2, Tone.E3, Tone.E3, Tone.E6]);
            foreach (var u in (ReadOnlySpan<int>)[-2, 2])
            {
                p.Box(x + u - 1, y - 4, 2, 2, bl ? Tone.E3 : Tone.E6);
                if (!bl) p.Put(x + u - (u < 0 ? 1 : 0), y - 4, Tone.K);
            }
            p.Box(x - 1, y + 1, 1, 2, Tone.E1);
        }
        // The rain: a drop falls, a splash, two rings that grow and fade.
        for (var i = 0; i < 14; i++)
        {
            var q = Mod(n + i * 11.3, 44);
            var c = Floor((n + i * 11.3) / 44);
            var x = Bits(i, c) * w;
            var y = Bits(i + 40, c) * h;
            if (q < 5)
            {
                p.Line(x + 5 - q, y - 15 + q * 3, x + 3.6 - q, y - 11 + q * 3, Tone.Y);
                continue;
            }
            if (q < 9)
            {
                p.Disc(x, y, 1, Tone.Y);
                p.Put(x - 2, y - q + 4, Tone.Y);
                p.Put(x + 2, y - q + 5, Tone.Y);
            }
            var r = (q - 5) * 0.32;
            if (Some<(double, double, double, double, int)>(P, (q4, _) =>
            {
                var (X, Y, l, _, _) = q4;
                return Dist(x - X, y - Y) < l + 1;
            })) continue;
            foreach (var (R, near) in (ReadOnlySpan<(double, int)>)[(r, 1), (r - 4, 0)])
            {
                if (R > 0.8 && q < 41)
                {
                    for (var a = 0; a < 60; a++)
                    {
                        var g = a / 60.0 * 2 * Math.PI;
                        if (q > 26 && a % 3 == 0) continue;
                        var s = Math.Sin(g) + Math.Cos(g);
                        p.Put(x + R * Math.Cos(g), y + R * 0.9 * Math.Sin(g), s < 0.2 && near != 0 && q < 30 ? Tone.Y : Tone.V3);
                        if (near != 0 && q < 20 && s > 0.7) p.Put(x + (R + 1) * Math.Cos(g), y + (R + 1) * 0.9 * Math.Sin(g), Tone.E8);
                    }
                }
            }
        }
    }
}
