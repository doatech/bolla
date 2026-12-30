using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopHeartsPlay
{
    // Flying Hearts: hearts with small wings between soft clouds.
    internal static void Winghearts(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 0.9 + ((double)x / w - 0.7) * 0.3;
            return Ramp(Clamp(q), [Tone.None, Tone.None, Tone.E7, Tone.E4], x, y, 1);
        });
        void Cl(int o, double y, int r, double v, Tone[] T)
        {
            var x = Mod(o + n * v, w + 50) - 25;
            Puffs(p, [(x - r, y + 1, r * 0.7), (x + r, y + 1, r * 0.75), (x, y - r * 0.3, r)], T, -0.3, -0.8);
        }
        Cl(20, h * 0.92, 9, 0.06, [Tone.E7, Tone.E3]);
        Cl(75, h * 0.98, 11, 0.06, [Tone.E7, Tone.E3]);
        Cl(126, h * 0.95, 12, 0.06, [Tone.E7, Tone.E3]);
        Cl(110, h * 0.16, 6, 0.1, [Tone.E7, Tone.E3]);
        for (var i = 0; i < 12; i++)
        {
            var q = Mod(n + i * 17, 60);
            var x = Bits(i, 1) * w;
            var y = Bits(i, 2) * h;
            if (q < 24)
            {
                var r = Round(3 * Math.Sin(Math.PI * q / 24)) * (i % 3 != 0 ? 0.7 : 1.3);
                if (i % 3 == 0 && r > 1)
                {
                    Form(p, x, y, r + 2, 0, (u, v, _, _) =>
                    {
                        var a = Math.Abs(u);
                        var b = Math.Abs(v);
                        var k = Math.Sqrt(a) + Math.Sqrt(b);
                        return k < Math.Sqrt(r + 0.6) ? Tone.E5 : k < Math.Sqrt(r + 0.6) + 0.55 ? Tone.E6 : Tone.None;
                    }, Softly(p, x, y, 4));
                }
                else Glint(p, x, y, r, Tone.E5, Tone.E3);
            }
        }
        void One(double x, double y, int r, double a, double i, Tone[] T)
        {
            var f = 0.5 * Math.Sin(n / 2.2 + i);
            var c = Math.Cos(a);
            var s = Math.Sin(a);
            var so = r < 8 ? Softly(p, x, y, r * 2) : Tone.None;
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                var wx = x + m * r * 0.8 * c;
                var wy = y + m * r * 0.8 * s - r * 0.25;
                var A = m > 0 ? a - 0.42 - f : a + Math.PI + 0.42 + f;
                var L = r * 1.25;
                int E(double u, double v)
                {
                    v *= m;
                    foreach (var (l, g, _) in (ReadOnlySpan<(double, double, double)>)[(1, 0, 0), (0.86, 0.36, 0.1), (0.62, 0.74, 0.16)])
                    {
                        var c = Math.Cos(g);
                        var s = Math.Sin(g);
                        var U = u * c + v * s;
                        var V = v * c - u * s;
                        var e = Square((U - L * l * 0.5) / (L * l * 0.56)) + Square(V / (r * 0.27));
                        if (e < 1) return V > r * 0.1 && l > 0.7 ? 2 : 1;
                    }
                    return 0;
                }
                Form(p, wx, wy, L * 1.25, A, (u, v, _, _) =>
                {
                    var e = E(u, v);
                    if (e == 0) return Tone.None;
                    return E(u + 1, v) == 0 || E(u, v + 1) == 0 || E(u, v - 1) == 0 ? Tone.E6 : e > 1 ? Tone.E4 : Tone.E3;
                }, so);
            }
            HeartAt(p, x, y, r, a, T, so);
        }
        Tone[] A = [Tone.E6, Tone.E2, Tone.E0, Tone.E1, Tone.S];
        Tone[] B = [Tone.E6, Tone.E0, Tone.E1, Tone.L1, Tone.S];
        var span = h + 60;
        foreach (var (x, o, r, i, T, v) in (ReadOnlySpan<(int, double, int, double, Tone[], double)>)[(w - 62, 0.05, 8, 1.3, B, 0.6), (w - 10, 0.92, 8, 2.2, B, 0.5), (w - 24, 0.1, 10, 4, A, 0.5), (w - 28, 0.55, 13, 0, A, 0.5), (w - 84, 0.62, 5, 3.6, A, 0.8), (18, 0.3, 5, 5, B, 0.7)])
        {
            var q = Mod(n * v + o * span, span);
            One(x + 7 * Math.Sin(q / 14 + i), h + 24 - q, r, 0.28 * Math.Sin(q / 14 + i + 1.2), i, T);
        }
    }

    // Floating Love: near ones are bright and shiny, far ones only a shape.
    internal static void Redhearts(PopCanvas p, int n, int w, int h)
    {
        var beat = Mod(n, 18) < 3 ? 1.06 : 1;
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.95 - Dist((x - w + 28) / 76.0, (y - h * 0.55) / 54);
            return q > 0 ? Ramp(q * 0.8 * beat, [Tone.None, Tone.E5, Tone.E4], x, y, 1) : Tone.None;
        });
        Bokeh(p, n, w, h, 9, (Tone.E5, Tone.E4), 90, 40);
        Risers(n, h, [(10, 0.2, 5, 0.25), (46, 0.75, 6, 0.3), (w - 78, 0.45, 7, 0.28), (w - 40, 0.05, 8, 0.32), (w - 4, 0.55, 8, 0.3)], (x, y, r, i, _) => HeartAt(p, x, y, r, 0.2 * Math.Sin(n / 20.0 + i), [Tone.None, Tone.E4, Tone.E4, Tone.E4, Tone.E4], Softly(p, x, y, r)));
        Risers(n, h, [(w - 9, 0.12, 6, 0.75), (w - 68, 0.3, 6, 0.8), (w - 44, 0.88, 5, 0.9), (w - 88, 0.8, 3.6, 1), (22, 0.05, 4, 0.9), (w - 56, 0.6, 9, 0.6), (w - 8, 0.72, 8, 0.65), (w - 18, 0.95, 11, 0.5), (w - 28, 0.44, 14.5, 0.5)], (x, y, r, i, _) =>
        {
            var so = r < 7 ? Softly(p, x, y, r) : Tone.None;
            var R = r * (r > 8 ? beat : 1);
            if (r > 7) Halo(p, x, y, r * 1.55, [Tone.E4, Tone.E2]);
            HeartAt(p, x, y, R, 0.26 * Math.Sin(n / 13.0 + i * 2), [Tone.E2, Tone.E2, Tone.E0, Tone.E1, Tone.S], so);
            if (r > 8)
            {
                p.Put(x + R * 0.45, y + R * 0.25, Tone.E1);
                p.Put(x + R * 0.38, y + R * 0.33, Tone.E1);
            }
        });
        for (var i = 0; i < 22; i++)
        {
            var q = Mod(n * (0.5 + 0.6 * Bits(i, 3)) + i * 9, h);
            p.Put(Bits(i, 1) * w + 3 * Math.Sin(q / 8 + i), h - q, i % 3 != 0 ? Tone.E2 : Tone.E1);
        }
    }

    // Extra Lives: three game hearts on blocks. They fill up one by one, and hop.
    internal static void Extralives(PopCanvas p, int n, int w, int h)
    {
        var by = h < 60 ? h - 9 : h - 14;
        var hz = Round(h * 0.42);
        Pixels(p, w, h, (x, y) => y < hz ? (Mod(x + (n >> 3), 12) == 0 || y % 12 == 5 ? Tone.E6 : Ramp(Clamp((double)y / hz * 0.6 + ((double)x / w - 0.55) * 0.5), [Tone.None, Tone.None, Tone.E6], x, y, 1)) : ((y - hz) % Math.Max(2, Round((y - hz) / 4.0 + 2)) == 0 || Math.Abs(Mod((x - w * 0.7) / (1 + (y - hz) / 12.0) + 100, 12)) < 0.8 ? Tone.E5 : Tone.E6));
        for (var i = 0; i < 18; i++)
        {
            var q = Mod(n * 0.6 + i * 13, h + 10);
            var x = Bits(i, 1) * w;
            p.Box(x, h - q, i % 3 != 0 ? 1 : 2, i % 3 != 0 ? 1 : 2, i % 2 != 0 ? Tone.E5 : Tone.E4);
        }
        var cyc = Mod(n, 128);
        ReadOnlySpan<(int, int)> list = [(w - 78, 12), (w - 51, 4), (w - 24, -6)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, dy) = list[i];
            var y = by + dy - 3;
            var at = cyc - 12 - i * 14;
            var back = cyc - 104 - i * 5;
            var fill = back > 0 ? Clamp(1 - back / 5) : Clamp(at / 6);
            var hop = at > 6 && at < 16 ? Math.Sin((at - 6) / 10 * Math.PI) * 6 : at > 40 && at < 76 ? Math.Max(0, Math.Sin((at - 40 + i * 4) / 6 * Math.PI)) * 1.5 : 0;
            // The block: top, front and side.
            for (var k = 0; k < 6; k++) p.Box(x - 1 - k + 4, y - 4 + k, 23, 1, k != 0 ? Tone.E1 : Tone.E5);
            p.Box(x - 3, y + 10, 23, 30, Tone.D4);
            p.Box(x + 20, y + 4, 6, 40, Tone.E3);
            p.Box(x - 3, y + 2, 23, 8, Tone.E4);
            p.Box(x - 3, y + 2, 23, 1, Tone.E7);
            p.Box(x - 3, y + 9, 23, 1, Tone.E3);
            for (var k = 0; k < 6; k++) p.Box(x + 20 + k, y + 1 - k, 1, 8, Tone.E3);
            foreach (var (a, b) in (ReadOnlySpan<(int, int)>)[(x - 1, y + 4), (x + 17, y + 4), (x - 1, y + 7), (x + 17, y + 7)]) p.Put(a, b, Tone.E7);
            p.Box(x + 5, y + 5, 7, 2, fill == 1 ? Tone.E0 : Tone.E3);
            Oval(p, x + 10, y - 1, 7 - hop * 0.4, 1.6, Tone.E2);
            var top = Round(y - 21 - hop);
            for (var v = 0; v < GAMEHEART.Length; v++)
            {
                var row = GAMEHEART[v];
                for (var u = 0; u < 11; u++)
                {
                    var c = row[u];
                    if (c == '.') continue;
                    var on = (u + 1) / 11.0 <= fill || fill == 1;
                    var t = on ? c switch { 'o' => Tone.E4, 'r' => Tone.E0, 'l' => Tone.S, 'd' => Tone.E2, _ => Tone.None } : c switch { 'o' or 'l' => Tone.E4, 'r' or 'd' => Tone.E3, _ => Tone.None };
                    p.Box(x - 1 + u * 2, top + v * 2, 2, 2, t);
                }
            }
            if (at > 5 && at < 14)
            {
                for (var k = 0; k < 8; k++)
                {
                    var g = k / 8.0 * 6.283;
                    var d = 9 + (at - 5) * 1.3;
                    p.Box(x + 10 + d * Math.Cos(g), top + 9 + d * Math.Sin(g), 2, 2, k % 2 != 0 ? Tone.E0 : Tone.S);
                }
            }
        }
    }

    // Heartbreak: a big game heart that cracks, falls apart and mends again.
    internal static void Heartbreak(PopCanvas p, int n, int w, int h)
    {
        var cx = w - 25;
        var cy = h * 0.47;
        var q = Mod(n, 150);
        var gap = q < 40 ? 0 : q < 46 ? (q - 40) * 0.5 : q < 60 ? 3 : q < 72 ? 3 + (q - 60) * 0.55 : q < 110 ? 9.6 : q < 124 ? 9.6 * (1 - (q - 110) / 14) : 0;
        var cold = q > 66 && q < 116;
        var crack = q > 26 && q < 124;
        var shake = q > 34 && q < 46 ? (q % 2 != 0 ? 1 : -1) : 0;
        var glow = q > 122 && q < 134;
        Pixels(p, w, h, (x, y) =>
        {
            var X = Floor(x / 6.0);
            var Y = Floor(y / 6.0);
            var line = x % 6 == 0 || y % 6 == 0;
            var v = Clamp(((double)x / w - 0.25) * 0.9 + 0.12 * Math.Sin(X * 1.7 + Y * 2.3 + n / 11.0) + (glow ? 0.3 : 0) + ((double)y / h - 0.5) * 0.3);
            return line ? (v > 0.3 ? Tone.E6 : Tone.E7) : Ramp(v, [Tone.None, Tone.E6, Tone.E5, glow ? Tone.E8 : Tone.E5], X, Y, 1);
        });
        var Z = h < 60 ? 3 : 4;
        var W = 11 * Z;
        var H = 10 * Z;
        int[] zig = [5, 6, 5, 4, 5, 6, 5, 4, 5, 5];
        var rise = (cold ? 1 : 0) + 1.5 * Math.Sin(n / 11.0);
        if (glow) Halo(p, cx, cy, 36, [Tone.E8, Tone.E8, Tone.S]);
        ReadOnlySpan<(int, int)> list = [(2, 3), (0, 0)];
        for (var pass = 0; pass < list.Length; pass++)
        {
            var (ox, oy) = list[pass];
            for (var v = 0; v < GAMEHEART.Length; v++)
            {
                var row = GAMEHEART[v];
                for (var u = 0; u < 11; u++)
                {
                    var c = row[u];
                    if (c == '.') continue;
                    var left = u < zig[v];
                    var g = left ? -gap * 0.35 : gap * 0.8;
                    var drop = left ? gap * 0.28 : gap * 0.7;
                    var x = cx - W / 2.0 + u * Z + g + ox + shake;
                    var y = cy - H / 2.0 + v * Z + drop + oy + rise;
                    var t = pass != 0 ? ((Func<char, Tone>)(cold ? (c2 => c2 switch { 'o' => Tone.E7, 'r' => Tone.E4, 'l' => Tone.E9, 'd' => Tone.D4, _ => Tone.None }) : (c3 => c3 switch { 'o' => Tone.E7, 'r' => Tone.E0, 'l' => Tone.E1, 'd' => Tone.E2, _ => Tone.None })))(c) : Tone.E7;
                    if (pass != 0 && crack && (u == zig[v] || u == zig[v] - 1) && c != 'o') t = u == zig[v] ? Tone.E7 : t;
                    p.Box(x, y, Z, Z, t);
                    if (pass != 0 && t == Tone.E0 && Z > 3 && v < 3) p.Box(x, y, Z, 1, Tone.E1);
                }
            }
        }
        if (q > 44 && q < 100)
        {
            for (var i = 0; i < 12; i++)
            {
                var m = (q - 44) * (0.6 + 0.5 * Bits(i, 3));
                var a = Bits(i, 1) * 6.28;
                var x = cx + Math.Cos(a) * m * 0.8;
                var y = cy + Math.Sin(a) * m * 0.5 + m * m * 0.012;
                p.Box(x, y, i % 3 != 0 ? 2 : 3, i % 3 != 0 ? 2 : 3, cold && i % 2 != 0 ? Tone.E4 : i % 2 != 0 ? Tone.E0 : Tone.E2);
            }
        }
        if (q > 112 && q < 140)
        {
            for (var i = 0; i < 6; i++)
            {
                var g = i * 1.05 + 0.4;
                var d = 12 + (q - 112) * 0.8;
                Glint(p, cx + d * Math.Cos(g) * 1.2, cy + d * Math.Sin(g), q % 6 < 3 ? 2 : 1, Tone.E8, Tone.S);
            }
        }
        ReadOnlySpan<(int, double, double)> list2 = [(w - 72, 0.86, 1), (w - 92, 0.8, 0.6), (w - 5, 0.12, 0.8)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, y, s) = list2[i];
            var Y = y * h + 2 * Math.Sin(n / 9.0 + i * 2);
            var on = Mod(n + i * 40, 110) < 70;
            for (var v = 0; v < GAMEHEART.Length; v++)
            {
                var row = GAMEHEART[v];
                for (var u = 0; u < 11; u++)
                {
                    if (row[u] != '.' && (s > 0.9 || (u % 2 == 0 && v % 2 == 0)))
                        p.Put(x + (s > 0.9 ? u : u / 2.0), Y + (s > 0.9 ? v : v / 2.0) - 5, on ? row[u] switch { 'o' => Tone.E7, 'r' => Tone.E0, 'l' => Tone.E1, 'd' => Tone.E2, _ => Tone.None } : row[u] switch { 'o' => Tone.E7, 'r' => Tone.E4, 'l' => Tone.E9, 'd' => Tone.D4, _ => Tone.None });
                }
            }
        }
    }

    // Candy Comets: pearly stars, hearts and beads that fall through slanted light.
    internal static void Candycomets(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var s = x + y * 0.62;
            var a = Math.Sin(s / 15 + n / 38.0) + 0.6 * Math.Sin(s / 6.3 - n / 27.0) + 0.35 * Math.Sin(s / 2.7 + n / 19.0);
            var q = (a + 0.6) / 2.6 * Clamp((x + 20) / 80.0) + 0.1;
            return Ramp(Clamp(q), [Tone.None, Tone.E6, Tone.E3, Tone.E2], x, y, 0.9);
        });
        Twinkle(p, n, w, h, 26, [Tone.S, Tone.E1, Tone.E2], 71);
        void P(double x, double y, int r, Tone so) => Form(p, x, y, r, 0, (u, v, X, Y) =>
        {
            var d = Dist(u, v) / r;
            return d > 1 ? Tone.None : Dist(u + r * 0.35, v + r * 0.4) < r * 0.24 || (d > 0.72 && d < 0.88 && u + v > r * 0.7) ? Tone.S : d > 1 - 1.1 / r ? Tone.E1 : Ramp(0.5 - (u * 0.5 - v * 0.5) / r * 0.5, [Tone.E4, Tone.E1, Tone.E2], X, Y, 1);
        }, so);
        foreach (var (i, o, r, v, k) in (ReadOnlySpan<(int, double, int, double, string)>)[(0, 0, 9, 1.1, "s"), (1, 0.3, 7, 1.35, "h"), (2, 0.62, 11, 0.95, "p"), (3, 0.8, 6, 1.6, "s"), (4, 0.15, 5, 1.7, "p"), (5, 0.48, 8, 1.2, "h"), (6, 0.92, 3, 1.9, "p"), (7, 0.55, 3, 2, "p"), (8, 0.7, 5, 1.5, "h"), (9, 0.36, 7, 1.15, "s"), (10, 0.86, 9, 1, "h")])
        {
            var span = h + 60;
            var q = Mod(n * v * 0.9 + o * span * 1.7, span);
            var x0 = i % 9 == 6 ? 60 : ((ReadOnlySpan<int>)[w + 26, w + 12, w + 4, w - 16, w - 34, w + 36, 0, w + 12, w - 50, w + 30, w + 18])[i];
            var y = q - 30;
            var x = x0 - q * 0.42;
            var so = Softly(p, x, y, r);
            if (so == Tone.None)
            {
                for (var t = 0; t < 22; t++)
                {
                    for (var u = -r * 0.6; u <= r * 0.6; u++)
                    {
                        if (Grain(Round(x + u + t * 0.42), Round(y - t)) > t / 24.0 + Math.Abs(u) / r * 0.5) p.Put(x + u + t * 0.42, y - t - r * 0.2, t > 12 ? Tone.E3 : k == "s" ? Tone.E4 : Tone.E1);
                    }
                }
            }
            if (k == "p") P(x, y, r, so);
            else if (k == "s") StarAt(p, x, y, r + 1, 0.3 * Math.Sin(q / 9), [Tone.S, Tone.E5, Tone.E4, Tone.L4, Tone.S], so);
            else HeartAt(p, x, y, r, 0.3 * Math.Sin(q / 9 + i), [Tone.S, Tone.E2, Tone.E1, Tone.L1, Tone.S], so);
        }
    }

    // Starry Sea: a clear blue sea that rolls in over glowing stone and draws back.
    internal static void Quartz(PopCanvas p, int n, int w, int h)
    {
        var foot = w - 35 + 8 * Math.Sin(n / 37.0);
        double Edge(double y) => foot - 11 * Math.Sin(y / 15 + n / 23.0) - 5 * Math.Sin(y / 7 - n / 17.0) + (1 - Math.Abs(y / h - 0.5) * 2) * 6;
        for (var y = 0; y < h; y++)
        {
            var E = Edge(y);
            for (var x = 0; x < w; x++)
            {
                var d = x - E;
                // The sand lies in the dark. Only the shallow water in front of the foam is lit: blue, then turquoise.
                if (d < 0)
                {
                    if (d > -26) p.Put(x, y, Ramp(Square(1 + d / 26), [Tone.None, Tone.E6, Tone.E7, Tone.E8, Tone.E9], x, y, 1));
                    continue;
                }
                if (d < 3)
                {
                    p.Put(x, y, Tone.E0);
                    continue;
                }
                var X = x + n * 0.12 + 4 * Math.Sin(y / 9.0 + n / 31.0);
                var v = Noise(X / 5.5, y / 5.0) * 0.65 + Noise(X / 2.6 + 50, y / 2.6) * 0.35;
                var k = d / 46;
                var m = v + 0.36 - k * 0.55;
                p.Put(x, y, d < 5 && v > 0.35 ? Tone.E0 : m > 0.72 ? Tone.E0 : m > 0.55 ? Tone.E1 : m > 0.38 ? Tone.E2 : m > 0.2 ? Tone.E3 : Tone.E7);
            }
        }
        ReadOnlySpan<(int, double, double)> list = [(26, 0.18, 6), (9, 0.36, 4), (20, 0.55, 7.5), (5, 0.76, 6), (30, 0.86, 4.5), (14, 0.02, 4)];
        for (var i = 0; i < list.Length; i++)
        {
            var (o, y, r) = list[i];
            var Y = y * h + 2 * Math.Sin(n / 15.0 + i);
            var x = Math.Max(Edge(Y) + 8, w - o + 3 * Math.Sin(n / 21.0 + i * 2));
            StarAt(p, x, Y, r, n / 60.0 * (i % 2 != 0 ? 1 : -1) + i, [Tone.E4, Tone.E5, Tone.L5, Tone.S, Tone.S]);
            if (Mod(n + i * 15, 70) < 10) Glint(p, x - 1, Y - 1, 4, Tone.S, Tone.S);
        }
        for (var i = 0; i < 26; i++)
        {
            var q = Mod(n * (0.5 + 0.5 * Bits(i, 3)) + i * 12, 70);
            var y = Bits(i, 2) * h;
            var x = Edge(y) - q * 0.95 + 4;
            if (q > 5) p.Put(x, y + 3 * Math.Sin(q / 9 + i), q < 25 ? Tone.E0 : q < 48 ? Tone.E9 : Tone.E7);
            if (i % 9 == 0 && q > 10 && q < 34) Glint(p, x, y + 3 * Math.Sin(q / 9 + i), 2, Tone.E9, Tone.S);
        }
    }

    // Pop Flower: a flower that dances, cut out like a sticker, in a field of small ones.
    internal static void Popflower(PopCanvas p, int n, int w, int h)
    {
        void Flower(double x, double y, double r, double a, (Tone, Tone, Tone, Tone, Tone) T, Tone so) => Form(p, x, y, r * 1.12 + 1, a, (u, v, _, _) =>
        {
            var o = r > 8 ? 2 : 1.1;
            double best = 9;
            var id = 0;
            double low = 99;
            double next = 99;
            for (var k = 0; k < 6; k++)
            {
                var g2 = k / 6.0 * 2 * Math.PI;
                var d = Dist(u - Math.Cos(g2) * r * 0.6, v - Math.Sin(g2) * r * 0.6);
                if (d < low)
                {
                    next = low;
                    low = d;
                }
                else if (d < next) next = d;
                if (d < best)
                {
                    best = d;
                    id = k;
                }
            }
            if (r < 3) best = Math.Min(9, Dist(u, v));
            var R = r * 0.4;
            var c = Dist(u, v);
            var m = r * (r > 8 ? 0.33 : 0.27);
            if (c < m) return r > 8 && u * Math.Cos(a) - v * Math.Sin(a) + u * Math.Sin(a) + v * Math.Cos(a) < -m * 0.95 ? Tone.S : T.Item4;
            if (c < m + o * 0.8) return T.Item1;
            if (best > R) return best < R + (r > 8 ? 0.6 : 0) || c < r * 0.5 ? T.Item1 : Tone.None;
            if (best > R - o * 0.75) return T.Item1;
            if (next - low < o * 0.7) return T.Item1;
            var g = id / 6.0 * 2 * Math.PI;
            var lx = u - Math.Cos(g) * r * 0.6;
            var ly = v - Math.Sin(g) * r * 0.6;
            var c1 = Math.Cos(a);
            var s1 = Math.Sin(a);
            var l = -(lx * c1 - ly * s1) - (lx * s1 + ly * c1);
            return l > R * 0.35 ? T.Item3 : l < -R * 0.75 ? T.Item5 : T.Item2;
        }, so);
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h - 0.2 + 0.05 * Math.Sin(x / 13.0 + n / 30.0);
            return q > 0 ? Ramp(q * 0.9, [Tone.None, Tone.None, Tone.E7, Tone.E8], x, y, 1) : Tone.None;
        });
        double Hill(int x) => h - 9 - 4 * Math.Sin(x / 21.0 + 1) - 5 * Clamp((x - 80) / 60.0);
        for (var x = 0; x < w; x++)
        {
            p.Col(x, Hill(x) - 1, Tone.E2);
            p.Col(x, Hill(x), Tone.E4);
            p.Col(x, Hill(x) + 4, Tone.D4);
        }
        var beat = Math.Sin(n / 4.0);
        (Tone, Tone, Tone, Tone, Tone) S = (Tone.E2, Tone.E0, Tone.E1, Tone.E3, Tone.E5);
        (Tone, Tone, Tone, Tone, Tone) B = (Tone.E2, Tone.E6, Tone.S, Tone.E3, Tone.E7);
        ReadOnlySpan<(int, int, double, int)> list = [(8, 4, 5, 1), (24, 7, 4, 0), (40, 4, 5, 1), (56, 6, 4, 0), (70, 3, 5.5, 1), (w - 54, 5, 5, 0), (w - 8, 9, 6.5, 1), (w - 44, 2, 4, 1)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, r, k) = list[i];
            var l = Math.Sin(n / 4.0 + i) * 1.4;
            var Y = Hill(x) - y;
            p.Line(x, Hill(x) + 5, x + l, Y, Tone.E2);
            p.Line(x + 1, Hill(x) + 5, x + 1 + l, Y, Tone.E9);
            Flower(x + l, Y, r, l * 0.14, k != 0 ? B : S, Tone.None);
        }
        for (var i = 0; i < 11; i++)
        {
            var q = Mod(n + i * 9, 46);
            var c = Floor((n + i * 9) / 46.0);
            var x = Bits(i, c) * w;
            var y = Bits(i + 5, c) * h * 0.72;
            var r = (i % 3 != 0 ? 2.6 : 4.6) * Math.Sin(Math.PI * Clamp(q / 30));
            var so = Softly(p, x, y, 4);
            if (q < 30 && r > 0.8)
            {
                Form(p, x, y, r + 3, 0, (u, v, _, _) =>
                {
                    var k = Math.Sqrt(Math.Abs(u)) + Math.Sqrt(Math.Abs(v));
                    var m = Math.Sqrt(r + 0.8);
                    return k < m ? Tone.E3 : k < m + 0.62 ? Tone.E2 : Tone.None;
                }, so);
            }
        }
        var X = w - 27;
        var foot = h + 2;
        var lean = 0.34 * beat;
        var up = Math.Min(h * 0.44, 38) - Math.Abs(beat) * 2;
        var fx = X + Math.Sin(lean) * 17;
        var fy = foot - up - 2 + (1 - Math.Cos(lean)) * 20;
        var R = h < 60 ? 15 : 17;
        (double, double)[] st = [(X, foot), (X - lean * 9, foot - up * 0.45), (fx, fy + 4)];
        Curve(p, st, Tone.E2, _ => 6);
        Curve(p, st, Tone.E4, _ => 3, Tone.E9);
        ReadOnlySpan<(int, double)> list2 = [(1, 0.6), (-1, 2.5)];
        for (var i = 0; i < list2.Length; i++)
        {
            var m = list2[i].Item1;
            var y = foot - up * 0.26;
            Form(p, X + m * 8, y - 3, 11, -m * (0.45 + 0.22 * Math.Sin(n / 4.0 + i * 3)), (u, v, _, _) =>
            {
                var W = 4.4 * (1 - Square(u / 9));
                return Math.Abs(v) > W || Math.Abs(u) > 9 ? Tone.None : W - Math.Abs(v) < 1.5 ? Tone.E2 : v < 0 ? Tone.E9 : Tone.E4;
            });
        }
        Flower(fx, fy, R, lean * 1.1, S, Tone.None);
        {
            var c = Math.Cos(lean);
            var s = Math.Sin(lean);
            void D(double u, double v, Tone t) => p.Put(fx + u * c - v * s, fy + u * s + v * c, t);
            var wink = Mod(n, 50) > 46;
            foreach (var u in (ReadOnlySpan<int>)[-2, 2])
            {
                if (!wink) D(u, -1.6, Tone.E2);
                D(u, -0.6, Tone.E2);
            }
            D(-1.4, 2, Tone.E2);
            D(-0.5, 2.8, Tone.E2);
            D(0.5, 2.8, Tone.E2);
            D(1.4, 2, Tone.E2);
        }
    }

    // Ribbonette: a satin bow with open loops that breathe, pixel hearts and frosty stars around it.
    internal static void Bigbow(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) => (Mod(x + y + (n >> 3), 16) < 8) ? Tone.E7 : Tone.None);
        var cx = w - 30;
        var cy = h * 0.42;
        var K = h < 60 ? 0.78 : 0.94;
        Halo(p, cx, cy + 2, 42, [Tone.E5, Tone.E5], 0.8);
        var a = 0.03 * Math.Sin(n / 13.0);
        var beat = 1 + 0.025 * Math.Sin(n / 7.0);
        Tone[] T = [Tone.E2, Tone.E8, Tone.E0, Tone.E0, Tone.E1, Tone.L1];
        Tone S(double v, int x, int y) => Ramp(Clamp(v), T, x, y, 0.5);
        var (D, C) = Math.SinCos(0.3);
        // Plump like a cushion: two round loops, a small knot and two short tails. Soft folds, and white dots.
        Form(p, cx, cy, 36 * K, a, (u, v, x, y) =>
        {
            u /= K;
            v /= K;
            var U = Math.Abs(u);
            if (v < -20 || v > 27) return Tone.None;
            var knot = U > 7.6 || Math.Abs(v) > 7.4 ? 1 : Math.Pow(U / 7.6, 2.6) + Math.Pow(Math.Abs(v) / 7.4, 2.6);
            if (knot < 1) return knot > 0.8 && u + v > 0 ? Tone.E2 : S(0.74 - u * 0.03 - v * 0.055 - knot * 0.12, x, y);
            // A loop, along its own line that points up a little.
            var s = (U - 3) * C - v * D;
            var t = (v * C + (U - 3) * D) / beat;
            var L = s is < 0 or > 26.6 ? 0 : s < 10 ? 5 + 6.2 * Smooth(s / 10) : s < 14 ? 11.2 + 1.2 * Math.Sin((s - 10) / 4 * Math.PI / 2) : 12.4 * Math.Sqrt(1 - Square((s - 14) / 12.6));
            if (Math.Abs(t) < L)
            {
                var V = t / 12.4;
                var q = (s - 14) / 12.6;
                var rim = q > 0 ? q * q + V * V : Square(t / L);
                if (rim > (q > 0 ? 0.84 : 0.82)) return t > 0 || q > 0.75 ? Tone.E2 : Tone.E8;
                var l = 0.7 - V * 0.36 - Math.Max(0, q) * 0.2 - rim * 0.12 - Clamp(0.3 - s * 0.045);
                // Two folds that start at the knot and fade.
                foreach (var (c, k) in (ReadOnlySpan<(double, double)>)[(-0.34, 11), (0.3, 14)])
                {
                    var f = 1 - s / k;
                    if (f > 0 && Math.Abs(t - c * L) < 0.5 + f * 0.8) l -= 0.16 + 0.2 * f;
                }
                // A shine on the upper curve.
                if (Dist((s - 14) / 4.2, (t + 7.6) / 1.1) < 1) return Tone.E5;
                foreach (var (b, c) in (ReadOnlySpan<(double, double)>)[(10.5, -1.5), (17, -1), (22.6, -4), (15, 5.6), (21.4, 4.4)])
                {
                    if (Dist(s - b, t - c) < 1.45) return Tone.E5;
                }
                return S(l, x, y);
            }
            // A tail: short and wide, it swings a little and ends in a soft notch.
            var z = (v - 3) / 23;
            if (z > 0)
            {
                var m = u < 0 ? -1 : 1;
                var c = 4.4 + 9.5 * Math.Pow(z, 0.8) + (0.3 + 1.3 * z) * Math.Sin(n / 9.0 - z * 2.2) * m * 0.7;
                var W = 3.4 + 4.2 * Math.Sqrt(z);
                var g = (U - c) / W;
                if (Math.Abs(g) < 1 && z < 0.98 - 0.2 * Math.Pow(1 - Math.Abs(g), 0.8) - (Math.Abs(g) > 0.8 ? (Math.Abs(g) - 0.8) * 0.45 : 0))
                {
                    if (g > 1 - 1.2 / W || z > 0.9 - 0.2 * Math.Pow(1 - Math.Abs(g), 0.8)) return Tone.E2;
                    if (Dist(U - c - 0.6, (z - 0.46) * 23) < 1.45) return Tone.E5;
                    return S(0.66 - g * 0.2 - Clamp(0.42 - z * 1.3) + 0.1 * Math.Sin(z * 6 + 0.5), x, y);
                }
            }
            return Tone.None;
        });
        var hx = cx - 4;
        var hy = Round(cy) - 3;
        ReadOnlySpan<string> list = [".rrr.rrr.", "rllrrrrrr", "rlrrrrrrd", "rrrrrrrrd", ".rrrrrrd.", "..rrrrd..", "...rrd...", "....d...."];
        for (var v = 0; v < list.Length; v++)
        {
            var row = list[v];
            for (var u = 0; u < 9; u++)
            {
                if (row[u] != '.') p.Put(hx + u, hy + v, row[u] switch { 'r' => Tone.E4, 'l' => Tone.E1, 'd' => Tone.D4, _ => Tone.None });
            }
        }
        var g = Mod(n, 72);
        if (g < 12) Glint(p, hx + 2, hy + 2, g < 3 || g > 8 ? 1 : 2, Tone.E1, Tone.E5);
        ReadOnlySpan<(int, double, int, int)> list2 = [(w - 62, 0.13, 1, 0), (w - 8, 0.11, 1, 22), (w - 68, 0.8, 1, 44), (w - 55, 0.92, 1, 60), (w - 90, 0.86, 1, 12), (16, 0.88, 1, 34)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, y, _, o) = list2[i];
            var q = Mod(n + o, 84);
            var g2 = q < 4 ? 0 : q < 8 ? 1 : q < 60 ? 2 : q < 64 ? 1 : 0;
            var Y = y * h + 1.5 * Math.Sin(n / 8.0 + i);
            var so = Softly(p, x, Y, 6);
            if (g2 == 0) continue;
            if (g2 == 1)
            {
                p.Art("small", x - 1, Y - 1, Tone.E4);
                continue;
            }
            for (var v = 0; v < GAMEHEART.Length; v++)
            {
                var row = GAMEHEART[v];
                for (var u = 0; u < 11; u++)
                {
                    if (row[u] != '.') p.Put(x - 5 + u, Y - 5 + v, row[u] switch { 'o' => Tone.E2, 'r' => Tone.E0, 'l' => Tone.E5, 'd' => Tone.E8, _ => Tone.None }, so);
                }
            }
        }
        ReadOnlySpan<(int, double, int)> list3 = [(w - 76, 0.5, 10), (w - 27, 0.93, 40), (w - 38, 0.05, 66), (w - 3, 0.67, 90), (40, 0.8, 54), (6, 0.66, 5)];
        for (var at = 0; at < list3.Length; at++)
        {
            var (x, y, o) = list3[at];
            var q = Mod(n + o, 104);
            var r = q > 40 ? 0 : Round(5 * Math.Sin(Math.PI * q / 40));
            y *= h;
            if (r > 0)
            {
                for (var k = 1; k <= r; k++)
                {
                    if (k % 2 != 0 || r < 3)
                        foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(k, 0), (-k, 0), (0, k), (0, -k)]) p.Put(x + u, y + v, Tone.E6);
                }
                if (r > 2)
                    foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(2, 2), (-2, 2), (2, -2), (-2, -2)]) p.Put(x + u, y + v, Tone.L6);
                p.Put(x, y, Tone.E6);
            }
        }
    }

    // Grumpy: the angry mark from comics, with speed lines and steam.
    internal static void Grumpy(PopCanvas p, int n, int w, int h)
    {
        var cx = w - 25;
        var cy = h * 0.5;
        var q = Mod(n, 16);
        var beat = q < 3 ? 1.12 : q < 5 ? 1.05 : 1;
        var jump = n >> 2;
        Pixels(p, w, h, (x, y) =>
        {
            var X = x - cx;
            var Y = y - cy;
            var d = Dist(X, Y * 1.15);
            var a = Floor((Math.Atan2(Y, X) + Math.PI) * 17);
            var b = Bits(a, jump);
            var f = Mod((Math.Atan2(Y, X) + Math.PI) * 17, 1);
            if (d > 33 + b * 26 && b > 0.35 && Math.Abs(f - 0.5) < (d - 30) / 160) return b > 0.75 ? Tone.E4 : Tone.E3;
            var dot = x % 4 == (y % 4 < 2 ? 0 : 2) && y % 2 == 0;
            return dot && d < 46 ? Tone.E3 : Tone.None;
        });
        Halo(p, cx, cy, 30, [Tone.E5, Tone.E5, Tone.E5]);
        for (var i = 0; i < 6; i++)
        {
            var k = Mod(n + i * 11, 40);
            var m = i % 2 != 0 ? 1 : -1;
            var x = cx + m * (20 + k * 0.4) + (m < 0 ? -2 : 0);
            var y = cy - 12 - k * 0.55;
            var r = 2 + k * 0.13;
            if (k < 32)
            {
                p.Disc(x, y, r + 1, Tone.E2);
                p.Disc(x, y, r, Tone.S);
                p.Disc(x + 1, y + 1, r - 1.4, Tone.E3);
            }
        }
        var R = (h < 60 ? 17 : 21) * beat;
        var a = 0.3 + 0.06 * Math.Sin(n / 2.0);
        Form(p, cx, cy, R * 1.5, a, (u, v, _, _) =>
        {
            var U = Math.Abs(u) / R;
            var V = Math.Abs(v) / R;
            var d = Math.Pow(Math.Pow(Math.Abs(1 - U), 3) + Math.Pow(Math.Abs(1 - V), 3), 1 / 3.0);
            var t = Math.Abs(d - 0.73);
            var k = Math.Max(U, V);
            if (k > 1.06 || t > 0.215) return Tone.None;
            if (k > 0.97 || t > 0.13) return Tone.E2;
            var s = (U + V) * 0 + (u < 0 ? 1 : -1) * (d - 0.73) + (v < 0 ? 1 : -1) * (d - 0.73);
            return s < -0.1 ? Tone.E6 : s > 0.12 ? Tone.E1 : Tone.E0;
        });
        var bx = w - 62;
        var by = h * 0.8 + 1.2 * Math.Sin(n / 5.0);
        var s = q < 3 ? 1.08 : 1;
        Form(p, bx, by, 17, -0.12, (u, v, _, _) =>
        {
            u /= s;
            v /= s;
            var e = Square(u / 12) + Square(v / 10.5);
            var tail = u > 6 && u < 16 && v < -2 && v > -12 && Math.Abs(v + 3 + (u - 6) * 0.62) < (16 - u) * 0.34;
            var T = u > 6 && u < 14.4 && Math.Abs(v + 3 + (u - 6) * 0.62) < (14.4 - u) * 0.34 - 0.8;
            if (e > 1 && !tail) return Tone.None;
            if (e > 0.76 && !T) return Tone.E2;
            if (Math.Abs(u + v * 0.12) < 2.1 - (v + 6) * 0.07 && v > -6.5 && v < 2.4) return Tone.E2;
            if (Dist(u + 0.6, v - 5.4) < 1.7) return Tone.E2;
            return e > 0.5 && u + v > 5 ? Tone.E3 : Tone.S;
        });
    }

    // Loading: a ring that never quite gets there, and a bar that tries.
    internal static void Loading(PopCanvas p, int n, int w, int h)
    {
        var cx = w - 26;
        var cy = h * 0.45;
        var K = h < 60 ? 0.8 : 0.96;
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.92 - Dist((x - cx) / 66.0, (y - cy) / 50);
            return x % 8 == 4 && y % 8 == 4 ? Tone.E5 : q > 0 ? Ramp(q * 0.75, [Tone.None, Tone.E6, Tone.E5], x, y, 1) : Tone.None;
        });
        for (var i = 0; i < 20; i++)
        {
            var a = Bits(i, 1) * 6.28 + n / (30 + 20 * Bits(i, 3));
            var d = 28 + Bits(i, 2) * 16;
            p.Put(cx + d * Math.Cos(a), cy + d * 0.8 * Math.Sin(a), i % 3 != 0 ? Tone.E4 : Tone.E2);
        }
        Tone[] T = [Tone.E0, Tone.E0, Tone.E1, Tone.E1, Tone.E2, Tone.E2, Tone.E3, Tone.E3, Tone.E3, Tone.E4, Tone.E4, Tone.E4];
        var at = n / 1.5;
        ReadOnlySpan<(int, int)> list = [(2, 3), (0, 0)];
        for (var ps = 0; ps < list.Length; ps++)
        {
            var (o, O) = list[ps];
            for (var i = 0; i < 12; i++)
            {
                var g = i / 12.0 * 2 * Math.PI;
                var k = Floor(Mod(at - i, 12));
                var r0 = 12 * K;
                var r1 = (22 + (k == 0 ? 2 : k == 1 ? 1 : 0)) * K;
                var W = 2.7 * K;
                var m = (r0 + r1) / 2;
                var half = (r1 - r0) / 2 - W + 0.6;
                Form(p, cx + Math.Sin(g) * m + o, cy - Math.Cos(g) * m + O, half + W + 1, g - Math.PI / 2, (u, v, _, _) =>
                {
                    var d = Dist(Math.Max(0, Math.Abs(u) - half), v);
                    if (d > W) return Tone.None;
                    if (ps == 0) return Tone.E7;
                    var c = Math.Cos(g - Math.PI / 2);
                    var s = Math.Sin(g - Math.PI / 2);
                    var l = (u * c - v * s) + (u * s + v * c);
                    return d > W - 1.1 && k > 3 ? (l > 0 ? Tone.E7 : NextE(T[k], 4)) : T[k];
                });
            }
        }
        var q = Mod(n, 200);
        var full = q < 60 ? q * 0.6 : q < 110 ? 36 + (q - 60) * 0.12 : q < 150 ? 42 + (q - 110) * 1.4 : 98.5;
        var bw = 84;
        var bx = w - bw - 8;
        var by = h - 10;
        p.Box(bx - 2, by - 2, bw + 4, 8, Tone.E4);
        p.Box(bx - 1, by - 1, bw + 2, 6, Tone.E7);
        for (var i = 0; i < 14; i++)
        {
            if (i / 14.0 * 100 < full)
            {
                p.Box(bx + 1 + i * 6, by, 5, 4, i == 13 ? (n % 8 < 4 ? Tone.E1 : Tone.E3) : Tone.E3);
                p.Box(bx + 1 + i * 6, by, 5, 1, Tone.E2);
                if (Math.Abs(Mod(n * 0.9, 40) - i) < 1.2) p.Box(bx + 1 + i * 6, by, 5, 4, Tone.E1);
            }
        }
    }
}
