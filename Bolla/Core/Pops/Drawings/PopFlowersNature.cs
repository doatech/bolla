using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopFlowersNature
{
    // Red Plum: a branch over a wash of ink and peach. The wind takes petals along.
    internal static void Redplum(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = (x - w * 0.6 + 16 * Noise(x / 16.0, y / 13.0) + 5 * Noise(x / 4.0, y / 4.0) - ((double)y / h - 0.4) * 8) / (w * 0.42);
            return q < 0.05 ? Tone.None : Ramp(Clamp(q * 0.86), [Tone.None, Tone.E5, Tone.E5, Tone.E4, Tone.E4, Tone.E3, Tone.E3], x, y, 1);
        });
        double Sway(double x) => 1.3 * Math.Sin(n / 15.0 + x / 30) * Clamp((w - x) / 60);
        (int, double, double)[][] lim = [[(w + 2, 0.72, 5.5), (w - 14, 0.7, 4.4), (w - 32, 0.66, 3.4), (w - 50, 0.72, 2.2), (w - 72, 0.8, 1)], [(w - 20, 0.68, 3), (w - 28, 0.48, 2.2), (w - 34, 0.3, 1.4), (w - 47, 0.2, 0.8)], [(w + 2, 0.3, 2.6), (w - 12, 0.24, 1.8), (w - 26, 0.12, 1)], [(w - 40, 0.68, 1.8), (w - 50, 0.58, 1.3), (w - 62, 0.9, 0.9)], [(w - 8, 0.74, 2.2), (w - 24, 0.94, 1)]];
        foreach (var L in lim)
        {
            var list = L[1..];
            for (var i = 0; i < list.Length; i++)
            {
                var (X, Y, R) = list[i];
                var (x, y, r) = L[i];
                var c = Ceil(Dist(X - x, (Y - y) * h));
                for (var k = 0; k <= c; k++)
                {
                    var t = (double)k / c;
                    var xx = x + (X - x) * t;
                    var yy = (y + (Y - y) * t) * h + 1.2 * Math.Sin(xx / 4) + Sway(xx);
                    var q = r + (R - r) * t;
                    p.Box(xx, yy - q / 2, 1, Math.Max(1, q), Tone.E7);
                    if (q > 1.4) p.Put(xx, yy - q / 2, Tone.E8);
                }
            }
        }
        void Bloom(double x, double y, double r, double a, bool k)
        {
            y += Sway(x);
            (Tone, Tone, Tone) T = k ? (Tone.E2, Tone.E6, Tone.E1) : (Tone.E0, Tone.L0, Tone.E1);
            Form(p, x, y, r + 1, a, (u, v, _, _) =>
            {
                var d = Dist(u, v);
                var g = Math.Atan2(v, u);
                if (d > r * (0.62 + 0.4 * Five(g))) return Tone.None;
                if (d < r * 0.24) return Tone.E9;
                if (Five(g) < 0.3 && d > r * 0.3) return T.Item3;
                return d > r * 0.62 && u + v < 0 ? T.Item2 : d < r * 0.45 ? T.Item3 : T.Item1;
            });
        }
        for (var i = 0; i < 46; i++)
        {
            var L = lim[i % 5];
            var j = Math.Min(L.Length - 2, Floor(Bits(i, 1) * (L.Length - 1)) + (i % 5 == 0 ? 1 : 0));
            var t = Bits(i, 2);
            var (x, y, _) = L[j];
            var (X, Y, _) = L[j + 1];
            var xx = x + (X - x) * t + (Bits(i, 3) - 0.5) * 9;
            var yy = (y + (Y - y) * t) * h + (Bits(i, 4) - 0.55) * 11;
            Bloom(xx, yy, 2.6 + Bits(i, 5) * 3.4, i + 0.08 * Math.Sin(n / 11.0 + i), i % 5 == 3 || i % 9 == 0);
        }
        for (var i = 0; i < 16; i++)
        {
            var q = Mod(n * (0.9 + 0.5 * Bits(i, 6)) + i * 21, 170);
            var x = w - 20 - q * 0.95 + 5 * Math.Sin(q / 9 + i);
            var y = h * (0.25 + 0.5 * Bits(i, 7)) + q * 0.22 + 4 * Math.Sin(q / 13 + i);
            var s = Softly(p, x, y, 2);
            var t = i % 3 != 0 ? Tone.E0 : Tone.E2;
            p.Put(x, y, t, s);
            p.Put(x + 1, y, t, s);
            if (Mod(q, 12) < 7) p.Put(x + 1, y + 1, Tone.E1, s);
            else p.Put(x, y - 1, Tone.L0, s);
        }
    }

    // Peach Lilies: flowers that open one after the other, petals in the wind.
    internal static void Lilies(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.9 - Dist((x - w + 8) / 74.0, (y - h + 8) / 60.0);
            return q > 0 ? Ramp(q, [Tone.None, Tone.E6, Tone.E6, Tone.E5], x, y, 1) : Tone.None;
        });
        void Lily(double x, double y, int r, double a, double o, int i)
        {
            var k = 0.82 + 0.18 * Math.Sin(n / 21.0 + i);
            foreach (var pass in (ReadOnlySpan<int>)[0, 1])
            {
                for (var j = pass; j < 6; j += 2)
                {
                    var g = a + j / 6.0 * 2 * Math.PI;
                    var L = r * (pass != 0 ? 1 : 0.94) * o * k;
                    var X = x + Math.Cos(g) * L * 0.5;
                    var Y = y + Math.Sin(g) * L * 0.5;
                    Form(p, X, Y, L * 0.62, g, (u, v, _, _) =>
                    {
                        var q = u / L + 0.5;
                        if (q < 0 || q > 1) return Tone.None;
                        var W = L * 0.3 * Math.Pow(Math.Sin(Math.PI * Math.Pow(q, 0.75)), 0.8);
                        var V = Math.Abs(v);
                        if (V > W) return Tone.None;
                        if (r > 7 && V > W - 1.1) return Tone.E4;
                        if (V < 0.55 && r > 9 && q < 0.8) return Tone.E2;
                        var l = -Math.Sin(g) * 0.3 - Math.Cos(g) * 0.2 + q * 0.6 - v * 0.03;
                        return l > 0.42 ? Tone.E1 : l < 0.02 ? Tone.E2 : Tone.E0;
                    });
                }
            }
            var R = Math.Max(1.3, r * 0.15);
            p.Disc(x, y, R + 0.8, Tone.E4);
            p.Disc(x, y, R, Tone.E3);
            if (r > 9)
            {
                for (var j = 0; j < 6; j++)
                {
                    var g = a + 0.5 + j;
                    p.Line(x, y, x + Math.Cos(g) * r * 0.3, y + Math.Sin(g) * r * 0.3, Tone.E3);
                    p.Put(x + Math.Cos(g) * r * 0.34, y + Math.Sin(g) * r * 0.34, Tone.E4);
                }
            }
        }
        Tone[] L = [Tone.E8, Tone.D7, Tone.E7];
        double S(int i) => 1.2 * Math.Sin(n / 18.0 + i);
        for (var i = 0; i < 16; i++) LeafAt(p, w - 96 + i * 6.4, h + 3, 11 + Bits(i, 1) * 8 + i * 0.7, -Math.PI / 2 + (Bits(i, 2) - 0.5) * 1.3 + S(i) * 0.04, L);
        double Wake(int i)
        {
            var q = Mod(n - i * 9, 220);
            return q < 26 ? Smooth(q / 26) * 0.3 + 0.7 : q > 200 ? 1 - (q - 200) / 20 * 0.3 : 1;
        }
        ReadOnlySpan<(int, int, int, double)> list = [(w - 108, 2, 5, 0.2), (w - 97, 1, 7, 0.6), (w - 84, 5, 7, 0.1), (w - 72, 1, 10, 0.9), (w - 58, 9, 10, 0.4), (w - 42, 3, 14, 0.7), (w - 4, 49, 15, 0.4), (w - 30, 24, 18, 0.2), (w - 5, 16, 21, 0.8)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, r, a) = list[i];
            Lily(x + S(i), h - y * Math.Min(1, h / 62.0), r, a + 0.04 * S(i + 2), Wake(i), i);
        }
        for (var i = 0; i < 13; i++)
        {
            var q = Mod(n * (0.8 + 0.4 * Bits(i, 3)) + i * 23, 150);
            var x = w - q * 0.95 + 4 * Math.Sin(q / 8);
            var y = h * (0.9 - 0.6 * Bits(i, 4)) - q * 0.16 + 5 * Math.Sin(q / 12 + i);
            var so = Softly(p, x, y, 3);
            var a = Math.Sin(q / 7 + i);
            if (a > 0)
            {
                p.Box(x, y, 1, 1, Tone.E2);
                p.Put(x + 1, y - 1, Tone.E0, so);
                p.Put(x + 2, y - 1, Tone.E0, so);
                p.Put(x + 1, y, Tone.E0, so);
            }
            else
            {
                p.Put(x, y, Tone.E0, so);
                p.Put(x + 1, y, Tone.E0, so);
                p.Put(x + 2, y + 1, Tone.E2, so);
            }
        }
    }

    // Sunflowers: a tall one in the evening sun, more behind it.
    internal static void Sunflowers(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1 - Dist((x - w + 14) / 92.0, (y - h * 0.4) / 72) + 0.05 * Math.Sin(Math.Atan2(y - 10, x - w) * 14 + n / 22.0);
            return q > 0 ? Ramp(q * 0.9, [Tone.None, Tone.E9, Tone.E9, Tone.E3, Tone.E3], x, y, 1) : Tone.None;
        });
        Tone[] L = [Tone.E7, Tone.D6, Tone.E6];
        double S(int i) => Math.Sin(n / 20.0 + i * 1.6);
        ReadOnlySpan<(int, int, int, double)> list = [(w - 58, h, 20, -0.7), (w - 64, h + 1, 17, -2.3), (w - 84, h + 1, 14, -0.9), (w - 13, h - 8, 22, -2.8), (w - 4, h - 24, 18, 2.7), (w - 44, h - 1, 18, -1.9)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, l, a) = list[i];
            LeafAt(p, x, y, l, a + 0.07 * S(i), L);
        }
        void Sun(double x, double y, double r, double a, int i)
        {
            var c = r > 14 ? 17 : r > 8 ? 13 : 9;
            foreach (var ps in (ReadOnlySpan<int>)[0, 1])
            {
                for (var k = 0; k < c; k++)
                {
                    var g = a + (k + ps * 0.5) / c * 2 * Math.PI;
                    var l = r * (ps != 0 ? 0.94 : 1) * (0.94 + 0.08 * Math.Sin(k * 2.3) + 0.03 * Math.Sin(n / 9.0 + k));
                    var l0 = r * 0.42;
                    var m = (l + l0) / 2;
                    var half = (l - l0) / 2;
                    var W = r * (r > 14 ? 0.15 : 0.19);
                    Form(p, x + Math.Cos(g) * m, y + Math.Sin(g) * m, half + 1, g, (u, v, _, _) =>
                    {
                        var q = (u + half) / (2 * half);
                        if (q < 0 || q > 1) return Tone.None;
                        var wi = W * Math.Pow(Math.Sin(Math.PI * (0.18 + q * 0.82)), 0.8);
                        if (Math.Abs(v) > wi) return Tone.None;
                        if (ps == 0) return Math.Abs(v) > wi - 1 ? Tone.E2 : Tone.E1;
                        return Math.Abs(v) > wi - 0.9 && v > 0 ? Tone.E2 : q < 0.3 ? Tone.E1 : -Math.Cos(g) * 0.4 - Math.Sin(g) * 0.5 > -0.1 && q > 0.45 ? Tone.L0 : Tone.E0;
                    });
                }
            }
            var R = r * 0.5;
            Form(p, x, y, R, 0, (u, v, _, _) =>
            {
                var d = Dist(u, v) / R;
                if (d > 1) return Tone.None;
                var seed = Bits(Round(Math.Atan2(v, u) * R * 0.9), Round(d * R * 0.7));
                if (d > 0.84) return seed > 0.5 ? Tone.E3 : Tone.E4;
                if (d > 0.45) return seed > 0.62 ? Tone.E2 : seed > 0.25 ? Tone.E3 : Tone.E4;
                return seed > 0.6 ? Tone.E3 : u + v < -R * 0.2 ? Tone.E4 : Tone.E5;
            });
        }
        var K = h < 60 ? 0.8 : 1;
        Curve(p, [(w - 27, h * 0.5), (w - 31, h * 0.8), (w - 30, h + 2)], Tone.E7, _ => 3, Tone.E6);
        Sun(w + 1, h * 0.03 + S(4) * 0.4, 16 * K, 0.2 + 0.03 * S(1), 1);
        Sun(w - 80 + S(5), h - 4, 9, 0.02 * S(3), 3);
        Sun(w - 100 + S(2), h - 1, 6, 0, 5);
        Sun(w - 3, h - 1, 16 * K, 0.4 + 0.03 * S(2), 2);
        Sun(w - 62 + S(6), h - 1, 11, 0.3 + 0.03 * S(3), 6);
        Sun(w - 27 + S(0) * 1.2, h * 0.47 + S(3) * 0.6, 22.5 * K, 0.06 * S(0), 0);
        ReadOnlySpan<(int, double, double)> list2 = [(w - 9, h * 0.33, 4.5), (w - 51, h * 0.83, 4)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, y, r) = list2[i];
            Form(p, x + S(i), y, r + 1, n / 60.0, (u, v, _, _) =>
            {
                var d = Dist(u, v);
                var q = Math.Abs(Math.Cos(4 * Math.Atan2(v, u)));
                return d < r * 0.32 ? Tone.E0 : d < r * (0.55 + 0.45 * q) ? (q < 0.35 ? Tone.E1 : Tone.E8) : Tone.None;
            });
        }
        for (var i = 0; i < 15; i++)
        {
            var q = Mod(n * (0.6 + 0.4 * Bits(i, 3)) + i * 19, 130);
            var x = w - 10 - q * 0.95 + 4 * Math.Sin(q / 9 + i);
            var y = h * Bits(i, 4) * 0.7 + q * 0.2;
            var so = Softly(p, x, y, 2);
            if (i % 3 != 0) p.Put(x, y, Tone.L0, so);
            else
            {
                p.Put(x, y, Tone.E0, so);
                p.Put(x + 1, y - (Mod(q, 14) < 7 ? 1 : 0), Tone.E0, so);
                p.Put(x + 2, y - (Mod(q, 14) < 7 ? 1 : 0), Tone.E1, so);
            }
        }
    }

    // Toads: red caps in the grass on a misty morning.
    internal static void Toadstools(PopCanvas p, int n, int w, int h)
    {
        ReadOnlySpan<(double, Tone, int, int)> list = [(0.3, Tone.F9, 11, 0), (0.42, Tone.E9, 8, 5)];
        for (var l = 0; l < list.Length; l++)
        {
            var (_, t, g, o) = list[l];
            for (var i = 0; i * g < w + g; i++)
            {
                var x = i * g + o + Bits(i, l) * 5;
                var q = 1.5 + l + Bits(i, 4) * 2;
                p.Box(x, 0, q, h, t);
                if (Bits(i, 5) > 0.4) p.Line(x + q, h * 0.35, x + q + 5, h * 0.35 - 6, t);
            }
        }
        Pixels(p, w, h, (x, y) =>
        {
            var a = (x + y * 0.8) / 17;
            var q = Math.Sin(a) + 0.4 * Math.Sin(a * 2.3 + n / 40.0) - (double)y / h * 0.9;
            return q > 0.45 + Grain(x, y) * 0.5 ? Tone.L3 : Tone.None;
        });
        double Gy(double x) => h - 9 - 9 * Clamp((x - 40) / 98) + 2 * Math.Sin(x / 13);
        for (var x = 0; x < w; x++) p.Col(x, Gy(x) - 2, Tone.E8);
        void Blades(int from, int up, Tone[] T, int k, int seed)
        {
            for (var i = 0; i < k; i++)
            {
                var x = (double)(i * w) / k + Bits(i, seed) * 3;
                var y = Gy(x) + from;
                var l = up * (0.6 + 0.8 * Bits(i, seed + 1));
                var a = (Bits(i, seed + 2) - 0.4) * 1.1 + 0.16 * Math.Sin(n / 9.0 + x / 12);
                for (var q = 0; q <= l; q++)
                {
                    var t = q / l;
                    p.Box(x + a * l * t * t, y - q, t < 0.4 ? 2 : 1, 1, T[t > 0.6 ? 0 : 1]);
                }
            }
        }
        Blades(2, 8, [Tone.E7, Tone.E8], 60, 1);
        void Shroom(int x, double foot, double tall, double rx, double ry, double lean, int i)
        {
            var s = lean + 0.02 * Math.Sin(n / 17.0 + i);
            var top = foot - tall;
            var tx = x + Math.Sin(s) * tall;
            for (var q = 0; q <= tall; q++)
            {
                var t = q / tall;
                var X = x + (tx - x) * t * t;
                var W = rx * (0.24 + 0.12 * Square(1 - t));
                for (var u = -W; u <= W; u++) p.Put(X + u, foot - q, u > W * 0.35 ? Tone.E5 : u < -W * 0.5 ? Tone.S : Mod(u * 1.7 + q * 0.15, 3) < 0.8 ? Tone.E4 : Tone.E3);
            }
            Form(p, tx, top, rx + 2, s * 1.6, (u, v, X, Y) =>
            {
                var U = u / rx;
                var under = (U * U + Square(v / (ry * 0.3)));
                var cap = v <= 0.5 && U * U + Square(v / ry) < 1;
                if (cap && !(v > -ry * 0.12 && under < 0.8))
                {
                    foreach (var (a, b, r) in (ReadOnlySpan<(double, double, double)>)[(-0.45, -0.5, 0.13), (0.05, -0.76, 0.11), (0.35, -0.42, 0.14), (-0.12, -0.3, 0.1), (0.68, -0.2, 0.09), (-0.78, -0.2, 0.08)])
                    {
                        if (Dist(U - a, (v / ry - b) * ry / rx * 1.2) < r) return rx > 7 || i % 2 != 0 ? Tone.E3 : Tone.None;
                    }
                    var l = 0.6 - U * 0.42 - (v / ry + 0.4) * 0.38;
                    return l > 0.88 ? Tone.L1 : Ramp(l, [Tone.E2, Tone.E0, Tone.E0, Tone.E1], X, Y, 0.6);
                }
                if (v > -ry * 0.2 && under < 1) return Mod(U * 9, 1.6) < 0.6 ? Tone.E5 : Tone.E4;
                return Tone.None;
            });
        }
        var K = h < 60 ? 0.78 : 1;
        Shroom(w - 76, Gy(w - 76) + 3, 12 * K, 7, 6, -0.12, 1);
        Shroom(w - 88, Gy(w - 88) + 3, 6 * K, 5.5, 5, 0.1, 2);
        Shroom(w - 27, Gy(w - 27) + 4, 33 * K, 18 * K, 15 * K, 0.05, 3);
        Shroom(w - 49, Gy(w - 49) + 4, 15 * K, 11 * K, 12 * K, -0.2, 4);
        Shroom(w - 5, Gy(w - 5) + 4, 13 * K, 12 * K, 9 * K, 0.12, 5);
        Shroom(22, Gy(22) + 3, 5, 4.5, 4, 0, 6);
        Blades(9, 11, [Tone.E6, Tone.E7], 54, 5);
        Blades(14, 10, [Tone.L6, Tone.E6], 40, 9);
        for (var i = 0; i < 20; i++)
        {
            var q = Mod(n * (0.3 + 0.3 * Bits(i, 3)) + i * 11, h);
            var x = Bits(i, 1) * w + 5 * Math.Sin(q / 12 + i);
            p.Put(x, h - 8 - q, Mod(n + i * 9, 30) < 20 ? Tone.E3 : Tone.E1);
        }
    }

    // Ladybug: one walks up and down a curled fern above dewy grass.
    internal static void Ladybirds(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = ((double)x / w - 0.3) * 0.7 + 0.3 - (double)y / h * 0.35 + 0.12 * Math.Sin((x + y) / 13.0 + n / 50.0);
            return Ramp(Clamp(q), [Tone.None, Tone.None, Tone.E5, Tone.E9], x, y, 1);
        });
        Bokeh(p, n, w, h, 8, (Tone.E9, Tone.E5), 120, 40);
        for (var i = 0; i < 12; i++)
        {
            var x = i * 12 + 3 * Math.Sin(i);
            var a = -Math.PI / 2 + 0.5 * (Bits(i, 1) - 0.5) + 0.05 * Math.Sin(n / 15.0 + i);
            LeafAt(p, x, h + 4, 12 + Bits(i, 2) * 9 + (i > 7 ? 5 : 0), a, [Tone.D5, Tone.E5, Tone.E9]);
        }
        // Blades of grass in front, some with a drop of dew that slides down and grows again.
        for (var i = 0; i < 15; i++)
        {
            var x = 4 + i * 9.4 + 4 * Bits(i, 5);
            var l = (h < 60 ? 6 : 9) + Bits(i, 6) * 7;
            var lean = (Bits(i, 7) - 0.5) * 9 + 0.9 * Math.Sin(n / 13.0 + i * 0.7);
            for (var k = 0; k <= l; k++)
            {
                var f = k / l;
                var X = x + lean * f * f;
                p.Put(X, h - k, i % 3 != 0 ? Tone.E9 : Tone.E4);
                if (f < 0.55) p.Put(X + 1, h - k, i % 3 != 0 ? Tone.E5 : Tone.E9);
            }
            if (i % 3 == 1)
            {
                var q = Mod(n + i * 23, 150);
                var f = 0.8 - 0.55 * Smooth(Clamp((q - 100) / 50));
                var X = x + lean * f * f;
                var Y = h - l * f;
                if (q > 14)
                {
                    p.Put(X, Y, Tone.E8);
                    p.Put(X + 1, Y, Tone.E8);
                    p.Put(X, Y + 1, Tone.E8);
                    p.Put(X + 1, Y + 1, Tone.E8);
                    p.Put(X, Y, Tone.S);
                    if (q > 50 && q < 62) Glint(p, X, Y, q < 53 || q > 58 ? 1 : 2, Tone.E8, Tone.S);
                }
                else if (q > 6) p.Put(X, Y, Tone.E8);
            }
        }
        // The fern rolls up in a spiral. s: how far along, 0 is the middle.
        var cx = w - 25;
        var cy = h * 0.45;
        var K = h < 60 ? 0.74 : 0.84;
        var sway = Math.Sin(n / 22.0);
        (double, double) At(double s)
        {
            if (s <= 1)
            {
                var g2 = 0.5 + s * 3.4 * Math.PI;
                var r2 = (4 + 19 * s) * K;
                return (cx + r2 * Math.Cos(g2) + sway * (1 - s), cy + r2 * Math.Sin(g2) + sway * 0.6 * (1 - s));
            }
            var g = 0.5 + 3.4 * Math.PI;
            var r = 23 * K;
            var x = cx + r * Math.Cos(g);
            var y = cy + r * Math.Sin(g);
            var q = s - 1;
            return (x + 34 * q, y + 3 * Math.Sin(q * 3) + 40 * q * q * (h / 73.0));
        }
        foreach (var (o, t, ww) in (ReadOnlySpan<(double, Tone, double)>)[(1.4, Tone.D5, 1.1), (0, Tone.E4, 1), (-0.9, Tone.E6, 0.35)])
        {
            for (double s = 0; s < 2; s += 0.006)
            {
                var (x, y) = At(s);
                var r = (1.3 + 1.7 * Math.Min(1, s)) * K * ww;
                p.Disc(x + o * 0.6, y + o, Math.Max(0.6, r), t);
            }
        }
        for (var s = 0.35; s < 1.9; s += 0.075)
        {
            var (x, y) = At(s);
            var (X, Y) = At(s + 0.01);
            var g = Math.Atan2(Y - y, X - x) - 1.3 + 0.12 * Math.Sin(n / 9.0 + s * 9);
            p.Line(x, y, x + Math.Cos(g) * 5 * K, y + Math.Sin(g) * 5 * K, Tone.E4);
            p.Put(x + Math.Cos(g) * 5 * K, y + Math.Sin(g) * 5 * K, Tone.E6);
        }
        foreach (var (s, i) in (ReadOnlySpan<(double, int)>)[(0.55, 0), (0.86, 1), (1.25, 2)])
        {
            var (x, y) = At(s);
            var q = Mod(n + i * 30, 120);
            p.Disc(x + 1, y + 4 * K + (q > 100 ? (q - 100) * 0.12 : 0), 1.7, Tone.E8);
            p.Put(x, y + 3 * K, Tone.S);
        }
        // It walks along the fern, turns around and walks back.
        {
            var q = 0.5 + 0.5 * Math.Cos(n / 95.0 * Math.PI);
            var s = 0.62 + q * 0.5;
            var t = Mod(n + 95, 190);
            double W(double x) => Smooth(Clamp((x + 7) / 14));
            var back = t < 47 ? 1 - W(t) : t < 142 ? W(t - 95) : 1 - W(t - 190);
            var (x, y) = At(s);
            var (X, Y) = At(s + 0.02);
            var g = Math.Atan2(Y - y, X - x);
            Ladybird(p, x + Math.Sin(g) * 2 * K, y - Math.Cos(g) * 2 * K, 10 * K, g + back * Math.PI, n);
        }
    }

    // Cherry Pop: glossy cherries on their stalks, blossoms, and lights out of focus.
    internal static void Cherries(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.95 - Dist((x - w + 22) / 84.0, (y - h * 0.5) / 60);
            return q > 0 ? Ramp(q * 0.8, [Tone.None, Tone.E7, Tone.E7], x, y, 1) : Tone.None;
        });
        Bokeh(p, n, w, h, 15, (Tone.E8, Tone.E8), 60, 46);
        void Cherry(double x, double y, double r)
        {
            p.Disc(x, y, r + 1, Tone.E2);
            Form(p, x, y, r, 0, (u, v, _, _) =>
            {
                var d = Dist(u, v) / r;
                if (d > 1) return Tone.None;
                var e = Dist(u + r * 0.38, v + r * 0.42) / r;
                if (e < 0.22) return Tone.S;
                if (Dist(u - r * 0.45, v - r * 0.5) < r * 0.2) return Tone.E1;
                if (e < 0.55) return Tone.E1;
                return e > 1.12 ? Tone.E2 : Tone.E0;
            });
            p.Box(x - 1, y - r + 1, 2, 1, Tone.E2);
        }
        var K = h < 60 ? 0.78 : 1;
        ReadOnlySpan<(int, double, int, double, double, int)> list = [(w - 32, -0.06, 27, 7.6, 1, 2), (w - 60, 0.2, 24, 5.2, 0.8, 1), (w - 9, 0.34, 22, 6, 0.9, 1), (w - 82, 0.52, 17, 4.6, 0.8, 2), (14, 0.62, 13, 4.2, 0.8, 2)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y0, q2, r, v, c) = list[i];
            double l = q2;
            l *= K;
            r *= Math.Max(0.85, K);
            var y = y0 * h;
            var s = 0.22 * Math.Sin(n / 11.0 * v + i * 1.7);
            double[] ends = c == 2 ? [-0.32, 0.34] : [0.05];
            for (var k = 0; k < ends.Length; k++)
            {
                var g = ends[k];
                var a = g + s * (k != 0 ? 0.85 : 1);
                var L = l * (k != 0 ? 1.12 : 1);
                var X = x + Math.Sin(a) * L;
                var Y = y + Math.Cos(a) * L;
                Curve(p, [(x, y), (x + Math.Sin(a * 0.45) * L * 0.55, y + L * 0.5), (X, Y - r)], Tone.E5, _ => (r > 7 ? 2 : 1), r > 7 ? Tone.E4 : Tone.None);
                if (r <= 7) Curve(p, [(x + 1, y), (x + 1 + Math.Sin(a * 0.45) * L * 0.55, y + L * 0.5)], Tone.E4);
                Cherry(X, Y, r);
            }
            LeafAt(p, x, y + (y0 < 0 ? 5 : 0), r * 2.1, (i % 2 != 0 ? 0.35 : 2.8) - s * 1.4, [Tone.E5, Tone.E4, Tone.L4]);
            if (i == 0) LeafAt(p, x, y + 5, r * 1.8, 0.5 + s, [Tone.E5, Tone.E4, Tone.L4]);
        }
        for (var i = 0; i < 12; i++)
        {
            var q = Mod(n * 0.45 + i * 14.3, h + 12);
            var x = 6 + Bits(i, 1) * (w - 8) + 4 * Math.Sin(q / 11 + i);
            var y = q - 6;
            var r = 2 + Bits(i, 2) * 1.6;
            var so = Softly(p, x, y, 4);
            Form(p, x, y, r + 1, q / 14 + i, (u, v, _, _) =>
            {
                var d = Dist(u, v);
                return d < 0.9 ? Tone.E9 : d < r * (0.6 + 0.5 * Five(Math.Atan2(v, u))) ? (u + v > r * 0.5 ? Tone.E6 : Tone.L6) : Tone.None;
            }, so);
        }
    }

    // Silky Fin: two fish with fins like veils swim along a level line, there and back, in shafts of blue light.
    internal static void Silkfins(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var a = Math.Sin(x / 11.0 + n / 41.0) + 0.7 * Math.Sin(x / 5.2 - n / 33.0) + 0.3 * Math.Sin(x / 2.3 + n / 25.0);
            var q = (a + 0.7) / 2.8 * (1.05 - (double)y / h * 0.35) * Clamp((x + 30) / 100.0) + 0.05;
            return Ramp(Clamp(q), [Tone.None, Tone.E5, Tone.E4, Tone.E4, Tone.E3], x, y, 0.8);
        });
        for (var i = 0; i < 26; i++)
        {
            var q = Mod(n * (0.2 + 0.3 * Bits(i, 3)) + Bits(i, 2) * h, h);
            p.Put(Bits(i, 1) * w + 2 * Math.Sin(q / 6 + i), h - q, i % 4 != 0 ? Tone.E2 : Tone.E0);
        }
        // l and r: the ends of the line. half: steps from one end to the other. turn: steps to turn round, towards the front.
        void Fish(int l, int r0, double Y, int half, int turn, int o, double r, double i, bool so0)
        {
            var m = Mod(n + o, half * 2);
            var k = m < half ? m / half : 2 - m / half;
            var x = l + (r0 - l) * (0.5 - 0.5 * Math.Sin(Math.PI * (0.5 - k)) * (1 - 0.12 * Math.Cos(2 * Math.PI * (k - 0.5)) + 0.12));
            var y = Y + 0.8 * Math.Sin(n / 11.0 + i);
            var so = so0 ? Softly(p, x, y, r * 2) : Tone.None;
            // Which way a part of the fish faces, 0 to the right and PI to the left. The tail follows the head a little later.
            double Way(double m)
            {
                m = Mod(m + turn / 2.0, half * 2);
                return m < turn ? Math.PI * (1 - Smooth(m / turn)) : m < half ? 0 : m < half + turn ? Math.PI * Smooth((m - half) / turn) : Math.PI;
            }
            var X = new double[45];
            var G = new double[45];
            var at0 = x;
            for (var j = 0; j <= 44; j++)
            {
                var g = Way(m - j * 0.32);
                X[j] = at0;
                G[j] = g;
                at0 -= Math.Cos(g) * r * 0.1;
            }
            var mid = X[11];
            double Far(double u) => Clamp((1.1 - u) * 10, 0, 43.9);
            double Along(double[] L, double u)
            {
                var f = Far(u);
                var j = Floor(f);
                return L[j] + (L[j + 1] - L[j]) * (f - j);
            }
            (double, double) At(double u, double v) => (x + Along(X, u) - mid + Math.Sin(Along(G, u)) * v * r * 0.45, y + v * r);
            void Fan(double bu, double bv, double dir, double open, double len, int rays, double o)
            {
                var R = new List<(double, double)[]>();
                for (var k = 0; k <= rays; k++)
                {
                    var f = (double)k / rays - 0.5;
                    var pts = new List<(double, double)>();
                    var u = bu;
                    var v = bv;
                    var g = dir + f * open;
                    var L = len * (1 - f * f * 0.9);
                    for (var q = 0; q <= 7; q++)
                    {
                        pts.Add(At(u, v));
                        g += 0.13 * Math.Sin(n / 5.0 - q * 0.75 + f * 2.4 + o);
                        u += Math.Cos(g) * L / 7;
                        v += Math.Sin(g) * L / 7;
                    }
                    R.Add(pts.ToArray());
                }
                Tone[] T = [Tone.E3, Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E1, Tone.E0];
                for (var k = 0; k < rays; k++)
                    for (var q = 0; q < 7; q++) Poly(p, [R[k][q], R[k][q + 1], R[k + 1][q + 1], R[k + 1][q]], T[q] | so);
                if (r > 7)
                {
                    for (var k = 0; k < R.Count; k++)
                    {
                        var pts = R[k];
                        if (k % 2 != 0)
                            for (var q = 1; q < 6; q++) p.Line(pts[q].Item1, pts[q].Item2, pts[q + 1].Item1, pts[q + 1].Item2, q < 3 ? Tone.E4 : Tone.E2);
                    }
                }
            }
            if (!so0) Halo(p, At(-0.7, 0).Item1, y, r * 2.3, [Tone.E4, Tone.E4, Tone.E3]);
            Fan(-0.75, -0.05, Math.PI + 0.42, 0.95, 1.75, r > 7 ? 7 : 4, i);
            Fan(-0.75, 0.05, Math.PI - 0.42, 0.95, 2, r > 7 ? 7 : 4, i + 1.5);
            Fan(0, -0.32, -2.2, 0.9, 0.85, 4, i + 1);
            Fan(-0.15, 0.32, 2.3, 0.8, 0.95, 4, i + 2);
            // The body in slices from the tail to the head, so it stays round while it turns.
            for (var u = -0.95; u < 1.03; u += 0.45 / r)
            {
                var W = 0.42 * Math.Pow(Math.Max(0, 1 - Square((u - 0.05) / 0.98)), 0.6) * (u < -0.3 ? 1 + (u + 0.3) * 0.5 : 1);
                var cx = At(u, 0).Item1;
                var side = Math.Sin(Along(G, u)) * W * 0.72 * r;
                for (var yy = Ceil(y - W * r); yy <= y + W * r; yy++)
                {
                    var v = (yy - y) / r;
                    var half2 = side * Math.Sqrt(Math.Max(0, 1 - Square(v / W)));
                    for (var xx = Round(cx - half2); xx <= Round(cx + half2); xx++)
                    {
                        var l2 = 0.5 - v / W * 0.42;
                        p.Put(xx, yy, Math.Abs(u - 0.34 + v * v * 1.4) < 0.5 / r ? Tone.E3 : u < 0.3 && r > 7 && (Round(u * r) + 2 * Round(v * r)) % 4 == 0 ? (l2 > 0.6 ? Tone.E0 : Tone.E3) : Ramp(l2, [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E0], xx, yy, 0.5), so);
                    }
                }
            }
            if (r > 6)
            {
                var g = Along(G, 0.6);
                var c = Math.Cos(g);
                var s = Math.Sin(g);
                var ex = At(0.6, 0).Item1;
                var ey = y - 0.1 * r;
                void Eye(double X, bool white)
                {
                    if (white) Form(p, X, ey, 2.4, 0, (u, v, _, _) => Dist(u, v) < 2.3 ? Tone.S : Tone.None);
                    Form(p, X, ey, 1.3, 0, (u, v, _, _) => Dist(u, v) < 1.3 ? Tone.K : Tone.None);
                }
                var m2 = c < 0 ? -1 : 1;
                if (s > 0.8) Eye(ex + m2 * s * r * 0.26, false);
                Eye(ex - m2 * s * r * 0.26, s < 0.5);
            }
            Fan(0.18, 0.14, 2.3 + 0.35 * Math.Sin(n / 4.0), 0.8, 0.62, 3, i + 4);
        }
        if (h < 60)
        {
            Fish(12, w - 14, h * 0.88, 150, 14, 60, 4.5, 1, true);
            Fish(w - 60, w - 24, h * 0.46, 104, 22, 20, 9, 0, false);
        }
        else
        {
            Fish(w - 38, w - 12, h * 0.17, 84, 16, 60, 4.5, 1, true);
            Fish(w - 86, w - 25, h * 0.8, 150, 22, 20, 10.5, 0, false);
        }
        for (var i = 0; i < 5; i++)
        {
            var q = Mod(n * 0.8 + i * 21, h + 14);
            var x = w - 20 + i * 4 + 2 * Math.Sin(q / 5);
            p.Ring(x, h + 4 - q, 1.5 + (i % 2), Tone.E1);
        }
    }

    // Bubbles: thin skins with a rainbow in them. One bursts, another grows.
    internal static void Soapbubbles(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = ((double)x / w - 0.2) * 0.8 + 0.16 * Math.Sin(x / 17.0 + y / 11.0 + n / 35.0);
            return q > 0 ? Ramp(q * 0.75, [Tone.None, Tone.E4, Tone.E4, Tone.E6], x, y, 1) : Tone.None;
        });
        Bokeh(p, n, w, h, 9, (Tone.E6, Tone.E4), 100, 30);
        void Bubble(double x, double y, double r, int i, Tone so) => Form(p, x, y, r + 1, 0, (u, v, X, Y) =>
        {
            var d = Dist(u, v) / r;
            if (d > 1) return Tone.None;
            if (r > 4 && Square((u + r * 0.4) * 0.8 + (v + r * 0.46) * 0.6) / Square(r * 0.12) + Square((v + r * 0.46) * 0.8 - (u + r * 0.4) * 0.6) / Square(r * 0.26) < 1) return Tone.E0;
            if (r > 6 && Dist(u - r * 0.42, v - r * 0.5) < r * 0.1) return Tone.E0;
            if (d > 1 - 1.2 / r) return u + v < -r * 0.2 ? Tone.E0 : Tone.E1;
            var film = d > 0.62;
            var sw = Math.Sin(Math.Atan2(v, u) * 2 + n / 13.0 + i + d * 5);
            if (film) return sw > 0.55 ? Tone.E5 : sw < -0.6 ? Tone.E7 : Grain(X, Y) < (d - 0.62) * 2.6 ? Tone.E1 : Tone.E2;
            return u + v > r * 0.3 && d > 0.4 ? Tone.E2 : Grain(X, Y) < d - 0.1 ? Tone.E2 : Tone.E3;
        }, so);
        Risers(n, h, [(w - 27, 0.47, 14, 0.4), (w - 15, 0.98, 12, 0.4), (w - 60, 0.18, 7.5, 0.5), (w - 8, 0.05, 7, 0.6), (w - 48, 0.72, 7.5, 0.55), (w - 74, 0.55, 5, 0.65), (w - 9, 0.82, 9, 0.45), (w - 92, 0.9, 4, 0.7), (16, 0.12, 6, 0.55), (50, 0.05, 3.5, 0.7)], (x, y, r, i, t) =>
        {
            var pop = i % 4 == 2 ? 0.62 : 2;
            var wob = 1 + 0.04 * Math.Sin(n / 4.0 + i);
            if (t < pop) Bubble(x, y, r * wob, i, r < 8 ? Softly(p, x, y, r) : Tone.None);
            else if (t < pop + 0.05)
            {
                for (var k = 0; k < 10; k++)
                {
                    var g = k * 0.628;
                    var d = r + (t - pop) * 90;
                    p.Put(x + d * Math.Cos(g), y + d * Math.Sin(g), Tone.E0);
                    p.Put(x + (d - 2) * Math.Cos(g), y + (d - 2) * Math.Sin(g), Tone.E1);
                }
            }
        });
        Twinkle(p, n, w, h, 16, [Tone.E0, Tone.E1, Tone.E2], 19);
    }
}
