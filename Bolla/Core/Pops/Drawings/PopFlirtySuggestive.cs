using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopFlirtySuggestive
{
    // Flirty & Suggestive. It flirts through things and mood: no bodies.
    // A satin bow without a hard edge, r is half its width. tones: deep fold, shade, colour, light, shine.
    private static void Satin(PopCanvas p, int x, double y, double r, double a, (Tone, Tone, Tone, Tone, Tone) q, Tone soft = Tone.None, double flap = 0)
    {
        var (deep, dark, mid, lite, shine) = q;
        double Loop(double U, double v)
        {
            var q = (U - 0.08) / 0.92;
            return q <= 0 || q >= 1 ? 9 : (v + 0.05 + q * (0.06 + flap)) / (0.14 + 0.42 * Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.06 + q * 0.8)), 0.8));
        }
        Form(p, x, y, r * 1.12, a, (u, v, X, Y) =>
        {
            u /= r;
            v /= r;
            var U = Math.Abs(u);
            var k = Dist(u / 0.22, v / 0.26);
            if (k < 1) return u + v < -0.1 ? shine : u + v < 0.12 ? lite : dark;
            if (k < 1.32 && r > 6) return deep;
            var l = Loop(U, v);
            if (Math.Abs(l) < 1)
            {
                var q2 = (U - 0.08) / 0.92;
                if (r > 6 && q2 < 0.5 && Math.Abs(v + 0.02 - q2 * 0.1) < 0.045) return deep;
                if (r > 6 && q2 < 0.42 && Math.Abs(v + 0.16 + q2 * 0.12) < 0.04) return dark;
                return r > 7 && l < -0.52 && l > -0.8 && q2 > 0.36 && q2 < 0.68 ? shine : Ramp(0.58 - l * 0.42 - (q2 > 0.82 ? 0.22 : 0) - u * 0.12, [deep, dark, mid, lite], X, Y, 0.8);
            }
            var q = (v - 0.05) / 0.8;
            var c = 0.14 + q * 0.42;
            var f = (U - c) / (0.1 + q * 0.14);
            if (q > 0 && q < 1 - (Math.Abs(U - c) < 0.12 ? 0.18 - Math.Abs(U - c) : 0) && Math.Abs(f) < 1) return q < 0.25 ? deep : f * Math.Sign(u) < -0.3 ? lite : f * Math.Sign(u) > 0.45 ? dark : mid;
            return Tone.None;
        }, soft);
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

    private static string[] EYES(int key) => key switch { 3 => WholeHeart([1], [2, 3, 3, 2, 1, 0]), 4 => WholeHeart([1], [3, 4, 4, 4, 3, 2, 1, 0]), 5 => WholeHeart([2, 1], [4, 5, 5, 5, 5, 4, 3, 2, 1, 0]), 6 => WholeHeart([2, 1], [5, 6, 6, 6, 6, 5, 5, 4, 3, 2, 1, 0]), _ => [] };

    // A metal heart, worked out once: a round rim, a groove, and a domed plate in it. Both halves have the same outline. Letters a to e from light to dark.
    private static string[] MetalHeart(int[] from, int[] half)
    {
        var W = Most(half);
        var H = half.Length;
        bool Inside(int u, int v) => v >= 0 && v < H && Math.Abs(u) <= half[v] && Math.Abs(u) >= Or(Get(from, v), 0);
        var rim = W > 9 ? 2.3 : 1.5;
        return Map<int, string>(half, (_, v) => string.Concat(Make<string>(W * 2 + 1, i =>
        {
            var u = i - W;
            if (!Inside(u, v)) return ".";
            double d = 9;
            double nx = 0;
            double ny = 0;
            for (var b = -4; b <= 4; b++)
            {
                for (var a = -4; a <= 4; a++)
                {
                    if (!Inside(u + a, v + b))
                    {
                        var e = Dist(a, b);
                        if (e < d - 0.01)
                        {
                            d = e;
                            nx = a / e;
                            ny = b / e;
                        }
                        else if (e < d + 0.01)
                        {
                            nx += a / e;
                            ny += b / e;
                        }
                    }
                }
            }
            var k = Or(Dist(nx, ny), 1);
            var l = -(nx * 0.6 + ny * 0.8) / k;
            if (d < rim) return l > 0.45 ? "a" : l > -0.3 ? "b" : l > -0.8 ? "c" : "d";
            if (d < rim + 1) return l > 0.2 ? "d" : l > -0.5 ? "c" : "b";
            var q = 0.66 - (double)u / W * 0.42 - ((double)v / H - 0.42) * 0.7;
            return q > 0.86 ? "a" : q > 0.6 ? "b" : q > 0.36 ? "c" : "d";
        })));
    }

    private static string[] CHARMS(int key) => key switch { 11 => MetalHeart([4, 2, 1], [8, 9, 10, 11, 11, 11, 11, 11, 10, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 0]), 8 => MetalHeart([3, 1], [6, 7, 8, 8, 8, 8, 8, 7, 6, 5, 4, 3, 2, 1, 0]), 7 => MetalHeart([2, 1], [5, 6, 7, 7, 7, 7, 6, 5, 4, 3, 2, 1, 0]), 6 => MetalHeart([2, 1], [5, 6, 6, 6, 6, 5, 4, 3, 2, 1, 0]), _ => [] };

    // A cute paw: four round beans over a plump pad like a heart. l light, m colour, d shade, s shine.
    private static readonly string[] PAW_L =
    [
        "....mm...mm....",
        "...lmmm.lmmm...",
        "...lmmm.lmmm...",
        ".m.mmmd.mmmd.m.",
        "lmm.md...md.lmm",
        "lmmm.......lmmm",
        "mmmd..mmm..mmmd",
        ".md.lmmmmmm.md.",
        "...lsmmmmmmm...",
        "..lsmmmmmmmmm..",
        "..lmmmmmmmmmd..",
        "..mmmmm.mmmmd..",
        "...mmd...mdd...",
    ];

    private static readonly string[] PAW_S =
    [
        "...mm.mm...",
        "..lmm.lmm..",
        "..mmd.mmd..",
        "lm.......lm",
        "mmm.lmm.mmm",
        ".d.lsmmm.d.",
        "..lmmmmmm..",
        "..mmmmmmd..",
        "...md.dd...",
    ];

    // E-girl: a stream desk. A headset with cat ears, and light that runs through the keys. A pressed key sends a heart up.
    internal static void Streamdesk(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var top = h - (low ? 16 : 22);
        var cx = w - 25;
        var R = low ? 12 : 15.5;
        var cy = top - (low ? 9 : 12);
        var glow = 0.5 + 0.5 * Math.Sin(n / 9.0);
        Pixels(p, w, h, (x, y) =>
        {
            if (y >= top) return Tone.None;
            var q = (double)y / top * 1.05 - 0.34 + 0.09 * Math.Sin(x / 21.0 - n / 34.0);
            var k = 1 - Dist((x - cx) / (R * 2.5), (y - cy) / (R * 2.1));
            var v = Math.Max(q, k * (0.9 + 0.2 * glow));
            return v > 0 ? Ramp(v * 0.95, [Tone.None, Tone.F6, Tone.E5, Tone.E5, Tone.L6], x, y, 1) : Tone.None;
        });
        // Hearts of light on the wall, and the lives.
        ReadOnlySpan<(int, double, int)> list = [(w - 66, 0.16, 9), (8, 0.6, 7), (w - 50, 0.5, 6), (44, 0.02, 7)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, r) = list[i];
            HeartAt(p, x, y * h + Math.Sin(n / 16.0 + i), r, 0.12 * Math.Sin(n / 19.0 + i), [Tone.None, Tone.E9, Tone.E9, Tone.E1, Tone.E1], Softly(p, x, y * h, r));
        }
        // The keyboard: rows that get larger towards you, dark plate, light under the caps.
        p.Box(0, top - 1, w, 1, Tone.E1);
        p.Box(0, top, w, h - top, Tone.E7);
        p.Box(0, top, w, 1, Tone.E6);
        Tone Light(int x, int r)
        {
            var v = Mod(x / 64.0 - r * 0.14 - n / 48.0, 1) * 4;
            var i = Floor(v);
            Tone[] T = [Tone.E3, Tone.E2, Tone.E8, Tone.E6];
            return T[(v - i > 0.7 && Mod(x + r, 2) < 1 ? i + 1 : i) % 4];
        }
        var vx = w * 0.42;
        var Y = top + 2;
        var list2 = (((int, double)[])[(6, 9), (7, 11.4), (8, 14)])[0..(low ? 2 : 3)];
        for (var r = 0; r < list2.Length; r++)
        {
            var (kh, kw) = list2[r];
            var m = Ceil(w / kw / 2) + 3;
            var skip = 0;
            for (var i = -m; i <= m; i++)
            {
                if (skip != 0)
                {
                    skip--;
                    continue;
                }
                var wide = r == 2 && i == -1 ? 2 : 0;
                int X(int j) => Round(vx + (j + ((ReadOnlySpan<double>)[0, 0.3, 0.12])[r]) * kw);
                var x = X(i);
                var kW = X(i + 1 + wide) - x - 2;
                var c = i * 13 + r * 7 + 200;
                var q = Mod(n + Bits(c, 4) * 120, 120);
                var down = q < 5 && Bits(c, 8) > 0.35 ? 1 : 0;
                var side = r > 1 ? 2 : 1;
                var tp = kh - 2 - side;
                skip = wide;
                if (x > w || x + kW < 0) continue;
                var kind = Bits(c, 6);
                (Tone, Tone, Tone) C = kind > 0.8 ? (Tone.E2, Tone.E3, Tone.E9) : kind > 0.62 ? (Tone.E5, Tone.E6, Tone.E1) : (Tone.E1, Tone.E5, Tone.E0);
                for (var u = -1; u <= kW; u++)
                {
                    p.Put(x + u, Y + kh - 2, Light(x + u, r));
                    if ((u < 0 || u == kW) && r != 0) p.Put(x + u, Y + kh - 3, Light(x + u, r));
                }
                p.Box(x, Y + down, kW, tp, down != 0 ? Light(x, r) : C.Item1);
                p.Box(x, Y + down, kW - 1, 1, C.Item3);
                if (r != 0) p.Box(x, Y + down, 1, tp - 1, C.Item3);
                p.Box(x, Y + tp + down, kW, side - down, C.Item2);
                if (r > 1 && wide == 0 && kind < 0.62 && Bits(c, 5) > 0.45)
                {
                    var X0 = x + Floor(kW / 2.0) - 1;
                    var y0 = Y + 1 + down;
                    p.Put(X0, y0, Tone.E3);
                    p.Put(X0 + 2, y0, Tone.E3);
                    p.Box(X0, y0 + 1, 3, 1, Tone.E3);
                    p.Put(X0 + 1, y0 + 2, Tone.E3);
                }
            }
            Y += kh;
        }
        // The headset stands on the back edge.
        var bob = low ? 0 : 0.8 * Math.Sin(n / 14.0);
        var hy = cy + bob;
        void Ear(double t, int big)
        {
            var c = Math.Cos(t);
            var s = Math.Sin(t);
            Form(p, cx + s * R, hy - c * R, big + 3, 0, (u, v, _, _) =>
            {
                var a = u * s - v * c + 1;
                var b = u * c + v * s;
                var H = big * 1.15;
                var q = a / H;
                if (a < 0 || q > 1 || Math.Abs(b) > big * 0.62 * Math.Pow(1 - q, 0.8) + 0.4) return Tone.None;
                if (a > 1.5 && Math.Abs(b) < big * 0.42 * (1 - q) - 0.4) return a < 3.5 + glow * 3 ? Tone.E8 : Tone.E0;
                return b < -big * 0.12 ? Tone.E2 : Tone.E3;
            });
        }
        Ear(-0.66 + 0.03 * Math.Sin(n / 7.0), low ? 8 : 11);
        Ear(0.66 - 0.03 * Math.Sin(n / 7.0), low ? 8 : 11);
        Form(p, cx, hy, R + 2, 0, (u, v, X, Y) =>
        {
            var d = Dist(u, v);
            if (v > R * 0.35 || d > R + 1.2 || d < R - 3.2) return Tone.None;
            var l = 0.55 - u / R * 0.32 - v / R * 0.1 + (d - R + 1) * 0.12;
            return d < R - 2.2 ? Tone.E4 : Ramp(l, [Tone.E4, Tone.E3, Tone.E2, Tone.E1], X, Y, 0.8);
        });
        foreach (var m in (ReadOnlySpan<int>)[-1, 1])
        {
            var x = cx + m * (R - 0.5);
            var y = hy + R * 0.5;
            var a = R * 0.4;
            var b = R * 0.58;
            Form(p, x - m * a * 0.62, y, b, 0, (u, v, _, _) => Square(u / a / 0.9) + Square(v / b / 0.94) < 1 ? (u * m < -a * 0.4 ? Tone.E7 : Tone.E6) : Tone.None);
            Form(p, x, y, b + 1, 0, (u, v, X, Y) =>
            {
                var d = Square(u / a) + Square(v / b);
                if (d > 1) return Tone.None;
                var e = Dist(u / a, v / b);
                return e > 0.42 && e < 0.68 ? (Mod(Math.Atan2(v, u) / 6.28 + n / 40.0, 1) < 0.55 ? Tone.E8 : Tone.E0) : Ramp(0.6 - u / a * 0.25 - v / b * 0.3, [Tone.E4, Tone.E3, Tone.E2, Tone.E1], X, Y, 0.8);
            });
        }
        Curve(p, [(cx - R, hy + R * 0.95), (cx - R + 3, hy + R * 1.18), (cx - R + 9, hy + R * 1.12)], Tone.E7, _ => 1);
        p.Box(cx - R + 9, hy + R * 1.05, 3, 2, Tone.E4);
        // Hearts and sparks out of the keys.
        ReadOnlySpan<(int, int, double)> list3 = [(20, 0, 4), (w - 70, 26, 5), (48, 50, 3.4), (w - 48, 74, 4.4), (w - 88, 92, 3.6), (w - 6, 60, 4)];
        for (var i = 0; i < list3.Length; i++)
        {
            var (x, o, r) = list3[i];
            var q = Mod(n + o, 108);
            if (q > 60) continue;
            var y = top - q * 0.72 + 2;
            var X = x + 4 * Math.Sin(q / 8 + i);
            var so = Softly(p, X, y, r + 1);
            var g = q < 5 ? 0.4 + q * 0.12 : q > 52 ? (60 - q) / 8 : 1;
            HeartAt(p, X, y, r * g, 0.25 * Math.Sin(q / 7), [Tone.None, Tone.E3, i % 2 != 0 ? Tone.E2 : Tone.E3, i % 2 != 0 ? Tone.E1 : Tone.E2, Tone.E0], so);
        }
        Twinkle(p, n, w, h * 0.7, 16, [Tone.E0, Tone.E0, Tone.E1], 23);
        if (!low)
        {
            for (var i = 0; i < 4; i++)
            {
                var lost = Floor(Mod(n / 26.0, 6));
                var on = i < 4 - (lost > 3 ? 6 - lost : lost);
                HeartAt(p, w - 92 + i * 9 + 46, 5, 3.6, 0, on ? [Tone.None, Tone.E3, Tone.E3, Tone.E2, Tone.E0] : [Tone.None, Tone.E9, Tone.E9, Tone.E9, Tone.E9]);
            }
        }
    }

    // E-boy: a wet window at night. Silver chains hang in front of it, with a lock and a cracked heart.
    internal static void Chainrain(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.22 + ((double)y / h) * 0.75 - Math.Abs(x - w * 0.72) / 150 + 0.05 * Math.Sin(x / 12.0 + n / 31.0);
            return q > 0.2 ? Ramp(q * 0.8, [Tone.None, Tone.E5, Tone.E4, Tone.E4], x, y, 1) : Tone.None;
        });
        // Roofs and lit windows, out of focus.
        for (var i = 0; i < 17; i++)
        {
            var x = i * 9 - 3;
            var t = h * (0.16 + 0.26 * Bits(i, 3));
            var W = 6 + Bits(i, 5) * 7;
            p.Box(x, h - t, W, t, i % 2 != 0 ? Tone.E5 : Tone.None);
            for (var k = 0; k < 5; k++)
            {
                if (Bits(i, k + 20) > 0.55 && Math.Sin(n / 40.0 + i * 3 + k * 5) > -0.6) p.Box(x + 1 + (k % 2) * 4, h - t + 3 + k * 4, 2, 2, k % 3 != 0 ? Tone.E3 : Tone.E7);
            }
        }
        Bokeh(p, n, w, h, 6, (Tone.E4, Tone.E4), 96, 20);
        // Rain far away, then drops that run down the glass.
        for (var i = 0; i < 26; i++)
        {
            var v = 2.4 + Bits(i, 1) * 1.6;
            var q2 = Mod(n * v + Bits(i, 2) * 200, h + 12);
            var x = Bits(i, 3) * (w + 20) - q2 * 0.12;
            p.Line(x, q2 - 5, x - 0.6, q2, i % 4 != 0 ? Tone.E4 : Tone.E3);
        }
        for (var i = 0; i < 46; i++)
        {
            var x = Bits(i, 11) * w;
            var y = Bits(i, 12) * h;
            p.Put(x, y, Tone.E2);
            if (i % 3 == 0) p.Put(x, y + 1, Tone.E1);
            if (i % 3 == 1) p.Put(x + 1, y, Tone.E3);
        }
        ReadOnlySpan<(int, int, double)> list = [(12, 0, 0.5), (31, 60, 0.36), (w - 88, 30, 0.45), (w - 71, 84, 0.6), (w - 47, 12, 0.4), (w - 16, 50, 0.55), (w - 4, 100, 0.42), (62, 100, 0.5)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, o, v) = list[i];
            var span = h + 40;
            var q3 = Mod(n * v + o, span);
            var y = q3 - 4;
            double X(double Y) => x + 1.6 * Math.Sin(Y / 7 + i);
            for (var k = 3; k < 30; k++)
            {
                if (Mod(Round(y) - k, 5) < (k < 12 ? 4 : 2)) p.Put(X(y - k), y - k, k < 10 ? Tone.E3 : Tone.E4);
            }
            var a = X(y);
            p.Box(a - 1, y - 1, 3, 3, Tone.E2);
            p.Box(a, y - 3, 1, 2, Tone.E3);
            p.Put(a - 1, y - 1, Tone.E0);
            p.Box(a - 1, y + 2, 3, 1, Tone.E1);
        }
        // One chain. Links in turn from the front and from the side, a light runs down it.
        (double, double, double) Chain(int x0, double L, double s, double o, (Tone, Tone, Tone, Tone) T)
        {
            var sw = 0.1 * Math.Sin(n / 13.0 + o);
            (double, double) At(double v) => (x0 + Math.Sin(sw) * v * (0.6 + v / L * 0.5), v);
            var step = 5 * s;
            var sh = Mod(n * 1.4 + o * 30, L + 90);
            var i = 0;
            for (double v = -2; v < L; v += step, i++)
            {
                var (x, y) = At(v + step / 2);
                var lit = Math.Abs(v - sh) < 7;
                if (i % 2 != 0)
                {
                    p.Box(x - (s > 1 ? 1 : 0), y - step * 0.62, s > 1 ? 2 : 1, step * 1.24, T.Item2);
                    p.Box(x - (s > 1 ? 1 : 0), y - step * 0.62, 1, step * 1.24, lit ? T.Item4 : T.Item3);
                }
                else
                {
                    var a = 2.1 * s;
                    var b = 3.4 * s;
                    Form(p, x, y, b + 1, sw, (u, V, _, _) =>
                    {
                        var e = Math.Pow(Math.Abs(u) / a, 2.6) + Math.Pow(Math.Abs(V) / b, 2.6);
                        var d = Square(Math.Abs(u) / (a - 1.25)) + Square(Math.Abs(V) / (b - 1.25));
                        return e > 1 || (d < 1 && a > 1.6) ? Tone.None : u + V * 0.7 < -a * 0.5 ? (lit ? T.Item4 : T.Item3) : u + V * 0.7 > a * 0.7 ? T.Item1 : T.Item2;
                    });
                }
            }
            var (ax, ay) = At(L);
            return (ax, ay, sw);
        }
        (Tone, Tone, Tone, Tone) dim = (Tone.None, Tone.E5, Tone.E4, Tone.E3);
        (Tone, Tone, Tone, Tone) mid = (Tone.E4, Tone.E3, Tone.E2, Tone.E1);
        (Tone, Tone, Tone, Tone) near = (Tone.E3, Tone.E2, Tone.E1, Tone.E0);
        var K = h / 73.0;
        foreach (var (x, l, o) in (ReadOnlySpan<(int, double, int)>)[(w - 86, 1.2, 0), (w - 48, 1.2, 4), (18, 1.2, 3)]) Chain(x, l * h, 1, o, dim);
        Chain(w - 3, 1.2 * h, 1, 5, mid);
        // A flash of lightning and a small star next to the heart.
        {
            var (x, y, a) = Chain(w - 15, 21 * K, 1.1, 1.2, near);
            var k = 1.05 * Math.Max(0.8, K);
            var c = Math.Cos(a * 1.5);
            var S = Math.Sin(a * 1.5);
            (double, double)[] P((int, int)[] L, int dx, int dy) => Map<(int, int), (double, double)>(L, (q4, _) =>
            {
                var (u, v) = q4;
                return (x + dx + (u * c - v * S) * k, y + dy + (v * c + u * S) * k);
            });
            (int, int)[] Z = [(-1, 0), (6, 0), (2, 8), (7, 8), (-4, 22), (-1, 12), (-6, 12)];
            Halo(p, x, y + 10 * k, 17 * k, [Tone.E4, Tone.E4]);
            Poly(p, P(Z, 1, 1), Tone.E4);
            Poly(p, P(Z, 0, 0), Tone.E2);
            Poly(p, P([(-1, 0), (3, 0), (-1, 8), (2, 9), (-3, 18), (0, 11), (-5, 11)], 0, 0), Tone.E1);
            var (e, f) = P([(-1, 1)], 0, 0)[0];
            var (E, F) = P([(-5, 10)], 0, 0)[0];
            p.Line(e, f, E, F, Tone.E0);
            p.Box(x - 1, y - 2, 3, 3, Tone.E1);
        }
        {
            var (x, y, a) = Chain(w - 62, 2 * K, 0.8, 3.3, mid);
            StarAt(p, x, y + 6 * K, 5 * K, a * 2, [Tone.None, Tone.E3, Tone.E2, Tone.E1, Tone.E0], Softly(p, x, y + 6, 3));
        }
        // The heart: a clean metal charm on the chain. It hangs straight and swings, now and then a light runs over it.
        var (hx, hy, _) = Chain(w - 40, 8 * K, 1.2, 2.4, near);
        var cx = Round(hx);
        var cy = Round(hy);
        Func<char, Tone> metal = c2 => c2 switch { 'a' => Tone.E0, 'b' => Tone.E1, 'c' => Tone.E2, 'd' => Tone.E3, 'e' => Tone.E4, _ => Tone.None };
        var H = CHARMS(h < 60 ? 8 : 11);
        var q = Mod(n, 120) * 1.5 - 14;
        Halo(p, cx, cy + H.Length * 0.55, H.Length, [Tone.E4, Tone.E4]);
        void Shiny(string[] rows, int x, int y, double m)
        {
            for (var v = 0; v < rows.Length; v++)
            {
                var row = rows[v];
                for (var u = 0; u < row.Length; u++)
                {
                    if (row[u] != '.') p.Put(x + u, y + v, m >= 0 && Math.Abs(u + v * 0.6 - m) < 1.6 && row[u] < 'e' ? (row[u] < 'c' ? Tone.E0 : Tone.E1) : metal(row[u]));
                }
            }
        }
        Shiny(H, cx - (H[0].Length >> 1), cy + 1, q);
        Paint(p, [".aab.", "a...c", "a...c", "b...c", ".bcc."], cx - 2, cy - 1, metal);
        // A chain that hangs across, with a lock in the shape of a heart.
        var lx = w * 0.42;
        double G(double x) => h * 0.8 - (h * 0.2) * Math.Pow(Math.Abs(x - lx) / (x > lx ? w - lx : lx), 1.7) + 0.8 * Math.Sin(n / 12.0 + x / 22);
        for (var i = 0; i < 25; i++)
        {
            var x = i * 6 - 2;
            var y = G(x);
            var a = Math.Atan2(G(x + 2) - G(x - 2), 4);
            var lit = Math.Abs(x - Mod(n * 1.5, w + 120)) < 9;
            Form(p, x, y, 6, a, (u, v, _, _) =>
            {
                if (i % 2 != 0) return Math.Abs(v) < 1.1 && Math.Abs(u) < 4 ? (v < -0.2 ? (lit ? Tone.E0 : Tone.E1) : Tone.E3) : Tone.None;
                var e = Math.Pow(Math.Abs(u) / 5, 2.6) + Math.Pow(Math.Abs(v) / 3.6, 2.6);
                var d = Square(u / 3.4) + Square(v / 1.9);
                return e > 1 ? Tone.None : d < 1 ? (Math.Abs(v) < 1.1 && Math.Abs(u) > 1.6 ? Tone.E2 : Tone.E6) : v < -1.2 ? (lit ? Tone.E0 : Tone.E1) : v > 1.4 ? Tone.E3 : Tone.E2;
            });
        }
        {
            var X = Round(lx + 1.6 * Math.Sin(n / 11.0));
            var y = Round(G(lx));
            var L = CHARMS(h < 60 ? 6 : 7);
            var W = L[0].Length >> 1;
            Paint(p, h < 60 ? ["..aabb..", ".a....c.", "aa....cc", "ab....cc"] : ["...aabb...", ".aa....bc.", ".a......c.", "aa......cc", "ab......cc"], X - (h < 60 ? 4 : 5), y - 2, metal);
            Shiny(L, X - W, y + 2, q - 60);
            p.Box(X - 1, y + (h < 60 ? 5 : 6), 3, 2, Tone.E6);
            p.Box(X, y + (h < 60 ? 7 : 8), 1, 3, Tone.E6);
        }
    }

    // Femboy: striped stockings, a pleated skirt and ribbons on a washing line in the wind.
    internal static void Washline(PopCanvas p, int n, int w, int h)
    {
        var K = Math.Min(1, h / 68.0);
        var wind = Math.Sin(n / 15.0) * 0.6 + Math.Sin(n / 6.3) * 0.25;
        Pixels(p, w, h, (x, y) =>
        {
            var s = y + 3 * Math.Sin(x / 27.0 + n / 38.0);
            var i = Mod(Floor(s / 7), 4);
            var k = 1 - Dist((x - w + 8) / 70.0, (y + 4) / 46.0);
            var d = ((double)y / h - 0.52) * 1.6 + 0.12 * Math.Sin(x / 19.0 + n / 45.0);
            return k > 0.12 ? Ramp(k, [Tone.None, Tone.E7, Tone.E0, Tone.E0], x, y, 1) : d > 0.1 ? Ramp(d, [Tone.None, Tone.F1, Tone.E1, Tone.E1], x, y, 1) : i == 1 ? ((x + y) % 2 != 0 || Mod(s, 7) > 2 && Mod(s, 7) < 5 ? Tone.F1 : Tone.None) : i == 3 ? (Mod(s, 7) > 1 && Mod(s, 7) < 6 || (x + y) % 2 != 0 ? Tone.E7 : Tone.None) : Tone.None;
        });
        double B(int i) => 1.6 * Math.Sin(n / 26.0 + i * 1.7);
        void P((int, int, int)[] L, Tone[] T, int k) => Puffs(p, Map<(int, int, int), (double, double, double)>(L, (q, i) =>
        {
            var (x, y, r) = q;
            return (x + B(i + k), h - y * K + B(i + 2) * 0.3, r);
        }), T, 0.4, -0.85);
        P([(-4, 9, 9), (44, 5, 9), (84, 3, 8), (100, 11, 9), (116, 16, 11), (134, 20, 12)], [Tone.E6, Tone.F6, Tone.E7, Tone.E0], 0);
        for (var i = 0; i < 10; i++)
        {
            var q = Mod(n * (0.8 + Bits(i, 2) * 0.5) + i * 23, w + 20);
            var y = Bits(i, 1) * h * 0.9 + 6 * Math.Sin(q / 14 + i);
            if (Math.Sin(q / 4 + i) > 0) p.Box(q - 10, y, 2, 1, Tone.E4);
            else p.Box(q - 10, y, 1, 2, i % 3 != 0 ? Tone.E5 : Tone.E4);
        }
        // The far line, only small and pale.
        double F(int x) => h * 0.1 + 13 * Math.Sin(Math.PI * Clamp(x / 104.0)) * K + 0.5 * Math.Sin(n / 11.0 + x / 20.0);
        for (var x = 0; x < w; x++) p.Put(x, F(x), Tone.E6);
        for (var i = 0; i < 9; i++)
        {
            var x = 6 + i * 11;
            var y = F(x);
            for (var v = 0; v < 6; v++) p.Box(x - 3 + v / 2.0 + wind * v * 0.2, y + v + 1, 6 - v, 1, i % 2 != 0 ? Tone.F2 : Tone.E4);
        }
        double Y(double x) => (x < 78 ? 45 + 4 * Math.Sin(Math.PI * x / 90) : 45 + 4 * Math.Sin(Math.PI * 78 / 90) - 38 * Math.Pow((x - 78) / 60, 1.25)) * K + 0.7 * Math.Sin(n / 9.0 + x / 18);
        void Peg(double x, int d = 0)
        {
            var y = Y(x);
            p.Box(x - 1, y - 2, 2, 5, Tone.E3);
            p.Box(x - 1, y - 2, 1, 5, Tone.E2);
        }
        // A stocking: cuff, stripes, heel and toe. dir: where the toe points.
        void Sock(double x, double L, double W, int dir, int c, double o)
        {
            var y = Y(x);
            var lean = (Y(x + 3) - Y(x - 3)) / 6;
            var s = (wind + 0.35 * Math.Sin(n / 7.0 + o)) * 0.2;
            var foot = W * 1.35;
            Form(p, x, y + L / 2, L * 0.5 + 12, 0, (u0, v0, _, _) =>
            {
                var v = v0 + L / 2 - 1 - lean * u0 * Math.Max(0, 0.5 - v0 / L);
                if (v < 0) return Tone.None;
                var u = (u0 - s * v * (0.5 + v / L * 0.7) - (v > L * 0.5 ? 0.6 * Math.Sin(v / 3 - n / 5.0 + o) : 0)) * dir;
                var half = W / 2 * (1 - 0.16 * Math.Sin(Math.PI * Clamp(v / L * 0.9)));
                var inside = v < L && Math.Abs(u) < half;
                var t = v;
                if (!inside && v > L - W && v < L + 1)
                {
                    var f = (u + half) / (foot + half);
                    var bot = L + 0.6 - 1.6 * Math.Max(0, f - 0.7) * 3;
                    var tp = L - W * 0.86 + f * W * 0.18;
                    if (f >= 0 && f < 1 && v > tp + (f > 0.86 ? 1.5 : 0) && v < bot)
                    {
                        inside = true;
                        if (u > half * 0.8 || v > L - W * 0.45) return f > 0.72 ? (c != 0 ? Tone.E5 : Tone.E3) : (v - tp) < 2 ? (c != 0 ? Tone.L4 : Tone.L2) : c != 0 ? Tone.E4 : Tone.E2;
                    }
                }
                if (!inside) return Tone.None;
                var l = u * dir < -half * 0.45 ? 1 : u * dir > half * 0.35 ? -1 : 0;
                Tone[][] C = c != 0 ? [[Tone.F5, Tone.E0, Tone.E0], [Tone.E5, Tone.E4, Tone.E4]] : [[Tone.E6, Tone.E0, Tone.E0], [Tone.E3, Tone.E2, Tone.E2]];
                if (v < 3) return l < 0 ? C[1][0] : c != 0 ? Tone.E5 : Tone.E3;
                if (v < 4) return C[0][0];
                var stripe = Mod(Floor((t - 4) / 3), 2);
                return v < L - W && l > 0 && stripe == 1 ? (c != 0 ? Tone.L4 : Tone.L2) : C[(int)stripe][l < 0 ? 0 : 1];
            });
            Peg(x - W * 0.28);
            Peg(x + W * 0.28 + 1);
        }
        for (var x = 0; x < w; x++) p.Put(x, Y(x), Tone.E8);
        Sock(11, 22 * K, 8, 1, 0, 0);
        Sock(26, 21 * K, 8, 1, 0, 0.7);
        Sock(w - 31, 27 * K, 8.4, 1, 1, 2.1);
        Sock(w - 13, 27 * K, 8.4, 1, 1, 2.8);
        // The skirt: pleats that open and close with the wind.
        {
            var x = 61;
            var y = Y(x) + 1;
            var H = 19.5 * K;
            var W0 = 10;
            var W1 = 18;
            var st = 0.04;
            Form(p, x, y + H * 0.55, H * 0.55 + 14, 0, (u, v0, X, Yy) =>
            {
                var v = v0 + H * 0.55 + st * u * 0.94;
                var tall = H + u * 0.02;
                var q = v / tall;
                var sway = wind * 3.5 * q * q;
                u -= sway;
                var half = W0 + (W1 - W0) * Math.Pow(Math.Max(0, q), 0.85) * (1 + 0.05 * Math.Sin(n / 9.0));
                if (v < -3 || Math.Abs(u) > half) return Tone.None;
                if (v < 0) return v < -1.6 ? Tone.E1 : Tone.E3;
                var f = u / half * 3.5 + 0.35 * Math.Sin(n / 10.0 + q * 2) * q;
                var i = Floor(f);
                var g = f - i;
                var hem = tall - 1.4 + 2.2 * g + 1.1 * Math.Sin(n / 7.0 + i * 1.3);
                if (v > hem) return Tone.None;
                var low = hem - v;
                if (g > 0.84) return low > 1.6 + g ? Tone.E3 : Tone.None;
                if (low > 2 && low < 4.6) return g > 0.55 ? Tone.E6 : Tone.E0;
                if (low > 6 && low < 7.6) return g > 0.55 ? Tone.E5 : Tone.E4;
                return g < 0.14 + q * 0.06 ? Tone.L2 : Ramp(0.98 - g * 0.9 - (1 - q) * 0.12, [Tone.E3, Tone.E2, Tone.E2, Tone.L2], X, Yy, 0.8);
            });
            Peg(x - 7);
            Peg(x + 7);
        }
        // A ribbon between them, and one in the corner.
        {
            var x = w - 49;
            var y = Y(x);
            Satin(p, x, y + 6, 10, 0.08 * wind, (Tone.E5, Tone.E5, Tone.E4, Tone.E7, Tone.E0), Tone.None, 0.05 * Math.Sin(n / 6.0));
            Peg(x);
        }
        P([(4, -4, 8), (22, -6, 8), (48, -3, 8), (68, -7, 9), (92, -3, 9), (108, 1, 9), (124, 4, 10), (138, 7, 11)], [Tone.E6, Tone.E1, Tone.E7, Tone.E0, Tone.E0], 5);
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(w - 52, 0.12, 0), (w - 4, 0.6, 34), (46, 0.92, 66)])
        {
            var q = Mod(n + o, 96);
            var r = q < 18 ? Round(3.4 * Math.Sin(q / 18 * Math.PI)) : 0;
            if (r != 0) Glint(p, x, y * h, r, Tone.E0, Tone.E0);
        }
    }

    // Baddie: hot pink satin with black leopard spots, in slow folds. Nothing else.
    internal static void Leopardsilk(PopCanvas p, int n, int w, int h)
    {
        var M = 14;
        var W = w + M * 2;
        var H = h + M * 2;
        var T = Still<int>(p, "leopard", W, H, (x, y) =>
        {
            var wx = x + 4 * Noise(x / 10.0, y / 10.0);
            var wy = y + 4 * Noise(x / 9.0 + 9, y / 9.0);
            var sx = 28;
            var sy = 21;
            double best = 99;
            var id = 0;
            double ang = 0;
            for (var j = Floor(wy / sy) - 1; j <= wy / sy + 1; j++)
            {
                for (var i = Floor(wx / sx) - 1; i <= wx / sx + 1; i++)
                {
                    var cx = (i + 0.5 + ((j & 1) != 0 ? 0.5 : 0) + (Bits(i, j + 40) - 0.5) * 0.36) * sx;
                    var cy = (j + 0.5 + (Bits(i + 40, j) - 0.5) * 0.4) * sy;
                    var s = 0.86 + Bits(i, j) * 0.36;
                    var d = Dist((wx - cx) * (0.82 + 0.3 * Bits(i + 9, j)), wy - cy) / s;
                    if (d < best)
                    {
                        best = d;
                        id = i * 7 + j * 13;
                        ang = Math.Atan2(wy - cy, wx - cx);
                    }
                }
            }
            var ring = best + 0.6 * Math.Sin(ang * 3 + id);
            var thick = 1.9 + 0.9 * Math.Sin(ang * 2 + id * 0.7);
            var gap = Math.Cos(ang - id * 1.1);
            var two = id % 3 != 0 ? -1 : Math.Cos(ang - id * 1.1 - 2.6);
            if (Math.Abs(ring - 5.4) < thick && gap < 0.8 && two < 0.93) return 1;
            if (ring < 5.4 && best < 6.5) return 2;
            return Bits(Floor(wx / 6), Floor(wy / 6) + 70) > 0.93 && best > 11 && Dist(Mod(wx, 6) - 3, Mod(wy, 6) - 3) < 1.9 ? 1 : 0;
        });
        Tone[] P0 = [Tone.E3, Tone.E2, Tone.None, Tone.None, Tone.E1, Tone.E0];
        Tone[] P1 = [Tone.X, Tone.X, Tone.X, Tone.X, Tone.X, Tone.E5];
        Tone[] P2 = [Tone.D3, Tone.E3, Tone.E2, Tone.E2, Tone.None, Tone.E1];
        for (var y = 0; y < h; y++)
        {
            var a = 5 * Math.Sin(y / 17.0 + n / 41.0);
            var b = y / 25.0;
            for (var x = 0; x < w; x++)
            {
                var f = (x + a) / 15.5 + b + n / 27.0;
                var s = Math.Sin(f) + 0.45 * Math.Sin(f * 0.47 + y / 31.0 - n / 50.0 + 2);
                var dx = 3.4 * Math.Cos(f);
                var t = T[Round(y + dx * 0.45 + M) * W + Round(x + dx + M)];
                var l = 0.47 + 0.27 * s + (s > 1.22 ? 0.12 : 0);
                var i = Math.Max(0, Math.Min(5, Floor(l * 6 + (Grain(x, y) - 0.5) * 0.55)));
                var k = Get(((Tone[])(t == 1 ? P1 : t == 2 ? P2 : P0)), i);
                if (k != Tone.None) p.Put(x, y, k);
            }
        }
    }

    // Lovesick: a whirlpool of green and pink love potion. Hearts ride around it and sink in.
    internal static void Lovewhirl(PopCanvas p, int n, int w, int h)
    {
        var cx = w * 0.6;
        var cy = h * 0.78;
        var far = h * 0.5;
        var k = 0.36;
        // Above: vapour that turns with it. Below: the whirl, seen from the side.
        Pixels(p, w, h, (x, y) =>
        {
            if (y < far + 1.2 * Math.Sin(x / 13.0 + n / 12.0))
            {
                var X2 = (x - cx) / 1.25;
                var Y2 = y - cy;
                var r2 = Dist(X2, Y2);
                var v = Mod(Math.Atan2(Y2, X2) / 6.283 * 2 + Math.Log(r2 + 4) * 2.1 - n / 90.0, 1);
                var q = Math.Sin(v * 6.283);
                return q > 0.45 ? (q > 0.45 + Grain(x, y) * 0.3 ? Tone.E6 : Tone.None) : q < -0.55 ? (q < -0.55 - Grain(x, y) * 0.35 ? Tone.F7 : Tone.None) : Tone.None;
            }
            var X = x - cx;
            var Y0 = (y - cy) / k;
            var r0 = Dist(X, Y0);
            var Y = Y0 - 26 / (1 + r0 / 9);
            var r = Dist(X, Y);
            if (r < 5.5) return Tone.E5;
            var t = Mod(Math.Atan2(Y, X) / 6.283 * 3 + Math.Log(r) * 2.3 + n / 62.0, 1);
            var lit = 0.1 * Math.Sin(Math.Atan2(Y, X) + 2.4);
            var g = (Grain(x, y) - 0.5) * 0.1;
            var u = t + g;
            var dark = r < 11 ? 1 : 0;
            if (y < far + 5 && Grain(x, y) > (y - far + 1.5) / 6) return y < far + 2 ? Tone.E6 : Tone.E7;
            if (u < 0.1) return dark != 0 ? Tone.E3 : Tone.E0;
            if (u < 0.1 + 0.14 + lit) return dark != 0 ? Tone.E3 : Tone.E1;
            if (u < 0.44 + lit) return dark != 0 ? Tone.E4 : Tone.E2;
            if (u < 0.58) return dark != 0 ? Tone.E5 : Tone.E3;
            if (u < 0.63) return dark != 0 ? Tone.E5 : Tone.E4;
            if (u < 0.74 + lit) return dark != 0 ? Tone.E4 : Tone.E8;
            return dark != 0 ? Tone.E4 : u < 0.94 ? Tone.E7 : Tone.E6;
        });
        // Hearts on the way in: they get faster and smaller, tip over and are gone.
        var L = new List<(double, double, double, double, int)>();
        for (var i = 0; i < 7; i++)
        {
            var span = 250;
            var q = Mod(n + i * span / 7.0, span) / span;
            var r = 76 * Math.Pow(1 - q, 0.8) + 2;
            var a = i * 2.4 + 0.6 + 8 * q + 6 * q * q * q;
            var x = cx + r * Math.Cos(a);
            var y = cy + r * k * Math.Sin(a) + 26 * k / (1 + r / 9);
            if (y > far + 3) L.Add((y, x, (3.6 + 4.2 * Clamp((y - far) / (h - far)) + (i % 3) * 0.8) * (0.35 + 0.65 * Clamp(r / 44)), a, i));
        }
        foreach (var (y, x, r, a, i) in Sorted<(double, double, double, double, int)>(L, (a, b) => a.Item1 - b.Item1))
        {
            var bob = 0.12 * Math.Sin(n / 6.0 + i);
            var g = 0.32 * Math.Sin(a) + bob;
            var so = Softly(p, x, y - r * 0.4, r * 0.8);
            var lift = 0.5 * Math.Sin(n / 6.0 + i);
            Form(p, x, y + r * 0.45, r * 1.6, 0, (u, v, _, _) =>
            {
                var e = Square(u / r / 1.35) + Square(v / r / 0.46);
                return e < 1 && e > 0.62 ? Tone.E0 : e <= 0.62 && v > -r * 0.1 ? Tone.E3 : Tone.None;
            }, so);
            if (r > 4) HeartAt(p, x, y - r * 0.45 + lift, r + 1, g, [Tone.None, Tone.E0, Tone.E0, Tone.E0, Tone.E0], so);
            HeartAt(p, x, y - r * 0.45 + lift, r, g, [Tone.None, Tone.E4, Tone.E9, Tone.E9, Tone.E0], so);
        }
        // Heart shaped bubbles come up out of it and burst.
        ReadOnlySpan<(int, int, double, double)> list = [(w - 14, 0, 7, 0.42), (w - 42, 50, 9.5, 0.34), (w - 28, 96, 5, 0.5), (w - 60, 20, 4.4, 0.52), (20, 70, 5, 0.45), (52, 110, 4, 0.5), (w - 6, 120, 4.5, 0.55)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x0, o, r, v) = list[i];
            var top = h * (0.1 + 0.14 * Bits(i, 3));
            var span = (h * 0.72 - top) / v + 40;
            var q = Mod(n + o, span);
            var rise = (h * 0.72 - top) / v;
            var x = x0 + 3 * Math.Sin(q / 13 + i);
            var y = h * 0.72 - q * v;
            var R = r * Math.Min(1, 0.3 + q / 24);
            var so = Softly(p, x, y, r);
            if (q < rise)
            {
                var wob = 1 + 0.05 * Math.Sin(n / 4.0 + i);
                Form(p, x, y, R * 1.25, 0.14 * Math.Sin(q / 9), (u, vv, X, Y) =>
                {
                    var U = u / R * wob;
                    var V = vv / R / wob;
                    if (!InHeart(U, V)) return Tone.None;
                    var m = 1 + 1.35 / R;
                    if (!InHeart(U * m, V * m)) return U + V < 0 ? Tone.E2 : Tone.E3;
                    if (Dist(U + 0.42, V + 0.36) < 0.18) return Tone.E0;
                    if (U + V > 0.42 && !InHeart(U * 1.35, V * 1.35)) return Tone.E0;
                    return (X + Y) % 2 != 0 ? Tone.E1 : V > 0.1 ? Tone.E1 : Tone.None;
                }, so);
            }
            else if (q < rise + 6)
            {
                for (var k2 = 0; k2 < 8; k2++)
                {
                    var a = k2 * 0.785;
                    var d = r + (q - rise) * 1.1;
                    p.Put(x + d * Math.Cos(a), h * 0.72 - rise * v + d * Math.Sin(a), k2 % 2 != 0 ? Tone.E2 : Tone.E3, so);
                }
            }
        }
        for (var i = 0; i < 12; i++)
        {
            var q = Mod(n * (0.4 + Bits(i, 3) * 0.4) + i * 11, h * 0.75);
            var x = Bits(i, 1) * w + 2 * Math.Sin(q / 7 + i);
            p.Put(x, h * 0.78 - q, i % 3 != 0 ? Tone.E2 : Tone.E0);
            if (i % 4 == 0) p.Put(x + 1, h * 0.78 - q, Tone.E2);
        }
    }

    // Heart Eyes: a crowd of smitten smileys. They sway, hop and swoon, and hearts fly up.
    internal static void Swooncrowd(PopCanvas p, int n, int w, int h)
    {
        var sx = w * 0.66;
        var sy = h * 0.42;
        var K = h < 60 ? 0.8 : 1;
        Pixels(p, w, h, (x, y) =>
        {
            var X = x - sx;
            var Y = y - sy;
            var d = Dist(X, Y);
            var v = Mod(Math.Atan2(Y, X) / Math.PI * 8 + n / 44.0, 1);
            var q = 1 - d / 46;
            if (q > 0.2 && (q > 0.3 || Grain(x, y) < (q - 0.2) * 10)) return Ramp(q - 0.12, [Tone.F0, Tone.F0, Tone.E0], x, y, 0.7);
            if (v < 0.5) return d > 18 && (v > 0.05 && v < 0.45 || (x + y) % 2 != 0) ? Tone.F0 : Tone.None;
            return (double)y / h * 1.2 - 0.62 > Grain(x, y) ? Tone.F9 : Tone.None;
        });
        ReadOnlySpan<(int, double, int, double)> list = [(10, 0.3, 4, 0.22), (w - 52, 0.8, 5, 0.26), (w - 33, 0.1, 6, 0.2), (58, 0.55, 4, 0.24)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, o, r, v) = list[i];
            Risers(n, h, [(x, o, r, v)], (X, Y, R, _, _) => HeartAt(p, X, Y, R, 0.2 * Math.Sin(n / 17.0 + i), [Tone.None, Tone.E9, Tone.E9, Tone.E9, Tone.E9], Softly(p, X, Y, R)));
        }
        // One smiley. sq: squashed when it lands. mood: smile, open mouth, or a dreamy one with closed eyes. E: size of the heart eyes, they beat.
        void Face(double x, double y, double r, double sq, int o, int mood, int E)
        {
            Tone[] T = [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E1, Tone.E1];
            var rx = r * (1 + sq);
            var ry = r * (1 - sq);
            x = Round(x);
            y = Round(y);
            Form(p, x, y, Math.Max(rx, ry) + 0.5, 0, (u, v, X, Y) =>
            {
                var e = Square(u / rx) + Square(v / ry);
                if (e > 1) return Tone.None;
                var U = u / rx;
                var V = v / ry;
                var A = Math.Abs(U);
                (double, double) m = mood == 1 ? (0.48, 0.46) : (0.4, 0.36);
                if (V > 0.2 && Square(U / m.Item1) + Square((V - 0.2) / m.Item2) < 1)
                    return mood == 1 && V < 0.2 + 2.2 / r && A < m.Item1 * 0.86 ? Tone.E8 : Square(U / m.Item1) * 1.1 + Square((V - 0.2 - m.Item2) / (m.Item2 * 0.6)) < 0.8 ? Tone.E6 : Tone.E7;
                if (Dist((A - 0.7) / 1.25, V - 0.22) < 0.16) return Dist((A - 0.7) / 1.25, V - 0.22) < 0.09 ? Tone.E6 : Tone.E9;
                if (e > 0.86 && u * 0.6 + v * 0.8 < -r * 0.68) return Tone.E0;
                return Ramp(0.62 - U * 0.24 - V * 0.4 + 0.1 * (1 - e), T, X, Y, 0.6);
            });
            if (mood != 2)
            {
                var q = Mod(n + o, 16);
                var rows = EYES(E + (q < 4 ? 1 : 0));
                var d = Round(r * 0.43);
                var up = Round(0.2 * ry);
                foreach (var m in (ReadOnlySpan<int>)[-1, 1])
                    Paint(p, rows, x + m * d - (rows[0].Length >> 1), y - up - (rows.Length >> 1), c => c switch { 'a' => Tone.E6, 'b' or 'c' => Tone.E5, 'd' => Tone.E7, 's' => Tone.E8, _ => Tone.None });
            }
            else
                foreach (var m in (ReadOnlySpan<int>)[-1, 1]) Paint(p, [".kkkk.", "kk..kk", "k....k"], x + m * 4 - (m > 0 ? 2 : 3), y - Round(0.24 * ry), c2 => c2 switch { 'k' => Tone.E4, _ => Tone.None });
        }
        (double, double) Hop(int o, int span, int high)
        {
            var q = Mod(n + o, span);
            var t = q / 15;
            return q < 15 ? (high * 4 * t * (1 - t), -0.05 * Math.Sin(Math.PI * t)) : q < 20 ? (0, 0.08 * Math.Sin((q - 15) / 5 * Math.PI)) : q > span - 4 ? (0, 0.06) : (0, 0.018 * Math.Sin(n / 5.0 + o));
        }
        ReadOnlySpan<(int, int, double, double)> list2 = [(104, 0, 7, 0.7), (82, 40, 4.5, 1), (131, 66, 5.5, 0.8), (40, 88, 4.2, 0.9)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (x, o, r, v) = list2[i];
            var q = Mod(n + o, 128);
            var Y = h * 0.66 - q * v;
            if (Y < -10) continue;
            var X = x + 5 * Math.Sin(q / 9 + i);
            var so = Softly(p, X, Y, r);
            var R = r * Math.Min(1, 0.3 + q / 10);
            HeartAt(p, X, Y, R, 0.3 * Math.Sin(q / 8 + i), [Tone.None, Tone.E7, Tone.E5, Tone.E6, Tone.E8], so);
        }
        // Only three, with room around each: a dreamy one, a happy one, and a big one that is head over heels.
        ReadOnlySpan<(int, double, int, int, int, int)> list3 = [(23, 9.5, 2, 20, 3, 0), (61, 11.5, 0, 84, 3, 0), (w - 30, 18.5, 1, 52, 5, 1)];
        for (var i = 0; i < list3.Length; i++)
        {
            var (x, r, m, o, E, big) = list3[i];
            var (u, s) = Hop(o, big != 0 ? 150 : 128, big != 0 ? 4 : 7);
            var R = r * K;
            var Y = h - 3 - R * (1 - s) - u;
            Oval(p, x, h - 2, R * (0.86 - u * 0.03), 1.8, Tone.F2);
            Oval(p, x, h - 2, R * (0.62 - u * 0.03), 1.1, Tone.E2);
            Face(x + 0.8 * Math.Sin(n / 13.0 + i * 1.4), Y, R, s, i * 5, m, K < 1 && big != 0 ? 4 : E);
        }
    }

    // Kiss Marks: a mirror with lamps. A lipstick draws a heart on the glass, then a kiss lands in it.
    internal static void Kissmirror(PopCanvas p, int n, int w, int h)
    {
        Pixels(p, w, h, (x, y) =>
        {
            var s = Mod(x + y * 0.9 + 6 * Math.Sin(n / 60.0), 74);
            var q = 0.75 - Dist((x - w * 0.5) / 80, (y - h * 0.4) / 44);
            var band = (s > 8 && s < 26) || (s > 31 && s < 35);
            return band ? ((s > 10 && s < 24) || s > 31 || (x + y) % 2 != 0 ? Tone.E1 : Tone.None) : q < 0.02 ? (Grain(x, y) < Clamp(-q * 1.5) ? Tone.E2 : Tone.None) : Tone.None;
        });
        // The gilt frame with its lamps, one flickers.
        var K = h < 60 ? 0.78 : 1;
        var fr = Round(8 * K);
        ReadOnlySpan<double> list = [0.08, 0.36, 0.64, 0.92];
        for (var i = 0; i < list.Length; i++)
        {
            var y0 = list[i];
            if (!(i == 1 && Mod(n, 160) > 150 && n % 3 != 0)) Halo(p, w - fr, y0 * h, (20 + 1.5 * Math.Sin(n / 10.0 + i * 2)) * K, [Tone.E1, Tone.E0, Tone.E0]);
        }
        for (var y = 0; y < h; y++)
        {
            var X = w - fr;
            p.Put(X - 2, y, Tone.E2);
            p.Put(X - 1, y, Tone.E8);
            for (var x = X; x < w; x++)
            {
                var q2 = (double)(x - X) / fr;
                p.Put(x, y, q2 < 0.14 ? Tone.E0 : Ramp(0.86 - q2 * 0.6 + 0.1 * Math.Sin(y / 9.0 - n / 26.0), [Tone.E8, Tone.E7, Tone.E7, Tone.E6], x, y, 0.8));
            }
        }
        ReadOnlySpan<double> list2 = [0.08, 0.36, 0.64, 0.92];
        for (var i = 0; i < list2.Length; i++)
        {
            var y0 = list2[i];
            var on = !(i == 1 && Mod(n, 160) > 150 && n % 3 != 0);
            var x = w - fr / 2.0 - 1;
            var Y = y0 * h;
            var r = 5.6 * K;
            if (on) Halo(p, x, Y, 11 * K, [Tone.E6, Tone.E0]);
            p.Disc(x + 0.6, Y + 1, r + 1.2, Tone.E8);
            Ball(p, x, Y, r, r, on ? [Tone.E7, Tone.E6, Tone.E6, Tone.E0, Tone.E0] : [Tone.E8, Tone.E7, Tone.E2, Tone.E1, Tone.E0], -0.35, -0.5);
            p.Put(x - 2, Y - 2, Tone.E0);
        }
        // The print of a kiss: a cupid's bow with two peaks, a gap, a fuller lower lip, and the fine creases of the skin. r: half its width. a: how it leans. show: 0 gone, 1 all there.
        int[] UT = [2, 2, 1, 0, 0, 0, 0, 1, 1, 2, 3, 4, 5, 7];
        int[] UB = [6, 6, 6, 5, 5, 5, 5, 5, 6, 6, 6, 6, 7, 7];
        int[] LB = [15, 15, 15, 15, 15, 14, 14, 13, 12, 11, 10, 9, 8, 7];
        double At13(int[] L, double t)
        {
            var i = Math.Min(12, Floor(t));
            return L[i] + (L[i + 1] - L[i]) * (t - i);
        }
        void Kiss(int x, double y, double r, double a, double show, int press, (Tone, Tone, Tone) T, int seed)
        {
            var so = Softly(p, x, y, r * 0.8);
            var R = Round(r) + press;
            var z = R / 13.0;
            var step = Math.Max(2.9, 3.1 / z);
            y = Round(y);
            for (var u = -R; u <= R; u++)
            {
                var t = Math.Abs(u) / z;
                var top = Round(At13(UT, t) * z);
                var ub = Round(At13(UB, t) * z);
                var lt = Math.Max(ub + (t < 8.5 ? 2 : 1), Round(8 * z));
                var lb = Round(At13(LB, t) * z);
                var dy = Round(u * a - 7.5 * z);
                for (var v = top; v <= lb; v++)
                {
                    if (v > ub && v < lt) continue;
                    var X = x + u;
                    var Y = y + v + dy;
                    if (Grain(X, Y) > show * 1.05) continue;
                    var up = v <= ub;
                    var q = up ? (ub - v + 0.5) / (ub - top + 1) : (v - lt + 0.5) / (lb - lt + 1);
                    var c = u / z / (0.82 + 0.18 * q);
                    var line = Math.Abs(Mod(c / step + 0.5 + (up ? 0.5 : 0), 1) - 0.5) * step * z < 0.5;
                    var span = Bits(Round(c / step) + 20, seed + (up ? 0 : 7));
                    p.Put(X, Y, (line && q > 0.28 + span * 0.35 && q < (up ? 0.74 : 0.86) ? T.Item3 : (up && q < 0.22) || (!up && (q > 0.88 || (q < 0.1 && t > 4))) ? T.Item1 : !up && q > 0.35 && q < 0.62 && t < 6 && Grain(X, Y) > 0.72 ? T.Item3 : T.Item2) | so);
                }
            }
        }
        (Tone, Tone, Tone) D = (Tone.E5, Tone.E4, Tone.E3);
        (Tone, Tone, Tone) M = (Tone.E4, Tone.E3, Tone.E2);
        (Tone, Tone, Tone) P = (Tone.E3, Tone.E2, Tone.E2);
        ReadOnlySpan<(int, double, int, double, int, (Tone, Tone, Tone))> list3 = [(18, 0.82, 13, -0.22, 0, D), (w - 78, 0.82, 11, 0.18, 44, M), (w - 51, 0.1, 9, -0.18, 88, P)];
        for (var i = 0; i < list3.Length; i++)
        {
            var (x, y, r, a, o, T) = list3[i];
            var q3 = Mod(n + o, 132);
            var show = q3 < 100 ? 1 : 1 - (q3 - 100) / 18;
            if (show > 0 && q3 < 118) Kiss(x, y * h, r * K, a, show, q3 < 2 ? 1 : 0, T, i + 1);
        }
        // The heart: one stroke of lipstick, from the notch around and back.
        var q = Mod(n, 176);
        var hx = w - 34;
        var hy = h * 0.44;
        var R = 1.12 * K * 16;
        (double, double) At(double t)
        {
            var g = t * 2 * Math.PI;
            var s = Math.Sin(g);
            return (hx + R * 0.98 * s * s * s, hy - R * (0.84 * Math.Cos(g) - 0.24 * Math.Cos(2 * g) - 0.12 * Math.Cos(3 * g) - 0.06 * Math.Cos(4 * g)) + 1);
        }
        var done = Clamp(q / 46);
        var fade = q < 150 ? 1 : 1 - (q - 150) / 20;
        if (q < 171)
        {
            for (var i = 0; i <= 150 * done; i++)
            {
                var (x, y) = At(i / 150.0);
                var W = 1.9 + 0.5 * Math.Sin(i / 9.0);
                Form(p, x, y, W, 0, (u, v, X, Y) => Dist(u, v) > W || Grain(X, Y) > fade * 1.05 ? Tone.None : Bits(X, Y) > 0.86 ? Tone.E3 : u + v > 0.9 ? Tone.E5 : Tone.E4);
            }
        }
        if (q > 58 && q < 171) Kiss(hx, hy + 2.6 * K, 10 * K, -0.08, fade, q < 60 ? 1 : 0, D, 6);
        // The lipstick itself comes in, writes, and leaves.
        if (q < 60 || q > 168)
        {
            var t = q > 168 ? 0 : done;
            var (x, y) = At(t);
            var outer = q > 168 ? (176 - q) * 6 : q > 46 ? Math.Pow(q - 46, 1.5) * 1.2 : 0;
            var a = 0.66 + 0.1 * Math.Sin(n / 3.0);
            var c = Math.Cos(a);
            var s = Math.Sin(a);
            var X = x + outer * 0.6 + 1;
            var Y = y + outer + 1;
            Form(p, X + s * 17 * K, Y + c * 17 * K, 21 * K, -a, (u, v0, _, _) =>
            {
                var v = v0 / K + 17;
                u /= K;
                var A = Math.Abs(u);
                if (v < 0) return Tone.None;
                if (v < 10) return A < 3 && v > (u + 3) * 0.75 ? (u < -1.2 ? Tone.E3 : u > 1.4 ? Tone.E5 : v < (u + 3) * 0.75 + 2 ? Tone.E3 : Tone.E4) : Tone.None;
                if (v < 15) return A < 3.9 ? (u < -2.4 ? Tone.E7 : u < -0.6 ? Tone.E6 : u < 0.6 ? Tone.E0 : u < 2.2 ? Tone.E7 : Tone.E8) : Tone.None;
                if (v < 17) return A < 4.8 ? (u < 0 ? Tone.E6 : Tone.E7) : Tone.None;
                return v < 36 && A < 5 ? (u < -3.4 ? Tone.E8 : u < -1.8 ? Tone.E5 : u < -0.8 ? Tone.E3 : u > 3.2 ? Tone.E9 : Tone.E9) : Tone.None;
            });
        }
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(w - 86, 0.66, 0), (30, 0.94, 40), (w - 50, 0.94, 74)])
        {
            var g = Mod(n + o, 90);
            var r = g < 18 ? Round(3.6 * Math.Sin(g / 18 * Math.PI)) : 0;
            if (r != 0) Glint(p, x, y * h, r, Tone.E0, Tone.E0);
        }
    }

    // Catgirl: a ribbon choker with a golden bell under the night sky. Paws of light walk up to a moon with ears.
    internal static void Bellribbon(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        // In the lowest bubbles the cat is small and right of the bow.
        var flat = h < 44;
        var mx = w - (flat ? 9 : 20);
        var my = h * (h < 60 ? 0.26 : 0.24);
        var R = flat ? 6.4 : 10.5 * K;
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 0.95 - 0.3 + 0.09 * Math.Sin(x / 17.0 + n / 33.0);
            var m = 0.95 - Dist((x - mx) / 46.0, (y - my) / 36);
            var v = Math.Max(q, m * 0.8);
            return v > 0 ? Ramp(v, [Tone.None, Tone.E8, Tone.E8, Tone.E7], x, y, 1) : Tone.None;
        });
        Twinkle(p, n, w, h * 0.75, 34, [Tone.E0, Tone.E4, Tone.E5, Tone.E7], 41);
        Halo(p, mx, my, R * 2.6, [Tone.E7, Tone.E6, Tone.E5, Tone.E4, Tone.E4, Tone.E4]);
        // The head of a black cat in front of the glow, nothing but its outline. Now and then an ear twitches.
        var twitch = Mod(n, 74) < 5 ? 0.12 * Math.Sin(Mod(n, 74) * 1.6) : 0;
        Form(p, mx, my, R * 1.7, 0.06 * Math.Sin(n / 19.0), (u, v, _, _) =>
        {
            var U = Math.Abs(u) / R;
            var V = v / R;
            if (Math.Pow(U / 1.22, 2) + Math.Pow(Math.Abs(V - 0.16) / 0.92, 2.1) < 1) return Tone.K;
            // An ear: from its tip down to the side of the head and to the forehead.
            var q = (V + 1.34) / 1.24;
            var tip = 0.84 + (u > 0 ? twitch * (1 - q) : 0);
            return q is > 0 and < 1 && U > tip - 0.9 * q - 0.04 && U < tip + 0.24 * q + 0.04 ? Tone.K : Tone.None;
        });
        // Paws: one after the other on a way up to the cat, left and right in turn. They light up and fade.
        var small = h < 60;
        ReadOnlySpan<(int, double, int)> list = [(10, 0.745, 1), (26, 0.57, -1), (43, 0.725, 1), (60, 0.55, -1), (76, 0.58, 1), (92, 0.37, -1), (98, 0.12, 1)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, side) = list[i];
            var q = Mod(n - i * 10, 116);
            if (q > 80) continue;
            string[] rows = small || i > 4 ? PAW_S : PAW_L;
            var X2 = Round(x / 138.0 * w);
            var Y2 = Round(y * h);
            var W = rows[0].Length;
            var H = rows.Length;
            var soft = Softly(p, X2, Y2, 6);
            Func<char, Tone> T = q < 3 ? (c3 => c3 switch { 'l' or 's' => Tone.E0, 'm' or 'd' => Tone.E4, _ => Tone.None }) : q < 46 ? (c4 => c4 switch { 'l' => Tone.L4, 's' => Tone.E0, 'm' => Tone.E4, 'd' => Tone.E5, _ => Tone.None }) : q < 64 ? (c5 => c5 switch { 'l' or 's' => Tone.E4, 'm' => Tone.E5, 'd' => Tone.E6, _ => Tone.None }) : (c6 => c6 switch { 'l' or 's' or 'm' => Tone.E6, 'd' => Tone.E7, _ => Tone.None });
            if (q < 40 && soft == Tone.None) Halo(p, X2, Y2, W * 0.95, [Tone.E7]);
            Paint(p, rows, X2 - (W >> 1), Y2 - (H >> 1), T, rows == PAW_L ? side * 0.1 : 0);
        }
        // The choker: satin with a lace edge, light runs along it.
        var bx = w - 36;
        double G(int x) => h - 9 * K - 17 * K * Smooth(Clamp((double)(x - 20) / (bx - 14))) - (x > bx ? 7 * K * Math.Pow((x - bx) / 36.0, 1.5) : 0) + 1.1 * Math.Sin(n / 13.0 + x / 24.0);
        var wide = 7 * K;
        for (var x = 0; x < w; x++)
        {
            var y = Round(G(x));
            var f = Math.Sin(x / 7.5 + 0.7 * Math.Sin(n / 17.0) + x * x / 900.0);
            var sh = Math.Abs(x - Mod(n * 1.3, w + 150)) < 6;
            for (var v = 0; v < wide; v++)
            {
                var l = 0.6 + f * 0.22 - Math.Abs(v / wide - 0.32) * 0.5;
                p.Put(x, y + v, v < 1 ? (sh ? Tone.E0 : Tone.E4) : v > wide - 1.1 ? Tone.E6 : sh ? Tone.E4 : Ramp(l, [Tone.E6, Tone.E5, Tone.E5, Tone.E4], x, y + v, 0.6));
            }
            var u = Mod(x, 7) - 3;
            var D = Round(3.4 - u * u * 0.26);
            for (var v = 0; v < D; v++) p.Put(x, y + wide + v, v == D - 1 ? Tone.E4 : u == 0 && v == 1 ? Tone.None : v == 0 ? Tone.E6 : Tone.E9);
            for (var v = 0; v < 2; v++) p.Put(x, y - 1 - v, v != 0 ? (x % 4 < 2 ? Tone.E4 : Tone.None) : Tone.E9);
        }
        var ring = Mod(n, 110);
        var sw = (ring < 44 ? 0.42 * (1 - ring / 44) * Math.Sin(ring / 1.9) : 0) + 0.05 * Math.Sin(n / 12.0);
        var by = G(bx) + 3 * K;
        var c = Math.Cos(sw);
        var s = Math.Sin(sw);
        var B = 7.6 * K;
        var X = bx - s * (B + 5);
        var Y = by + c * (B + 4 * K) - 2;
        Satin(p, bx, by - 3 * K, 15 * K, sw * 0.18, (Tone.E7, Tone.E6, Tone.E5, Tone.E4, Tone.E0), Tone.None, 0.05 * Math.Sin(n / 9.0));
        Form(p, X, Y, B + 1.5, sw, (u, v, x, y) =>
        {
            var d = Dist(u, v) / B;
            if (d > 1) return v < 0 && Dist(u, v + B + 0.4) < 1.6 ? Tone.E2 : Tone.None;
            if (Math.Abs(v - B * 0.12) < 0.9) return u < 0 ? Tone.E1 : Tone.E3;
            if (Math.Abs(v - B * 0.12 - 1.4) < 0.6) return Tone.E3;
            if (v > 0)
            {
                if (Dist(u, v - B * 0.46) < 1.7 * K) return Tone.E9;
                if (Math.Abs(u) < 0.7 && v > B * 0.4) return Tone.E9;
            }
            if (Dist(u + B * 0.4, v + B * 0.46) < B * 0.2) return Tone.E0;
            return Ramp(0.6 - u / B * 0.36 - v / B * 0.34, [Tone.E3, Tone.E2, Tone.E1, Tone.E1, Tone.E0], x, y, 0.8);
        });
        if (ring < 34)
        {
            for (var k = 0; k < 2; k++)
            {
                var r = B + 5 + Mod(ring + k * 8, 16) * 0.5;
                foreach (var m in (ReadOnlySpan<int>)[-1, 1])
                {
                    for (var a = -0.5; a <= 0.5; a += 0.2)
                    {
                        if (Mod(ring + k * 8, 16) < 11) p.Put(X + m * r * Math.Cos(a), Y + r * Math.Sin(a), Tone.E2);
                    }
                }
            }
        }
        foreach (var (x, y, o) in (ReadOnlySpan<(double, double, int)>)[(X - 4, Y - 5, 0), (w - 9, h * 0.7, 40), (24, h * 0.62, 70), (w - 74, h * 0.92, 96)])
        {
            var q = Mod(n + o, 110);
            var r = q < 18 ? Round(3.8 * Math.Sin(q / 18 * Math.PI)) : 0;
            if (r != 0) Glint(p, x, y, r, Tone.E0, Tone.E0);
        }
    }

    // Maid-sama: tea by candle light. Silver, white lace, strawberry cake, and steam that turns into hearts.
    internal static void Teatime(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        var foot = h - 9;
        var fx = w - 45;
        var flick = 0.03 * Math.Sin(n / 2.3) + 0.03 * Math.Sin(n / 5.1);
        var low = h < 60;
        // Striped wallpaper with a pattern, in the light of the candle.
        var W = Still<int>(p, "wall", w, h, (x, y) =>
        {
            var i = Floor(x / 23.0);
            var s = Mod(x, 23);
            var a = Math.Abs(s - 6);
            var v = Mod(y + (i % 2 != 0 ? 0 : 15), 30) - 15;
            if (s == 13 || s == 22) return 3;
            if (s > 13) return 1;
            return InHeart(a / 5, (v - 1) / 5) && !InHeart(a / 3.2, (v - 1) / 3.2) || InHeart(a / 1.8, (v - 1) / 1.8) || (a < 0.6 && Math.Abs(v) > 7 && Math.Abs(v) < 11) || (Math.Abs(Math.Abs(v) - 9) < 0.6 && a < 3 && a > 0.6) ? 2 : 0;
        });
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.95 + flick - Dist((x - fx) / 58.0, (y - foot + 26) / 40.0);
            var t = Get(W, y * w + x);
            var l = q > 0.62 * Grain(x, y) + 0.3 ? 2 : q > 0.45 * Grain(x, y) ? 1 : 0;
            return t == 2 ? ((ReadOnlySpan<Tone>)[Tone.E4, Tone.E3, Tone.E7])[l] : t == 3 ? ((ReadOnlySpan<Tone>)[Tone.E5, Tone.E4, Tone.E3])[l] : t != 0 ? ((ReadOnlySpan<Tone>)[Tone.E5, Tone.None, Tone.E4])[l] : ((ReadOnlySpan<Tone>)[Tone.None, Tone.F3, Tone.F7])[l];
        });
        Form(p, fx + 0.5, foot - 29 * K, 21, 0, (u, v, x, y) =>
        {
            var q = 1.05 + flick - Dist(u, v) / 20;
            return q * 1.25 > Grain(x, y) + 0.05 ? (q > 0.45 + Grain(x, y) * 0.3 ? Tone.F6 : Tone.F7) : Tone.None;
        });
        // The lace at the top: a white frill with holes, bows on it.
        var F = low ? 5 : 7;
        for (var x = 0; x < w; x++)
        {
            var g = 15;
            var u = Mod(x + 5, g) - 7;
            var D = Round(F + 5.4 * Math.Sqrt(Math.Max(0, 1 - Square(u / 7.7))) + 0.4 * Math.Sin(n / 13.0 + x / 19.0));
            var fold = Math.Sin(x / 3.1 + 0.4 * Math.Sin(n / 16.0));
            for (var v = 0; v <= D; v++)
            {
                var e = D - v;
                var c = Dist(u, v - F - 0.4);
                var dot = e == 2 && Mod(u + 7, 3) == 1;
                if (dot || (v > F - 1 && c > 1.7 && c < 2.7))
                {
                    if (v < F + 5)
                    {
                        p.Put(x, v, Tone.E4);
                        continue;
                    }
                }
                p.Put(x, v, e < 1 ? Tone.E0 : v < 1 ? Tone.E2 : v == F - 2 ? Tone.E7 : v == F - 3 ? Tone.E6 : v < F - 3 ? (fold > 0.4 ? Tone.E0 : fold < -0.5 ? Tone.E2 : Tone.E1) : Tone.E1);
            }
            p.Put(x, D + 1, Tone.E5);
            p.Put(x, D + 2, (x + D) % 2 != 0 ? Tone.E5 : Tone.None);
        }
        Satin(p, w - 15, F, 11 * K, 0.05 * Math.Sin(n / 12.0), (Tone.E5, Tone.E7, Tone.E6, Tone.E8, Tone.E0));
        Satin(p, 93, F - 2, 7 * K, 0.06 * Math.Sin(n / 12.0 + 2), (Tone.E5, Tone.E7, Tone.E6, Tone.E8, Tone.E0));
        // The table: a cloth with a lace edge.
        for (var x = 0; x < w; x++)
        {
            p.Put(x, foot - 1, Tone.E0);
            var fold = Math.Sin(x / 5.5 + 1.2 * Math.Sin(x / 17.0));
            for (var y = foot; y < h; y++)
            {
                var v = y - foot;
                var c = Mod(x, 10) - 5;
                p.Put(x, y, v < 3 ? Tone.E1 : v == 4 ? Tone.E6 : v > 5 && Dist(c, v - 7) < 1.4 ? Tone.E3 : v > 5 && Math.Abs(Dist(c, v - 7) - 3) < 0.6 ? Tone.E0 : fold > 0.45 ? Tone.E0 : fold < -0.4 ? Tone.E2 : Tone.E1);
            }
        }
        void Shade(int x, double W) => Oval(p, x + 1, foot + 1.2, W, 1.8, Tone.E2);
        Tone[] S = [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        Tone[] C = [Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0];
        // One turned shape: half width for every height, light from the candle side.
        void Turned(int x, double y0, double tall, Func<double, double> half, Tone[] T, int side = 1, Func<double, int, double, Tone>? band = null)
        {
            for (var v = 0; v <= tall; v++)
            {
                var q = half(v / tall);
                for (var u = -Round(q); u <= q; u++)
                {
                    var f = u / (q + 0.5);
                    var t = band is not null ? band(v / tall, u, f) : Tone.None;
                    p.Put(x + u, y0 - v, t is var o && o != Tone.None ? o : Ramp(0.52 + 0.36 * f * side - 0.42 * Math.Max(0, Math.Abs(f) - 0.72), T, x + u, Round(y0 - v), 0.7));
                }
            }
        }
        Shade(fx, 6);
        Turned(fx, foot, 3 * K, v => 5.5 * K * (1 - v * 0.75), S, 1, null);
        Turned(fx, foot - 3 * K, 7 * K, v => 1 + (v > 0.45 && v < 0.65 ? 1.6 : 0) + (v > 0.86 ? 2.2 : 0), S, 1, null);
        p.Box(fx - 1, foot - 23 * K, 4, 13 * K, Tone.E1);
        p.Box(fx + 1, foot - 23 * K, 2, 13 * K, Tone.E8);
        p.Box(fx - 1, foot - 23 * K, 4, 1, Tone.E9);
        {
            var y = foot - 24 * K;
            var t = 1.2 * Math.Sin(n / 2.7) + 0.6 * Math.Sin(n / 1.3);
            Form(p, fx + 0.5, y - 4, 7, 0, (u, v, _, _) =>
            {
                var q = (4 - v) / 8.5;
                if (q < 0 || q > 1) return Tone.None;
                var m = u - t * q * q;
                var W = 2.7 * Math.Pow(Math.Sin(Math.PI * Math.Min(1, 0.22 + q * 0.8)), 0.9);
                return Math.Abs(m) > W ? Tone.None : Math.Abs(m) < W * 0.5 && q < 0.6 ? Tone.E0 : q > 0.7 ? Tone.E6 : Tone.E9;
            });
        }
        // Its smoke curls up into small hearts too.
        for (var k = 0; k < 2; k++)
        {
            var q = Mod(n + k * 62, 124);
            var y = foot - 33 * K - q * 0.34;
            var X = fx + 3 + 3.4 * Math.Sin(q / 11 + k) + q * 0.05;
            if (q > 74) continue;
            if (q < 26)
                for (var v = 0; v < 5; v++) p.Put(X + Math.Sin((q + v) / 3), y - v, v % 2 != 0 ? Tone.E3 : Tone.E2);
            else
                HeartAt(p, X, y, (q < 44 ? 1.8 + (q - 26) * 0.12 : 4) * K, 0.22 * Math.Sin(q / 8), q < 62 ? [Tone.None, Tone.E7, Tone.E6, Tone.E8, Tone.E0] : [Tone.None, Tone.E7, Tone.E7, Tone.E6, Tone.E6], Softly(p, X, y, 3));
        }
        {
            var x = 60;
            var r = 11 * K;
            var y = foot - r * 0.86;
            Shade(x, 11 * K);
            Curve(p, [(x + r * 0.8, y + 2), (x + r * 1.35, y - 1), (x + r * 1.5, y - r * 0.62), (x + r * 1.8, y - r * 0.8)], Tone.E1, q => 4 - q * 1.6, Tone.E0);
            Form(p, x - r * 1.05, y - 1, r * 0.7, 0, (u, v, _, _) =>
            {
                var d = Dist(u / 1, v / 1.15) / r;
                return d > 0.4 && d < 0.6 && u < r * 0.3 ? (v < 0 ? Tone.E1 : Tone.E3) : Tone.None;
            });
            Turned(x, foot, 2, _ => r * 0.62, S, band: null);
            Form(p, x, y, r + 1, 0, (u, v, X, Y) =>
            {
                var d = Square(u / r) + Square(v / r / 0.88);
                if (d > 1) return Tone.None;
                if (Math.Abs(v - r * 0.08) < 0.6) return Tone.E6;
                if (InHeart(u / r / 0.25, (v - r * 0.4) / r / 0.25)) return u < 0 ? Tone.E7 : Tone.E6;
                if (Dist(u - r * 0.42, v + r * 0.42) < r * 0.15) return Tone.E0;
                return Ramp(0.6 + u / r * 0.28 - v / r * 0.26, C, X, Y, 0.7);
            });
            Turned(x, y - r * 0.74, 3 * K, v => r * 0.58 * Math.Sqrt(1 - v * v * 0.7), C, 1, (v, _, _) => v < 0.1 ? Tone.E6 : Tone.None);
            p.Disc(x, y - r * 0.74 - 4 * K, 1.8, Tone.E6);
            p.Put(x, y - r * 0.74 - 5 * K, Tone.E8);
        }
        void Cup(int x, double s, int i)
        {
            s *= K;
            Shade(x, 9 * s);
            Oval(p, x, foot - 0.6, 9 * s, 1.6, Tone.E1);
            p.Box(x - 8 * s, foot - 1.4, 16 * s, 1, Tone.E0);
            Form(p, x + 6 * s, foot - 6 * s, 4 * s, 0, (u, v, _, _) =>
            {
                var d = Dist(u, v);
                return d < 3.4 * s && d > 1.9 * s && u > -1 ? Tone.E2 : Tone.None;
            });
            Turned(x, foot - 2, 8 * s, v => (3 + 3.6 * Math.Pow(v, 0.55)) * s, C, 1, (v, _, _) => v > 0.93 ? Tone.E0 : v > 0.66 && v < 0.8 ? Tone.E6 : Tone.None);
            p.Box(x - 5 * s, foot - 1.6 - 8 * s, 10 * s, 1, Tone.E7);
            for (var k = 0; k < 3; k++)
            {
                var q = Mod(n * 0.8 + k * 24 + i * 11, 72);
                var y = foot - 12 * s - q * 0.52;
                var X = x + 3 * Math.Sin(q / 9 + k + i) * (0.4 + q / 72);
                if (q < 40)
                {
                    for (var v = 0; v < 6; v++)
                    {
                        if (Grain(Round(X), Round(y - v)) < 0.9 - q / 50) p.Put(X + 1.4 * Math.Sin((q + v) / 4), y - v, q < 20 ? Tone.E2 : Tone.E3);
                    }
                }
                else
                    HeartAt(p, X, y, (q < 60 ? 1.8 + (q - 40) * 0.09 : 3.4) * s, 0.2 * Math.Sin(q / 6), q < 62 ? [Tone.None, Tone.E7, Tone.E6, Tone.E8, Tone.E0] : [Tone.None, Tone.F7, Tone.F7, Tone.F6, Tone.F6], Softly(p, X, y, 3));
            }
        }
        Cup(26, 1, 0);
        {
            var x = w - 21;
            Shade(x, 9 * K);
            Turned(x, foot, 2, v => 7 * K * (1 - v * 0.6), S, band: null);
            p.Box(x - 1, foot - 35 * K, 2, 34 * K, Tone.E2);
            p.Box(x, foot - 35 * K, 1, 34 * K, Tone.E0);
            void Plate(double y, int r)
            {
                Oval(p, x, y, r, 1.8, Tone.E3);
                Oval(p, x, y - 1, r, 1.5, Tone.E1);
                p.Box(x - r + 1, y - 1, r * 2 - 2, 1, Tone.E0);
                for (var u = -r + 1; u < r; u += 3) p.Put(x + u, y + 2, Tone.E0);
            }
            void Berry(double X, double y, double r)
            {
                Form(p, X, y, r + 1, 0, (u, v, a, b) => InHeart(u / r / 1.05, v / r / 1.15) ? (u < -0.5 && v < 0 ? Tone.E8 : u > r * 0.35 ? Tone.E7 : Mod(a + b * 2, 4) < 1 ? Tone.E8 : Tone.E7) : Tone.None);
                p.Box(X - 1, y - r + 0.4, 2, 1, Tone.E1);
            }
            void Slice(double X, double y, double s)
            {
                var W = 8 * s;
                p.Box(X - W / 2, y - 7 * s, W, 7 * s, Tone.E9);
                p.Box(X - W / 2, y - 7 * s, W, 2 * s, Tone.E0);
                p.Box(X - W / 2, y - 3.6 * s, W, 1, Tone.E6);
                p.Box(X - W / 2, y - 2.6 * s, W, 1, Tone.E0);
                p.Box(X + W / 2 - 1, y - 7 * s, 1, 7 * s, Tone.E1);
                for (var k = 0; k < W; k += 3) p.Put(X - W / 2 + k, y - 5 * s, Tone.E0);
                Berry(X, y - 9 * s, 2.6 * s);
            }
            void Mac(double X, double y, (Tone, Tone) T)
            {
                p.Box(X - 3 * K, y - 4 * K, 6 * K, 2 * K, T.Item1);
                p.Box(X - 2 * K, y - 5 * K, 4 * K, 1, T.Item2);
                p.Box(X - 2.4 * K, y - 2.4 * K, 5 * K, 1, Tone.E0);
                p.Box(X - 3 * K, y - 1.4 * K, 6 * K, 1.4 * K, T.Item1);
            }
            var y1 = foot - 11 * K;
            var y2 = foot - 27 * K;
            Plate(y1, Round(16 * K));
            Slice(x - 9 * K, y1 - 2, K);
            Slice(x + 9 * K, y1 - 2, K);
            Mac(x + 0.5, y1 - 2, (Tone.E6, Tone.E8));
            Plate(y2, Round(10 * K));
            Mac(x - 5 * K, y2 - 2, (Tone.E7, Tone.E6));
            Mac(x + 5 * K, y2 - 2, (Tone.E8, Tone.E0));
            Berry(x, y2 - 5 * K, 3 * K);
            p.Disc(x, foot - 37 * K, 1.6, Tone.E1);
        }
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(w - 33, foot - 15 * K, 0), (57, foot - 15 * K, 40), (w - 6, foot - 29 * K, 74), (30, foot - 4, 96)])
        {
            var q = Mod(n + o, 112);
            var r = q < 16 ? Round(3.4 * Math.Sin(q / 16 * Math.PI)) : 0;
            if (r != 0) Glint(p, x, y, r, Tone.E0, Tone.E0);
        }
        for (var i = 0; i < 9; i++)
        {
            var q = Mod(n * 0.3 + i * 17, h);
            var x = fx + (Bits(i, 1) - 0.5) * 90 + 3 * Math.Sin(q / 9 + i);
            if (Math.Sin(n / 9.0 + i * 2) > 0) p.Put(x, h - 12 - q, Tone.E9);
        }
    }

    // The Boss: a desk late at night, like in an old gangster film: light through the blinds, a hat, and a cigar in a heavy glass ashtray.
    internal static void Ashtray(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        var desk = h - Round(17 * K);
        // The light changes a little, as if a car went by.
        var slide = 2.5 * Math.Sin(n / 60.0);
        Pixels(p, w, desk, (x, y) =>
        {
            var from = 1 - Dist((x - w + 26) / 78.0, (y - desk * 0.36) / (desk * 0.72));
            var row = Mod(y + (x - 60) * 0.16 + slide, 9);
            var lit = x + y * 0.32 > 56 && from > 0 && row < 5 && Mod(x + y * 0.32 - 56, 43) > 2;
            var light = from * 0.6 + (lit ? 0.12 + from * 0.42 : 0) - (row is < 1 or >= 4 && lit ? 0.12 : 0);
            return Ramp(Clamp(light), [Tone.E5, Tone.None, Tone.E4, Tone.E3, Tone.E2], x, y, 1);
        });
        // Polished wood. Its edge shines, and the ashtray stands in its own glow.
        var X = w - 41;
        Frozen("desk", p, w, h, p =>
        {
            for (var y = desk; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var grain = Noise(x / 21.0, (y + 3 * Math.Sin(x / 26.0)) / 1.7);
                    var light = 0.92 - Math.Abs(x - X - 4) / 74.0 - (y - desk) / 46.0 + (grain - 0.5) * 0.5;
                    p.Put(x, y, y == desk ? (light > 0.35 ? Tone.E1 : Tone.E3) : Ramp(Clamp(light), [Tone.E5, Tone.E4, Tone.E4, Tone.E3, Tone.E2], x, y, 1));
                }
            }
            // The hat: a wide brim, a dent in the crown and a red band.
            var (hx, hy) = (36, desk + 6 * K);
            var H = 1.5 * K;
            Oval(p, hx + 2, hy + 3 * H, 21 * H, 3 * H, Tone.E5);
            for (var u = -13 * H; u <= 13 * H; u++)
            {
                var t = u / 13 / H;
                // Higher at the back, with a soft dent, and round at both sides.
                var tall = (14.5 - 1.8 * t - 2.6 * Math.Exp(-Square((t + 0.12) / 0.34)) - 7 * Math.Pow(Math.Abs(t), 7)) * H;
                for (var v = 0.0; v < tall; v++)
                {
                    var light = 0.48 + t * 0.34 + (v > tall - 2 ? 0.2 : 0) - 0.16 * Math.Exp(-Square((t + 0.22) / 0.13)) * Clamp(v / tall * 2 - 0.7);
                    p.Put(hx + u, hy - v, v < 4 * H ? (t > 0.35 ? Tone.E7 : Tone.D7) : v > tall - 1.4 && t > -0.75 ? Tone.E1 : Ramp(Clamp(light), [Tone.E5, Tone.E4, Tone.E3, Tone.E2], hx + u, hy - v, 1));
                }
            }
            for (var u = -20 * H; u <= 20 * H; u++)
            {
                var t = u / 20 / H;
                var y = hy - 1.5 * H * t * t * t * t * 2 + 1;
                var deep = 3.4 * H * Math.Sqrt(Math.Max(0, 1 - t * t)) + 1;
                for (var v = 0.0; v < deep; v++) p.Put(hx + u, y + v, v < 1 ? (t > -0.75 ? Tone.E1 : Tone.E2) : t > 0.4 ? Tone.E3 : Tone.E4);
            }
        });
        // The ashtray: thick cut glass, dark inside, with ash.
        var Y = h - 13 * K;
        var (across, down) = (27 * K, 5.8 * K);
        Frozen("glass", p, w, h, p =>
        {
            Oval(p, X - 1, Y + 8.5 * K, across + 3, 3.4 * K, Tone.E5);
            for (var u = -across; u <= across; u++)
            {
                var t = u / across;
                var y = Y + down * Math.Sqrt(1 - t * t);
                var deep = 7 * K * (1 - 0.35 * t * t);
                // Facets, each with a light and a dark side.
                var facet = Mod(Math.Asin(t) * 3.4 + 0.4, 1);
                for (var v = 0.0; v < deep; v++)
                {
                    var light = 0.34 + t * 0.2 + (facet < 0.2 ? 0.26 : facet > 0.8 ? -0.16 : 0) - v / deep * 0.16 + (v > deep - 2 ? 0.22 : 0);
                    p.Put(X + u, y + v, Ramp(Clamp(light), [Tone.E4, Tone.E9, Tone.E8, Tone.E1, Tone.E0], X + u, y + v, 0.5));
                }
            }
            Oval(p, X, Y, across, down, Tone.E8);
            Oval(p, X + 0.5, Y + 0.6, across - 2.4, down - 1.2, Tone.E4);
            Oval(p, X + 1, Y + 1.4, across - 5, down - 2, Tone.E5);
            for (var i = 0; i < 24; i++) p.Put(X - 9 + Bits(i, 1) * 17, Y + 1 + Bits(i, 2) * 2.6 * K, i % 3 != 0 ? Tone.E9 : Tone.E8);
            for (var u = -across + 4; u < across * 0.1; u++) p.Put(X + u, Y - down * Math.Sqrt(1 - Square(u / across)) + 1, Tone.E0);
            for (var u = across * 0.35; u < across * 0.8; u++) p.Put(X + u, Y + down * Math.Sqrt(1 - Square(u / across)), Tone.E0);
        });
        // The cigar lies in a dent of the rim. Its glow comes and goes, as if somebody was still smoking it.
        const double angle = -0.2;
        var half2 = 22 * K;
        var thick = 4.6 * K;
        var (cx, cy) = (X + 18 * K, Y - 7.5 * K);
        var glow = 0.5 + 0.5 * Math.Sin(n / 9.0);
        var (ex, ey) = (cx - Math.Cos(angle) * (half2 - 3), cy - Math.Sin(angle) * (half2 - 3));
        Halo(p, ex, ey, (8 + 3 * glow) * K, [Tone.E3, Tone.D6]);
        Form(p, cx, cy, half2 + 1, angle, (u, v, x, y) =>
        {
            var fat = u > half2 - 5 * K ? thick * Math.Sqrt(Clamp((half2 - u) / 5 / K)) : thick;
            if (Math.Abs(v) > fat || u < -half2) return Tone.None;
            var light = 0.6 - v / thick * 0.5;
            var along = u + half2;
            if (along < 4 * K + 0.8 * Math.Sin(v * 2.2)) return Ramp(Clamp(light), [Tone.E9, Tone.E8, Tone.E8, Tone.E0], x, y, 1.2);
            if (along < 6.4 * K + 0.8 * Math.Sin(v * 2.2)) return glow > 0.35 + Grain(x, y) * 0.5 ? (v < 0 ? Tone.L6 : Tone.E6) : v < 0 ? Tone.E6 : Tone.E7;
            if (along < 7.6 * K) return Tone.E5;
            if (u > half2 * 0.36 && u < half2 * 0.58) return u < half2 * 0.36 + 1 || u > half2 * 0.58 - 1 ? Tone.E1 : v < -1 ? Tone.L7 : Tone.E7;
            return Ramp(Clamp(light - (Mod(u + v * 1.4, 6) < 1 ? 0.2 : 0)), [Tone.E5, Tone.E3, Tone.E2, Tone.E1, Tone.E1], x, y, 0.8);
        });
        // The smoke: two bands that rise, turn around each other and get wider and thinner.
        for (var y = Round(ey - 3 * K); y >= 0; y--)
        {
            var up = ey - y;
            var t = up / Math.Max(60.0, ey);
            var swing = 1 + 13 * Math.Pow(t, 0.8);
            for (var i = 0; i < 2; i++)
            {
                var wave = Math.Sin(up / 11.0 - n / 7.0 + i * 2.6) * 0.7 + Math.Sin(up / 23.0 - n / 13.0 + i * 1.1) * 0.6;
                var x0 = ex + 7 * t + swing * wave;
                var wide = 1.2 + 6.5 * t * (0.7 + 0.5 * Math.Sin(up / 8.0 - n / 9.0 + i * 3));
                for (var x = Round(x0 - wide); x <= x0 + wide; x++)
                {
                    var thickness = (1 - Math.Abs(x - x0) / (wide + 0.6)) * (1.15 - t * 0.75);
                    if (thickness < 0.18 + Grain(x, y) * 0.5) continue;
                    p.Put(x, y, thickness > 0.86 ? Tone.E0 : thickness > 0.5 ? Tone.E8 : Tone.E9, Softly(p, x, y, 1));
                }
            }
        }
        // Dust in the light, and a flake of ash that glows on its way up.
        for (var i = 0; i < 12; i++)
        {
            var q = Mod(n * (0.1 + 0.12 * Bits(i, 3)) + i * 11, desk);
            var x = 64 + Bits(i, 1) * 72 + 4 * Math.Sin(q / 9 + i);
            if (Mod(n + i * 9, 34) < 20) p.Put(x, q, i % 3 != 0 ? Tone.E2 : Tone.E1);
        }
        var fly = Mod(n, 84);
        if (fly < 30) p.Put(ex + 2 + 3 * Math.Sin(fly / 5), ey - 4 - fly * 0.8, fly < 18 ? Tone.E6 : Tone.E7);
    }

    // Petcare: a pink wall and a wooden floor. A bowl of milk stands on it, and next to it a collar with a gold heart.
    internal static void Milkbowl(PopCanvas p, int n, int w, int h)
    {
        var K = h < 44 ? 0.62 : h < 60 ? 0.74 : Math.Min(1.4, 0.96 + (h - 60) * 0.007);
        var floor = h - Round(29 * K);
        var boards = h < 60 ? floor + 1 : floor - Round(h * 0.14);
        // Wallpaper in soft stripes with small paws, lit from the upper left, white boards below, and planks that get wider towards you.
        Frozen("room", p, w, h, p =>
        {
            Pixels(p, w, floor, (x, y) =>
            {
                if (y < boards)
                {
                    var light = 0.9 - (x * 0.55 + y) / 190.0;
                    var stripe = Mod(x + 6, 24) < 12;
                    return Ramp(Clamp(light + (stripe ? 0.16 : -0.1)), [Tone.F3, Tone.F2, Tone.F2, Tone.None, Tone.E1, Tone.E1], x, y, 1);
                }
                var d = y - boards;
                if (d < 4) return d == 0 ? Tone.S : d < 3 ? Tone.E1 : Tone.E2;
                return d == 4 ? Tone.F3 : Mod(x, 11) == 0 ? Tone.E2 : Mod(x, 11) == 1 ? Tone.S : Ramp(Clamp(0.9 - x / 200.0 - d / 60.0), [Tone.F2, Tone.None, Tone.E1, Tone.E1], x, y, 1);
            });
            for (var i = 0; i < 40; i++)
            {
                var (x, y) = (i % 6 * 24 + (i / 6 % 2 != 0 ? 12 : 0), 8 + i / 6 * 17);
                if (y > Math.Min(boards, floor) - 7) break;
                Oval(p, x, y + 1.5, 2, 1.5, Tone.F2);
                foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(-3, -1), (-1, -3), (1, -3), (3, -1)]) p.Put(x + u, y + v, Tone.F2);
            }
            for (var y = floor; y < h; y++)
            {
                var z = (y - floor) / (29 * K);
                var row = Floor(5 * Math.Pow(z, 0.72));
                var seam = y > floor && row != Floor(5 * Math.Pow((y - 1 - floor) / (29 * K), 0.72));
                for (var x = 0; x < w; x++)
                {
                    var along = x + row * 37 + Bits(row, 3) * 20;
                    var plank = Floor(along / 58.0);
                    var grain = Noise(x / 13.0 + plank * 9, y / 1.3 + row * 5);
                    var light = 0.86 - x / 260.0 - (1 - z) * 0.12 + (Bits(plank, row) - 0.5) * 0.3 + (grain - 0.5) * 0.45;
                    p.Put(x, y, y == floor ? Tone.E7 : seam || Mod(along, 58) < 1 ? Tone.D9 : Ramp(Clamp(light), [Tone.D9, Tone.E9, Tone.E9, Tone.L9], x, y, 1));
                }
            }
        });
        var (across, down, strap) = (19 * K, 8.5 * K, 4 * K);
        var X = w - 5 - across;
        var foot = h - 10 * K;
        var bowl = X - across - 21 * K;
        Frozen("things", p, w, h, p =>
        {
            // The bowl: wide at its foot, with a paw on it, and milk up to the rim.
            var (rim, lip) = (16 * K, 4.4 * K);
            var top = foot - 9 * K;
            Oval(p, bowl + 4 * K, foot + 3 * K, 21 * K, 4.4 * K, Tone.D9);
            for (var u = -20 * K; u <= 20 * K; u++)
            {
                for (var v = 0.0; v < 14 * K; v++)
                {
                    var half = rim + 4 * K * Square(Clamp(v / 10 / K));
                    if (Math.Abs(u) > half) continue;
                    var t = u / half;
                    var arc = lip * Math.Sqrt(Math.Max(0, 1 - t * t));
                    if (v > 9 * K + arc) continue;
                    var low = v > 7.4 * K + arc;
                    p.Put(bowl + u, top + v, low ? Tone.E5 : Ramp(Clamp(0.62 - t * 0.5 - v / 40 / K + (t is > -0.72 and < -0.58 ? 0.3 : 0)), [Tone.E5, Tone.E4, Tone.E4, Tone.E3, Tone.E3, Tone.E2], bowl + u, top + v, 0.8));
                }
            }
            Oval(p, bowl, top, rim + 1, lip + 0.8, Tone.E2);
            Oval(p, bowl + 0.6, top + 0.4, rim - 0.8, lip - 0.5, Tone.E4);
            Oval(p, bowl, top + 1, rim - 2, lip - 1.2, Tone.S);
            for (var u = -rim * 0.7; u < rim * 0.2; u++) p.Put(bowl + u, top - lip * Math.Sqrt(1 - Square(u / rim)) - 0.4, Tone.S);
            Oval(p, bowl, top + 9.6 * K, 2.7 * K, 2 * K, Tone.E1);
            foreach (var (u, v) in (ReadOnlySpan<(double, double)>)[(-4, 7.4), (-1.5, 6), (1.5, 6), (4, 7.4)]) Oval(p, bowl + u * K, top + v * K, 1.1 * K, 1.2 * K, Tone.E1);
            // The collar: a band that stands on the floor, seen a little from above, so that behind its front is the inside of its back.
            var Y = foot - strap - down;
            bool IsOn(double u, double v, int side) => Math.Abs(u) <= across && Math.Abs(v - side * down * Math.Sqrt(1 - Square(u / across))) <= strap;
            Oval(p, X + 3 * K, Y + strap + 1, across + 2, down + 1.5 * K, Tone.D9);
            Form(p, X, Y, across + 1, 0, (u, v, x, y) =>
            {
                var arc = down * Math.Sqrt(Math.Max(0, 1 - Square(u / across)));
                if (IsOn(u, v, 1))
                {
                    var into = (v - arc) / strap;
                    var turn = Math.Asin(u / across) * 5.4;
                    if (into < -0.72) return Tone.E2;
                    if (into > 0.76) return Tone.E5;
                    // Gold studs, and a buckle on the left with the end of the strap in it.
                    var stud = Mod(turn + 0.5, 1) - 0.5;
                    if (u > -across * 0.3 && Dist(stud * across * 0.19, v - arc) < 1.5 * K) return stud + into < 0 ? Tone.E8 : Tone.E6;
                    return Ramp(Clamp(0.62 - u / across * 0.42 - into * 0.16), [Tone.E5, Tone.E4, Tone.E4, Tone.E3, Tone.E3], x, y, 0.8);
                }
                if (!IsOn(u, v, -1)) return Tone.None;
                return (v + arc) / strap < -0.7 ? Tone.E3 : Ramp(Clamp(0.4 + u / across * 0.4), [Tone.D5, Tone.E5, Tone.E5, Tone.E4], x, y, 0.8);
            });
            Form(p, X - across * 0.56, Y + down * 0.83, 7 * K, 0.3, (u, v, _, _) =>
            {
                var (a, b) = (Math.Abs(u) / K, Math.Abs(v) / K);
                if (a > 4 || b > 5.4) return Tone.None;
                return a > 2.7 || b > 4 ? (u + v < -3 * K ? Tone.E8 : u + v > 3 * K ? Tone.E7 : Tone.E6) : b < 0.8 ? Tone.E8 : Tone.None;
            });
            // The heart on its ring, at the front.
            p.Ring(X, foot - 1.5 * K, 2.4 * K, Tone.E6);
            HeartAt(p, X + 1.4, foot + 5 * K, 6.6 * K, 0, [Tone.D9, Tone.D9, Tone.D9, Tone.D9, Tone.D9]);
            HeartAt(p, X, foot + 4 * K, 6.6 * K, 0, [Tone.E7, Tone.E7, Tone.E6, Tone.E8, Tone.S]);
        });
        // A ring runs over the milk, as if somebody had just been drinking.
        var ring = Mod(n, 60) / 30.0;
        if (ring < 1)
            for (var a = 0.0; a < 6.3; a += 0.12) p.Put(bowl + Math.Cos(a) * 13 * K * ring, foot - 9 * K + 1 + Math.Sin(a) * 2.8 * K * ring, ring < 0.6 ? Tone.E2 : Tone.E1);
        var gleam = Mod(n, 70);
        if (gleam < 12) Glint(p, X - 2 * K, foot + 2 * K, 4 * Math.Sin(gleam / 12 * Math.PI), Tone.E8, Tone.S);
        // Small hearts float up.
        Risers(n, h, [(14, 0.05, 4.6, 0.42), (40, 0.55, 4, 0.5), (66, 0.25, 5, 0.4), (84, 0.72, 4.4, 0.46), (w - 6, 0.1, 4.6, 0.44), (w - 7, 0.6, 4, 0.5), (24, 0.8, 5.4, 0.36)], (x, y, r, i, along) =>
        {
            var size = r * (along > 0.75 ? 1 - (along - 0.75) * 2.4 : 1);
            HeartAt(p, x, y, size, 0.12 * Math.Sin(n / 9.0 + i * 2), i % 3 == 0 ? [Tone.None, Tone.E3, Tone.E2, Tone.E1, Tone.S] : [Tone.None, Tone.E4, Tone.E3, Tone.E2, Tone.S], Softly(p, x, y, size));
        });
        Twinkle(p, n, w, h, 10, [Tone.S, Tone.E0, Tone.E1], 23);
    }
}
