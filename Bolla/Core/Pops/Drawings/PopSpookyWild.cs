using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopSpookyWild
{
    // A hand held flat against the glass, seen from the palm, fingers up, thumb on the right (m -1: on the left). Gives 0 to 1 for how bright a point is, or -1.
    private static readonly (double, double, double, double, double)[] FINGERS = [(6.3, -5.4, 9.8, -16.2, 2.05), (2.2, -7, 3.3, -20.2, 2.1), (-2.2, -7, -3.5, -18.9, 2.05), (-6.4, -4.6, -10.6, -13.6, 1.8)];

    private static double PalmAt(double u, double v)
    {
        double l = -1;
        void Lit(double q)
        {
            if (q > l) l = q;
        }
        // Wrist and arm sink into the dark.
        if (v > 5 && v < 40 && Math.Abs(u + 0.2) < 5.4 + Math.Max(0, v - 12) * 0.05) Lit(Clamp(0.66 - (v - 5) / 30 - (u > 2.6 ? 0.14 : 0), 0));
        var W = v < -4 ? 8.7 - Square(v + 4) * 0.1 : 8.7 - (v + 4) * 0.17;
        if (v > -7.4 && v < 10 - u * u * 0.05 && Math.Abs(u) < W)
        {
            var thumb = Square((u - 4.2) / 4.4) + Square((v - 3.4) / 5.4);
            var heel = Square((u + 4.4) / 3.6) + Square((v - 3) / 5.6);
            var pads = v + 0.045 * u * u - 0.3 * u;
            l = 0.5;
            if (thumb < 1) l = 0.94 - thumb * 0.2;
            else if (heel < 1) l = 0.88 - heel * 0.24;
            else if (thumb < 1.35 && u < 5.4 && v < 6) l = 0.54;
            if (pads < -2.4) l = 0.84;
            else if (pads < -1.3 && u < 5 && u > -7) l = 0.34;
            if (u > W - 1) l -= 0.2;
        }
        void Digit(double ax, double ay, double bx, double by, double r, double[] joints, double from)
        {
            var X = bx - ax;
            var Y = by - ay;
            var t = Clamp(((u - ax) * X + (v - ay) * Y) / (X * X + Y * Y));
            var D = Dist(u - ax - X * t, v - ay - Y * t);
            var R = r + (t > 0.84 ? 0.2 : 0);
            if (D > R) return;
            var q = from + t * (1 - from);
            l = Some<double>(joints, (j, _) => Math.Abs(q - j) < 0.04) ? 0.46 : q > 0.74 ? 1 : 0.74;
        }
        foreach (var (a, b, c, d, r) in FINGERS) Digit(a, b, c, d, r, [0.4, 0.7], 0);
        Digit(6, 3.6, 10.5, 0, 2.6, [], 0.2);
        Digit(10.5, 0, 13.3, -5.8, 2.2, [], 0.6);
        return l;
    }

    // The brightness of a turned hand, worked out once. s: size, a: angle.
    private static readonly int HAND = 34;

    private static double[] HandMap(PopCanvas p, double s, double a, int m) => Still<double>(p, $"hand{s} {a} {m}", HAND * 2, HAND * 2, (x, y) =>
    {
        var X = x - HAND;
        var Y = y - 26;
        var c = Math.Cos(a);
        var S = Math.Sin(a);
        return PalmAt((X * c + Y * S) / s * m, (Y * c - X * S) / s);
    });

    // A skull from the front, r: half its width. u and v from -1 to 1. '0' to '4' bone from light to shade, 'r' cold light on the far edge, 'a' to 'd' the eye from dark to glowing.
    private static Tone SkullAt(int U, int V, int r, double a, int x, int y)
    {
        var c = Math.Cos(a);
        var s = Math.Sin(a);
        var u = (U * c + V * s) / r;
        var v = (V * c - U * s) / r;
        var A = Math.Abs(u);
        var px = 1.0 / r;
        var dome = u * u + Square((v + 0.25) / 0.9);
        var cheek = v > 0.1 && v < 0.6 && A < 0.84 - Math.Max(0, v - 0.42) * 0.9;
        var jaw = v > 0.5 && v < 1.26 && A < (v < 0.86 ? 0.63 : 0.63 - Square(v - 0.86) * 2.2);
        if (dome > 1 && !cheek && !jaw) return Tone.None;
        // Eyes: round, a little lower on the outside.
        var ex = (A - 0.41) / 0.31;
        var ey = (v - 0.13 - (A - 0.41) * 0.22) / 0.3;
        var E = ex * ex + ey * ey;
        if (E < 1) return Dist(ex, ey - 0.1) < 0.3 ? Tone.F0 : Dist(ex, ey - 0.1) < 0.54 ? Tone.C : Dist(ex, ey - 0.08) < 0.76 ? Tone.B : Tone.A;
        // Nose: a small heart upside down.
        if (v > 0.36 && v < 0.62 && A < 0.02 + (v - 0.34) * 0.72 && !(v > 0.53 && A < px * 0.6)) return Tone.A;
        // Teeth and the hollow beside them.
        if (v > 0.7 && v < 1.06)
        {
            var bite = Math.Abs(v - 0.885) < 0.55 * px;
            if (A < 0.47)
            {
                if (bite) return Tone.E4;
                var k = r > 12 ? 3 : 2;
                return Mod(Round(U * c + V * s) + (k == 3 ? 1 : 0), k) == 0 && r > 6 ? Tone.E3 : u > 0.22 ? Tone.E1 : v > 0.89 ? Tone.E1 : Tone.E0;
            }
            if (A < 0.56 && r > 6) return Tone.E4;
        }
        var l = 0.6 - u * 0.34 - (v + 0.25) * 0.3 - 0.5 * Square(Dist(u + 0.38, (v + 0.68) * 1.1)) * (v < 0.1 ? 0.55 : 0.12) + 0.08;
        if (E < 1.75) l += v < 0.1 ? 0.12 : 0.05;
        else if (v < -0.08 && v > -0.26 && A < 0.8) l -= 0.1;
        if (v > 0.36 && v < 0.54 && A > 0.42) l += 0.16;
        if (v > 0.54 && v < 0.72) l -= A > 0.3 ? 0.24 : 0.04;
        if (v > 1.05) l += 0.04;
        if (A > 0.76 && v > -0.12 && v < 0.3) l -= 0.18;
        if (r > 9 && u > 0.02 && u < 0.5 && Math.Abs(v + 0.62 - 0.35 * Math.Abs(Mod(u * 5, 1) - 0.5) - u * 0.35) < 0.5 * px) l -= 0.22;
        var R = 1 - 1.5 * px;
        var edge = v < 0.1 ? dome > R * R : jaw && !cheek ? A > 0.63 - 1.5 * px || false : A > 0.8 - 1.2 * px;
        if (edge && u > 0.25) return Tone.F4;
        return Ramp(Clamp(l), [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0], x, y, 0.5);
    }

    // Watching You: something in the dark, scratched in ink, looks back.
    internal static void Inkeyes(PopCanvas p, int n, int w, int h)
    {
        for (var i = 0; i < 190; i++)
        {
            var x = Bits(i, 1) * w;
            var y = Bits(i, 2) * h;
            var a = 0.9 + 0.8 * Math.Sin(x / 26) + y / 60 + 0.05 * Math.Sin(n / 9.0 + i);
            var l = 2 + Bits(i, 3) * 6;
            p.Line(x, y, x + l * Math.Cos(a), y - l * Math.Sin(a), x > 74 ? (i % 4 != 0 ? Tone.E3 : Tone.E2) : Tone.E3);
        }
        ReadOnlySpan<(int, double, int, double, int, double)> list = [(w - 37, 0.13, 11, 0.25, 0, 0.5), (w - 31, 0.47, 18, -0.6, 23, 0.4), (w - 6, 0.4, 12, 0.72, 55, 0.55), (w - 7, 0.07, 13, 1, 81, 0.5), (w - 11, 0.76, 14, -0.4, 38, 0.5), (w - 41, 0.82, 11, 0.12, 97, 0.6), (w - 74, 0.88, 13, 0.1, 12, 0.55), (16, 0.93, 11, -0.2, 70, 0.5)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y0, r, a, o, fat) = list[i];
            var y = y0 * h;
            var q = Mod(n + o * 1.7, 118);
            var open = q < 5 ? q / 5 : q < 84 ? 1 - (q > 40 && q < 44 ? 0.8 : 0) : q < 89 ? 1 - (q - 84) / 5 : 0;
            var H = r * fat * open;
            var look = 0.26 * r * Math.Sin(Floor((n + o) / 22.0) * 2.1);
            Form(p, x, y, r + 4, a, (u, v, _, _) =>
            {
                var lid = (1 - Square(u / r));
                var L = Math.Abs(v);
                var edge = H * lid;
                if (Math.Abs(u) > r + 2) return Tone.None;
                if (lid <= 0 || L > edge)
                {
                    var m = L - Math.Max(0, edge);
                    return m < 1.4 && lid > -0.1 ? (open < 0.1 && m < 0.7 ? Tone.E2 : Tone.K) : m < 3.2 && lid > 0 ? (Mod(u + v * 0.5, 4) < 1 && open != 0 ? Tone.E1 : Tone.K) : Tone.None;
                }
                var I = Dist(u - look, v);
                var R = r * 0.32;
                if (I < R * 0.42) return Tone.K;
                if (I < R) return i % 3 == 1 ? Tone.E4 : I > R - 1.1 ? Tone.K : Mod(Math.Atan2(v, u - look) * 3, 1) < 0.35 ? Tone.E2 : Tone.E4;
                if (v < -edge * 0.55 + 0.4) return Tone.E1;
                return Math.Abs(u) > r * 0.55 && Mod(v * 1.3 + u * 0.4, 3) < 0.8 ? Tone.E4 : Tone.E0;
            });
        }
    }

    // Stitches: a mended plush bear, white and calm. It breathes, tilts its head, and small hearts rise.
    internal static void Bear(PopCanvas p, int n, int w, int h)
    {
        var k = h < 60 ? 0.86 : 1;
        var cx = w - 25;
        // It sits on the lower edge, however tall the bubble is.
        var head = h < 60 ? 24 : Math.Max(32, h - 41);
        var breath = 0.6 * Math.Sin(n / 10.0);
        var cy = head + breath * 0.8;
        var a = 0.09 * Math.Sin(n / 13.0);
        Tone[] T = [Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0];
        Halo(p, cx, cy, 44, [Tone.U, Tone.U2], 0.9);
        for (var i = 0; i < 7; i++)
        {
            var q = Mod(n * 0.7 + i * 17, 119);
            var x = w - 62 + Bits(i, 1) * 60;
            var y = h - q * 0.8;
            if (q < 90) p.Art("small", x, y, Tone.E5);
        }
        var by0 = head + 34 * k;
        Ball(p, cx, by0, 22 + breath * 0.5, 19 * k + breath, T, -0.4, -0.7);
        for (var y = 0; y < 14; y++) p.Put(cx - 1 + (y % 4 != 0 ? 0 : 1), by0 - 17 * k + y, y % 3 != 0 ? Tone.E3 : Tone.E4);
        // A heart sewn on, with a stitch every other pixel.
        if (h >= 60)
            Paint(p, ["..aba.aba..", ".accbabccb.", "bclccccccca", "acccccccccb", "bccccccccca", ".acccccccb.", "..bccccca..", "...acccb...", "....bca....", ".....b....."], cx - 18, by0 - 7, c => c switch { 'a' => Tone.D5, 'b' => Tone.E5, 'c' => Tone.E6, 'l' => Tone.S, _ => Tone.None });
        var C = Math.Cos(a);
        var S = Math.Sin(a);
        double[] At(int u, int v) => [cx + (u * C - v * S) * k, cy + (u * S + v * C) * k];
        ReadOnlySpan<(int, int, int)> list = [(-16, -14, 8), (16, -14, 8)];
        for (var i = 0; i < list.Length; i++)
        {
            var (u, v, r) = list[i];
            var q2 = At(u, v);
            var (x, y) = (q2[0], q2[1]);
            p.Disc(x, y, r * k + 1, Tone.K);
            Ball(p, x, y, r * k, r * k, T);
            p.Disc(x + (i != 0 ? -0.5 : 0.5), y + 0.5, r * k * 0.55, i != 0 ? Tone.E6 : Tone.E2);
        }
        Form(p, cx, cy, 25, a, (u, v, x, y) =>
        {
            u /= k;
            v /= k;
            var d = Square(u / 21.5) + Square(v / 17.5);
            return d > 1.12 ? Tone.None : d > 1 ? Tone.K : Ramp(0.55 - u / 21 * 0.28 - v / 17 * 0.34, T, x, y);
        });
        void Dot(int u, int v, Tone t)
        {
            var q3 = At(u, v);
            var (x, y) = (q3[0], q3[1]);
            p.Put(x, y, t);
        }
        void Stroke(int u, int v, int U, int V, Tone t)
        {
            var q4 = At(u, v);
            var (x, y) = (q4[0], q4[1]);
            var q5 = At(U, V);
            var (X, Y) = (q5[0], q5[1]);
            p.Line(x, y, X, Y, t);
        }
        {
            var q6 = At(0, 7);
            var (x, y) = (q6[0], q6[1]);
            Ball(p, x, y, 8 * k, 6 * k, [Tone.E2, Tone.E0, Tone.E0], -0.2, -0.8);
        }
        {
            var q7 = Map<double, int>(At(8, -4), (q, _) => Round(q));
            var (x, y) = (q7[0], q7[1]);
            var r = 4.4 * k;
            p.Disc(x, y, r, Tone.K);
            p.Disc(x - 0.3, y - 0.3, r - 1, Tone.E3);
            p.Disc(x + 0.3, y + 0.3, r - 1.4, Tone.E4);
            foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-1, -1), (1, -1), (-1, 1), (1, 1)]) p.Put(x + u, y + v, Tone.E0);
            p.Put(x - 2, y - 3, Tone.E1);
        }
        Stroke(-11, -7, -5, -1, Tone.K);
        Stroke(-11, -1, -5, -7, Tone.K);
        Stroke(-10, -7, -4, -1, Tone.K);
        Stroke(-10, -1, -4, -7, Tone.K);
        for (var v = -17; v < -7; v++)
        {
            Dot(-1 + (v % 4 != 0 ? 0 : 1), v, Tone.E3);
            if (v % 3 == 0)
            {
                Dot(-3, v, Tone.E3);
                Dot(-2, v, Tone.E3);
                Dot(0, v, Tone.E3);
                Dot(1, v, Tone.E3);
            }
        }
        var q8 = At(0, 5);
        var (nx, ny) = (q8[0], q8[1]);
        Oval(p, nx, ny, 2.6, 1.6, Tone.K);
        Stroke(0, 6, 0, 9, Tone.K);
        Stroke(0, 9, -4, 11, Tone.K);
        Stroke(0, 9, 4, 11, Tone.K);
        foreach (var u in (ReadOnlySpan<int>)[-4, -2, 2, 4]) Stroke(u, 9, u, 12, Tone.E4);
        foreach (var u in (ReadOnlySpan<int>)[-14, 13])
        {
            var q9 = At(u, 5);
            var (x, y) = (q9[0], q9[1]);
            p.Box(x - 1, y, 4, 2, Tone.E6);
        }
        Form(p, cx, head + 20 * k + breath * 0.5, 12, 0.05 * Math.Sin(n / 9.0), (u, v, _, _) =>
        {
            var U = Math.Abs(u);
            if (U < 2.4 && Math.Abs(v) < 2.6) return U < 1.4 && Math.Abs(v) < 1.6 ? Tone.E6 : Tone.E4;
            if (U < 11 && Math.Abs(v) < 1.6 + U * 0.36) return U > 9.6 || Math.Abs(v) > 0.6 + U * 0.36 ? Tone.K : v < 0 ? Tone.E5 : Tone.D5;
            return Tone.None;
        });
    }

    // Behind Glass: hands come out of the dark, press against a fogged window, slide down and leave their print.
    internal static void Glass(PopCanvas p, int n, int w, int h)
    {
        (int, double, double, double, int, int, int)[] H = [(w - 82, h - 9, 0.62, -0.16, 1, 30, 1), (21, h - 6, 0.56, 0.14, -1, 118, 1), (w - 62, h + 1, 0.74, 0.1, -1, 160, 1), (w - 45, h * 0.47, 0.96, -0.12, 1, 60, 0), (w - 15, Math.Max(22, h * 0.36), 0.96, 0.1, -1, 160, 0)];
        Pixels(p, w, h, (x, y) =>
        {
            if ((x + (y & 2)) % 4 != 0 || y % 2 != 0) return Tone.None;
            var q = Noise(x / 13.0 + n / 90.0, y / 9.0) * 0.8 - 0.28 + (x > 70 ? 0.1 : 0);
            return q > 0.32 ? Tone.E3 : q > 0.12 ? Tone.E4 : Tone.None;
        });
        Tone[] T = [Tone.E0, Tone.E1, Tone.E2, Tone.E3, Tone.E4];
        foreach (var (x, y, s, a, m, o, far) in H)
        {
            var q = Mod(n + o, 200);
            var map = HandMap(p, s, a, m);
            var slide = q < 70 ? 0 : Math.Min(9, (q - 70) * 0.14);
            var X = x;
            var Y0 = Round(y);
            var Y = Y0 + Round(slide);
            // away: 0 on the glass, 4 gone in the dark.
            var away = q < 14 ? 4 - q / 14 * 4 : q < 140 ? 0 : q < 156 ? (q - 140) / 4 : 4;
            var mark = q < 24 ? q / 24 : q < 140 ? 1 : 1 - (q - 140) / 60;
            // Breath of warmth around it, and the print that stays.
            if (mark > 0)
            {
                Form(p, X, Y0 - 4 * s, 24 * s, 0, (u, v, i, j) =>
                {
                    var d = 1 - Dist(u, v * 0.9) / (24 * s);
                    return d * mark * 0.55 < Grain(i, j) ? Tone.None : d > 0.45 && far == 0 ? Tone.E3 : Tone.E4;
                });
                if (away > 1 && q > 100)
                {
                    for (var j = 0; j < HAND * 2; j++)
                    {
                        for (var i = 0; i < HAND * 2; i++)
                        {
                            if (map[j * HAND * 2 + i] > 0.7 && Grain(i, j) < mark * 0.55) p.Put(X + i - HAND, Y + j - 26, far != 0 ? Tone.E3 : Tone.E2);
                        }
                    }
                }
            }
            if (slide != 0 && away < 4)
            {
                for (var i = 0; i < FINGERS.Length; i++)
                {
                    var (_, _, u, v, _) = FINGERS[i];
                    var c = Math.Cos(a);
                    var S = Math.Sin(a);
                    var fx = X + (u * m * c - v * S) * s;
                    var fy = Y0 + (u * m * S + v * c) * s;
                    for (var k = -2; k < slide - 1; k++)
                    {
                        if ((k + i) % 3 != 0)
                        {
                            p.Put(fx, fy + k, far != 0 ? Tone.E3 : Tone.E2);
                            if (far == 0 && k % 2 != 0) p.Put(fx + 1, fy + k, Tone.E3);
                        }
                    }
                }
            }
            if (away < 4)
            {
                for (var j = 0; j < HAND * 2; j++)
                {
                    for (var i = 0; i < HAND * 2; i++)
                    {
                        var l = map[j * HAND * 2 + i];
                        if (l < 0) continue;
                        var g = Grain(X + i, Y + j) - 0.5;
                        var t = Floor((1 - l) * 3.6 + g * 0.7 + 0.12 + away + far * 0.9 + (away != 0 ? g : 0));
                        if (l < 0.12 && l < g * 0.12 + 0.06) continue;
                        if (t < 5) p.Put(X + i - HAND, Y + j - 26, T[Math.Max(0, t)]);
                    }
                }
            }
        }
    }

    // Soulfire: a heap of old skulls with cold fire inside.
    internal static void Soulskulls(PopCanvas p, int n, int w, int h)
    {
        void Fire(int cx, double foot, int wide, int tall, double o) => Form(p, cx, foot - tall / 2.0, Math.Max(wide, tall) / 2.0 + 4, 0, (u, v, x, y) =>
        {
            if (Math.Abs(v) > tall / 2.0 || Math.Abs(u) > wide * 0.63 + 5) return Tone.None;
            var up = 0.5 - v / tall;
            var q = up < 0 ? 0 : up;
            var b = 5 * q * Math.Sin(n / 5.0 - q * 4 + o);
            var W = wide / 2.0 * Math.Pow(1 - Clamp(q), 0.75) * (0.8 + 0.45 * Noise(x / 3.0, y / 6.0 + n / 3.0 + o)) * (up < 0.22 ? Math.Sqrt(Clamp(up / 0.22)) : 1);
            if (up < 0 || up > 1 || Math.Abs(u - b) > W) return Tone.None;
            var e = 1 - Math.Abs(u - b) / W - q * 0.35;
            return e > 0.5 ? Tone.E6 : e > 0.22 ? Tone.E5 : Tone.E7;
        });
        Pixels(p, w, h, (x, y) =>
        {
            var b = ((double)x / w - 0.4) * 0.7 + ((double)y / h - 0.6) * 0.5;
            if (b < -0.15) return Tone.None;
            var q = b + 0.15 * Noise(x / 12.0, y / 9.0 + n / 12.0);
            return q > 0 ? Ramp(Clamp(q), [Tone.None, Tone.E4, Tone.E8, Tone.E8], x, y, 1) : Tone.None;
        });
        Func<Tone, Tone> bone = c => c switch { Tone.E0 => Tone.L0, Tone.E1 => Tone.E0, Tone.E2 => Tone.E1, Tone.E3 => Tone.E2, Tone.E4 => Tone.E3, Tone.F4 => Tone.E7, _ => Tone.None };
        void Skull(int cx, double cy, int r, double a, int i)
        {
            var R = Ceil(r * 1.4);
            var W = R * 2 + 1;
            var map = Still<Tone>(p, $"skull{r} {a}", W, W, (x, y) => SkullAt(x - R, y - R, r, a, x, y));
            var f = 0.5 + 0.5 * Math.Sin(n / 9.0 + i * 2.1);
            Func<Tone, Tone> eye = c2 => c2 switch { Tone.A => Tone.E4, Tone.B => f > 0.35 ? Tone.E7 : Tone.E8, Tone.C => Tone.E5, Tone.F0 => f > 0.2 ? Tone.E6 : Tone.E5, _ => Tone.None };
            cy = Round(cy + 0.7 * Math.Sin(n / 12.0 + i * 1.9));
            for (var y = 0; y < W; y++)
            {
                for (var x = 0; x < W; x++)
                {
                    var t = Get(map, y * W + x);
                    if (t != Tone.None) p.Put(cx + x - R, cy + y - R, bone(t) is var o2 && o2 != Tone.None ? o2 : eye(t));
                }
            }
        }
        var H = Math.Min(1, h / 66.0);
        Fire(w - 65, h - 8, 15, 30, 0);
        Fire(w - 43, h - 18 * H, 15, 33, 1);
        Fire(w - 21, h - 14 * H, 15, 39, 5.5);
        Fire(w - 33, h - 28 * H, 24, 38, 2);
        Fire(w - 7, h - 44 * H, 14, 24, 4);
        Skull(w - 9, h - 38 * H, 9, 0.14, 0);
        Skull(w - 80, h - 7, 7, -0.16, 1);
        Skull(w - 60, h - 13, 10, 0, 2);
        Skull(w - 5, h - 12, 12, 0.12, 3);
        Fire(w - 17, h + 2, 11, 22, 7);
        Skull(w - 33, h - 22, 15, 0, 4);
        Fire(w - 91, h + 1, 10, 18, 3);
        for (var i = 0; i < 24; i++)
        {
            var q = Mod(n * (0.7 + 0.6 * Bits(i, 3)) + i * 13, 90);
            var x = w - 100 + Bits(i, 1) * 100 + 3 * Math.Sin(q / 6 + i);
            if (h - q > 0) p.Put(x, h - q, q > 60 ? Tone.E7 : i % 3 != 0 ? Tone.E5 : Tone.E6);
        }
    }

    // Puppy: white bones with a baby-blue edge that tumble through soft pink.
    internal static void Glowbones(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.95 - Dist((x - w + 30) / 78.0, (y - h * 0.5) / 54);
            return q > 0 ? Ramp(q * 0.75, [Tone.None, Tone.E4, Tone.E4], x, y, 1) : Tone.None;
        });
        Bokeh(p, n, w, h, 7, (Tone.E6, Tone.E4), 110, 36);
        for (var i = 0; i < 26; i++)
        {
            var q = Mod(n * (0.4 + 0.5 * Bits(i, 3)) + i * 9, h);
            if (Mod(n + i * 5, 16) < 11) p.Put(Bits(i, 1) * w + 3 * Math.Sin(q / 8 + i), h - q, i % 3 != 0 ? Tone.E0 : Tone.E5);
        }
        // far: one tone and no edge. The edge is every empty pixel that touches the bone.
        void Bone(double cx, double cy, double r, double a, Tone far)
        {
            var R = Ceil(r * 1.3) + 1;
            var W = R * 2 + 1;
            var c = Math.Cos(a);
            var s = Math.Sin(a);
            var on = new Tone[W * W];
            var soft = Softly(p, cx, cy, r);
            cx = Round(cx);
            cy = Round(cy);
            for (var y = 1; y < W - 1; y++)
            {
                for (var x = 1; x < W - 1; x++)
                {
                    var X = x - R;
                    var Y = y - R;
                    var u = (X * c + Y * s) / r;
                    var v = (Y * c - X * s) / r;
                    var A = Math.Abs(u);
                    var V = Math.Abs(v);
                    if (V > 0.6 || A > 1.22) continue;
                    if (Dist(A - 0.86, V - 0.25) > 0.33 && !(A < 0.9 && V < Math.Max(0.18, 1.6 / r) + 0.09 * u * u)) continue;
                    if (far != Tone.None)
                    {
                        on[y * W + x] = far;
                        continue;
                    }
                    var k = A > 0.62 ? (V < 0.02 ? 0 : v > 0 ? 0.25 : -0.25) : 0;
                    var U = A > 0.62 ? u - Math.Sign(u) * 0.86 : 0;
                    var l = -((U * s + (v - k) * c) * 0.8 + (U * c - (v - k) * s) * 0.45) / (A > 0.62 ? 0.33 : 0.24);
                    on[y * W + x] = l > -0.12 ? Tone.E0 : l > -0.52 + (Grain(x, y) - 0.5) * 0.2 ? Tone.E1 : Tone.E2;
                }
            }
            for (var y = 0; y < W; y++)
            {
                for (var x = 0; x < W; x++)
                {
                    var i = y * W + x;
                    var t = Get(on, i);
                    if (t != Tone.None) p.Put(cx + x - R, cy + y - R, t, soft);
                    else if (far == Tone.None && ((x != 0 && Get(on, i - 1) != Tone.None) || (x < W - 1 && Get(on, i + 1) != Tone.None) || Get(on, i - W) != Tone.None || Get(on, i + W) != Tone.None))
                        p.Put(cx + x - R, cy + y - R, Tone.E3, soft);
                }
            }
        }
        foreach (var (x, y, r, i) in (ReadOnlySpan<(int, double, int, int)>)[(w - 74, 0.72, 7, 5), (30, 0.92, 6, 2), (w - 2, 0.08, 8, 4), (14, 0.7, 5, 7)])
            Bone(x + 3 * Math.Sin(n / 19.0 + i), y * h + 2 * Math.Sin(n / 14.0 + i), r, i + n / 60.0, Tone.E5);
        ReadOnlySpan<(int, double, double, double, double)> list = [(w - 25, 0.7, 15, -0.12, 0), (w - 36, 0.22, 10, 0.4, 1.4), (w - 10, 0.33, 8.5, -0.7, 2.7), (w - 58, 0.82, 8, 0.75, 4), (w - 88, 0.86, 6.5, -0.4, 5.3)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, r, a, o) = list[i];
            var spin = Mod(n + i * 37, 190);
            var turn = spin < 22 ? Smooth(spin / 22) * Math.PI * (i % 2 != 0 ? 1 : -1) : 0;
            var X = x + 2 * Math.Sin(n / 17.0 + o);
            var Y = y * h + 3 * Math.Sin(n / 11.0 + o);
            Halo(p, X, Y, r * 1.8, [Tone.E4, Tone.E6], 0.75);
            Bone(X, Y, r, a + turn + 0.18 * Math.Sin(n / 13.0 + o), Tone.None);
            if (Mod(n + i * 21, 80) < 12) Glint(p, X - r * 0.8, Y - r * 0.75, 2, Tone.E0, Tone.E0);
        }
    }

    // Pink Flames: fire that climbs to the right.
    internal static void Pinkfire(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var up = (double)(h - y) / h;
            var tall = 0.22 + 0.62 * Math.Pow((double)x / w, 2.2) + 0.07 * Math.Sin(x / 9.0 + n / 11.0);
            var sx = x + 3 * Math.Sin(y / 7.0 + n / 5.0);
            var f = Noise(sx / 6.5, y / 11.0 + n / 4.6) * 0.62 + Noise(sx / 3.1 + 40, y / 5.5 + n / 3.0) * 0.38;
            var v = f * 1.35 + 0.12 - up / tall * 0.86;
            if (v > 0.7) return Tone.E0;
            if (v > 0.52) return Tone.E1;
            if (v > 0.33) return Tone.E2;
            if (v > 0.24) return Tone.E3;
            var g = tall * 1.35 - up + 0.08;
            return g > 0 ? Ramp(Clamp(g * 1.1), [Tone.None, Tone.E5, Tone.E4], x, y, 1) : Tone.None;
        });
        for (var i = 0; i < 9; i++)
        {
            var q = Mod(n * 1.5 + i * 31, 90);
            var x = w - 6 - Bits(i, Floor((n * 1.5 + i * 31) / 90)) * 62 + 5 * Math.Sin(q / 6 + i);
            var y = h * 0.72 - q * 0.75;
            var r = 4.6 * (1 - q / 90) * (0.6 + 0.6 * Bits(i, 4));
            if (r > 0.7)
            {
                Form(p, x, y, r * 2, 0.5 * Math.Sin(q / 7 + i), (u, v, _, _) =>
                {
                    var W = v > 0 ? Math.Sqrt(Math.Max(0, r * r - v * v)) * 0.8 : r * 0.8 * (1 + v / (r * 2));
                    return Math.Abs(u) > W || v > r ? Tone.None : Math.Abs(u) < W - 1.3 ? Tone.E1 : Tone.E2;
                });
            }
        }
        for (var i = 0; i < 34; i++)
        {
            var q = Mod(n * (0.8 + Bits(i, 3)) + i * 9, 80);
            var x = Bits(i, 1) * w + 4 * Math.Sin(q / 6 + i);
            var y = h - q * 0.95;
            if (Bits(i, 5) < x / w + 0.2) p.Put(x, y, q > 55 ? Tone.E3 : i % 3 != 0 ? Tone.E1 : Tone.E0);
        }
    }

    // Snow Leopard: white fur with near-black rosettes. A light goes over it and small glints wake up.
    internal static void Rosettes(PopCanvas p, int n, int w, int h)
    {
        var T = Still<Tone>(p, "rosettes", w, h, (x, y) =>
        {
            var j = Bits(x, y >> 1) - 0.5;
            var wx = x + 4 * Noise(x / 11.0, y / 11.0) + j * 0.9;
            var wy = y + 4 * Noise(x / 10.0 + 9, y / 10.0) + j * 1.3;
            var sx = 32;
            var sy = 25;
            double ink = 0;
            double warm = 0;
            for (var J = Floor(wy / sy) - 1; J <= wy / sy + 1; J++)
            {
                for (var I = Floor(wx / sx) - 1; I <= wx / sx + 1; I++)
                {
                    var cx = (I + 0.5 + ((J & 1) != 0 ? 0.5 : 0) + (Bits(I + 3, J + 40) - 0.5) * 0.3) * sx;
                    var cy = (J + 0.5 + (Bits(I + 40, J) - 0.5) * 0.3) * sy;
                    var s = 0.86 + Bits(I, J) * 0.3;
                    var X = (wx - cx) / s * 0.86;
                    var Y = (wy - cy) / s;
                    var d = Dist(X, Y);
                    var g = Math.Atan2(Y, X);
                    var o = Bits(I + 7, J + 9) * 6.3;
                    var c = 4 + (Bits(I + 5, J) > 0.5 ? 1 : 0);
                    // A ring of four or five thick strokes with gaps between them.
                    var R = 6.4 + 0.6 * Math.Sin(2 * g + o);
                    var fat = 2.7 * (Math.Pow(Math.Abs(Math.Cos(c * g / 2 + o)), 0.6) - 0.3) + 0.5 * Math.Sin(g + o);
                    var q = fat - Math.Abs(d - R);
                    if (q > ink) ink = q;
                    if (d < R) warm = Math.Max(warm, R - d);
                    var X2 = wx - cx - sx * 0.5;
                    var Y2 = wy - cy - 1.5;
                    var r2 = 1.7 + Bits(I + 11, J) * 0.8;
                    var z = r2 - Dist(X2, Y2 * 0.75);
                    if (z > ink) ink = z;
                }
            }
            if (ink > 0.55) return Tone.E4;
            if (ink > 0) return Tone.E3;
            var hair = Bits(x + (y >> 1), y >> 2);
            if (warm > 0.4) return hair > 0.72 ? Tone.L2 : hair < 0.14 ? Tone.D2 : Tone.E2;
            return hair > 0.6 ? Tone.E0 : hair > 0.26 ? Tone.None : hair < 0.1 ? Tone.F2 : Tone.E1;
        });
        var at = Mod(n * 1.6, w + 170) - 40;
        Pixels(p, w, h, (x, y) =>
        {
            var t = T[y * w + x];
            var q = 1 - Math.Abs(x + y * 0.5 - at) / 24;
            return q > Grain(x, y) + 0.1 ? Or(t switch { Tone.E4 => Tone.E3, Tone.D2 => Tone.E2, Tone.E2 => Tone.L2, Tone.L2 => Tone.F2, Tone.F2 => Tone.E1, Tone.E1 or Tone.None => Tone.E0, _ => Tone.None }, t) : t;
        });
        for (var i = 0; i < 9; i++)
        {
            var q = Mod(n + i * 13.7, 62);
            var c = Floor((n + i * 13.7) / 62);
            var x = Bits(i, c) * w;
            var y = Bits(i + 9, c) * h;
            var s = Math.Sin(Math.PI * Clamp(q / 26));
            if (q < 26)
            {
                Halo(p, x, y, 2 + s * 4, [Tone.E0, Tone.E0]);
                Glint(p, x, y, s * (i % 3 != 0 ? 4 : 6), Tone.E5, Tone.S);
            }
        }
    }

    // Golden Tiger: black stripes that run to a point, on gold that turns to cream below. Light runs through the hair.
    internal static void Tigerfur(PopCanvas p, int n, int w, int h)
    {
        var T = Still<Tone>(p, "tigerfur", w, h, (x, y) =>
        {
            // Stripes come from the back (top) and from the belly (bottom) in turn, lean and bend together.
            var j = (Bits(x, y >> 1) - 0.5) * 0.9;
            var Y = (double)y / h;
            var X = x + 5 * Math.Sin(y / 15.0 + x / 50.0) + (y - h / 2.0) * 0.28 + 3.5 * Noise(x / 16.0, y / 12.0) + j;
            var gap = 9.5;
            double ink = -9;
            for (var i = Floor(X / gap) - 2; i <= X / gap + 2; i++)
            {
                var up = Mod(i, 2);
                double B(int k) => Bits(i + 50, k);
                var len = 0.62 + B(1) * 0.36;
                var t = (up != 0 ? 1.04 - Y : Y + 0.04) / len;
                var fat = 2.3 + B(2) * 1.5;
                if (t > 1) continue;
                var c = (i + 0.5 + (B(3) - 0.5) * 0.3) * gap + (B(4) - 0.5) * 7 * t * t;
                var W = fat * Math.Pow(1 - t, 0.6) * (0.72 + 0.5 * Math.Sin(Math.PI * Math.Min(1, t * 1.25)));
                var q = W - Math.Abs(X - c);
                // Some open into a loop in the middle, some have a side branch.
                if (B(5) > 0.6 && t > 0.2 && t < 0.62) q = Math.Min(q + 1.1, Math.Abs(X - c) - 1.5 * Math.Sin((t - 0.2) / 0.42 * Math.PI) + 0.2);
                else if (B(5) < 0.35 && t > 0.3 && t < 0.72)
                {
                    var z = (t - 0.3) / 0.42;
                    q = Math.Max(q, 1.6 * Math.Pow(1 - z, 0.6) - Math.Abs(X - c - (up != 0 ? 1 : -1) * z * 6));
                }
                if (q > ink) ink = q;
            }
            if (ink > 0.5) return Tone.E4;
            if (ink > 0) return Tone.E3;
            var hair = Bits(x + (y >> 1), y >> 2);
            var low = Smooth(Clamp((Y - 0.45) / 0.5));
            if (hair < low * 0.75) return hair > low * 0.4 ? Tone.E1 : Tone.E5;
            return hair > 0.8 ? Tone.E1 : hair > 0.5 ? Tone.E0 : hair < 0.1 + low * 0.7 && hair > low * 0.75 ? Tone.E2 : Tone.None;
        });
        var at = Mod(n * 1.5, w + 180) - 50;
        Pixels(p, w, h, (x, y) =>
        {
            var t = T[y * w + x];
            var q = 1 - Math.Abs(x - y * 0.5 - at) / 22;
            return q > Grain(x, y) + 0.1 ? t switch { Tone.E4 or Tone.E3 => Tone.E3, Tone.E2 => Tone.E0, Tone.None or Tone.E0 => Tone.E1, Tone.E1 => Tone.E5, Tone.E5 => Tone.S, _ => Tone.None } : t;
        });
        for (var i = 0; i < 8; i++)
        {
            var q = Mod(n + i * 11.3, 58);
            var c = Floor((n + i * 11.3) / 58);
            var x = Bits(i, c + 3) * w;
            var y = Bits(i + 9, c) * h;
            var s = Math.Sin(Math.PI * Clamp(q / 24));
            if (q < 24)
            {
                Halo(p, x, y, 3 + s * 5, [Tone.E1, Tone.E5]);
                Glint(p, x, y, s * (i % 3 != 0 ? 4 : 6), Tone.S, Tone.S);
            }
        }
    }

    // Shark Waters: a fin that comes closer, turns and goes under.
    internal static void Shark(PopCanvas p, int n, int w, int h)
    {
        var top = Round(h * 0.36);
        Pixels(p, w, top, (x, y) => Ramp(Clamp(Square((double)y / top) * (0.75 + 0.3 * Math.Sin((double)x / w * 3))), [Tone.None, Tone.E4, Tone.E3, Tone.E2, Tone.E1], x, y, 1));
        Twinkle(p, n, w, top * 0.6, 12, [Tone.E1, Tone.E2], 31);
        Tone Sea(int x, int y)
        {
            var z = (double)(y - top) / (h - top);
            var s = 0.35 + z * 1.5;
            var X = (x - w * 0.6) / s;
            var q = Math.Sin(X / 13 + n / 24.0 + 2.2 * Noise(X / 16, z * 5 + n / 60.0)) + Math.Sin(z * 15 / (0.5 + z) - n / 19.0 + X / 21 + 2.5 * Noise(X / 12 + 9, z * 6));
            return q > 1.05 ? Tone.E1 : q > 0.72 ? Tone.E2 : q < -1.2 ? Tone.E4 : z < 0.1 ? Tone.E2 : z < 0.3 && Grain(x, y) > z * 3 ? Tone.E2 : Tone.E3;
        }
        for (var y = top; y < h; y++)
            for (var x = 0; x < w; x++) p.Put(x, y, Sea(x, y));
        p.Box(0, top, w, 1, Tone.E0);
        var q = Mod(n + 30, 240) / 240;
        var near = q < 0.5 ? Smooth(q * 2) : Smooth(2 - q * 2);
        var dir = q < 0.5 ? 1 : -1;
        var dive = q > 0.9 ? (q - 0.9) * 10 : q < 0.06 ? 1 - q / 0.06 : 0;
        var S = (9 + 30 * near) * (h < 60 ? 0.72 : 1);
        var fx = w - 34 + 10 * near + 3 * Math.Sin(n / 17.0);
        var fy = top + 4 + near * (h - top) * 0.52;
        var tall = S * (1 - dive) + 1.2 * Math.Sin(n / 8.0);
        Form(p, fx, fy + 3, S * 0.95, 0, (u, v, _, _) =>
        {
            var e = Square(u / (S * 0.85)) + Square(v / (S * 0.12 + 1));
            return e > 1 || v < -1 ? Tone.None : Mod(u + v * 3 + n, 7) < 4 ? Tone.E4 : Tone.None;
        });
        for (var v = 0; v < tall && v <= S; v++)
        {
            var y = fy - v;
            var back = -S * 0.52 * Math.Pow(1 - v / S, 0.62) + S * 0.24 * (v / S);
            var front = S * 0.3 * (1 - Math.Pow(v / S, 0.8)) * 0.85 + S * 0.24 * (v / S) + (v / S < 0.7 ? -S * 0.13 * Math.Sin(Math.PI * v / S / 0.7) : 0);
            var l = Round(fx + (dir > 0 ? back : -front));
            var r = Round(fx + (dir > 0 ? front : -back));
            for (var x = l; x <= r; x++)
            {
                var f = (double)(x - l) / Math.Max(1, r - l);
                var nick = S > 22 && v > S * 0.4 && v < S * 0.46 && (dir > 0 ? x > r - 2 : x < l + 2);
                if (!nick) p.Put(x, y, (dir > 0 ? x == l : x == r) ? Tone.E0 : Ramp(dir > 0 ? 0.95 - f * 1 : f, [Tone.E5, Tone.E5, Tone.E6, Tone.E7], x, y, 0.8));
            }
            if (v < 2)
            {
                p.Put(l - 1, y, Tone.E0);
                p.Put(r + 1, y, Tone.E0);
            }
        }
        if (dive < 0.95)
        {
            for (var i = 0; i < 26; i++)
            {
                var k = Bits(i, 1);
                var m = i % 2 != 0 ? 1 : -1;
                var x = fx + m * S * (0.25 + k * 0.75);
                var y = fy + 1 + Math.Abs(x - fx) * 0.1 + 1.4 * Math.Sin(n / 4.0 + i);
                p.Box(x, y, 1 + S / 14 * Bits(i, 2) * 2, 1, Tone.S);
                if (i < 9 && Mod(n + i * 3, 12) < 6) p.Put(x, y - 1 - Mod(n + i * 3, 12) * 0.5, Tone.S);
            }
        }
    }
}
