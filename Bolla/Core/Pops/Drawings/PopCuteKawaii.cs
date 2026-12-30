using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopCuteKawaii
{
    // A satin bow, r is half its width. tones: edge, shade, colour, light, shine.
    private static void BowAt(PopCanvas p, double x, double y, double r, double a, Tone[] tones, Tone soft = Tone.None, int flap = 0)
    {
        var (edge, dark, mid, lite, shine) = (tones[0], tones[1], tones[2], tones[3], tones[4]);
        bool Loop(double U, double v)
        {
            var q = (U - 0.1) / 0.9;
            return q > 0 && q < 1 && Math.Abs(v + 0.06 + q * (0.06 + flap)) < 0.16 + 0.42 * Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.06 + q * 0.8)), 0.8);
        }
        bool Tail(double U, double v)
        {
            var q = (v - 0.05) / 0.78;
            var c = 0.16 + q * 0.42;
            return q > 0 && q < 1 - (Math.Abs(U - c) < 0.12 ? 0.18 - Math.Abs(U - c) : 0) && Math.Abs(U - c) < 0.1 + q * 0.13;
        }
        var e = 1.05 / r;
        bool Edged(Func<double, double, bool> f, double U, double v) => !f(U + e, v) || !f(U - e, v) || !f(U, v + e) || !f(U, v - e);
        Form(p, x, y, r * 1.12, a, (u, v, _, _) =>
        {
            u /= r;
            v /= r;
            var U = Math.Abs(u);
            var k = Dist(u / 0.24, v / 0.27);
            if (k < 1) return edge != Tone.None && k > 1 - 0.75 * e / 0.24 && r > 5 ? edge : u + v < -0.04 ? lite : mid;
            if (Loop(U, v))
            {
                if (edge != Tone.None && Edged(Loop, U, v)) return edge;
                var q = (U - 0.1) / 0.9;
                return r > 7 && q < 0.42 && Math.Abs(v + 0.05 - q * 0.12) < 0.05 ? dark : v < -0.2 - q * 0.1 ? (r > 8 && q > 0.35 && q < 0.6 && v < -0.32 && v > -0.44 ? shine : lite) : v > 0.16 ? dark : mid;
            }
            if (Tail(U, v)) return edge != Tone.None && Edged(Tail, U, v) ? edge : u > 0 == v < 0.5 ? mid : dark;
            return Tone.None;
        }, soft);
    }

    // Rounded box, half sizes a and b.
    private static double Pill(double u, double v, double a, double b, double r) => Dist(Math.Max(0, Math.Abs(u) - a + r), Math.Max(0, Math.Abs(v) - b + r)) - r;

    // A small flower with round petals.
    private static void Blossom(PopCanvas p, double x, double y, double r, double a, (Tone, Tone, Tone, Tone) q, Tone soft = Tone.None, int k = 5)
    {
        var (edge, dark, mid, core) = q;
        Form(p, x, y, r + 1, a, (u, v, _, _) =>
        {
            var d = Dist(u, v);
            var g = Math.Atan2(v, u);
            var R = r * (0.62 + 0.38 * Math.Abs(Math.Cos(g * k / 2)));
            return d < r * 0.3 ? core : d > R ? Tone.None : edge != Tone.None && d > R - 1 ? edge : u + v > r * 0.42 || Math.Abs(Math.Cos(g * k / 2)) < 0.28 ? dark : mid;
        }, soft);
    }

    // How far a point is from a heart, in hearts of growing size.
    private static double[] HeartRings(PopCanvas p, string key, int w, int h, int cx, double cy)
    {
        var edge = new double[181];
        for (var i = 0; i <= 1440; i++)
        {
            var t = i / 1440.0 * Math.PI;
            var x = 16 * Math.Pow(Math.Sin(t), 3);
            var y = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t);
            edge[Math.Max(0, Math.Min(180, Round(Math.Atan2(x, y) / Math.PI * 180)))] = Dist(x, y) / 16;
        }
        for (var i = 1; i < 181; i++) edge[i] = Get(edge, i) is var o && o != 0 ? o : edge[i - 1];
        edge[0] = Get(edge, 0) is var o2 && o2 != 0 ? o2 : edge[1];
        return Still<double>(p, key, w, h, (x, y) => Dist(x - cx, y - cy) / edge[Round(Math.Atan2(Math.Abs(x - cx), cy - y) / Math.PI * 180)]);
    }

    // A plump whole heart, worked out once from its half widths: the first rows start at |u| = from. Light from the top left. a light, b colour, c shade, d deep, s shine.
    private static string[] WholeHeart(int[] from, int[] half)
    {
        var W = half[Floor(half.Length / 3.0)];
        var H = half.Length;
        bool Inside(int u, int v) => v >= 0 && v < H && Math.Abs(u) <= half[v] && Math.Abs(u) >= Or(Get(from, v), 0);
        var sx = -Round(W * 0.52);
        var sy = Round(H * 0.2);
        var big = W > 7;
        return Map<int, string>(half, (_, v) => string.Concat(Make<string>(W * 2 + 1, i =>
        {
            var u = i - W;
            if (!Inside(u, v)) return ".";
            if (big ? (v == sy && u >= sx - 1 && u <= sx + 1) || (v == sy + 1 && u >= sx - 1 && u <= sx) || (v == sy + 2 && u == sx - 1) : (v == sy && u == sx) || (v == sy && u == sx + 1)) return "s";
            var l = -((double)u / W) * 0.55 - ((double)v / H - 0.4) * 0.95;
            if (!Inside(u + 1, v + 1) && l < -0.12) return "d";
            if ((big && !Inside(u + 2, v + 2) && l < -0.05) || l < -0.52) return "c";
            return l > 0.3 || (!Inside(u - 1, v - 1) && l > -0.05) ? "a" : "b";
        })));
    }

    private static string[] HEARTS(int key) => key switch { 5 => WholeHeart([1], [3, 4, 4, 4, 3, 2, 1, 0]), 6 => WholeHeart([2, 1], [4, 5, 5, 5, 5, 4, 3, 2, 1, 0]), 7 => WholeHeart([2, 1], [5, 6, 6, 6, 6, 5, 5, 4, 3, 2, 1, 0]), 8 => WholeHeart([2, 1], [5, 6, 7, 7, 7, 7, 6, 5, 4, 3, 2, 1, 0]), 13 => WholeHeart([3, 2, 1], [8, 10, 11, 12, 12, 12, 12, 12, 12, 11, 11, 10, 9, 8, 7, 6, 5, 4, 3, 1, 0]), 14 => WholeHeart([4, 2, 1], [9, 11, 12, 13, 13, 13, 13, 13, 13, 12, 12, 11, 11, 10, 9, 8, 7, 6, 5, 4, 3, 1, 0]), _ => [] };

    // Cutiepie: gingham cloth that moves in soft folds, with padded hearts and bows sewn on.
    internal static void Cutecloth(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var f = x / 17.0 + y / 25.0 + n / 19.0;
            var d = 2.4 * Math.Sin(f);
            var i = Mod(Floor(x + d + 40), 16) < 8;
            var j = Mod(Floor(y + d * 0.8 + 40), 16) < 8;
            var l = Math.Cos(f) + (Grain(x, y) - 0.5) * 0.5;
            return ((ReadOnlySpan<Tone>)[Tone.E3, Tone.E5, Tone.E1, Tone.E4, Tone.E6])[(i ? 1 : 0) + (j ? 1 : 0) + (l > 0.68 ? 0 : l < -0.66 ? 2 : 1)];
        });
        Tone[] A = [Tone.None, Tone.E2, Tone.E0, Tone.E1, Tone.E3];
        Tone[] B = [Tone.None, Tone.E0, Tone.E1, Tone.E3, Tone.E3];
        // Everything has a white seam and a shadow on the cloth.
        ReadOnlySpan<(int, double, int, int, double)> list = [(9, 0.88, 8, 0, -0.2), (31, 0.8, 10, 1, 0.12), (53, 0.93, 7, 2, 0.2), (74, 0.82, 9, 0, -0.1), (98, 0.86, 12, 1, -0.1), (122, 0.8, 10, 0, 0.22), (104, 0.52, 7, 2, -0.2), (127, 0.4, 10, 1, 0.16), (104, 0.18, 9, 0, 0.12), (130, 0.05, 7, 2, -0.2), (75, -0.02, 7, 1, 0.1), (3, 0.52, 6, 2, 0.3)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y0, r, k, a) = list[i];
            var q = Mod(n - x * 0.16, 44);
            var up = q < 10 ? Math.Sin(q / 10 * Math.PI) : 0;
            var y = y0 * h;
            var R = r * (1 + 0.14 * up);
            var g = a + 0.07 * Math.Sin(n / 11.0 + i * 2);
            var so = Softly(p, x, y, r);
            Tone[] T = k == 2 ? B : A;
            if (k == 1)
            {
                BowAt(p, x + 1, y + 2, R + 1.4, g, [Tone.None, Tone.E6, Tone.E6, Tone.E6, Tone.E6], so);
                BowAt(p, x, y - up, R + 1.6, g, [Tone.None, Tone.E3, Tone.E3, Tone.E3, Tone.E3], so);
                BowAt(p, x, y - up, R, g, [Tone.E7, Tone.E2, Tone.E0, Tone.E1, Tone.E3], so);
            }
            else
            {
                HeartAt(p, x + 1, y + 2, R + 1.5, g, [Tone.None, Tone.E6, Tone.E6, Tone.E6, Tone.E6], so);
                HeartAt(p, x, y - up, R + 1.7, g, [Tone.None, Tone.E3, Tone.E3, Tone.E3, Tone.E3], so);
                HeartAt(p, x, y - up, R, g, [k != 0 ? Tone.E0 : Tone.E2, .. T[1..]], so);
            }
        }
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(88, 0.68, 0), (64, 0.68, 30), (116, 0.62, 52), (20, 0.7, 70), (90, 0.34, 88)])
        {
            var q = Mod(n + o, 96);
            var r = q < 18 ? Round(3.4 * Math.Sin(q / 18 * Math.PI)) : 0;
            if (r != 0) Glint(p, x, y * h, r, Tone.E3, Tone.E3);
        }
    }

    // Falling Stars: a sleepy moon between two banks of sugar cloud. Plump stars drift down with pastel trails.
    internal static void Yumevalley(PopCanvas p, int n, int w, int h)
    {
        var mx = w - 33;
        var my = h * 0.47;
        var R = h < 60 ? 13 : 16;
        var bob = 1.2 * Math.Sin(n / 17.0);
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1.05 - Dist((x - mx) / 88.0, (y - my) / 62);
            return q > 0 ? Ramp(q * 0.85, [Tone.None, Tone.F7, Tone.E2, Tone.E1], x, y, 1) : Tone.None;
        });
        Twinkle(p, n, w, h * 0.7, 30, [Tone.E0, Tone.E5, Tone.E7], 14);
        foreach (var (i, o, r, k) in (ReadOnlySpan<(int, double, double, Tone)>)[(0, 0, 6.5, Tone.A), (1, 0.42, 7.5, Tone.B), (2, 0.74, 5.5, Tone.C), (3, 0.22, 6, Tone.B), (4, 0.6, 6.5, Tone.A)])
        {
            var span = 150;
            var q = Mod(n * (0.8 + i * 0.07) + o * span, span);
            var x = ((ReadOnlySpan<int>)[w + 2, w - 22, w - 40, 74, w + 30])[i] - q * 0.55;
            var y = -8 + q * 0.62;
            Tone[] T = k switch { Tone.A => [Tone.E6, Tone.E6, Tone.E5, Tone.E0, Tone.E0], Tone.B => [Tone.None, Tone.D7, Tone.E7, Tone.L7, Tone.E0], Tone.C => [Tone.None, Tone.D8, Tone.E8, Tone.L8, Tone.E0], _ => [] };
            var so = Softly(p, x, y, r + 1);
            if (so == Tone.None)
            {
                for (var t = 5; t < 30; t++)
                {
                    for (var s = -1; s < 2; s++)
                    {
                        if (Grain(Round(x + t * 0.67) + s, Round(y - t * 0.75)) > t / 30.0) p.Put(x + t * 0.67 + s, y - t * 0.75 + s, ((ReadOnlySpan<Tone>)[Tone.E7, Tone.E5, Tone.E8])[s + 1]);
                    }
                }
            }
            StarAt(p, x, y, r, 0.35 * Math.Sin(q / 11 + i), T, so);
        }
        Tone[] C0 = [Tone.E4, Tone.E3, Tone.E3, Tone.E2];
        Tone[] C1 = [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E0];
        Tone[] C2 = [Tone.E2, Tone.F7, Tone.E1, Tone.E0, Tone.E0];
        var K = Math.Min(1, h / 66.0);
        double B(int i) => 1.4 * Math.Sin(n / 25.0 + i * 1.7);
        void P((int, int, int)[] L, Tone[] T, int k, double lx) => Puffs(p, Map<(int, int, int), (double, double, double)>(L, (q2, i) =>
        {
            var (x, y, r) = q2;
            return ((x < 0 ? w - x - 200 : x) + B(i + k), h - y * K + B(i + 2) * 0.4, r);
        }), T, lx, -0.8);
        P([(8, 14, 11), (24, 10, 10), (42, 8, 9), (58, 5, 8), (136, 26, 9), (137, 15, 11), (123, 12, 9), (74, 2, 8)], C0, 0, 0.3);
        Halo(p, mx, my + bob, R * 1.7, [Tone.E2, Tone.E1]);
        // The moon sleeps: a closed eye, a rosy cheek.
        Form(p, mx, my + bob, R + 1, -0.42 + 0.06 * Math.Sin(n / 21.0), (u, v, x, y) =>
        {
            var d = Dist(u, v);
            var D = Dist(u - R * 0.48, v + R * 0.04);
            if (d > R || D < R * 0.74) return Tone.None;
            if (d > R - 1.1 && u + v > -R * 0.6) return Tone.E6;
            if (Dist(u + R * 0.5, v - R * 0.28) < R * 0.15) return Tone.E7;
            var E = Dist(u + R * 0.52, v + R * 0.1);
            if (v > -R * 0.1 && E > R * 0.11 && E < R * 0.11 + 1.1) return Tone.E9;
            return Ramp(0.62 - u / R * 0.2 - v / R * 0.42, [Tone.E6, Tone.E5, Tone.E5, Tone.E0], x, y, 0.8);
        });
        {
            var q = Mod(n, 90);
            for (var i = 0; i < 3; i++)
            {
                var t = Mod(q + i * 30, 90);
                if (t < 60) p.Art("zed", mx + 5 + t * 0.2, my - 6 - t * 0.35, t > 50 ? Tone.E3 : Tone.E9);
            }
        }
        P([(4, 5, 10), (20, 1, 9), (37, 0, 9), (54, -2, 8), (138, 14, 10), (126, 9, 10), (112, 3, 9), (70, -3, 8)], C1, 3, 0.3);
        P([(86, 1, 9), (99, 0, 10), (138, 2, 10), (122, -2, 10), (10, -6, 10), (30, -7, 10), (60, -6, 9)], C2, 6, -0.3);
    }

    // Kawaii Dream: strings of felt stars, hearts and bows over a pastel rainbow.
    internal static void Fairyfair(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) => Ramp(Clamp((double)y / h * 1.1 - 0.15 + 0.08 * Math.Sin(x / 19.0 + n / 40.0)), [Tone.None, Tone.None, Tone.E8, Tone.F6], x, y, 1));
        // The rainbow: five soft bands that shimmer.
        var cx = w * 0.46;
        var cy = h * 1.42;
        var R0 = h * 0.98;
        for (var y = Floor(h * 0.42); y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var d = R0 - Dist((x - cx) * 0.62, y - cy) + 0.5 * Math.Sin(x / 9.0 + n / 11.0);
                var i = Floor(d / 4);
                if (d > 0 && i < 5)
                    p.Put(x, y, Mod(x + y * 2 - n * 1.3, 90) < 8 && Grain(x, y) > 0.3 ? Tone.E4 : ((Tone[])(d % 4 < 1 ? [Tone.L0, Tone.L7, Tone.L2, Tone.L1, Tone.L3] : [Tone.E0, Tone.E7, Tone.E2, Tone.E1, Tone.E3]))[i]);
            }
        }
        (Tone[], Tone[]) T = ([Tone.E3, Tone.F3, Tone.E8, Tone.E4, Tone.E4], [Tone.F3, Tone.E8, Tone.E4, Tone.E4]);
        var K = Math.Min(1, h / 66.0);
        double B(int i) => 1.3 * Math.Sin(n / 27.0 + i * 1.9);
        void P((int, int, int)[] L, Tone[] T, int k) => Puffs(p, Map<(int, int, int), (double, double, double)>(L, (q, i) =>
        {
            var (x, y, r) = q;
            return (x + B(i + k), h - y * K + B(i + 1) * 0.3, r);
        }), T, -0.4, -0.8);
        P([(4, 12, 9), (17, 6, 9), (30, 2, 8), (134, 16, 9), (122, 8, 10), (108, 3, 8)], T.Item1, 0);
        P([(-2, 2, 10), (44, -3, 8), (62, -3, 9), (80, -3, 8), (138, 3, 10), (95, -4, 9)], T.Item2, 5);
        // Two strings, the near one lower.
        void String(int g, int o, int deep, int y0, string[] ids, double r, int v, bool dim)
        {
            double Y(double x) => y0 + deep * Math.Sin(Math.PI * Mod(x + o, g) / g) + 0.8 * Math.Sin(n / 14.0 + x / 30);
            for (var x = 0; x < w; x++) p.Put(x, Y(x), dim ? Tone.E3 : Tone.E5);
            for (var i = 0; i * v < w + v; i++)
            {
                var x = i * v + v * 0.4;
                var y = Y(x);
                var a = 0.24 * Math.Sin(n / 9.0 + i * 1.3);
                var k = ids[i % ids.Length];
                var X = x - Math.Sin(a) * r;
                var V = y + r + 1;
                var so = Softly(p, X, V, r);
                var C = ((ReadOnlySpan<Tone[]>)[[Tone.D0, Tone.E0, Tone.L0], [Tone.D6, Tone.E6, Tone.L6], [Tone.D1, Tone.E1, Tone.L1], [Tone.E2, Tone.E2, Tone.E4], [Tone.D3, Tone.E3, Tone.L3]])[(int)Mod(i * 2 + (dim ? 1 : 0), 5)];
                Tone[] Q = dim ? [Tone.None, C[1], C[2], C[2], C[2]] : [Tone.None, .. C, Tone.E4];
                if (dim) Q[1] = Q[2] = Q[3] = C[2];
                p.Line(x, y, X, V - r * 0.6, dim ? Tone.E3 : Tone.E5);
                if (k == "s") StarAt(p, X, V, r + 0.6, a, Q, so);
                else if (k == "h") HeartAt(p, X, V, r, a, Q, so);
                else BowAt(p, X, V, r * 1.2, a, Q, so);
                if (!dim && k != "b" && so == Tone.None)
                    for (var u = -1; u < 2; u++) p.Put(X + u, V + 1 + Math.Abs(u) * -1, Tone.E5);
            }
        }
        String(40, 12, 9, 1, ["h", "s"], 3.4, 15, true);
        String(58, 22, 15, 1, ["s", "b", "h"], 7, 21, false);
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(92, 0.56, 0), (126, 0.5, 26), (70, 0.66, 48), (16, 0.66, 66), (112, 0.78, 80), (44, 0.8, 12)])
        {
            var q = Mod(n + o, 92);
            var r = q < 24 ? 4 * Math.Sin(q / 24 * Math.PI) : 0;
            if (r > 0.8) Form(p, x, y * h, r + 1, 0, (u, v, _, _) => Math.Sqrt(Math.Abs(u)) + Math.Sqrt(Math.Abs(v)) < Math.Sqrt(r + 0.8) ? Tone.E4 : Tone.None);
        }
    }

    // Jirai Kei: black lace with a pink ribbon through it. Pretty hearts crack, and are pinned together again.
    internal static void Jirailace(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 1.1 - 0.42 + 0.07 * Math.Sin(x / 15.0 + n / 30.0);
            return q > 0 ? Ramp(q, [Tone.None, Tone.E4, Tone.E3, Tone.E3], x, y, 1) : Tone.None;
        });
        for (var j = 0; j * 13 < h + 13; j++)
            for (var i = -1; i * 22 < w + 22; i++) BowAt(p, i * 22 + (j % 2 != 0 ? 11 : 0) + Mod(n / 9.0, 22), j * 13 + 4, 4, 0, [Tone.None, Tone.E4, Tone.E4, Tone.E7, Tone.E7], Tone.None);
        // Lace: scallops with holes, a ribbon that runs through them. dir 1 hangs down, -1 stands up.
        void Lace(int y0, int dir, int s, int o)
        {
            for (var x = 0; x < w; x++)
            {
                var g = 14;
                var u = Mod(x + o, g) - g / 2.0 + 0.5;
                var D = s + 5.4 * Math.Sqrt(Math.Max(0, 1 - Square(u / 7.6))) + 0.6 * Math.Sin(n / 12.0 + x / 20.0);
                for (var v = 0; v <= D; v++)
                {
                    var e = D - v;
                    var c = Dist(u, v - s - 0.5);
                    var hole = (c < 2.8 && c > 1.4) || (e > 2 && Math.Abs(c - 4.7) < 0.7 && Mod(Math.Atan2(v - s, u) * 3.2, 1.3) < 0.65);
                    var row = v < s - 1.5 && v > s - 5.5;
                    p.Put(x, y0 + dir * v, e < 1 ? (x % 2 != 0 ? Tone.E0 : Tone.E2) : row ? (v < s - 4.5 || v > s - 2.5 ? Tone.E5 : Mod(x + o, 7) < 5 ? (Mod(x + o, 7) < 1 ? Tone.E2 : v < s - 3.5 ? Tone.E1 : Tone.E0) : Tone.E3) : hole ? Tone.E3 : Tone.E5);
                }
            }
        }
        var s = h < 60 ? 5 : 7;
        Lace(0, 1, s, 3);
        Lace(h - 1, -1, s, 10);
        // The hearts: all whole. They bob and beat softly, the large one glows.
        ReadOnlySpan<(int, double, int, int)> list = [(w - 25, 0.44, 13, 0), (w - 62, 0.62, 7, 44), (w - 5, 0.66, 6, 84), (w - 47, 0.27, 5, 100), (46, 0.745, 6, 20), (14, 0.735, 5, 66)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y0, r, o) = list[i];
            var y = Round(y0 * h + 1.8 * Math.Sin(n / 12.0 + i * 2));
            var rows = HEARTS(Mod(n + o, 26) < 5 ? r + 1 : r);
            if (r > 9) Halo(p, x, y, r * 2.1, [Tone.E4, Tone.E3, Tone.E3]);
            Paint(p, rows, x - (rows[0].Length >> 1), y - (rows.Length >> 1), c2 => c2 switch { 'a' => Tone.E1, 'b' => Tone.E0, 'c' or 'd' => Tone.E2, 's' => Tone.E6, _ => Tone.None });
        }
        Tone[] T = [Tone.E3, Tone.E2, Tone.E0, Tone.E1, Tone.E6];
        BowAt(p, 27, h - s + 1, 10, 0.05 * Math.Sin(n / 10.0), T);
        BowAt(p, w - 40, h - s + 2, 8, 0.05 * Math.Sin(n / 10.0 + 2), T);
        BowAt(p, w - 8, s - 1, 9, 0.16 + 0.05 * Math.Sin(n / 10.0 + 1), T);
        BowAt(p, 96, s - 2, 6, 0, T);
    }

    // Heartthrob: a tunnel of cut paper hearts, each with its shadow on the one below. Light shines at the end.
    internal static void Lovetunnel(PopCanvas p, int n, int w, int h)
    {
        var cx = w - 29;
        var cy = h * 0.6;
        var D = HeartRings(p, "lovetunnel", w, h, cx, cy);
        var G = 12.5;
        var o = n / 6.0;
        var beat = Mod(n, 20) < 6 ? 0.16 * Math.Sin(Mod(n, 20) / 6 * Math.PI) : 0;
        double At(int x, int y)
        {
            var d = D[Math.Max(0, Math.Min(h - 1, y)) * w + Math.Max(0, Math.Min(w - 1, x))];
            return d < 26 ? d / (1 + beat * (1 - d / 26)) : d;
        }
        Tone[] T = [Tone.E0, Tone.E1, Tone.E2, Tone.E3, Tone.E4, Tone.E5, Tone.E6];
        Pixels(p, w, h, (x, y) =>
        {
            var d = At(x, y);
            var k = Floor((d - o) / G);
            var q = (d - o) / G - k;
            if (k * G + o < 7) return Grain(x, y) > (d - 5) / 9 ? Tone.E0 : Tone.E1;
            var i = Math.Max(1, Math.Min(5.4, d / 11.5 + 0.2 + q * 0.7 + (Grain(x, y) - 0.5) * 0.4));
            return T[Floor(i) + (q * G < 1.2 ? -1 : Floor((At(x - 2, y - 3) - o) / G) > k ? 1 : 0)];
        });
        // Confetti hearts fly out of the light towards you.
        for (var i = 0; i < 13; i++)
        {
            var q = Mod(n * 0.9 + i * 11, 143) / 143;
            var g = i * 2.4 + 0.5;
            var d = 6 + q * q * 105;
            var x = cx + Math.Cos(g) * d;
            var y = cy + Math.Sin(g) * d * 0.62;
            var r = 1.2 + q * 7.5;
            if (q > 0.04)
                HeartAt(p, x, y, r, 0.5 * Math.Sin(n / 9.0 + i), [r > 4 ? Tone.E4 : Tone.None, i % 3 != 0 ? Tone.E3 : Tone.E2, i % 3 != 0 ? Tone.E2 : Tone.E1, i % 3 != 0 ? Tone.E1 : Tone.E0, Tone.E0], Softly(p, x, y, r));
        }
    }

    // Strawberry: a strawberry bed with ripe fruit, blossoms, and runners that hang from above.
    internal static void Berrygarden(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var s = Math.Sin((x + y * 0.8) / 17 + n / 60.0);
            var q = (double)y / h * 0.75 + s * 0.12 - 0.1;
            return Ramp(Clamp(q), s > 0.45 && x > 60 - y ? [Tone.F7, Tone.F7, Tone.None, Tone.E8] : [Tone.None, Tone.None, Tone.E8, Tone.E8], x, y, 1);
        });
        double S(int i) => 1.2 * Math.Sin(n / 15.0 + i * 1.3);
        var K = h < 60 ? 0.8 : 1;
        Tone[] L = [Tone.E6, Tone.E5, Tone.E4];
        Tone[] F = [Tone.E5, Tone.F5, Tone.F4];
        void Berry(double x, double y, double r, double a, Tone so = Tone.None, (Tone, Tone, Tone) T = default)
        {
            double W(double t) => t < 0 || t > 1 ? -1 : t < 0.3 ? Math.Sqrt(1 - Square((0.3 - t) / 0.38)) : Math.Pow(Math.Cos((t - 0.3) / 0.7 * Math.PI / 2), 0.72);
            bool In(double u, double v) => Math.Abs(u) < W((v + 1) / 2.1) * 0.92;
            Form(p, x, y, r * 1.35, a, (u, v, _, _) =>
            {
                u /= r;
                v /= r;
                var e = 1.05 / r;
                if (r > 4 && v < 0)
                {
                    foreach (var g in (ReadOnlySpan<double>)[0.1, 0.85, 1.57, 2.3, 3.04])
                    {
                        var c = Math.Cos(g);
                        var q = Math.Sin(g);
                        var U = u * c + (v + 0.95) * q;
                        var V = (v + 0.95) * c - u * q;
                        var L = 0.82;
                        if (U > -0.1 && U < L && Math.Abs(V) < 0.25 * Math.Sin(Math.PI * (0.25 + 0.72 * U / L))) return V * c > 0.02 ? Tone.E5 : Tone.E4;
                    }
                }
                if (!In(u, v)) return Tone.None;
                if (!In(u + e, v) || (v > 0 && !In(u, v + e))) return T.Item1;
                var gy = Floor((v + 1) * r / 3);
                var gx = Mod(Round(u * r) + (gy % 2 != 0 ? 2 : 0), 4);
                if (r > 4 && gx == 0 && Floor((v + 1) * r) % 3 == 1) return Tone.E3;
                if (Dist(u + 0.42, (v + 0.32) * 0.8) < 0.17) return Tone.S;
                var l = -u * 0.6 - v * 0.35;
                return l > 0.3 ? T.Item3 : l < -0.36 ? T.Item1 : T.Item2;
            }, so);
        }
        // Far plants, soft.
        for (var i = 0; i < 13; i++) LeafAt(p, i * 11.4, h - 6, (13 + Bits(i, 3) * 9) * K, -Math.PI / 2 + (Bits(i, 4) - 0.5) * 1.5 + S(i) * 0.03, F);
        foreach (var (x, y0, r, i) in (ReadOnlySpan<(int, double, double, int)>)[(w - 11, 0.42, 7.5, 0), (w - 28, 0.24, 6, 1), (w - 41, 0.06, 4.6, 2), (w, 0.12, 5.5, 3)])
        {
            var a = 0.13 * Math.Sin(n / 13.0 + i * 1.7);
            var l = y0 * h;
            var X = x + Math.Sin(a) * l;
            var Y = l;
            Curve(p, [(x, -2), (x + Math.Sin(a) * l * 0.4 + 1, l * 0.5), (X, Y)], Tone.E5);
            LeafAt(p, x + 1, l * 0.3 - 1, 9, 0.5 + a, L);
            LeafAt(p, x, l * 0.3 - 2, 9, 2.6 + a, L);
            Berry(X - Math.Sin(a) * r, Y + r, r * K, -a, Softly(p, X, Y + r, r), (Tone.E2, Tone.E0, Tone.E1));
        }
        // The bed: leaves, then fruit, then leaves in front.
        for (var i = 0; i < 17; i++) LeafAt(p, i * 8.7 - 2, h + 2, (12 + Bits(i, 1) * 9) * K, -Math.PI / 2 + (Bits(i, 2) - 0.5) * 2 + S(i) * 0.04, L);
        ReadOnlySpan<(int, int, double, double)> list = [(13, 13, 8.5, 0.2), (30, 7, 6.5, -0.3), (58, 9, 7.5, 0.15), (w - 60, 7, 6, -0.2), (w - 41, 12, 8.5, 0.25), (w - 9, 8, 7.5, -0.25)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, r, a) = list[i];
            var X = x + S(i) * 0.6;
            var Y = h - y * K;
            Curve(p, [(X - 6, h), (X - 3, Y - r * 1.7), (X, Y - r)], Tone.E5);
            Berry(X, Y, r * K, a + 0.05 * S(i + 1), T: (Tone.E2, Tone.E0, Tone.E1));
        }
        for (var i = 0; i < 13; i++) LeafAt(p, i * 11.4 - 3 + Bits(i, 7) * 5, h + 3, 9 + Bits(i, 5) * 5, -Math.PI / 2 + (Bits(i, 6) - 0.5) * 2.2 + S(i + 4) * 0.05, [Tone.E6, Tone.E4, Tone.L4]);
        ReadOnlySpan<(int, int, double)> list2 = [(43, 17, 5), (22, 23, 3.6), (w - 70, 16, 4.4), (w - 25, 15, 5.2), (74, 8, 4), (2, 7, 4)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, y, r) = list2[i];
            var X = x + S(i + 2);
            var Y = h - y * K;
            p.Line(x, h - 3, X, Y, Tone.E5);
            Blossom(p, X, Y, r, 0.3 * i + S(i) * 0.08, (Tone.E8, Tone.E8, Tone.E7, Tone.E9), Softly(p, X, Y, r));
        }
        for (var i = 0; i < 9; i++)
        {
            var q = Mod(n * 0.55 + i * 13, h + 20);
            var x = Bits(i, 11) * w + 6 * Math.Sin(q / 10 + i);
            var y = q - 8;
            var so = Softly(p, x, y, 2);
            var f = Math.Sin(q / 5 + i) > 0;
            p.Put(x, y, Tone.E7, so);
            p.Put(x + 1, y, Tone.E7, so);
            p.Put(x + (f ? 2 : 1), y + (f ? 0 : 1), Tone.E8, so);
        }
    }

    // Menhera: a pastel sickroom wall, a heartbeat that runs along it, and padded pills and plasters that float by.
    internal static void Wardtiles(PopCanvas p, int n, int w, int h)
    {
        var shine = Mod(n * 1.5, w + 150) - 30;
        Pixels(p, w, h, (x, y) =>
        {
            var X = x % 15;
            var Y = (y + 4) % 15;
            var q = Math.Abs(x + y * 0.7 - shine);
            if (X == 14 || Y == 14) return Tone.E4;
            if (q < 9 && Grain(x, y) > q / 9) return Tone.E6;
            if (X == 0 || Y == 0) return Tone.E6;
            return (double)y / h - 0.45 + (X + Y) / 60.0 > Grain(x, y) * 0.9 ? Tone.F5 : Tone.None;
        });
        // The line: flat, a beat, then a heart.
        var foot = h - (h < 60 ? 9 : 13);
        var at = Mod(n * 1.7, w + 46);
        double Y(double x)
        {
            var q = Mod(x, 69);
            return q < 30 ? 0 : q < 36 ? -Math.Sin((q - 30) / 6 * Math.PI) * 3 : q < 40 ? 0 : q < 42 ? (q - 40) * 2 : q < 46 ? 4 - (q - 42) * 5 : q < 50 ? -16 + (q - 46) * 5.5 : q < 53 ? 6 - (q - 50) * 2 : q < 60 ? -Math.Sin((q - 53) / 7 * Math.PI) * 3.4 : 0;
        }
        void Shade(Action<double, double, bool, Tone> draw, double x, double y, Tone so)
        {
            draw(x + 2, y + 3, true, so);
            draw(x, y, false, so);
        }
        Action<double, double, bool, Tone> Caps(double r, double a, bool two) => (x, y, dark, so) => Form(p, x, y, r + 1, a, (u, v, _, _) =>
        {
            var d = Pill(u, v, r, r * 0.46, r * 0.46);
            if (d > 0) return Tone.None;
            if (dark) return Tone.E5;
            if (d > -1.05 && v > -r * 0.1) return two && u > 0 ? Tone.E5 : Tone.E2;
            var l = v < -r * 0.14;
            return u > 0 ? (l ? Tone.E3 : v > r * 0.2 ? Tone.E4 : Tone.E6) : (v < -r * 0.12 && v > -r * 0.3 && u < -r * 0.15 && u > -r * 0.75) ? Tone.E3 : l ? Tone.E1 : v > r * 0.2 ? Tone.E2 : Tone.E0;
        }, so);
        Action<double, double, bool, Tone> Strip(double r, double a) => (x, y, dark, so) => Form(p, x, y, r + 1, a, (u, v, _, _) =>
        {
            var d = Pill(u, v, r, r * 0.38, r * 0.3);
            if (d > 0) return Tone.None;
            if (dark) return Tone.E5;
            if (d > -1 && v > 0) return Tone.E2;
            if (Math.Abs(u) < r * 0.36) return Math.Abs(u) > r * 0.36 - 1 ? Tone.E2 : v < 0 ? Tone.E3 : Tone.E6;
            if (Round(Math.Abs(u) - r * 0.36) % 3 == 2 && Round(v + 30) % 3 == 0) return Tone.E2;
            return v < -r * 0.12 ? Tone.E1 : Tone.E0;
        }, so);
        Action<double, double, bool, Tone> Plus(double r, double a) => (x, y, dark, so) => Form(p, x, y, r + 1, a, (u, v, _, _) =>
        {
            var d = Math.Min(Pill(u, v, r, r * 0.4, 1.2), Pill(u, v, r * 0.4, r, 1.2));
            if (d > 0) return Tone.None;
            if (dark) return Tone.E5;
            return d > -1 && u + v > -r * 0.2 ? Tone.E2 : u + v < -r * 0.3 ? Tone.E1 : u + v > r * 0.5 ? Tone.E2 : Tone.E0;
        }, so);
        Action<double, double, bool, Tone> Heart(int r, double a) => (x, y, dark, so) =>
        {
            HeartAt(p, x, y, r, a, dark ? [Tone.E5, Tone.E5, Tone.E5, Tone.E5, Tone.E5] : [Tone.E0, Tone.E0, Tone.E1, Tone.E3, Tone.E3], so);
            if (!dark)
            {
                void S(double g) => Form(p, x + r * 0.1, y - r * 0.05, r * 0.7, a + g, (u, v, _, _) =>
                {
                    var d = Pill(u, v, r * 0.62, r * 0.2, 1.4);
                    return d > 0 ? Tone.None : Math.Abs(u) < r * 0.2 ? Tone.E3 : d > -0.9 ? Tone.E9 : Tone.E8;
                }, so);
                S(0.75);
                S(-0.75);
            }
        };
        double Wob(int i) => 0.16 * Math.Sin(n / 14.0 + i * 2);
        ReadOnlySpan<(int, double, int, Action<double, double, bool, Tone>)> list = [(w - 13, 0.2, 9, Caps(10, 0.7 + Wob(0), true)), (w - 48, 0.1, 5, Plus(6, 0.2 + Wob(1))), (w - 34, 0.45, 11, Heart(11, Wob(3))), (w - 5, 0.55, 6, Plus(7.5, -0.2 + Wob(4))), (19, 0.74, 7, Strip(10, -0.35 + Wob(2))), (66, 0.73, 6, Plus(7, 0.12 + Wob(6))), (w - 50, 0.94, 7, Caps(8, -0.5 + Wob(5), true)), (2, 0.98, 6, Plus(6, Wob(7)))];
        for (var i = 0; i < list.Length; i++)
        {
            var (o, y, r, d) = list[i];
            var x = o + 4 * Math.Sin(n / 37.0 + i * 2.6);
            var Y2 = y * h + 2.4 * Math.Sin(n / 13.0 + i * 1.9);
            Shade(d, x, Y2, Softly(p, x, Y2, r));
        }
        for (var x = 0; x < w; x++)
        {
            var d = at - x;
            var on = d > 0 && d < 60;
            var a = foot + Y(x);
            var b = foot + Y(x + 1);
            var l = Math.Min(a, b);
            var m = Math.Abs(a - b);
            if (on && d < 44) p.Box(x, l - 1, 2, m + 4, Tone.E1);
            p.Box(x, l, 1, m + 1, on ? Tone.E0 : Tone.E5);
            if (on && d < 30) p.Box(x, l + 1, 1, m + 1, Tone.E2);
        }
        if (at < w)
        {
            p.Disc(at, foot + Y(at), 3.2, Tone.E1);
            p.Disc(at, foot + Y(at), 1.8, Tone.E3);
        }
        for (var i = 0; i < 10; i++)
        {
            var q = Mod(n * 0.5 + i * 17, h + 8);
            var x = Bits(i, 21) * w;
            p.Box(x, h - q, i % 3 != 0 ? 1 : 2, i % 3 != 0 ? 1 : 2, i % 2 != 0 ? Tone.E1 : Tone.E3);
        }
    }

    // Decora: a heap of glossy clips, beads and sweets. They wiggle, and one after the other hops.
    internal static void Clippile(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var X = Mod(x + (n >> 3), 12);
            var Y = Mod(y + (n >> 3), 12);
            return Dist(X - 3, Y - 3) < 1.8 || Dist(X - 9, Y - 9) < 1.8 ? Tone.F6 : (double)y / h * 0.9 + (double)x / w * 0.5 - 0.85 > Grain(x, y) ? Tone.F8 : Tone.None;
        });
        int[] C = [0, 1, 2, 3, 4, 5, 8];
        Tone[] ToneOf(int c) => [Tone.None, c == 2 ? Tone.E8 : Nth(Tone.D0, c), Nth(Tone.E0, c), Nth(Tone.L0, c), Tone.E6];
        void Beads((int, double)[] pts, double r, int o)
        {
            var N = pts.Length - 1;
            for (var i = 0; i < 40; i++)
            {
                var q = i / 39.0 * N;
                var k = Math.Min(N - 1, Floor(q));
                var f = q - k;
                var x = pts[k].Item1 + (pts[k + 1].Item1 - pts[k].Item1) * f;
                var y = pts[k].Item2 + (pts[k + 1].Item2 - pts[k].Item2) * f + Math.Sin(f * Math.PI) * 7 + 0.7 * Math.Sin(n / 10.0 + i / 5.0);
                if (i % 2 != 0) continue;
                var c = C[(int)Mod(i / 2.0 + o, 7)];
                var so = Softly(p, x, y, r);
                p.Disc(x + 1, y + 1, r, Tone.E7 | so);
                p.Disc(x, y, r, ToneOf(c)[1] | so);
                p.Disc(x - 0.5, y - 0.5, r - 0.7, Nth(Tone.E0, c) | so);
                p.Put(x - 1, y - 1, Tone.E6, so);
            }
        }
        Beads([(w - 58, -4), (w - 22, 6), (w + 6, -6)], 2.2, 0);
        Beads([(-6, h * 0.52), (26, h * 0.66), (66, h * 0.64), (w - 28, h * 0.5), (w + 8, h * 0.18)], 2.2, 3);
        // No outlines: each thing has a lit side, a shaded side, and a warm shadow on what lies below it.
        Tone[] Flat(Tone t) => [Tone.None, t, t, t, t];
        void Shape(string k, double x, double y, double r, double a, Tone[] T, Tone so)
        {
            var dark = T[1] == T[2];
            if (k == "s") StarAt(p, x, y, r + 1, a, T, so);
            else if (k == "h") HeartAt(p, x, y, r, a, T, so);
            else if (k == "b") BowAt(p, x, y, r * 1.25, a, T, so);
            else if (k == "f") Blossom(p, x, y, r + 1, a, (Tone.None, T[1], T[2], dark ? T[1] : T[2] == Tone.E2 ? Tone.E6 : Tone.E2), so);
            else if (k == "m")
            {
                Form(p, x, y, r + 0.5, a, (u, v, _, _) =>
                {
                    var d = Dist(u, v) / r;
                    if (d > 1) return Tone.None;
                    if (dark) return T[1];
                    if (Math.Abs(Math.Abs(u) - r * 0.32) < 0.6 && v < 0 && v > -r * 0.42) return Tone.E9;
                    if (v > r * 0.2 && Math.Abs(Dist(u, v) - r * 0.52) < 0.6) return Tone.E9;
                    if (Dist(u + r * 0.55, v + r * 0.55) < r * 0.2) return Tone.E6;
                    return u + v < -r * 0.62 ? T[3] : u + v > r * 0.72 || (d > 1 - 1.1 / r && u + v > 0) ? T[1] : T[2];
                }, so);
            }
            else if (k == "c")
            {
                Form(p, x, y, r * 1.6, a, (u, v, _, _) =>
                {
                    var U = Math.Abs(u);
                    var W = U > r * 0.75 ? (U - r * 0.75) * 0.9 + 1.4 : 0;
                    var d = Dist(u, v);
                    if (d < r * 0.86)
                        return dark ? T[1] : d > r * 0.86 - 1.1 && u + v > 0 ? T[1] : Dist(u + r * 0.35, v + r * 0.35) < r * 0.16 ? Tone.E6 : Mod(Math.Atan2(v, u) / 6.283 * 6 + d / r * 1.1, 2) < 1 ? Tone.E6 : T[2];
                    return U < r * 1.5 && Math.Abs(v) < W ? (dark || v > W * 0.35 ? T[1] : Round(v) % 2 != 0 ? T[2] : T[3]) : Tone.None;
                }, so);
            }
            else if (k == "o")
            {
                Form(p, x, y, r * 1.5, a, (u, v, _, _) =>
                {
                    var d = Pill(u, v, r * 1.4, r * 0.36, r * 0.34);
                    return d > 0 ? Tone.None : dark || v > r * 0.12 ? T[1] : v < -r * 0.06 ? (v < -r * 0.14 && u < -r * 0.3 && u > -r * 0.9 ? Tone.E6 : T[3]) : T[2];
                }, so);
            }
        }
        void One(string k, int x, double y, double r, double a, int c, Tone so)
        {
            Shape(k, x + 1.2, y + 1.8, r, a, Flat(Tone.E7), so);
            Shape(k, x, y, r, a, ToneOf(c), so);
        }
        // From back to front: the heap is high on the right and low on the left.
        string[] kinds = ["s", "b", "f", "c", "h", "m", "o", "s", "h", "f", "b", "m"];
        var i = 0;
        var hopping = Floor(n / 9.0) % 23;
        foreach (var (row, gap, k, r) in (ReadOnlySpan<(int, int, double, double)>)[(1, 14, 0.52, 7), (2, 13, 0.82, 6.8), (3, 13, 1.02, 7.8)])
        {
            for (var x = row == 1 ? w - 37 : row * 5 - 6; x < w + 6; x += gap)
            {
                i++;
                var rise = h * (row == 1 ? 0.04 * Math.Cos(x / 5.0) - 0.32 * Clamp((x - w + 40) / 40.0) : row == 2 ? -0.22 * Math.Pow(Clamp((x - 80) / 58.0), 1.2) : -0.05 * Clamp((x - 80) / 58.0));
                var y = h * k * 0.94 + rise + 2.5 * Math.Sin(i * 2.6);
                var t = Mod(n, 9);
                var up = hopping == i % 23 ? Math.Sin(t / 9 * Math.PI) * 5 : 0;
                var a = (Bits(i, 31) - 0.5) * (kinds[(i * 5) % 12] == "m" ? 0.3 : 0.9) + 0.09 * Math.Sin(n / 7.0 + i * 1.9);
                var so = Softly(p, x, y, r);
                One(kinds[(i * 5) % 12], x, y - up, r * (0.86 + Bits(i, 32) * 0.3), a, row == 1 ? ((ReadOnlySpan<int>)[4, 1, 0])[i % 3] : C[(i * 3) % 7], so);
            }
        }
        ReadOnlySpan<(int, double, string, int, int)> list = [(w - 9, 0.1, "h", 6, 0), (w - 29, 0.17, "f", 5, 4), (w - 47, 0.05, "s", 5, 1)];
        for (var j = 0; j < list.Length; j++)
        {
            var (x, y, k, r, c) = list[j];
            One(k, x, y * h, r, 0.2 * Math.Sin(n / 8.0 + j * 2), c, Softly(p, x, y * h, r));
        }
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(92, 0.4, 0), (72, 0.58, 30), (20, 0.62, 55), (w - 5, 0.34, 75)])
        {
            var q = Mod(n + o, 88);
            var r = q < 16 ? Round(3.5 * Math.Sin(q / 16 * Math.PI)) : 0;
            if (r != 0) Glint(p, x, y * h, r, Tone.E6, Tone.E6);
        }
    }

    // Custard Nap: puddings doze in the last sun, on a lake of cream. They breathe, and caramel runs down.
    internal static void Puddinghills(PopCanvas p, int n, int w, int h)
    {
        var sx = w - 15;
        var sy = h * 0.3;
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1.05 - Dist((x - sx) / 84.0, (y - sy) / 56);
            return Ramp(Clamp(q), [Tone.None, Tone.None, Tone.E8, Tone.E1, Tone.E1, Tone.S], x, y, 1);
        });
        p.Disc(sx, sy, h < 60 ? 11 : 15, Tone.E6);
        foreach (var (o, y, r) in (ReadOnlySpan<(int, double, int)>)[(20, 0.12, 5), (96, 0.1, 6), (124, 0.4, 5)])
        {
            var x = Mod(o + n * 0.05, w + 40) - 20;
            Puffs(p, [(x - r, y * h + 1, r * 0.7), (x + r, y * h + 1, r * 0.8), (x, y * h - 1, r)], [Tone.E8, Tone.S, Tone.E6], -0.3, -0.8);
        }
        // One pudding: b its breath, T tones from shade to light.
        (int, int, int) Pud(int x, int foot, int wide, double tall, int i, bool near)
        {
            var b = Math.Sin(n / 10.0 + i * 1.7);
            var H = Round(tall + b * tall / 20);
            var top = foot - H;
            double Half(int v) => wide / 2.0 * (0.66 + 0.34 * Math.Pow(Clamp((double)v / H), 0.8)) - (v < 3 ? (3 - v) * (3 - v) * 0.5 : 0) - (v > H - 2 ? 1 : 0) - b * 0.6;
            Tone[] T = near ? [Tone.E5, Tone.E2, Tone.E0, Tone.E0, Tone.E1] : [Tone.E2, Tone.E9, Tone.E8, Tone.E1];
            Tone[] S = near ? [Tone.E4, Tone.E3, Tone.E3, Tone.E5] : [Tone.E5, Tone.E5, Tone.E2];
            for (var v = 0; v <= H; v++)
            {
                var q = Half(v);
                var l = Round(x - q);
                var r = Round(x + q);
                for (var u = l; u <= r; u++)
                {
                    var f = (double)(u - l) / Math.Max(1, r - l);
                    var drip = H * 0.22 + H * 0.2 * (0.5 + 0.5 * Math.Sin((double)((u - x) * 13) / wide + i * 2)) * (0.8 + 0.2 * Math.Sin(n / 30.0 + i + Floor((u - x) / 4.0)));
                    var l0 = 0.94 - Math.Pow(Math.Abs(f - 0.34) * 1.35, 1.4);
                    var X = u;
                    var Y = top + v;
                    Tone t = Tone.None;
                    if (v < drip)
                        t = v < drip - 1 || f > 0.8 ? (near && v > 1 && v < 3.5 && f > 0.2 && f < 0.48 ? Tone.E6 : near && f > 0.12 && f < 0.17 && v > 3 ? Tone.E5 : Ramp(l0 * (v < 3 ? 1.1 : 0.8), S, X, Y, 0.35)) : near ? Tone.E4 : Tone.E5;
                    else t = v < drip + 1.4 && near ? Tone.E2 : Ramp(l0 - (v > H - 3 ? 0.15 : 0), T, X, Y, 0.8);
                    p.Put(X, Y, t);
                }
            }
            return (x, top, H);
        }
        void Face(int x, int y, int s, int i)
        {
            var o = Mod(n + i * 30, 160) > 150;
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                var X = x + m * s;
                if (o) p.Box(X, y - 1, 1, 2, Tone.E4);
                else
                {
                    p.Put(X - 1, y, Tone.E4);
                    p.Put(X, y + 1, Tone.E4);
                    p.Put(X + 1, y, Tone.E4);
                }
                p.Box(X + (m > 0 ? 1 : -2), y + 3, 2, 1, Tone.F7);
            }
            p.Put(x, y + 2, Tone.E4);
        }
        var K = h < 60 ? 0.74 : 1;
        ReadOnlySpan<(int, int, int)> list = [(8, 22, 21), (36, 28, 24), (70, 24, 19), (104, 30, 30), (134, 26, 25)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, q, t) = list[i];
            Pud(x, h - 7, q, t * K, i, false);
        }
        // Cream: a lake with soft waves.
        for (var x = 0; x < w; x++)
        {
            for (var y = Round(h - 9 + Wave(x + n * 0.2, 37, 1.2)); y < h; y++)
            {
                var v = y - h + 9;
                p.Put(x, y, Mod(x + v * 5 + Round(3 * Math.Sin(n / 12.0 + v)), 23) < 7 - v * 0.4 && v % 3 == 1 ? Tone.E1 : v < 1 ? Tone.E6 : Tone.S);
            }
        }
        foreach (var (x, q, t, i, k) in (ReadOnlySpan<(int, int, int, int, int)>)[(20, 25, 20, 5, 1), (62, 21, 15, 6, 0), (97, 34, 29, 2, 2), (128, 22, 18, 8, 3)])
        {
            var foot = h - 3 + (k % 2);
            Oval(p, x + 1, foot, q / 2.0 + 3, 1.8, Tone.E8);
            var (X, top, H) = Pud(x, foot, q, t * K, i, true);
            if (H > 12) Face(X - 1, Round(top + H * 0.62), q > 30 ? 5 : 3, k);
            else Face(X, Round(top + H * 0.62), 3, k);
            if (k == 2)
            {
                Ball(p, X - 4, top - 1, 3.4, 2.6, [Tone.E1, Tone.E6, Tone.E6]);
                Ball(p, X + 4, top - 1, 3.4, 2.6, [Tone.E8, Tone.E6, Tone.E6]);
                Ball(p, X, top - 3, 4, 3, [Tone.E1, Tone.E6, Tone.E6]);
                Curve(p, [(X + 1, top - 9), (X + 2, top - 13), (X + 6, top - 15)], Tone.E3);
                Ball(p, X, top - 7, 3, 3, [Tone.D7, Tone.E7, Tone.E7]);
                p.Put(X - 1, top - 8, Tone.E6);
            }
            if (k == 1)
            {
                Ball(p, X, top - 1, 4, 2.6, [Tone.E1, Tone.E6, Tone.E6]);
                Ball(p, X, top - 3, 2, 2, [Tone.E1, Tone.E6, Tone.E6]);
            }
        }
        ReadOnlySpan<(int, double, int)> list2 = [(108, 0.36, 0), (30, 0.7, 40), (134, 0.62, 66)];
        for (var k = 0; k < list2.Length; k++)
        {
            var (x, y, o) = list2[k];
            for (var i = 0; i < 3; i++)
            {
                var q = Mod(n + o + i * 28, 84);
                if (k != 0 && q > 54) continue;
                p.Art("zed", x + q * 0.14 + 2 * Math.Sin(q / 9), y * h - q * 0.34, q > 70 ? Tone.E5 : Tone.E3);
            }
        }
    }
}
