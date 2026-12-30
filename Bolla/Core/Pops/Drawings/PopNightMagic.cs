using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopNightMagic
{
    // Midnight Clouds: a crescent between banks of silver cloud.
    internal static void Silverclouds(PopCanvas p, int n, int w, int h)
    {
        var mx = w - 34;
        var my = h * 0.33;
        Halo(p, mx, my, 34, [Tone.E5, Tone.E4], 0.9);
        Twinkle(p, n, w, h * 0.8, 34, [Tone.E0, Tone.E1, Tone.E2, Tone.E3], 5);
        Form(p, mx, my, 12, -0.35, (u, v, _, _) => Dist(u, v) < 11 && Dist(u - 5, v + 2) > 9.2 ? (Dist(u, v) > 9.8 && u < 0 ? Tone.E1 : Tone.E0) : Tone.None);
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(w - 63, 0.2, 0), (w - 24, 0.14, 40), (w - 58, 0.62, 66)])
        {
            var q = Mod(n + o, 96);
            if (q < 26) Glint(p, x, h * y, q < 5 || q > 20 ? 1 : q < 9 || q > 16 ? 2 : 4, Tone.E1, Tone.E0);
        }
        var s = Mod(n, 170);
        if (s < 14)
            for (var k = 0; k < 12; k++) p.Put(w - 20 - s * 5 + k, 4 + s * 1.7 - k * 0.34, k < 2 ? Tone.E0 : k < 6 ? Tone.E2 : Tone.E3);
        Tone[] far = [Tone.E5, Tone.E4, Tone.E3, Tone.E2];
        Tone[] near = [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        double B(int i) => 1.6 * Math.Sin(n / 26.0 + i * 1.3);
        Puffs(p, Map<(int, int, int), (double, double, double)>([(8, 2, 13), (30, 0, 11), (50, 3, 13)], (q2, i) =>
        {
            var (x, y, r) = q2;
            return (x + B(i) * 2, h + y, r);
        }), [Tone.E5, Tone.E5, Tone.E4, Tone.E3], 0.6, -0.8);
        Puffs(p, Map<(int, int, int), (double, double, double)>([(54, -11, 9), (68, -15, 11), (82, -13, 9), (92, -7, 9), (60, -4, 10), (76, -4, 12), (104, -1, 8)], (q3, i) =>
        {
            var (x, y, r) = q3;
            return (x + B(i), h + y + B(i + 3) * 0.4, r);
        }), Joined(far, Tone.E1), 0.75, -0.65);
        Puffs(p, Map<(int, int, int), (double, double, double)>([(w + 4, -46, 9), (w - 4, -36, 9), (w + 2, -26, 12), (w - 13, -23, 9), (w - 7, -13, 13), (w - 24, -9, 9), (w - 34, -2, 9), (w - 14, -1, 12), (w - 47, 1, 6)], (q4, i) =>
        {
            var (x, y, r) = q4;
            return (x + B(i + 4) * 0.7, h + y * Math.Min(1, h / 66.0) + B(i) * 0.4, r);
        }), near, -0.8, -0.55);
    }

    // Golden Stars: a mobile of plump golden stars and a crescent, hung on threads in a night blue sky.
    internal static void Mobile(PopCanvas p, int n, int w, int h)
    {
        Halo(p, w - 26, h * 0.5, 46, [Tone.E4, Tone.E4], 0.85);
        Twinkle(p, n, w, h, 24, [Tone.E1, Tone.E7, Tone.E6], 11);
        Tone[] S = [Tone.None, Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        Tone[] F = [Tone.None, Tone.D6, Tone.E6, Tone.E7, Tone.E7];
        foreach (var (x, y, r, i) in (ReadOnlySpan<(int, double, int, int)>)[(w - 78, 0.13, 5, 1), (w - 96, 0.05, 4, 2), (w - 60, 0.24, 5, 3), (w - 46, 0.06, 4, 5), (16, 0.8, 5, 6)])
        {
            var s = 2 * Math.Sin(n / 14.0 + i * 1.4);
            var Y = i == 6 ? h * 0.86 : y * h + 2;
            if (i < 6) p.Line(x, 0, x + s, Y, Tone.E4);
            StarAt(p, x + s, Y, r, 0.15 * Math.Sin(n / 9.0 + i), F);
        }
        var N = Map<(int, double, int, int, double), (int, double, double, int, int)>([(w - 16, 0.17, 8, 0, 0.8), (w - 58, 0.8, 7, 2, 0.9), (w - 6, 0.47, 5, 4, 1.1), (w - 17, 0.87, 6, 5, 0.9), (w - 76, 0.91, 4, 7, 1.2), (w - 38, 0.95, 4, 8, 1)], (q, _) =>
        {
            var (x, y, r, i, v) = q;
            return (x, x + 1.8 * Math.Sin(n / 12.0 * v + i), y * h, r, i);
        });
        foreach (var (x, X, Y, r, _) in N) p.Line(x, 0, X, Y - r, Tone.E5);
        var mx = w - 26 + 1.6 * Math.Sin(n / 19.0);
        var my = h * 0.5;
        var R = h < 60 ? 16 : 18;
        p.Line(w - 26, 0, mx - 3, my - R, Tone.E5);
        var shine = Mod(n * 0.9, 90) - 30;
        Form(p, mx, my, R + 1, -0.5 + 0.07 * Math.Sin(n / 19.0), (u, v, x, y) =>
        {
            var d = Dist(u, v);
            var D = Dist(u - R * 0.42, v + R * 0.1);
            if (d > R || D < R * 0.8) return Tone.None;
            if (d > R - 1.2 || D < R * 0.8 + 1) return d > R - 1.2 && u < 0 ? Tone.E2 : Tone.E1;
            var m = (R - d) / (R - d + D - R * 0.8);
            if (Math.Abs(v + u * 0.4 - shine) < 3) return Tone.E0;
            return Ramp(0.42 + 0.34 * m - v / R * 0.42 - u / R * 0.1, [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E1, Tone.E0], x, y);
        });
        foreach (var (_, X, Y, r, i) in N) StarAt(p, X, Y, r + 1, 0.22 * Math.Sin(n / 10.0 + i), S);
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(w - 90, 0.8, 0), (w - 19, 0.44, 30), (w - 44, 0.86, 60)])
        {
            var q = Mod(n + o, 88);
            if (q < 20) Glint(p, x, y * h, q < 5 || q > 15 ? 1 : 3, Tone.E1, Tone.E0);
        }
    }

    // Pink Moon: the shadow passes over a rosy moon above violet clouds.
    internal static void Pinkmoon(PopCanvas p, int n, int w, int h)
    {
        var mx = w - 28;
        var my = h * 0.34;
        var R = h < 60 ? 13 : 16.5;
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1 - Dist((x - mx) / 74.0, (y - my) / 54);
            return q > 0 ? Ramp(q * 0.8, [Tone.None, Tone.E7, Tone.E7, Tone.E6], x, y, 1) : Tone.None;
        });
        for (var i = 0; i < 60; i++)
        {
            var x = Bits(i, 1) * w;
            var y = Bits(i, 2) * h * 0.8;
            var b = Math.Sin(n / 9.0 + i * 1.9);
            if (b > -0.5) p.Put(x, y, b > 0.5 ? Tone.E0 : i % 3 != 0 ? Tone.E4 : Tone.E2);
            if (i % 13 == 0 && b > 0.7) Glint(p, x, y, 2, Tone.E3, Tone.E0);
        }
        // The shadow goes over it in six seconds, and then it is full for as long.
        var q = Mod(n, 96);
        var o = q is >= 48 ? (q - 72) / 24 * R * 2.3 : 99;
        Halo(p, mx, my, R * 1.9, Math.Abs(o) < R * 0.5 ? [Tone.E6] : [Tone.E6, Tone.E5, Tone.E4]);
        Form(p, mx, my, R + 1, 0, (u, v, x, y) =>
        {
            var d = Dist(u, v);
            if (d > R) return Tone.None;
            if (Dist(u - o, v + o * 0.2) < R + 0.5) return d > R - 1.1 ? Tone.E5 : Tone.E7;
            foreach (var (a, b, r) in (ReadOnlySpan<(double, double, double)>)[(-0.3, -0.35, 0.22), (0.35, -0.1, 0.28), (-0.15, 0.4, 0.2), (0.1, -0.68, 0.13), (-0.62, 0.12, 0.13), (0.5, 0.5, 0.15)])
            {
                var e = Dist(u / R - a, v / R - b);
                if (e < r) return e > r - 0.08 && u / R - a + v / R - b > 0 ? Tone.E0 : Tone.E2;
            }
            return Ramp(0.72 - (u + v) / R * 0.28 + 0.2 * (Noise(x / 3.0, y / 3.0) - 0.5), [Tone.E2, Tone.E1, Tone.E1, Tone.E0], x, y, 0.8);
        });
        double B(int i) => 1.5 * Math.Sin(n / 28.0 + i * 1.7);
        var K = Math.Min(1, h / 66.0);
        void P((int, int, int)[] L, Tone[] T, int k) => Puffs(p, Map<(int, int, int), (double, double, double)>(L, (q2, i) =>
        {
            var (x, y, r) = q2;
            return (w - x + B(i + k), h - y * K + B(i) * 0.3, r);
        }), T, -0.45, -0.85);
        P([(2, 34, 10), (12, 25, 11), (26, 18, 10), (40, 13, 9), (2, 20, 12), (54, 8, 9), (66, 4, 8), (80, 1, 7)], [Tone.E6, Tone.E5, Tone.E4, Tone.E3, Tone.E0], 0);
        P([(-2, 20, 11), (12, 14, 11), (28, 9, 11), (44, 4, 10), (58, 0, 8), (92, -1, 6), (118, -3, 8)], [Tone.E6, Tone.E6, Tone.E5, Tone.E4, Tone.E3], 4);
        P([(-4, 7, 11), (10, 3, 10), (26, -1, 9), (40, -4, 9), (130, -5, 11)], [Tone.E7, Tone.E6, Tone.E6, Tone.E5, Tone.E4], 9);
    }

    // Moonlit Butterflies: wings of light that rise through the dark.
    internal static void Lightwings(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.75 - Dist((x - w * 0.8) / (w * 0.62), (y - h * 0.5) / (h * 0.95)) + 0.12 * Math.Sin(x / 19.0 + n / 33.0 + y / 14.0);
            return q > 0 ? Ramp(q, [Tone.None, Tone.E4, Tone.E4, Tone.V2], x, y, 1) : Tone.None;
        });
        for (var i = 0; i < 40; i++)
        {
            var q = Mod(n * (0.25 + 0.25 * Bits(i, 3)) + Bits(i, 2) * h, h);
            var x = Bits(i, 1) * w + 2 * Math.Sin(n / 12.0 + i);
            var b = Math.Sin(n / 6.0 + i * 2);
            if (b > -0.4) p.Put(x, h - q, b > 0.5 ? Tone.E1 : Tone.E2);
            if (i % 8 == 0 && b > 0.6) Glint(p, x, h - q, b > 0.9 ? 3 : 2, Tone.E1, Tone.E0);
        }
        Tone[] T = [Tone.E0, Tone.E1, Tone.E2, Tone.E0];
        foreach (var (x0, o, r, v, i) in (ReadOnlySpan<(int, int, double, double, int)>)[(w - 60, 30, 6.5, 0.7, 1), (w - 10, 76, 7.5, 0.65, 3), (w - 48, 98, 6.5, 0.8, 4), (w - 92, 82, 6, 0.6, 5), (20, 60, 6.5, 0.6, 6), (w - 12, 0, 13, 0.55, 7), (w - 28, 0, 16, 0.55, 0)])
        {
            var big = r > 10;
            var span = big ? 124 : h + r * 5;
            var q = Mod(n * v * (big ? 0.8 : 1) + o + (big ? (i != 0 ? 110 : 48) : 0), span);
            var y = h + r * 2 - q + 2 * Math.Sin(n / 4.0 + i);
            var x = x0 + (big ? 5 : 6) * Math.Sin(q / 17 + i);
            var beat = Math.Abs(Math.Sin(n / (big ? 5 : 2.6) + i));
            var a = 0.45 + 0.25 * Math.Sin(q / 19 + i);
            var s = big ? Tone.None : Softly(p, x, y, r);
            if (s == Tone.None) Halo(p, x, y, r * 1.75, big ? [Tone.E4, Tone.E3, Tone.E3] : [Tone.E3]);
            Butterfly(p, x, y, r, a, (big ? 0.5 : 0.4) + 0.5 * beat, T, s);
            for (var k = 1; k < 7; k++) p.Put(x + 4 * Math.Sin(k * 2 + i) - k, y + r * 0.7 + k * 3 + Mod(n, 3), k % 2 != 0 ? Tone.E2 : Tone.E1, s);
        }
    }

    // Midnight Roses: a hedge of violet roses. A blue butterfly rests, then flies on.
    internal static void Nightrose(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = ((double)y / h - 0.1) * 0.6 + ((double)x / w - 0.45) * 0.9 + 0.1 * Math.Sin(x / 15.0 + n / 35.0);
            return q > 0 ? Ramp(q * 0.8, [Tone.None, Tone.E7, Tone.E7, Tone.E8], x, y, 1) : Tone.None;
        });
        Twinkle(p, n, w, h * 0.8, 26, [Tone.E6, Tone.E5, Tone.E8], 3);
        Tone[] L = [Tone.E8, Tone.E3, Tone.E4];
        (Tone, Tone, Tone, Tone, Tone) R = (Tone.E8, Tone.E2, Tone.E1, Tone.E0, Tone.L0);
        double B(int i) => Math.Sin(n / 17.0 + i * 1.3);
        double Top(double x) => h - 4 - 17 * Math.Pow(Clamp((x - w + 74) / 74), 1.2);
        for (var i = 0; i < 30; i++)
        {
            var x = w - 98 + i * 3.6;
            var y = Top(x) + 4 + Bits(i, 1) * 6;
            LeafAt(p, x, y, 8 + Bits(i, 2) * 6, -Math.PI / 2 + (Bits(i, 3) - 0.5) * 2.2 + 0.08 * B(i), L);
        }
        for (var x = w - 78; x < w; x++) p.Col(x, Top(x) + 5, Tone.E8);
        ReadOnlySpan<(int, int, double)> list = [(w - 58, 9, 0.2), (w - 30, 13, 1.2), (w - 2, 13, 0.7)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, _) = list[i];
            var Y = Top(x) - y + B(i) * 0.5;
            Curve(p, [(x + 2, h), (x + 1, Y + 9), (x + B(i), Y)], Tone.E3, _ => 2, Tone.E4);
            LeafAt(p, x + 1, Y + 9, 8, -0.7, L);
        }
        ReadOnlySpan<(int, int, double, double)> list2 = [(w - 58, 9, 7, 0.2), (w - 30, 14, 9, 1.2), (w - 1, 15, 9, 0.7), (w - 45, 0, 10, 0.9), (w - 15, -1, 12, 0.1), (w - 72, -1, 6, 0.4), (w - 90, -2, 4.5, 1.5)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, y, r, a) = list2[i];
            Rose(p, x + B(i), Top(x) - y + B(i) * 0.4, r, a + 0.05 * B(i), R);
        }
        ReadOnlySpan<(int, int)> list3 = [(w - 47, 3), (w - 12, 5), (w - 30, 17)];
        for (var i = 0; i < list3.Length; i++)
        {
            var (x, y) = list3[i];
            var q = Mod(n + i * 27, 80);
            if (q < 18) Glint(p, x, Top(x) - y, q < 5 || q > 13 ? 1 : 3, Tone.E6, Tone.S);
        }
        BigFly(p, n, w - 27, h * 0.25, h < 60 ? 10 : 13, 2, [Tone.E6, Tone.E5, Tone.L0, Tone.S], [Tone.E7, Tone.E8]);
    }

    // Neon City: towers against a violet sky, mirrored in wet ground.
    internal static void Neoncity(PopCanvas p, int n, int w, int h)
    {
        var sea = h - 11;
        Pixels(p, w, sea, (x, y) => Ramp(Clamp((double)y / sea * 0.95 + ((double)x / w - 0.6) * 0.25), [Tone.None, Tone.E7, Tone.E6, Tone.E5, Tone.E4], x, y, 1));
        Twinkle(p, n, w, h * 0.5, 30, [Tone.E0, Tone.E3, Tone.E5], 21);
        ReadOnlySpan<(int, double, int, double)> list = [(0, 0.1, 26, 0.09), (60, 0.22, 18, 0.13), (104, 0.06, 22, 0.07)];
        for (var at = 0; at < list.Length; at++)
        {
            var (o, y, q, v) = list[at];
            double l = q;
            var x = Mod(o + n * v, w + 40) - 30;
            foreach (var (a, b, c) in (ReadOnlySpan<(double, int, double)>)[(0, 0, l), (4, -1, l * 0.5), (l * 0.4, 1, l * 0.7)]) p.Box(x + a, y * h + b, c, 1, Tone.E5);
        }
        var s = Mod(n, 130);
        if (s < 16)
            for (var k = 0; k < 14; k++) p.Put(w - s * 6 + k, 3 + s * 1.3 - k * 0.22, k < 2 ? Tone.S : k < 6 ? Tone.E0 : Tone.E4);
        var K = h / 73.0;
        void Tower(int x, int wide, int tall, int i, bool near)
        {
            tall = Round(tall * K);
            var y = sea - tall;
            var side = near ? Math.Max(2, Round(wide * 0.24)) : 1;
            p.Box(x, y, wide, tall, near ? Tone.E8 : Tone.E6);
            p.Box(x, y, side, tall, near ? Tone.E6 : Tone.E5);
            p.Box(x, y, wide, 1, near ? Tone.E3 : Tone.E5);
            p.Box(x + wide - 1, y, 1, tall, near ? Tone.E4 : Tone.E6);
            var g = near ? 3 : 4;
            for (var v = 2; v < tall - 1; v += near ? 2 : 3)
            {
                for (var u = side + 1; u < wide - 2; u += g)
                {
                    var b = Bits(i * 31 + u, v);
                    var on = b > 0.38 && Mod(Floor(n / 26.0 + b * 40), 9) > 1;
                    if (on) p.Box(x + u, y + v, near && b > 0.6 ? 2 : 1, 1, !near ? Tone.E4 : b > 0.86 ? Tone.E0 : b > 0.7 ? Tone.E2 : Tone.E3);
                }
            }
        }
        ReadOnlySpan<(int, int, int)> list2 = [(2, 11, 11), (15, 8, 17), (26, 13, 13), (42, 9, 21), (54, 13, 16), (72, 10, 30), (86, 12, 37), (104, 11, 30), (120, 13, 44)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, q, t) = list2[i];
            Tower(x, q, t, i + 20, false);
        }
        Tower(w - 74, 12, 14, 1, true);
        Tower(w - 60, 13, 30, 2, true);
        Tower(w - 47, 10, 19, 3, true);
        Tower(w - 36, 14, 41, 4, true);
        Tower(w - 21, 9, 24, 5, true);
        Tower(w - 12, 14, 55, 6, true);
        Tower(8, 14, 7, 7, true);
        Tower(34, 11, 9, 8, true);
        var ax = w - 29;
        var ay = sea - Round(41 * K);
        p.Box(ax, ay - 8, 1, 8, Tone.E4);
        p.Box(ax - 2, ay - 4, 5, 1, Tone.E4);
        p.Put(ax, ay - 9, n % 16 < 8 ? Tone.E2 : Tone.E5);
        {
            var sx = w - 40;
            var sy = sea - Round(36 * K);
            p.Box(sx, sy, 4, 13 * K, n % 40 < 3 || n % 40 == 5 ? Tone.E4 : Tone.E2);
            for (var i = 1; i < 12 * K; i += 3) p.Box(sx + 1, sy + i, 2, 2, Tone.E8);
        }
        p.Box(0, sea, w, 1, Tone.E3);
        for (var y = 0; y < 10; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var q = Noise(x / 3.2, 7) * 0.8 + 0.2 * Math.Sin(y * 1.3 + n / 4.0 + x / 6.0) + ((double)x / w - 0.5) * 0.3;
                p.Put(x, sea + 1 + y, q > 0.62 ? (y < 3 ? Tone.E3 : Tone.E4) : q > 0.4 ? Tone.E6 : Tone.E8);
            }
        }
        for (var i = 0; i < 3; i++)
        {
            var x = Mod(n * (1.2 + i * 0.3) + i * 60, w + 30) - 15;
            p.Box(x, sea, 4, 1, Tone.S);
            p.Box(x - 6, sea, 6, 1, Tone.E2);
        }
    }

    // Fallen Hero: an old blade on a small island at night.
    internal static void Lakesword(PopCanvas p, int n, int w, int h)
    {
        var sea = h - Round(h * 0.26);
        Pixels(p, w, sea, (x, y) => Ramp(Clamp((double)y / sea * 0.8 + 0.25 - Dist((x - w + 30) / 90.0, (y - sea) / 60.0) * 0.4), [Tone.None, Tone.None, Tone.E7, Tone.E6], x, y, 1));
        Twinkle(p, n, w, sea - 8, 34, [Tone.E0, Tone.E1, Tone.E2], 41);
        Halo(p, w - 9, h * 0.16, 13, [Tone.E7, Tone.E6]);
        Form(p, w - 9, h * 0.16, 7, 0, (u, v, _, _) => Dist(u, v) < 6 && Dist(u - 2.6, v + 1.6) > 5 ? Tone.E0 : Tone.None);
        for (var x = 0; x < w; x++)
        {
            var t = 4 + 5 * Noise(x / 7.0, 3) + 9 * Clamp((x - 80) / 60.0) + (x % 3 == 0 ? 2 : 0) * Noise(x / 2.0, 8) * 2;
            p.Box(x, sea - t, 1, t, Tone.E6);
            var u = t * 0.55 + 1.5 * Noise(x / 3.0, 20);
            p.Box(x, sea - u, 1, u, Tone.D7);
        }
        foreach (var (o, y, v) in (ReadOnlySpan<(int, double, double)>)[(0, 0.3, 0.12), (50, 0.16, 0.08), (96, 0.42, 0.1)])
        {
            var x = Mod(o + n * v, w + 30) - 20;
            p.Box(x, y * h, 14, 1, Tone.E2);
            p.Box(x + 4, y * h - 1, 7, 1, Tone.E1);
            p.Box(x - 4, y * h + 1, 11, 1, Tone.F2);
        }
        for (var y = sea; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var z = y - sea;
                var q = Noise((x + n * 0.14 * (y % 2 != 0 ? 1 : -1)) / 9, y * 0.9 + n / 40.0);
                var m = Math.Abs(x - w + 31) < 4 + z * 0.4;
                p.Put(x, y, q > 0.88 || (m && q > 0.5) ? Tone.E8 : q > 0.64 ? Tone.E5 : q > 0.22 ? Tone.E6 : Tone.E7);
            }
        }
        p.Box(0, sea, w, 1, Tone.E8);
        var X = w - 31;
        var K = h / 73.0;
        var g = sea + Round(6 * K);
        Halo(p, X, g - 20 * K, 27, [Tone.E7, Tone.E6, Tone.E6], 1.1);
        ReadOnlySpan<(int, double, Tone)> list = [(24, 2.6, Tone.D9), (22, 2.2, Tone.E9), (15, 3.6, Tone.E9), (6, 4.2, Tone.L9)];
        for (var i = 0; i < list.Length; i++)
        {
            var (rx, ry, t) = list[i];
            Oval(p, X - (i > 1 ? 1 : 0), g + 2 - (i > 1 ? 1 : 0), rx, ry * K, t);
        }
        for (var i = 0; i < 14; i++) p.Box(X - 19 + i * 2.9, g - 1 - Bits(i, 2) * 2 - (i > 3 && i < 11 ? 2 : 0), 1, 3, i % 3 != 0 ? Tone.E6 : Tone.E5);
        var top = Round(g - 40 * K);
        var L = Tone.E1;
        var bl = Round(12 * K);
        for (var y = top + bl; y < g; y++)
        {
            p.Box(X - 4, y, 9, 1, Tone.K);
            p.Box(X - 3, y, 3, 1, Tone.E0);
            p.Box(X, y, 1, 1, Tone.E2);
            p.Box(X + 1, y, 3, 1, L);
            if ((y - top) % 5 == 2 && y < g - 12) p.Put(X, y, Tone.E8);
        }
        var s = Mod(n, 64);
        for (var y = top + bl; y < g; y++)
        {
            for (var x = X - 3; x <= X + 3; x++)
            {
                if (Math.Abs((y - top - bl) + (x - X) * 0.8 - s * 1.3) < 3) p.Put(x, y, Tone.S);
            }
        }
        var gy = top + bl - 3;
        p.Box(X - 12, gy - 1, 25, 5, Tone.K);
        p.Box(X - 11, gy, 23, 3, Tone.E3);
        p.Box(X - 11, gy, 23, 1, Tone.L3);
        p.Box(X - 11, gy + 2, 23, 1, Tone.E4);
        foreach (var u in (ReadOnlySpan<int>)[-13, 12])
        {
            p.Box(X + u - 1, gy, 4, 6, Tone.K);
            p.Box(X + u, gy + 1, 2, 4, Tone.E3);
        }
        p.Box(X - 3, top + 1, 7, bl - 4, Tone.K);
        for (var y = top + 2; y < gy - 1; y++) p.Box(X - 2, y, 5, 1, y % 2 != 0 ? Tone.E4 : Tone.E3);
        p.Disc(X, top - 1, 3.6, Tone.K);
        p.Disc(X, top - 1, 2.6, Tone.E3);
        p.Put(X - 1, top - 2, Tone.L3);
        p.Disc(X, gy + 1, 2, Tone.E8);
        p.Put(X, gy, Tone.S);
        if (s > 26 && s < 40) Glint(p, X - 2, gy + 6, s < 30 || s > 36 ? 2 : 5, Tone.S, Tone.S);
        for (var i = 0; i < 16; i++)
        {
            var q = Mod(n * 0.5 + i * 9.7, 74);
            var x = X - 46 + Bits(i, 1) * 78 + 4 * Math.Sin(q / 9 + i);
            var y = g + 4 - q * 0.9;
            if (Mod(n + i * 7, 20) < 14)
            {
                p.Put(x, y, Tone.E8);
                if (i % 4 == 0)
                {
                    p.Put(x + 1, y + 1, Tone.E5);
                    p.Put(x - 1, y + 1, Tone.E0);
                }
            }
        }
    }

    // Bardsong: brown notes that swing upwards along the staves on old, yellow paper.
    internal static void Nightmusic(PopCanvas p, int n, int w, int h)
    {
        // Old paper: fibres, stains, and browner towards its edges.
        Frozen("paper", p, w, h, p => Pixels(p, w, h, (x, y) =>
        {
            var edge = Math.Min(Math.Min(x, w - 1 - x) * 0.8, Math.Min(y, h - 1 - y)) + 5 * Noise(x / 9.0, y / 7.0);
            var stain = Noise(x / 17.0 + 4, y / 14.0 + 9);
            if (Hash(x, y) > 0.992) return Tone.E4;
            return Ramp(Clamp(0.94 - edge / 11) + Clamp(stain - 0.56) * 1.6, [Tone.None, Tone.E5, Tone.E4, Tone.E7], x, y, 1);
        }));
        for (var l = 0; l < 5; l++)
        {
            for (var x = 0; x < w; x++)
            {
                var y = h * 0.52 + l * 5 - 10 + 9 * Math.Sin(x / 24.0 - n / 17.0) * (0.5 + (double)x / w * 0.6) + ((double)x / w) * (l - 2) * 3;
                p.Put(x, y, Softly(p, x, y, 1) != Tone.None ? Tone.E6 : x > 80 && Mod(x - n, 46) < 10 ? Tone.E0 : Tone.E1);
            }
        }
        (Tone, Tone, Tone) near = (Tone.E2, Tone.E1, Tone.E3);
        Risers(n, h, [(w - 64, 0.66, 7, 0.85), (w - 38, 0.84, 7, 0.8), (w - 82, 0.35, 5.5, 0.9), (18, 0.1, 6, 0.8), (58, 0.05, 5, 0.9), (w - 7, 0.62, 7, 0.75), (w - 44, 0.12, 8, 0.7), (w - 16, 0.98, 11, 0.55), (w - 26, 0.46, 13, 0.55)], (x, y, r, i, _) =>
        {
            var a = 0.28 * Math.Sin(n / 7.0 + i * 2);
            var so = r < 7.5 ? Softly(p, x, y, r) : Tone.None;
            if (r > 7.5) Halo(p, x, y, r * 1.5, [Tone.E8, Tone.E8]);
            NoteAt(p, x, y, r, a, i % 3 != 1, near, so);
        });
        Twinkle(p, n, w, h, 16, [Tone.E8, Tone.E8, Tone.E4], 15);
    }
}
