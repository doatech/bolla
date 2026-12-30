using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopKemonomimiFantasy
{
    private static double At(double[] T, double x, double y) => T[(Floor(y) & 63) * 128 + (Floor(x) & 127)];

    // A face from its left half: the last column is the middle. The right half can have other tones, for the side away from the light.
    private static void Half(PopCanvas p, string[] rows, int x, double y, Func<char, Tone> left, Func<char, Tone> right, Tone soft = Tone.None)
    {
        var m = rows[0].Length - 1;
        Func<char, Tone> R = c => Or(right(c), left(c));
        y = Round(y);
        for (var v = 0; v < rows.Length; v++)
        {
            var row = rows[v];
            for (var u = 0; u <= m; u++)
            {
                if (row[u] != '.')
                {
                    p.Put(x - m + u, y + v, left(row[u]), soft);
                    if (u < m) p.Put(x + m - u, y + v, R(row[u]), soft);
                }
            }
        }
    }

    // Is a point in the triangle a, b, c?
    private static bool Tri3(double u, double v, (double, double) q, (double, double) q2, (double, int) q3)
    {
        var (ax, ay) = q;
        var (bx, by) = q2;
        var (cx, q4) = q3;
        double cy = q4;
        double S(double x, double y, double X, double Y) => (u - X) * (y - Y) - (x - X) * (v - Y);
        var a = S(ax, ay, bx, by) < 0;
        var b = S(bx, by, cx, cy) < 0;
        var c = S(cx, cy, ax, ay) < 0;
        return a == b && b == c;
    }

    // A rounded stroke from a to b, r wide at a and R wide at b, in the light.
    private static void Limb(PopCanvas p, double x, double y, double X, double Y, double r, double R, Tone[] tones, double lx = -0.5, double ly = -0.6, Tone soft = Tone.None)
    {
        var L = Or(Square(X - x) + Square(Y - y), 1);
        var m = Math.Max(r, R);
        for (var b = Floor(Math.Min(y, Y) - m); b <= Math.Max(y, Y) + m; b++)
        {
            for (var a = Floor(Math.Min(x, X) - m); a <= Math.Max(x, X) + m; a++)
            {
                var t = Clamp(((a - x) * (X - x) + (b - y) * (Y - y)) / L);
                var q = r + (R - r) * t;
                var u = (a - x - (X - x) * t) / q;
                var v = (b - y - (Y - y) * t) / q;
                if (u * u + v * v <= 1) p.Put(a, b, Ramp(0.55 + 0.5 * (u * lx + v * ly), tones, a, b), soft);
            }
        }
    }

    // A hill or ridge that is lit at its upper edge. top gives the height at x.
    private static void Bank(PopCanvas p, int w, int h, Func<double, double> top, Tone[] tones, int deep = 14, int k = 1)
    {
        for (var x = 0; x < w; x++)
        {
            var y0 = Round(top(x));
            var s = Clamp((top(x + 2) - top(x - 2)) * 0.12 + 0.12, -0.2, 0.35);
            for (var y = Math.Max(0, y0); y < h; y++)
            {
                var t = Ramp(Clamp(1 - (double)(y - y0) / deep - s, 0, 0.999), tones, x, y, k);
                if (t != Tone.None) p.Put(x, y, t);
            }
        }
    }

    private static void Pine(PopCanvas p, double x, double foot, double tall, double wide, Tone dark, Tone lite, Tone tip)
    {
        x = Round(x);
        foot = Round(foot);
        for (var v = 0; v < tall; v++)
        {
            var q = v / tall;
            var tier = Mod(v, 4) / 4;
            var W = (0.12 + q * 0.75 + tier * 0.28) * wide / 2;
            for (var u = -Floor(W); u <= W; u++) p.Put(x + u, foot - tall + v, u < -W * 0.25 && tier > 0.2 ? lite : tier < 0.25 && u < 1 && v > 1 ? tip : dark);
        }
    }

    // Holy paper, folded in a zigzag.
    private static readonly string[] PAPER =
    [
        "wwwwwlg...",
        "wwwwwlg...",
        "wwwwwlg...",
        "wwwwwlg...",
        "ddhhwwwwlg",
        "...lwwwwlg",
        "...wwwwwlg",
        "...wwwwwlg",
        "wwwwlhhddd",
        "wwwwwlg...",
        "wwwwwlg...",
        "wwwwwlg...",
        "ddhhwwwwlg",
        "...lwwwwlg",
        "...wwwwwlg",
        "...wwwwwlg",
        "...wwwwwlg",
        "...gggggg.",
    ];

    // A wolf that lies on the ground, head up, looking left: grey fur with a dark back and a pale muzzle, chest and belly. a is the lightest tone, d the darkest.
    private static readonly string[] WOLF =
    [
        "..............a..............................",
        ".........d...cba.............................",
        ".........dd..ccba............................",
        ".........ddc.cdcba...........................",
        ".........dcbccdcba...........................",
        "........bbbccccccba..........................",
        ".......bbcccccccccba.........................",
        "..bbbbbbkkcccccccccb.........................",
        "kkbbbbbccccccccccccbaa.......................",
        "kkaaaaaabcccccccccdcbbaa.....................",
        ".aaaddddaaaabccccddddcbbaaaaa................",
        "...aaaaaaaaaaabccddddddddddbbbbaaaaab........",
        "........aaaaaaabccddddddddddddddddddcba......",
        "........aaaaaabbcccdddddddddddddddddddcba....",
        ".........aaaaabbccccdcddddddddcbbbbbbddcb....",
        ".........aaaaaabbccccccccddcccbbccccccbdcb...",
        "..........aaaaabbccccccccccccbbccccccccccba..",
        "..........aaaaabbccccccccccccbccccccccccccba.",
        "...........aaaabcccccccccbbccbcccccccccccccba",
        "...........baaabccccccccddddccccccccccccdcba.",
        ".....ddddddaaabbccccccdddddddccccccccccdddcb.",
        "..aaaaaaaaabbbbbcccccddddddbaaabbbcccddddddb.",
        ".aabbbbbbbbbbbbcccccdddddddabbbbbbbccdddddc..",
        ".abcbcbbccccccccccccdddddddbcdcbcccccddddd...",
    ];

    // The head of the lucky cat, straight from the front. It looks over the ledge from behind.
    private static void LuckyCat(PopCanvas p, int n, int w, int h, int low)
    {
        var small = h < 60;
        var K = small ? 0.98 : 1.4;
        var cx = w - (small ? 28 : 31);
        var hy = low - (small ? 9 : 13);
        Tone[] W = [Tone.E8, Tone.E9, Tone.E9, Tone.E0, Tone.E0, Tone.E0];
        Tone[] O = [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E1];
        Tone[] B = [Tone.E5, Tone.E4, Tone.E4];
        // It rises and sinks by a pixel. The ledge hides its chin.
        var down = Round(0.5 - 0.5 * Math.Cos(n / 48.0 * 2 * Math.PI));
        var shut = Mod(n, 96) < 4;
        Lay(p, Plate(p, shut ? "lucky head shut" : "lucky head", w, h, p =>
        {
            void Head(PopCanvas p) => Form(p, cx, hy, 24 * K, 0, (u, v, x, y) =>
            {
                u /= K;
                v /= K;
                var A = Math.Abs(u);
                var q = Math.Pow(A / 16.6, 2.3) + Math.Pow(Math.Abs(v / 12.4), 2.2);
                if (q > 1 && (v > -2 || v < -18.6 || !Tri3(A, v, (4.4, -10), (13.4, -20), (16.8, -3)))) return Tone.None;
                if (v < -6.5 && Tri3(A, v, (8, -9.4), (13, -17), (14.8, -7))) return u < 0 ? Tone.X : Tone.E3;
                Tone[] T = u > 3.4 + Math.Max(0, v + 12) * 0.5 && v < -3.5 ? O : u < -9 && v < -7.5 - (u + 9) * 0.4 ? B : W;
                return Ramp(Clamp(0.76 - u / 16.6 * 0.26 - v / 12.4 * 0.3), T, x, y, 0.6);
            });
            // A thin soft edge, so that the white does not get lost in the pale wall.
            foreach (var (a, b, t) in (ReadOnlySpan<(int, int, Tone)>)[(1, 0, Tone.D8), (1, 1, Tone.D8), (-1, 0, Tone.E8), (0, -1, Tone.E8)]) Shifted(p, a, b, t, Head);
            Head(p);
            var y = hy + (small ? 1 : 2);
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                var e = cx + m * (small ? 6 : 9);
                var left = m > 0 ? e - (small ? 1 : 2) : e - (small ? 2 : 3);
                string[] eye = shut ? small ? ["....", "....", ".kk.", "k..k", "...."] : ["......", "......", "......", "..kk..", ".kkkk.", "kk..kk", "k....k", "......"]
                    : small ? [".kk.", "kskk", "kkkk", "kkrk", ".kk."] : [".kkkk.", "kksskk", "kksskk", "kkkkkk", "kkkkkk", "kkkkrk", "kkkrrk", ".kkkk."];
                Paint(p, eye, left, y - (small ? 3 : 5), c => c switch { 'k' => Tone.E5, 's' => Tone.E0, 'r' => Tone.E3, _ => Tone.None });
                // The cheek.
                Oval(p, cx + m * (small ? 11 : 15.5), y + (small ? 3 : 5), small ? 1.6 : 2.6, small ? 0.9 : 1.6, Tone.E8);
                foreach (var (v, d) in (ReadOnlySpan<(int, int)>)[(2, 0), (6, 2)])
                {
                    var l = small ? 3 : 5;
                    p.Box(m < 0 ? cx - (small ? 16 : 22) + d : cx + (small ? 16 : 22) - d - l + 1, y + (small ? v - 1 : v), l, 1, Tone.E8);
                }
            }
            string[] mouth = small ? [".xxx.", "..x..", "b.b.b", ".b.b."] : ["..xxxxx..", "...xxx...", "....b....", "b...b...b", "bb.bbb.bb", ".bbb.bbb."];
            Paint(p, mouth, cx - mouth[0].Length / 2, y + (small ? 2 : 3), c => c switch { 'x' => Tone.X, 'b' => Tone.E4, _ => Tone.None });
        }), w, h, 0, down, low);
    }

    // Neko: one lucky cat on a red cushion in front of a pattern of waves. Only its raised paw beckons, while lucky coins rain down.
    internal static void Catledge(PopCanvas p, int n, int w, int h)
    {
        // Rows of waves, each a fan of rings. A light runs through them.
        var T = Still<int>(p, "waves", w, h, (x, y) =>
        {
            for (var j = Floor(y / 7.0) + 3; j >= 0; j--)
            {
                var cy = j * 7 + 4;
                var o = j % 2 != 0 ? 12 : 0;
                var i = Round((x - o) / 24.0);
                var d = Dist(x - o - i * 24, (y - cy) * 1.12);
                if (y <= cy + 0 && d < 13) return Floor(d) + 20 * (j + 1);
            }
            return 0;
        });
        var low = h - 8;
        Pixels(p, w, low, (x, y) =>
        {
            var v = T[y * w + x];
            var d = v % 20;
            var j = Floor(v / 20.0);
            var l = (double)y / h * 0.7 + 0.22 * Sine(x / 23.0 + j * 0.8 - n / 17.0) + d / 30.0 - 0.1;
            if (d == 12) return l > 0.62 ? Tone.E1 : Tone.E8;
            if (d == 8 || d == 4) return l > 0.45 ? Tone.E8 : Tone.E9;
            return Ramp(Clamp(l), [Tone.None, Tone.None, Tone.E9, Tone.E9, Tone.E8], x, y, 0.9);
        });
        void Coin(double x, double y, double r, double q, Tone so)
        {
            var c = Math.Cos(q);
            var W = Math.Max(0.9, r * 0.66 * Math.Abs(c));
            Form(p, x, y, r + 1, 0.3, (u, v, _, _) =>
            {
                var d = Square(u / W) + Square(v / r);
                if (d > 1) return Tone.None;
                if (W > 2 && d < 0.62 && Math.Abs(u) < 0.6 && Math.Abs(v) < r * 0.45) return Tone.E2;
                if (d > 0.62 && u + v > 0) return Tone.E2;
                return u + v < -r * 0.35 || Math.Abs(c) > 0.96 ? Tone.E7 : Tone.E6;
            }, so);
        }
        for (var i = 0; i < 17; i++)
        {
            var near = i % 3 == 0;
            var r = near ? 4.6 : 2.6 + Bits(i, 4);
            var span = h + 22;
            var q = Mod(n * (near ? 0.95 : 0.6) + Bits(i, 2) * span, span);
            var x = Mod(i * 0.618 + 0.06, 1) * w + 3 * Math.Sin(q / 13 + i);
            var y = q - 10;
            Coin(x, y, r, n / 5.0 + i * 2, Softly(p, x, y, r));
        }
        LuckyCat(p, n, w, h, low);
        Frozen("ledge", p, w, h, p =>
        {
            // Coins lie in small piles on the ledge.
            var list = ((int, int)[])(h < 60 ? [(10, 1), (88, 1), (w - 7, 2)] : [(9, 2), (17, 4), (25, 1), (60, 1), (68, 3), (76, 2)]);
            for (var i = 0; i < list.Length; i++)
            {
                var (x, k) = list[i];
                for (var j = 0; j < k; j++)
                {
                    var a = x - 3 + Round(Bits(i, j + 2) * 2 - 1);
                    var y = low - 2 - j * 2;
                    p.Box(a + 1, y, 5, 1, Tone.E7);
                    p.Box(a, y + 1, 7, 1, Tone.E6);
                    p.Box(a + 5, y + 1, 2, 1, Tone.E2);
                    p.Put(a, y + 1, Tone.E2);
                    p.Put(a + 3, y + 1, Tone.E2);
                }
            }
            for (var y = low; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                    p.Put(x, y, y == low ? Tone.E1 : y == low + 1 ? Tone.E2 : y == low + 2 ? Tone.E4 : Noise(x / 9.0, y * 0.8) + (y - low) * 0.06 > 0.68 ? Tone.E4 : Mod(x + 20, 46) < 1 ? Tone.E4 : Tone.E3);
            }
        });
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(96, 0.1, 0), (w - 60, 0.52, 34), (w - 4, 0.3, 60), (40, 0.72, 80)])
        {
            var q = Mod(n + o, 96);
            if (q < 18) Glint(p, x, y * h, 3.4 * Math.Sin(q / 18 * Math.PI), Tone.E7, Tone.E0);
        }
    }

    // Inugami: a holy rope with tassels and folded paper, hung low through a wood in the snow.
    internal static void Spiritdog(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 0.9 - 0.2 + 0.09 * Sine(x / 18.0 + n / 45.0 + y / 9.0);
            return Ramp(Clamp(q), [Tone.None, Tone.None, Tone.E2, Tone.E2, Tone.E1], x, y, 1);
        });
        Frozen("wood 2", p, w, h, p =>
        {
            for (var i = 0; i < 24; i++)
            {
                var x = i * 6 + Bits(i, 1) * 4;
                var t = (16 + Bits(i, 2) * 16) * K;
                Pine(p, x, h - 6, t, t * 0.42, Tone.E3, Tone.F4, Tone.E2);
            }
            for (var x = 0; x < w; x++)
            {
                for (var y = h - 14; y < h; y++)
                {
                    if ((y - h + 14) / 14.0 > Grain(x, y) * 1.1) p.Put(x, y, Tone.E2);
                }
            }
            foreach (var (x, t) in (ReadOnlySpan<(int, int)>)[(2, 30), (w - 34, 37), (w - 47, 22), (w - 3, 62), (w - 17, 46), (70, 17), (49, 14)])
                Pine(p, x, h + 2, t * K, t * 0.44 * K, Tone.E5, Tone.E4, Tone.E1);
        });
        // The rope hangs low across the whole picture: slim, of twisted straw, with tassels and folded paper that stir in the wind.
        var small = h < 60;
        var low = small ? 28.6 : 50.5;
        double Y(int x)
        {
            var u = (double)x / w - 0.36;
            return low - (u > 0 ? (small ? 15 : 27) * Math.Pow(u / 0.64, 1.75) : (small ? 2 : 4) * Math.Pow(-u / 0.36, 1.6)) + 0.5 * Math.Sin(n / 19.0 + x / 40.0);
        }
        double Wide(int x) => (small ? 1.9 : 2.3) + (small ? 0.2 : 0.5) * Math.Sin(Math.PI * Clamp((double)x / w));
        ReadOnlySpan<int> list = [2, 38, 72, 103, 131];
        for (var i = 0; i < list.Length; i++)
        {
            var x = list[i];
            var y = Y(x) + Wide(x);
            var l = 11 * K;
            var a = 0.8 * Math.Sin(n / 11.0 + i * 1.3 + 1);
            var so = Softly(p, x, y + 4, 4);
            for (var v = 0; v < l; v++)
            {
                var q = v / l;
                var W = 1.3 + q * 2.2;
                for (var u = -Round(W); u <= Round(W); u++)
                {
                    if (v < l - 1 - 2 * Hash(u + 9, i)) p.Put(x + u + a * q, y + v, v < 2 ? Tone.E9 : Mod(u, 2) != 0 ? (u < 0 ? Tone.E8 : Tone.E9) : u < 1 ? Tone.E7 : Tone.E8, so);
                }
            }
        }
        // Paper, folded in a zigzag.
        ReadOnlySpan<int> list2 = [19, 55, 89, 117];
        for (var i = 0; i < list2.Length; i++)
        {
            var x = list2[i];
            var y = Round(Y(x) + Wide(x)) - 1;
            var a = 1.3 * Math.Sin(n / 12.0 + i * 1.6);
            var so = Softly(p, x, y + 9, 5);
            for (var v = 0; v < PAPER.Length; v++)
            {
                var row = PAPER[v];
                var X = Round(x - 5 + a * v / 17);
                for (var c = 0; c < 10; c++)
                {
                    if (row[c] != '.') p.Put(X + c, y + v, row[c] switch { 'w' => Tone.E0, 'l' => Tone.E1, 'h' => Tone.E2, 'g' => Tone.E3, 'd' => Tone.E4, _ => Tone.None }, so);
                }
            }
        }
        for (var x = 0; x < w; x++)
        {
            var y = Y(x);
            var g = Y(x + 1) - y;
            var W = Wide(x);
            var R = W * Math.Sqrt(1 + g * g);
            var a = x - g * 6;
            for (var v = -Round(R); v <= Round(R); v++)
            {
                var q = v / R;
                var s = Mod(a + v * 1.25 + q * q * 1.5, 9) / 9;
                if (Math.Abs(q) > 0.93 && (s < 0.12 || s > 0.86)) continue;
                p.Put(x, y + v, s > 0.88 ? Tone.E9 : Ramp(Clamp(0.7 - q * 0.42 - Math.Abs(s - 0.4) * 0.5), [Tone.E9, Tone.E8, Tone.E8, Tone.E7, Tone.E7], x, v + 8, 0.6));
            }
        }
        for (var i = 0; i < 40; i++)
        {
            var near = i % 6 == 0;
            var q = Mod(n * (near ? 0.8 : 0.4) + Bits(i, 2) * h, h);
            var x = Mod(Bits(i, 1) * w - n * 0.14 + 3 * Math.Sin(q / 9 + i), w);
            p.Box(x, q, near ? 2 : 1, near ? 2 : 1, Tone.E0);
        }
    }

    // Awooo: a sky full of stars over the ridges, and a wolf that rests on a rock in the moonlight.
    internal static void Wolfnight(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.76 : 1;
        var T = Still<Tone>(p, "sky", w, h, (x, y) =>
        {
            var d = (x * 0.42 + y * 1 - h * 0.98) / 17;
            var b = Math.Exp(-d * d);
            var q = b * (0.3 + 0.85 * Noise(x / 9.0, y / 7.0)) + 0.16 * Noise(x / 21.0, y / 15.0);
            return b > 0.25 && Hash(x * 1.7 + 0.3, y + 0.6) < b * 0.1 ? (Hash(x, y + 9) > 0.6 ? Tone.E1 : Tone.E2) : Ramp(Clamp(q), [Tone.None, Tone.E5, Tone.E4, Tone.E9, Tone.E3], x, y, 1);
        });
        Pixels(p, w, h, (x, y) => T[y * w + x]);
        Twinkle(p, n, w, h * 0.4, 64, [Tone.E0, Tone.E1, Tone.E2, Tone.E3], 71);
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(w - 60, 0.1, 0), (w - 6, 0.12, 36), (w - 50, 0.24, 66), (22, 0.62, 50)])
        {
            var q = Mod(n + o, 92);
            if (q < 28) Glint(p, x, y * h, 4.4 * Math.Sin(q / 28 * Math.PI), Tone.E1, Tone.E0);
        }
        var s = Mod(n, 150);
        if (s < 15)
            for (var k = 0; k < 18; k++) p.Put(w - 4 - s * 6 + k, 3 + s * 2.6 - k * 0.44, k < 3 ? Tone.E0 : k < 8 ? Tone.E1 : Tone.E3);
        var mx = w - 21;
        var my = h * 0.2;
        Halo(p, mx, my, 22, [Tone.E5, Tone.E4, Tone.E4]);
        Form(p, mx, my, 9, 0, (u, v, _, _) =>
        {
            var d = Dist(u, v);
            if (d > 8) return Tone.None;
            foreach (var (a, b, r) in (ReadOnlySpan<(int, int, double)>)[(-2, -3, 1.8), (3, 0, 2.2), (-3, 3, 1.5), (2, 5, 1.2)])
            {
                if (Dist(u - a, v - b) < r) return Tone.E1;
            }
            return d > 6.6 && u + v > 3 ? Tone.E1 : Tone.E0;
        });
        Frozen("ridge 1", p, w, h, p =>
        {
            Bank(p, w, h, x => h - 26 * K - 10 * K * Math.Abs(Math.Sin(x / 19 + 0.6)) - 4 * Noise(x / 5, 2) - 6 * K * Clamp((x - 70) / 60), [Tone.E5, Tone.E5, Tone.E5, Tone.E4, Tone.E3, Tone.E2], 17);
            for (var i = 0; i < 30; i++)
            {
                var x = i * 4.8 + Bits(i, 1) * 3;
                Pine(p, x, h - 14 * K + 3 * Math.Sin(x / 13), (7 + Bits(i, 2) * 7) * K, 6, Tone.E5, Tone.E4, Tone.E4);
            }
        });
        double R2(double x) => h - 15 * K + 3 * Math.Sin(x / 13 + 1);
        Frozen("ridge 2", p, w, h, p =>
        {
            Bank(p, w, h, R2, [Tone.E6, Tone.E6, Tone.E5], 10);
            for (var i = 0; i < 24; i++)
            {
                var x = i * 6 + Bits(i, 4) * 5;
                Pine(p, x, R2(x) + 5, (9 + Bits(i, 5) * 9) * K, 8, Tone.E6, Tone.E5, Tone.E4);
            }
        });
        double R3(double x) => h - 6 * K + 2 * Math.Sin(x / 9 + 2);
        Frozen("ridge 3", p, w, h, p =>
        {
            Bank(p, w, h, R3, [Tone.E7, Tone.E7, Tone.E6], 7);
            for (var i = 0; i < 20; i++)
            {
                var x = i * 7.3 + Bits(i, 7) * 5;
                if (x < w - 62) Pine(p, x, h + 2, (11 + Bits(i, 8) * 10) * K, 9, Tone.E7, Tone.E6, Tone.E5);
            }
        });
        // The rock, and the wolf that rests on it. Its back rises and sinks as it breathes, and its bushy tail wags, slow and lazy.
        var top = h - (h < 60 ? 6 : 12);
        var X = w - 50;
        Frozen("rock", p, w, h, p =>
        {
            for (var y = 0; y < h; y++)
            {
                for (var x = 60; x < w; x++)
                {
                    var q = 1.28 - Dist((x - w + 26) / 46.0, (double)(y - top + 11) / (h < 60 ? 22 : 30)) + 0.34 * (Noise(x / 13.0, y / 3.4) - 0.5);
                    if (q > 0.3) p.Put(x, y, Ramp(Clamp(q - 0.3), [Tone.None, Tone.E5, Tone.E6, Tone.E6, Tone.E6], x, y, 1));
                }
            }
            for (var x = X - 16; x < w; x++)
            {
                var l = X - 3 - x;
                var y0 = Round(top + (l > 0 ? Math.Pow(l / 13.0, 1.5) * 13 + 2 * Noise(x / 2.0, 5) : 0));
                for (var y = y0; y < h; y++)
                {
                    var d = y - y0;
                    var c = Noise(x / 5.0 + y / 7.0, y / 3.0 + 20);
                    p.Put(x, y, d < 1 ? (Hash(x, 4) > 0.3 ? Tone.E3 : Tone.E2) : d < 3 ? Tone.E4 : c > 0.6 - (d < 6 ? 0.2 : 0) ? Tone.E5 : c > 0.28 ? Tone.E6 : Tone.E7);
                }
            }
        });
        var air = 1.5 * (0.5 + 0.5 * Math.Sin(n / 7.6));
        Func<char, Tone> F = c2 => c2 switch { 'a' => Tone.E1, 'b' => Tone.E2, 'c' => Tone.E3, 'd' => Tone.E4, 'k' => Tone.E7, _ => Tone.None };
        {
            // The tail goes up behind its back. The tip follows a little later than the root.
            const int count = 12;
            Span<(double X, double Y, double Wide)> tail = stackalloc (double, double, double)[count + 1];
            var (x, y) = (X + 38.5, top - 7.0);
            for (var i = 0; i <= count; i++)
            {
                var t = (double)i / count;
                tail[i] = (x, y, 2 + 2.6 * Math.Pow(Math.Sin(Math.PI * Math.Pow(t, 0.9) * 0.97), 0.8) - 1.4 * t * t * t);
                var angle = -0.85 - 1.6 * t + (0.05 + 0.42 * t) * Math.Sin(n / 8.0 - t * 1.1);
                x += Math.Cos(angle) * 2;
                y += Math.Sin(angle) * 2;
            }
            var (left, right) = ((int)X + 32, Math.Min(w - 1, X + 64));
            for (var v = Math.Max(0, top - 36); v < top; v++)
            {
                for (var u = left; u <= right; u++)
                {
                    var (best, side, along) = (9.0, 0.0, 0.0);
                    for (var i = 0; i < count; i++)
                    {
                        var (ax, ay, wide) = tail[i];
                        var (bx, by) = (tail[i + 1].X - ax, tail[i + 1].Y - ay);
                        var q = Clamp(((u - ax) * bx + (v - ay) * by) / 4);
                        var away = Dist(u - ax - bx * q, v - ay - by * q) / (wide + (tail[i + 1].Wide - wide) * q);
                        if (away >= best) continue;
                        best = away;
                        side = ((u - ax) * by - (v - ay) * bx) / 2 / wide;
                        along = (i + q) / count;
                    }
                    // Tufts of fur along the edge.
                    if (best > 0.94 + 0.14 * Math.Sin(along * 26 + (side > 0 ? 2 : 0))) continue;
                    // Lit by the moon from the left, with a pale tip.
                    var l = 0.5 + side * 0.42 + (along > 0.74 + side * 0.06 ? 0.3 : 0) - (along < 0.2 ? 0.1 : 0) - (Math.Abs(side + 0.15 - 0.2 * Math.Sin(along * 13)) < 0.12 ? 0.14 : 0);
                    p.Put(u, v, Ramp(Clamp(l), [Tone.E4, Tone.E4, Tone.E3, Tone.E3, Tone.E2, Tone.E1], u, v, 0.15));
                }
            }
        }
        for (var u = 0; u < 45; u++)
        {
            var up = u > 18 && u < 42 ? Round(air * Math.Sin((u - 18) / 24.0 * Math.PI)) : 0;
            for (var v = -up; v < WOLF.Length; v++)
            {
                var t = F(WOLF[v < 13 ? Math.Min(13, v + up) : v][u]);
                if (t != Tone.None) p.Put(X + u, top - 24 + v, t);
            }
        }
    }

    // Dragonkin: scales as far as you can see, light runs over them, and one golden eye opens.
    internal static void Dragonhide(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        var ex = w - 33;
        var ey = h * 0.6;
        var A = -0.22;
        var C = Math.Cos(A);
        var S = Math.Sin(A);
        var W = 16;
        var H = 8;
        // For every pixel how light it is, and the row of its scale. The scales bend around the eye.
        var T = Still<(double, int, bool)>(p, "hide", w, h, (x, y) =>
        {
            var dx = x - ex;
            var dy = y - ey;
            var d = Dist(dx, dy * 1.3);
            var b = 9 * Math.Exp(-Square(d - 8) / 700);
            var X = x + dx / (d + 1) * -b;
            var Y = y + dy / (d + 1) * -b * 1.2;
            var u0 = X * C + Y * S;
            var v0 = Y * C - X * S + 60;
            for (var j = Floor(v0 / H) - 2; j <= v0 / H; j++)
            {
                var o = Mod(j, 2) != 0 ? W / 2.0 : 0;
                var i = Round((u0 - o) / W);
                var u = (u0 - o - i * W) / (W / 2.0);
                var v = (v0 - j * H) / (H * 1.95);
                var e = 1 - Math.Pow(Math.Abs(u), 2.1) - v;
                if (v >= 0 && e > 0)
                {
                    var up = (v0 - (j - 1) * H) / (H * 1.95);
                    var o2 = Mod(j - 1, 2) != 0 ? W / 2.0 : 0;
                    var i2 = Round((u0 - o2) / W);
                    var U = (u0 - o2 - i2 * W) / (W / 2.0);
                    var under = up - (1 - Math.Pow(Math.Abs(U), 2.1));
                    return (e < 0.13 ? 0.95 : under < 0.16 ? -0.5 : 0.52 - u * 0.24 + (Math.Abs(u) < 0.13 ? 0.16 : 0) - e * 0.22 + (Hash(i, j) - 0.5) * 0.16, i * 3 + j, under < 0.1);
                }
            }
            return (-0.6, 0, true);
        });
        // The light: how bright each place is, and when the sweep comes by.
        var U = Still<(double, double, double, double, double)>(p, "hide light", w, h, (x, y) =>
        {
            var (b, id, gap) = T[y * w + x];
            var L = 0.3 + 0.22 * Math.Sin((x + y * 1.5) / 31 - 2.6) + 0.12 * x / w;
            var d = Dist(x - ex, (y - ey) * 1.3);
            return (b + 0.42, L * 0.92 + 0.3, (x * 0.8 + y) / 27 + id * 0.05, gap ? 1.05 - d / 58 : 0, gap && d < 70 ? id * 2.1 : -1);
        });
        var Z = new List<double>();
        for (var i = 0; i < 64; i++) Z.Add(0.193 * Math.Pow(Math.Max(0, Math.Cos(i / 64.0 * 2 * Math.PI)), 6));
        var go = n * 1.1 / 27;
        var beat = 0.775 + 0.225 * Math.Sin(n / 11.0);
        Tone[] HT = [Tone.E6, Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0];
        for (int y = 0, i = 0; y < h; y++)
        {
            for (var x = 0; x < w; x++, i++)
            {
                var (b, L, f, g, id) = U[i];
                if (id >= 0)
                {
                    var q2 = g * beat + 0.3 * Math.Sin(id + n / 13.0);
                    p.Put(x, y, q2 > 0.72 ? Tone.E8 : q2 > 0.45 ? Tone.D8 : Tone.E6);
                }
                else if (T[i].Item3) p.Put(x, y, Tone.E6);
                else p.Put(x, y, Ramp(Clamp(b * (L + Z[Floor((f - go) * 10.186) & 63]) - 0.06, 0, 0.99), HT, x, y, 0.4));
            }
        }
        Frozen("horns 2", p, w, h, p =>
        {
            foreach (var (u, v, l, a) in (ReadOnlySpan<(int, int, int, double)>)[(-22, -7, 7, -2.5), (-14, -12, 9, -2.2), (-4, -16, 12, -1.9), (8, -18, 14, -1.55), (21, -18, 13, -1.25)])
            {
                var x = ex + u * K;
                var y = ey + v * K;
                var L = l * K;
                Form(p, x + Math.Cos(a + 0.25) * L * 0.4, y + Math.Sin(a + 0.25) * L * 0.4, L * 0.75, a + 0.25, (U, V, X, Y) =>
                {
                    var q = Clamp(U / L + 0.5);
                    var R = (1 - q) * L * 0.38 + 0.4;
                    var V2 = V + q * q * 2.4;
                    if (U < -L * 0.5 || U > L * 0.5 || Math.Abs(V2) > R) return Tone.None;
                    return q < 0.12 ? Tone.E5 : Mod(U, 4) < 1 && V2 > -R * 0.3 ? Tone.E2 : Ramp(Clamp(0.52 - V2 / R * 0.42 + q * 0.22), [Tone.E4, Tone.E2, Tone.E1, Tone.E9], X, Y, 0.7);
                });
            }
        });
        var q = Mod(n, 124);
        var open = q < 6 ? q / 6 : q > 116 ? (124 - q) / 8 : q > 54 && q < 59 ? 0.25 : 1;
        var look = 2.6 * Math.Sin(Floor(n / 34.0) * 1.9);
        var slit = 2.1 + 0.9 * Math.Sin(n / 21.0);
        Halo(p, ex, ey, 31 * K, [open > 0.5 ? Tone.E8 : Tone.E4], 0.62);
        Form(p, ex, ey, 24 * K, -0.16, (u, v, x, y) =>
        {
            u /= K;
            v /= K;
            var e = 1 - Square(u / 19);
            if (Math.Abs(u) > 23 || Math.Abs(v) > 16) return Tone.None;
            var top = e > 0 ? -9.5 * Math.Pow(e, 0.7) : 0;
            var low = e > 0 ? 7.5 * Math.Pow(e, 0.8) : 0;
            var t = top * open + (1 - open) * 4;
            var E = 4.6 * Clamp(1.15 - Math.Abs(u) / 26);
            if (v < t)
                return v > t - 1.3 ? Tone.E6 : v > t - E - 1.2 ? (Mod(u + 40, 5) < 1 ? Tone.E5 : v < t - E * 0.75 ? Tone.E1 : v < t - E * 0.4 ? Tone.E2 : Tone.E3) : v > t - E - 2.4 ? Tone.E6 : Tone.None;
            if (v > low) return v < low + 1.2 ? Tone.E6 : v < low + E * 0.8 ? (Mod(u + 40, 5) < 1 ? Tone.E5 : v < low + 2.4 ? Tone.E2 : Tone.E4) : v < low + E * 0.8 + 1 ? Tone.E6 : Tone.None;
            if (e <= 0) return Tone.None;
            var X = u - look;
            var r = Dist(X, v + 1);
            var P = slit * Math.Sqrt(Math.Max(0, 1 - Square((v + 1) / 10)));
            if (Math.Abs(X) < P) return Tone.E6;
            if (v < t + 2.2) return Tone.D8;
            if (r > 15) return Tone.D8;
            return Ramp(Clamp(1.02 - r / 15 + 0.16 * Math.Sin(Math.Atan2(v + 1, X) * 13) + (v > 2 ? 0.1 : 0)), [Tone.E8, Tone.E8, Tone.E7, Tone.E7, Tone.E9], x, y, 0.5);
        });
        if (open == 1)
        {
            p.Box(ex - 6 * K + look, ey - 5 * K, 3, 2, Tone.S);
            p.Put(ex - 7 * K + look, ey - 3 * K, Tone.S);
            p.Put(ex + 5 * K + look, ey + 3 * K, Tone.S);
        }
        for (var i = 0; i < 26; i++)
        {
            var q3 = Mod(n * (0.5 + 0.5 * Bits(i, 3)) + i * 11, h + 8);
            var x = Bits(i, 1) * w + 5 * Math.Sin(q3 / 9 + i);
            var y = h + 2 - q3;
            p.Put(x, y, q3 > h * 0.7 ? Tone.E8 : i % 3 != 0 ? Tone.E7 : Tone.E9);
            if (i % 7 == 0) Glint(p, x, y, Mod(n + i * 4, 18) < 9 ? 1 : 0, Tone.E7, Tone.E9);
        }
    }

    // Foxfire: blue flames come over a lake at night, one after the other. A fox waits for them on the shore.
    internal static void Foxlake(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.8 : 1;
        var sea = h - Round(19 * K);
        Pixels(p, w, sea, (x, y) => Ramp(Clamp((double)y / sea * 1.05 - 0.22 + 0.24 * ((double)x / w - 0.4)), [Tone.None, Tone.None, Tone.E6, Tone.E5, Tone.E4], x, y, 1));
        Twinkle(p, n, w, sea * 0.8, 40, [Tone.E1, Tone.E2, Tone.E3, Tone.E4], 91);
        Frozen("far shore", p, w, h, p =>
        {
            for (var x = 0; x < w; x++)
            {
                var t = (5 + 9 * Math.Abs(Math.Sin(x / 27.0 + 0.5)) + 2 * Noise(x / 4.0, 1)) * K;
                var u = (2 + 4 * Noise(x / 2.5, 5) + (x % 4 == 0 ? 2 : 0)) * K;
                for (var v = 0; v < t; v++) p.Put(x, sea - v, v > t - 2 ? Tone.E5 : v < 4 && Grain(x, v) > v / 4.0 ? Tone.E4 : Tone.E6);
                p.Box(x, sea - u, 1, u, Tone.E7);
            }
        });
        var WA = Cloth(p, "water", 8, 1);
        for (var y = sea; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var z = (double)(y - sea) / (h - sea);
                var q = At(WA, x + n * 0.16 * (y % 2 != 0 ? 1 : -1) + y * 37, y + n / 30.0);
                p.Put(x, y, q > 0.84 ? Tone.E4 : q + (1 - z) * 0.35 > 0.72 ? Tone.E5 : q > 0.3 ? Tone.E6 : Tone.E7);
            }
        }
        p.Box(0, sea, w, 1, Tone.E4);
        {
            var x = 72;
            var b2 = sea + 3;
            p.Box(x - 7, b2 - 13 * K, 15, 1, Tone.E8);
            p.Box(x - 6, b2 - 13 * K + 1, 13, 1, Tone.E9);
            p.Box(x - 5, b2 - 9 * K, 11, 1, Tone.E9);
            p.Box(x - 4, b2 - 12 * K, 2, 12 * K, Tone.E9);
            p.Box(x + 3, b2 - 12 * K, 2, 12 * K, Tone.E9);
            for (var v = 0; v < 6; v++)
            {
                if (v % 2 == (n >> 3) % 2)
                {
                    p.Box(x - 4 + v % 3, b2 + 1 + v, 2, 1, Tone.E9);
                    p.Box(x + 3 - v % 3, b2 + 1 + v, 2, 1, Tone.E9);
                }
            }
        }
        void Flame(double x, double y, double r, int i, Tone so = Tone.None)
        {
            var T = n / 3.2 + i * 5;
            if (so == Tone.None) Halo(p, x, y, r * 2.5, [Tone.E5, Tone.E4, Tone.E3]);
            Form(p, x, y - r * 0.5, r * 2.2, 0, (u, v, _, _) =>
            {
                var V = v / r - 0.5;
                var up = Clamp((0.4 - V) / 2.2);
                var b = up * up * 1.1 * Math.Sin(n / 5.0 - up * 3 + i) * r;
                var q = V > 0 ? Math.Sqrt(Math.Max(0, 1 - V * V)) : Math.Pow(Clamp(1 + V / 1.9), 0.85) * (0.86 + 0.34 * Noise(v / 2.2 + T, u < b ? 3 : 8));
                var W = q * r * 0.86;
                if (V > 1 || Math.Abs(u - b) > W) return Tone.None;
                var c = Dist((u - b * 0.6) / (r * 0.8), (V - 0.26) / (V < 0.26 ? 1.25 : 0.72));
                return c < 0.42 ? Tone.E0 : c < 0.68 ? Tone.E1 : c < 0.95 ? Tone.E2 : Tone.E3;
            }, so);
        }
        var F = Map<(int, double, double), (double, double, double, int)>([(50, 0.74, 2.2), (60, 0.735, 2.8), (86, 0.715, 3.6), (101, 0.5, 5.2), (w - 17, 0.29, 7.6), (w - 12, 0.63, 5.6)], (q2, i) =>
        {
            var (x, y, r) = q2;
            return (x + 2.4 * Math.Sin(n / 21.0 + i * 1.9), y * h + 2.2 * Math.Sin(n / 11.0 + i * 1.4), r * (h < 60 ? 0.82 : 1), i);
        });
        foreach (var (x, _, r, i) in F)
        {
            for (var v = 1; v < h - sea; v++)
            {
                var q = 1 - (double)v / (h - sea + 4);
                var W2 = r * (0.5 + 0.7 * Noise(v * 0.8 - n / 4.0, i * 3)) * (0.6 + v / 22.0);
                var o = 1.6 * Math.Sin(v * 1.1 + n / 4.0 + i);
                if (v % 3 != 2) p.Box(x - W2 + o, sea + v, W2 * 2, 1, q > 0.66 && r > 4 ? Tone.E2 : q > 0.35 ? Tone.E3 : Tone.E4);
                if (v < 8 && r > 4 && v % 3 == 0) p.Box(x - W2 * 0.4 + o, sea + v, W2 * 0.8, 1, Tone.E1);
            }
        }
        foreach (var (x, y, r, i) in F) Flame(x, y, r, i, Softly(p, x, y, r * 0.8));
        for (var i = 0; i < 26; i++)
        {
            var (x, y, r, _) = F[i % 6];
            var q = Mod(n * 0.8 + i * 13, 44);
            var X = x + (Bits(i, 2) - 0.5) * r * 2.4 + 2 * Math.Sin(q / 5 + i);
            var Y = y - r - q * 0.6;
            if (q < 36) p.Put(X, Y, q < 16 ? Tone.E1 : q < 28 ? Tone.E2 : Tone.E3);
        }
        // The shore, grass, and the fox with its tails.
        for (var x = 0; x < 52; x++)
        {
            var y0 = h - 7.5 * K * Math.Sqrt(Clamp(1 - x / 52.0)) - Noise(x / 3.0, 4) * 2;
            for (var y = Round(y0); y < h; y++) p.Put(x, y, y < y0 + 1 ? Tone.E4 : y < y0 + 3 && Grain(x, y) > 0.4 ? Tone.E5 : Tone.E7);
        }
        var fx = 25;
        var fy = h - 6.5 * K;
        Tone[] O = [Tone.E9, Tone.E9, Tone.E8, Tone.E8];
        Tone[] W = [Tone.E2, Tone.E1, Tone.E0, Tone.E0];
        var b = 0.4 * Math.Sin(n / 10.0);
        for (var k = 0; k < 5; k++)
        {
            var a0 = -3.25 + k * 0.4;
            var x = fx - 4 * K;
            var y = fy - 3 * K;
            var a = a0;
            for (var q = 0; q < 17; q++)
            {
                a += 0.055 + 0.05 * Math.Sin(n / 9.0 - q * 0.35 + k * 0.9);
                x += Math.Cos(a) * 1.15 * K;
                y += Math.Sin(a) * 1.15 * K;
                var r = (1.2 + 2.5 * Math.Sin(Math.PI * Math.Pow(Clamp(q / 17.0 + 0.04), 0.9))) * K;
                p.Disc(x - 0.8, y + 0.8, r, q > 11 ? Tone.E3 : Tone.D9);
                Ball(p, x, y, r, r, q > 11 ? W : O, 0.4, -0.6);
            }
        }
        Ball(p, fx - 2 * K, fy - 4 * K, 6 * K, 5.4 * K, O, 0.5, -0.6);
        Limb(p, fx + 1 * K, fy - 5 * K, fx + 4 * K, fy - 12 * K, 4.4 * K, 3.4 * K, O, 0.6, -0.5);
        Limb(p, fx + 3.4 * K, fy - 4 * K, fx + 5.6 * K, fy - 9 * K, 2 * K, 2.2 * K, W, 0.6, -0.5);
        foreach (var u in (ReadOnlySpan<int>)[2, 5])
        {
            p.Box(fx + u * K, fy - 4 * K, 2, 5 * K, Tone.E8);
            p.Box(fx + u * K, fy + 0.5, 3, 1, Tone.D9);
        }
        {
            var x = fx + 6 * K;
            var y = fy - 15.5 * K + b;
            var r = 5 * K;
            ReadOnlySpan<(double, double)> list = [(-0.55, -0.2), (0.35, 0.22)];
            for (var i = 0; i < list.Length; i++)
            {
                var (u, a) = list[i];
                Form(p, x + u * r, y - r * 0.95, r * 1.1, a, (U, V, _, _) =>
                {
                    var q = (V + r * 0.9) / (r * 1.4);
                    return q < 0 || q > 1 || Math.Abs(U) > q * r * 0.42 ? Tone.None : q < 0.3 ? Tone.D9 : i != 0 && Math.Abs(U) < q * r * 0.18 ? Tone.E1 : i != 0 ? Tone.E8 : Tone.E9;
                });
            }
            Ball(p, x, y, r * 1.08, r * 0.9, O, 0.5, -0.6);
            Limb(p, x + r * 0.3, y + r * 0.25, x + r * 1.5, y + r * 0.45, r * 0.52, r * 0.22, W, 0.3, -0.7);
            Limb(p, x, y - r * 0.1, x + r * 1.35, y + r * 0.22, r * 0.5, r * 0.18, O, 0.3, -0.8);
            p.Box(x + r * 1.6, y + r * 0.2, 2, 1, Tone.E7);
            if (Mod(n, 80) < 4) p.Box(x + r * 0.2, y, 2, 1, Tone.E7);
            else p.Box(x + r * 0.3, y - 1, 1, 2, Tone.E7);
        }
        for (var i = 0; i < 15; i++)
        {
            var x = 1 + i * 3.4;
            var l = (5 + 6 * Bits(i, 6)) * K * (x > 14 && x < 38 ? 0.55 : 1);
            var a = 0.12 * Math.Sin(n / 12.0 + i);
            for (var v = 0; v < l; v++) p.Put(x + a * v + (Bits(i, 7) - 0.5) * v * v * 0.05, h - 1 - v, v > l * 0.6 ? Tone.E4 : Tone.E5);
        }
    }

    // Oni: a carved mask in the smoke. Its eyes glow, and its hair is fire.
    internal static void Onimask(PopCanvas p, int n, int w, int h)
    {
        var cx = w - 33;
        var cy = h * 0.55;
        var s = (h < 60 ? 15.6 : 20.5) / 20;
        var FAR = Still<double>(p, "oni", w, h, (x, y) => 1.02 - Dist((x - cx) / 80.0, (y - cy) / 56));
        Pixels(p, w, h, (x, y) =>
        {
            var q = FAR[y * w + x] + 0.1 * Sine(x / 12.0 + n / 23.0 + y / 9.0);
            return q > 0 ? Ramp(Clamp(q * 0.8), [Tone.None, Tone.E6, Tone.E5, Tone.E5, Tone.E4], x, y, 1) : Tone.None;
        });
        // Clouds with a curl, as on old prints.
        void Kumo(double x, double y, double r, (Tone, Tone, Tone, Tone) q2, int m)
        {
            var (dark, mid, lite, line) = q2;
            Stamp(p, $"kumo {Round(r * 2)},{m},{line},{dark}", x, y, r, (u, v) =>
            {
                var X = u + 40;
                var Y = v + 40;
                u *= m;
                var d = Dist(u, v) / r;
                if (d > 1) return Tone.None;
                var g = Math.Atan2(v, u);
                var q = Mod(d * 2.1 - g / 6.283 + 0.1, 1);
                if (d > 1 - 1.1 / r) return v > r * 0.35 ? Tone.None : line == Tone.E3 && u * m < -r * 0.1 && v < -r * 0.3 ? Tone.E2 : line;
                if (q < 0.17 * (0.6 + 6 / r) && d > 0.12) return line;
                return Ramp(Clamp(0.5 - v / r * 0.42 - u / r * 0.2), [dark, mid, lite], X, Y, 0.8);
            }, Softly(p, x, y, r));
        }
        void BankK(double y, (Tone, Tone, Tone, Tone) T, int gap, double r, double v, int o)
        {
            for (var i = -1; i * gap < w + gap * 2; i++)
            {
                var k = i - Floor(n * v / gap);
                var x = i * gap + Mod(n * v, gap) - gap;
                var R = Round(r * (1.5 + Bits(k, o))) / 2.0;
                Kumo(x, y + (Bits(k, o + 1) - 0.5) * 7 + 0.8 * Math.Sin(n / 15.0 + k), R, T, Mod(k, 2) != 0 ? 1 : -1);
            }
        }
        BankK(h - 12 * s, (Tone.E6, Tone.E6, Tone.E5, Tone.E4), 15, 10 * s, 0.1, 3);
        BankK(4, (Tone.E6, Tone.E6, Tone.E5, Tone.E4), 27, 8 * s, -0.07, 7);
        for (var i = 0; i < 15; i++)
        {
            var g = -Math.PI * (0.02 + i / 14.0 * 0.96) + 0.05;
            var L = (15 + 9 * Bits(i, 2) + 3 * Math.Sin(n / 5.0 + i * 2.2)) * s;
            var bx = cx + Math.Cos(g) * 14 * s;
            var by = cy - 1 * s + Math.Sin(g) * 13 * s;
            for (var k = 0; k <= 11; k++)
            {
                var q = k / 11.0;
                var a = 2.2 * s * Math.Sin(n / 4.4 - q * 4 + i * 1.7) * q;
                var r = (5.2 * (1 - q) + 0.4) * s;
                var x = bx + Math.Cos(g) * L * q - Math.Sin(g) * a;
                var y = by + Math.Sin(g) * L * q * 0.9 + Math.Cos(g) * a - q * q * 5 * s;
                p.Disc(x, y, r, q > 0.75 ? Tone.E5 : q > 0.42 ? Tone.E4 : i % 3 != 0 ? Tone.E3 : Tone.E2);
            }
        }
        Frozen("horns", p, w, h, p =>
        {
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                (double, int, double)[] P = [(8, -12, 4.6), (13, -17, 4.2), (16.5, -23, 3.3), (17, -29, 2.1), (15.5, -34, 0.8)];
                var list = P[1..];
                for (var i = 0; i < list.Length; i++)
                {
                    var (x, y, r) = list[i];
                    var (X, Y, R) = P[i];
                    for (var k = 0; k <= 7; k++)
                    {
                        var q = k / 7.0;
                        var a = X + (x - X) * q;
                        var b = Y + (y - Y) * q;
                        var c = R + (r - R) * q;
                        Ball(p, cx + m * a * s, cy + b * s, c * s, c * s, k == 3 && i < 3 ? [Tone.E9, Tone.E9, Tone.E1] : [Tone.E9, Tone.E1, Tone.E0, Tone.E0], -0.6, -0.4);
                    }
                }
            }
        });
        Tone[] M = [Tone.E5, Tone.E4, Tone.E3, Tone.E3, Tone.E2];
        // The mask never moves, and neither do its eyes. Only the fire around it does.
        Frozen("mask", p, w, h, p =>
        {
            Form(p, cx, cy, 23 * s, 0, (u, v, x, y) =>
            {
                u /= s;
                v /= s;
                var U = Math.Abs(u);
                var J = 18 - Math.Max(0, v - 5) * 0.46;
                if (Math.Pow(U / 18, 2.7) + Math.Pow(Math.Abs(v - 1) / 18.5, 2.7) > 1 || U > J) return Tone.None;
                var l = 0.56 - u / 18 * 0.26 - v / 19 * 0.26;
                var bv = -3.6 - (U - 3) * 0.42;
                var E = v - (0.2 - (U - 8) * 0.36);
                if (U > 2.4 && U < 14.5 && v > bv - 4.4 && v < bv) return v < bv - 3.2 ? Tone.E2 : v < bv - 1.6 ? Tone.E3 : Tone.E4;
                if (U > 2.6 && U < 14 && v >= bv && v < bv + 1.4) return Tone.E7;
                if (U > 2.2 && U < 14.5 && E > 0 && E < 4.6 - Math.Abs(U - 8) * 0.3) return Tone.E4;
                if (U < 2.4 && v > -11 && v < -3 && Math.Abs(U - 1.3) < 0.6) return Tone.E5;
                if (v < -9 && v > -13 && U < 11 && Math.Abs(v + 11 + 0.5 * Math.Cos(u / 2.4)) < 0.6) return Tone.E4;
                var N = Square(u / 5.6) + Square((v - 4.6) / 3.4);
                if (N < 1) return Dist(U - 2.8, v - 6.4) < 1.15 ? Tone.E7 : Ramp(Clamp(0.62 - u / 5.6 * 0.3 - (v - 4.6) / 3.4 * 0.36), M, x, y, 0.6);
                if (N < 1.5 && v > 5) return Tone.E5;
                if (Dist(U - 14, v - 6) < 3.4) l += 0.22;
                if (Math.Abs(Dist(U - 13, v - 6.5) - 4.6) < 0.5 && U < 13) return Tone.E4;
                return Ramp(Clamp(l), M, x, y, 0.8);
            });
            // Eyes that glow, without pupils, and a small grim mouth with two tusks.
            Func<char, Tone> T = c2 => c2 switch { 'k' => Tone.E7, 'g' => Tone.E8, 'w' or 'L' => Tone.E0, 'T' or 't' => Tone.E1, 'm' => Tone.E5, 'r' => Tone.E4, 'h' => Tone.E2, _ => Tone.None };
            Func<char, Tone> R = c3 => c3 switch { 'L' => Tone.E1, 'T' => Tone.E0, 'h' => Tone.E3, _ => Tone.None };
            var small = h < 60;
            Half(p, small ? ["kk.........", "kgggk......", "kggggggkk..", ".kggggggggk.", "..kkggggk..", "....kkkk..."] : ["kkk...........", "kkgggk........", "kkgggggkk.....", ".kggggggggk...", ".kkggggggggkk.", "..kkgggggggk..", "....kkkkkk...."], cx, cy - 3.4 * s, T, R);
            Half(p, small ? [".T.....", ".LT.hhh", "rLTttkt", "rLTkmmm", ".rttktt", "..rrrrr"] : ["..T......", ".LT......", ".LTrhhhhh", "rLTttkttk", "rLTkTkkkk", "rLTkkmmmm", ".rLttkttk", "..rrrrrrr"], cx, cy + 7.6 * s, T, R);
        });
        BankK(h - 1, (Tone.E6, Tone.E5, Tone.E4, Tone.E3), 19, 10 * s, -0.16, 11);
        for (var i = 0; i < 34; i++)
        {
            var q = Mod(n * (0.6 + 0.7 * Bits(i, 3)) + i * 9, 88);
            var x = Bits(i, 1) * w + 5 * Math.Sin(q / 7 + i);
            var y = h - q * 0.92;
            p.Put(x, y, q > 62 ? Tone.E4 : i % 3 != 0 ? Tone.E2 : Tone.E8);
            if (i % 6 == 0 && q < 60) p.Put(x + 1, y, Tone.E2);
        }
    }

    // Yokai: old lanterns and an umbrella have come alive, and drift through the fog together.
    internal static void Lanternfolk(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.78 : 1;
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 1 - 0.2 + 0.1 * Sine(x / 16.0 + n / 37.0) + 0.05 * Sine(x / 6.0 - n / 29.0);
            return Ramp(Clamp(q), [Tone.None, Tone.None, Tone.E7, Tone.E6, Tone.E5], x, y, 1);
        });
        Twinkle(p, n, w, h * 0.5, 26, [Tone.E9, Tone.E5, Tone.E6], 33);
        // Roofs of a village, windows lit, in fog that rolls by.
        void Roof(int x, double b, int W, double H, Tone t, Tone lite, int i)
        {
            p.Box(x - W * 0.34, b - H * 0.55, W * 0.68, H, t);
            var v0 = Round(H * 0.5);
            for (var v = 0; v <= v0; v++)
            {
                var r = W / 2.0 * (0.2 + 0.8 * Math.Pow((double)v / v0, 1.8));
                p.Box(x - r, b - H + v, r * 2 + 1, 1, t);
                p.Put(x - r, b - H + v, lite);
            }
            p.Box(x - W / 2.0 - 1, b - H + v0 - 1, 2, 1, lite);
            p.Box(x + W / 2.0, b - H + v0 - 1, 2, 1, t);
            p.Box(x - W * 0.11, b - H - 1, W * 0.24, 1, lite);
            for (var u = -1; u < 2; u++)
            {
                if (Mod(Floor(n / 60.0) + u + i, 4) != 0) p.Box(x + u * W * 0.2 - 1, b - H * 0.34, 2, 3, u != 0 ? Tone.E2 : Tone.E1);
            }
        }
        ReadOnlySpan<(int, int, int)> list = [(20, 22, 17), (47, 16, 13), (78, 22, 18), (103, 18, 15), (w - 8, 24, 21)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, W, H) = list[i];
            Roof(x, h - 6, W, H * K, Tone.E8, Tone.E6, i);
        }
        Roof(78, h - 6 - 14 * K, 14, 10 * K, Tone.E8, Tone.E6, 2);
        var FO = Cloth(p, "fog", 16, 4);
        void Fog(double y0, Tone t, Tone lite, double v, int o, double much)
        {
            for (var y = Round(y0); y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var q = At(FO, x + n * v, y + o * 7) * 0.75 + (y - y0) / (h - y0) * much - 0.28 - (Grain(x, y) - 0.5) * 0.16;
                    if (q > 0.28) p.Put(x, y, q > 0.62 ? lite : t);
                }
            }
        }
        Fog(h - 16 * K, Tone.E6, Tone.E5, 0.16, 3, 0.5);
        void Eye(double x, double y, double r, int i, double look)
        {
            var shut = Mod(n + i * 41, 92) < 5;
            Form(p, x, y, r + 1, 0, (u, v, _, _) =>
            {
                var d = Dist(u, v * 1.12);
                if (d > r) return Tone.None;
                if (shut) return Math.Abs(v) < 0.7 ? Tone.E8 : v < 0 ? Tone.E2 : Tone.None;
                if (v < -r * 0.5) return Tone.E3;
                var D = Dist(u - look, v - 0.4);
                return D < r * 0.36 ? Tone.E8 : D < r * 0.62 ? Tone.E3 : Tone.S;
            });
            if (!shut) p.Put(x - r * 0.2 + look, y - r * 0.2, Tone.S);
        }
        // A paper lantern: a light in the middle, ribs, black caps. The old ones have a face, and a torn mouth.
        void Lamp(double x, double y, double r, int i, bool face)
        {
            var a = 0.11 * Math.Sin(n / 11.0 + i * 1.7);
            var so = Softly(p, x, y, r);
            var H = r * 1.14;
            if (so == Tone.None) Halo(p, x, y, r * 2.2, [Tone.E6, Tone.E4, Tone.E4]);
            p.Line(x + a * r, y - H, x + a * r * 1.6, y - H - r * 0.8, Tone.E8 | so);
            Form(p, x, y, r * 1.6, -a, (u, v, X, Y) =>
            {
                var V = v / H;
                var A = Math.Abs(V);
                var U = Math.Abs(u);
                var W = r * Math.Pow(Math.Max(0, 1 - Math.Pow(A * 0.96, 2.8)), 0.42);
                if (A > 0.9) return A < 0.9 + 2.6 / H && U < r * 0.6 ? (V < 0 && v < -H * 0.9 - 1.2 ? Tone.E4 : Tone.E8) : Tone.None;
                if (U > W) return Tone.None;
                if (face)
                {
                    var m = v - r * 0.3 - 0.5 * Math.Abs(Mod(u, 3) - 1.5) + 0.4;
                    var D = r * (0.46 + 0.1 * Math.Sin(n / 9.0 + i)) * (1 - Square(U / r) * 0.6);
                    if (m > 0 && m < D && U < r * 0.8) return Tone.E8;
                    if (m > -1.1 && m < D + 1 && U < r * 0.86) return Tone.E1;
                }
                var g = 1.02 - Dist(u / r * 0.98 + 0.1, V * 0.66 + 0.06) * 0.92 + 0.05 * Math.Sin(n / 3.3 + i * 3) - (r > 5 && Mod(v + 40, r * 0.4) < 1 ? 0.17 : 0);
                return Ramp(Clamp(g), [Tone.E4, Tone.E3, Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E0], X, Y, 0.45);
            }, so);
            if (face)
            {
                Eye(x + a * r * 0.3, y - r * 0.24, r * 0.4, i, r * 0.15 * Math.Sin(Floor((n + i * 9) / 26.0) * 2.3));
                var L = Round(r * (0.86 + 0.14 * Math.Sin(n / 7.0 + i)));
                var t = Math.Max(2, Round(r * 0.34));
                for (var k = 0; k < L; k++)
                {
                    var X = Round(x + r * 0.02 + 1.6 * Math.Sin(n / 6.0 - k * 0.28 + i) * k / L);
                    p.Box(X - (k == L - 1 ? 0 : 1), y + r * 0.56 + k, k == L - 1 ? t - 1 : t, 1, Tone.L3);
                    p.Put(X + t - 2, y + r * 0.56 + k, Tone.E3);
                }
            }
        }
        foreach (var (x, y, r, i) in (ReadOnlySpan<(int, double, double, int)>)[(54, 0.08, 2.4, 1), (w - 74, 0.05, 2.8, 2), (w - 41, 0.17, 3.6, 3), (w - 3, 0.6, 3.2, 4), (w - 24, 0.52, 2.8, 8), (38, 0.7, 2.2, 6)])
            Lamp(x + 4 * Math.Sin(n / 40.0 + i), y * h + 2 * Math.Sin(n / 14.0 + i * 2), r, i, false);
        foreach (var (x0, y0, r, i) in (ReadOnlySpan<(int, double, double, int)>)[(20, 0.8, 4.6, 0), (w - 25, 0.86, 3.6, 3)])
        {
            (double, double) Pos(double m) => (x0 + 8 * Math.Sin(m / 27 + i), y0 * h + 3 * Math.Sin(m / 11 + i));
            var (hx, hy) = Pos(n);
            Halo(p, hx, hy, r * 2.3, [Tone.E6, Tone.E5, Tone.E5]);
            for (var k = 11; k >= 0; k--)
            {
                var (x, y) = Pos(n - k * 1.2);
                var q = k / 11.0;
                var R = r * K * (1 - q * 0.86);
                Ball(p, x + Math.Sin(n / 5.0 - k * 0.6) * q * 2, y - k * r * 0.22, R, R, k > 7 ? [Tone.E5] : [Tone.E5, Tone.E9, Tone.E9, Tone.E9, Tone.S]);
            }
            var X = Round(hx);
            var Y = Round(hy);
            p.Box(X - 2, Y - 1, 1, 2, Tone.E8);
            p.Box(X + 1, Y - 1, 1, 2, Tone.E8);
            p.Box(X - 1, Y + 2, 2, 1, Tone.E8);
        }
        // The umbrella hops on its one leg.
        {
            var q = Mod(n, 16) / 16;
            var up = q < 0.62 ? Math.Sin(q / 0.62 * Math.PI) * 5 * K : 0;
            var H = 20 * K * (q >= 0.62 ? 1 - 0.1 * Math.Sin((q - 0.62) / 0.38 * Math.PI) : 1.03);
            var x = Round(60 + 5 * Math.Sin(n / 60.0));
            var b = h - 3;
            var y = Round(b - 6 * K - up);
            var a = 0.09 * Math.Sin(n / 8.0);
            for (var u = -7 + up; u <= 7 - up; u++)
            {
                if (Grain(x + Round(u), b) < 0.8) p.Put(x + u, b + 1, Tone.E8);
            }
            p.Box(x - 1, y - 1, 2, b - up - y, Tone.E1);
            p.Box(x + 1, y - 1, 1, b - up - y, Tone.E2);
            p.Box(x - 3, b - up - 1, 7, 1, Tone.E4);
            p.Put(x - 2, b - up, Tone.E4);
            p.Put(x + 2, b - up, Tone.E4);
            Form(p, x, y - H * 0.42, H * 0.8, a, (u, v, X, Y) =>
            {
                var V = v + H * 0.58;
                var k = V / H;
                var W = (0.6 + 9.6 * Math.Pow(Clamp(k), 0.72)) * K;
                if (k < -0.14) return Tone.None;
                if (k < 0.05) return Math.Abs(u) < 1 ? Tone.E1 : Tone.None;
                if (Math.Abs(u) > W) return Tone.None;
                var r = u / W;
                var f = Math.Abs(Mod(r * 2.5 + 0.5, 1) - 0.5);
                var hem = H - 2.4 * (0.5 - f) * -1 - 1.2;
                if (V > hem + 1.2) return Tone.None;
                if (V > hem) return Tone.E2;
                if (f < 0.55 / W && k > 0.25) return Tone.E4;
                if (k > 0.22 && k < 0.3) return Tone.E1;
                return Ramp(Clamp(0.6 - r * 0.4 + (f - 0.25) * 0.3), [Tone.E4, Tone.E4, Tone.E3, Tone.E3, Tone.E2], X, Y, 0.5);
            });
            Eye(x + a * 2, y - H * 0.36, 3.6 * K, 7, 0.8 * Math.Sin(n / 17.0));
            p.Box(x - 3, y - H * 0.13, 7, 2, Tone.E8);
            for (var k = 0; k < 6 * K; k++) p.Box(x + 1.4 * Math.Sin(n / 5.0 - k * 0.4) * k / 7, y - H * 0.13 + 1 + k, 3, 1, Tone.F3);
            for (var k = 0; k < 6 * K; k++) p.Box(x + 1.4 * Math.Sin(n / 5.0 - k * 0.4) * k / 7, y - H * 0.13 + 1 + k, 2, 1, Tone.L3);
        }
        Lamp(w - 40, h * 0.63 + 2 * Math.Sin(n / 13.0), 10 * K, 11, true);
        Lamp(w - 14, h * 0.27 + 2 * Math.Sin(n / 15.0 + 2), 8 * K, 12, true);
        Lamp(w - 6, h * 0.86 + 1.6 * Math.Sin(n / 12.0 + 4), 6.4 * K, 13, true);
        Fog(h - 8 * K, Tone.E5, Tone.E9, -0.24, 9, 0.42);
    }

    // Torii Gates: a path through one red gate after the other, a mountain behind them, and petals on the wind.
    internal static void Toriipath(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var vx = w - 25;
        var fx = w - 39;
        var vy = h * 0.79;
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.96 - Dist((x - vx) / 100.0, (y - vy) / 58) + 0.05 * Sine(x / 13.0 + n / 41.0);
            return y > vy + 1 ? Tone.None : Ramp(Clamp(q), [Tone.E5, Tone.E5, Tone.None, Tone.None, Tone.E0], x, y, 1);
        });
        Frozen("shrine", p, w, h, p =>
        {
            // A mountain far away, with snow on its flat top.
            for (var x = 0; x < w; x++)
            {
                var d = Math.Max(0, Math.Abs(x - 48) - 4);
                var y0 = vy - 6 * K - 34 * K * Math.Exp(-d / 26.0);
                var snow = vy + (6 * Noise(x / 2.5, 3) - 32) * K;
                for (var y = Round(y0); y < vy; y++)
                {
                    var lit = (x - 48 + 3 * Math.Sin(y / 4.0)) / 9;
                    p.Put(x, y, y < snow ? (lit > 0.6 ? Tone.F5 : Tone.E0) : (y - y0) / (34 * K) > 0.55 + Grain(x, y) * 0.4 ? Tone.E5 : Ramp(Clamp(0.5 + lit * 0.5), [Tone.F6, Tone.F6, Tone.E6], x, y, 1));
                }
            }
            Bank(p, w, h, x => vy - 7 * K - 6 * K * Math.Sin(x / 24 + 4.4) - 2 * Noise(x / 4, 6), [Tone.E9, Tone.E9, Tone.E5, Tone.E5], 12);
            for (var i = 0; i < 9; i++)
            {
                Puffs(p, Map<(int, double, double), (double, double, double)>([(i * 17 - 2, vy - 2, 7 + 3 * Bits(i, 3))], (q2, _) =>
                {
                    var (x, y, r) = q2;
                    return (x, y, r * K);
                }), [Tone.E2, Tone.E6, Tone.E6, Tone.E5], -0.6, -0.8);
            }
            // The way: flat stones that get wider towards you.
            for (var y = Floor(vy); y < h; y++)
            {
                var z = (y - vy) / (h - vy);
                var c = vx + (fx - vx) * z;
                var W = 3 + 27 * z;
                for (var x = 0; x < w; x++)
                {
                    var d = Math.Abs(x - c);
                    if (d < W)
                    {
                        var row = Floor(9 / (z + 0.22));
                        var k = Floor((x - c) / (5 + 13 * z) + (row % 2) * 0.5);
                        p.Put(x, y, row != Floor(9 / (z - 1 / (h - vy) + 0.22)) ? Tone.E8 : Hash(k, row) > 0.72 ? Tone.E0 : d > W - 1.5 ? Tone.E8 : Tone.E9);
                    }
                    else p.Put(x, y, Ramp(Clamp(0.92 - z * 0.62 + 0.16 * Math.Sin(x / 9.0 + z * 5)), [Tone.E8, Tone.E9, Tone.E9, Tone.E5, Tone.E5], x, y, 1));
                }
            }
        });
        // One gate. s is its size, c its tones from shade to light, the last is the dark cap.
        void Gate(PopCanvas p, double s, (Tone, Tone, Tone, Tone) q3, bool near)
        {
            var (dark, mid, lite, cap) = q3;
            var cx = vx + (fx - vx) * s;
            var foot = vy + (h + 5 - vy) * s;
            var H = 50 * s * Math.Min(K, 1.12);
            var W = 29 * s;
            var top = foot - H;
            var r = Math.Max(0.6, 3.4 * s);
            double Bow(int x) => -4.5 * s * Square((x - cx) / (W * 1.3));
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                for (var y = Round(top + 5 * s); y < foot; y++)
                {
                    var lean = m * 2.5 * s * (y - top) / H;
                    var X = cx + m * W * 0.8 + lean;
                    var foot2 = y > foot - 7 * s;
                    for (var u = -Round(r); u <= Round(r); u++)
                        p.Put(X + u, y, foot2 ? (u < 0 && near ? Tone.E3 : cap) : Ramp(Clamp(0.62 - u / (r + 0.5) * 0.5 - (y < top + 13 * s ? 0.25 : 0)), [dark, mid, mid, lite], Round(X + u), y, 0.5));
                }
            }
            void Beam(double y0, double t, double half, Tone[] T)
            {
                for (var x = Round(cx - half); x <= cx + half; x++)
                    for (var v = 0; v < Math.Max(1, t); v++) p.Put(x, y0 + Bow(x) * (T.Length > 3 ? 1 : 0) + v, T[Math.Min(T.Length - 1, Floor(v / Math.Max(1, t) * T.Length))]);
            }
            Beam(top + 17 * s, 3.6 * s, W, [lite, mid, dark]);
            Beam(top + 1.5 * s, 7.5 * s, W * 1.3, [cap, cap, lite, mid, mid, dark]);
            if (near)
            {
                var y = top + 8 * s;
                var a = Round(cx) - 3;
                var b = Round(y);
                var c = Round(10 * s);
                p.Box(a, b, 7, c, cap);
                p.Box(a + 1, b + 1, 5, c - 2, Tone.E7);
                p.Box(a + 1, b + 1, 1, c - 2, Tone.L7);
                for (var k = 2; k < c - 2; k += 2) p.Box(a + 2, b + k, 3, 1, cap);
            }
        }
        Halo(p, vx, vy - 4 * K, 13 * Math.Min(K, 1.12), [Tone.E7, Tone.L7, Tone.E0]);
        Frozen("gates", p, w, h, p =>
        {
            foreach (var (s, T) in (ReadOnlySpan<(double, (Tone, Tone, Tone, Tone))>)[(0.15, (Tone.E6, Tone.E6, Tone.E5, Tone.E8)), (0.24, (Tone.F2, Tone.E6, Tone.E6, Tone.E8)), (0.37, (Tone.L2, Tone.F1, Tone.E6, Tone.E8)), (0.54, (Tone.E2, Tone.E1, Tone.L1, Tone.E3))])
                Gate(p, s, T, false);
            Gate(p, 0.76, (Tone.E3, Tone.E2, Tone.E1, Tone.E4), false);
            Gate(p, 1.06, (Tone.E3, Tone.E2, Tone.E1, Tone.E4), true);
        });
        // Stone lanterns with a small fire.
        void Toro(int x, double b, double s, int i)
        {
            var f = 0.5 + 0.5 * Math.Sin(n / 4.0 + i * 2) * Math.Sin(n / 7.0 + i);
            void L(int x0, double y0, double a, double c, Tone t)
            {
                for (var u = -a; u <= a; u++) p.Box(x0 + u, y0, 1, c, u < -a * 0.35 ? (t == Tone.D8 ? Tone.E8 : Tone.E9) : u > a * 0.4 ? Tone.D8 : t);
                if (c <= 1) p.Put(x0 - a, y0, Tone.E8);
            }
            Halo(p, x, b - 15 * s, 8 * s, [Tone.L7, Tone.L7]);
            L(x, b - 3 * s, 5 * s, 3 * s, Tone.E8);
            L(x, b - 11 * s, 1.8 * s, 8 * s, Tone.E8);
            L(x, b - 13 * s, 4 * s, 2 * s, Tone.E8);
            L(x, b - 18 * s, 3 * s, 5 * s, Tone.E8);
            p.Box(x - 1.6 * s, b - 17 * s, 3.4 * s, 4 * s, f > 0.4 ? Tone.E7 : Tone.L7);
            p.Box(x - 0.5, b - 16 * s, 1.5, 2.6 * s, Tone.E1);
            for (var v = 0; v < 4 * s; v++) L(x, b - 22 * s + v, (1.4 + v * 1.7 / s) * s, 1, v > 2.6 * s ? Tone.D8 : Tone.E8);
            p.Disc(x, b - 23 * s, 1.1 * s, Tone.E8);
        }
        Toro(56, h - 6 * K, 0.42 * K, 1);
        Toro(39, h - 4 * K, 0.53 * K, 2);
        Toro(17, h - 1, 0.68 * K, 0);
        // Leaves of a tree at the edge, and petals.
        ReadOnlySpan<(int, int, int)> list = [(w + 3, 3, 9), (w - 8, -3, 8), (w + 1, 14, 6), (w - 20, -5, 7), (-3, 6, 7), (5, -3, 7), (15, -5, 6)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, y, r) = list[i];
            var X = x + 0.8 * Math.Sin(n / 13.0 + i);
            var Y = y + 0.6 * Math.Sin(n / 17.0 + i * 2);
            Form(p, X, Y, r, 0, (u, v, a, b) =>
            {
                var d = Dist(u, v) / r;
                return d + 0.42 * Hash(a - Round(X), b - Round(Y)) > 1.1 ? Tone.None : Ramp(Clamp(0.6 - (u * 0.3 + v * 0.7) / r * 0.55), [Tone.E3, Tone.E2, Tone.E2, Tone.E1, Tone.E6], a, b, 1.6);
            });
        }
        for (var i = 0; i < 30; i++)
        {
            var near = i % 4 == 0;
            var q = Mod(n * (0.6 + 0.5 * Bits(i, 3)) + i * 23, 200);
            var x = w + 8 - q * 0.86 + 6 * Math.Sin(q / 11 + i);
            var y = -14 + Bits(i, 2) * h * 0.95 + q * 0.26 + 4 * Math.Sin(q / 9 + i * 2);
            var so = Softly(p, x, y, 2);
            var f = Mod(q + i, 16) < 8;
            if (near)
            {
                p.Box(x, y, f ? 3 : 2, 1, Tone.E1 | so);
                p.Box(x + (f ? 1 : 0), y + 1, 2, 1, Tone.E2 | so);
                if (!f) p.Put(x + 1, y - 1, Tone.E6, so);
            }
            else
            {
                p.Put(x, y, i % 3 != 0 ? Tone.E2 : Tone.E6, so);
                if (f) p.Put(x + 1, y, Tone.E1, so);
            }
        }
    }

    // Mermaid: a tail that shimmers from pink to blue dives past a reef full of treasure.
    internal static void Mermaidtail(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.76 : 1;
        Pixels(p, w, h, (x, y) =>
        {
            var X = x - y * 0.55;
            var a = Sine(X / 12 + n / 47.0) + 0.6 * Sine(X / 5.3 - n / 35.0);
            var q = 0.78 - (double)y / h * 0.75 + a * 0.13 * (1.2 - (double)y / h);
            return Ramp(Clamp(q), [Tone.E6, Tone.E5, Tone.E5, Tone.None, Tone.None, Tone.E9], x, y, 0.55);
        });
        // The net of light under the surface.
        for (var y = 0; y < 7; y++)
        {
            for (var x = 0; x < w; x++)
            {
                if (Math.Abs(Sine(x / 7.0 + 1.6 * Sine(y / 2.4 + n / 17.0)) + Sine(x / 4.1 - n / 13.0 + y)) < 0.34 - y * 0.035) p.Put(x, y, Tone.E0);
            }
        }
        // Far away: rocks and a school of fish.
        Frozen("reef", p, w, h, p => Bank(p, w, h, x => h - (11 + 9 * Noise(x / 13, 2) + 10 * Clamp((x - 96) / 44)) * K, [Tone.E6, Tone.E6, Tone.E5, Tone.E5], 16));
        for (var i = 0; i < 9; i++)
        {
            var x = Mod(n * 0.34 + Bits(i, 1) * 34, w + 50) - 40 + (i % 3) * 7;
            var y = h * 0.7 + (i % 5) * 2.6 + 2 * Math.Sin(n / 9.0 + i);
            p.Box(x, y, 3, 1, Tone.E7);
            p.Put(x + 1, y - 1, Tone.E6);
            p.Put(x - 1 - (n + i) % 2, y, Tone.E7);
        }
        void Coral(PopCanvas p, double x, double y, double a, double l, double r, Tone[] T, int i, int deep = 0)
        {
            var s = a;
            var X = x + Math.Cos(s) * l;
            var Y = y + Math.Sin(s) * l;
            Limb(p, x, y, X, Y, r, r * 0.8, T, -0.7, -0.4);
            if (deep < 3)
            {
                Coral(p, X, Y, a - 0.5 - 0.2 * Bits(i, deep), l * 0.76, r * 0.78, T, i * 2 + 1, deep + 1);
                Coral(p, X, Y, a + 0.42 + 0.2 * Bits(i, deep + 5), l * 0.72, r * 0.78, T, i * 2 + 2, deep + 1);
            }
        }
        void Weed(int x, double l, (Tone, Tone) T, int i)
        {
            for (var v = 0; v < l; v++)
            {
                var q = v / l;
                var X = x + (1.5 + 3 * q) * Math.Sin(v / 5.0 - n / 9.0 + i);
                var W = 1.7 * Math.Sin(Math.PI * Clamp(q * 0.9 + 0.12));
                p.Box(X - W, h - 3 - v, W * 2 + 1, 1, T.Item1);
                p.Put(X - W, h - 3 - v, T.Item2);
                if (v % 4 == 1) p.Put(X + (v % 8 < 4 ? -W - 1 : W + 1), h - 3 - v, T.Item2);
            }
        }
        Weed(4, 23 * K, (Tone.E7, Tone.E6), 0);
        Weed(33, 15 * K, (Tone.E6, Tone.E5), 1);
        Weed(38, 21 * K, (Tone.E7, Tone.E6), 2);
        Weed(w - 3, 26 * K, (Tone.E7, Tone.E6), 3);
        Frozen("coral", p, w, h, p =>
        {
            Coral(p, 16, h - 3, -1.57, 7 * K, 2 * K, [Tone.E4, Tone.E3, Tone.E2, Tone.E2], 1);
            Coral(p, w - 12, h - 2, -1.7, 7 * K, 2.2 * K, [Tone.E4, Tone.E4, Tone.E3, Tone.E2], 4);
            Coral(p, 80, h - 3, -1.45, 4.4 * K, 1.5 * K, [Tone.D8, Tone.E8, Tone.E1], 7);
        });
        // The tail: from the sand up in a curve, with two fins at the end.
        var sway = Round(Math.Sin(n / 13.0) * 12);
        var sw = sway / 12.0;
        double[] Pos(double q)
        {
            var c = 1 - q;
            (int[], double[], double[], double[]) P = ([w - 60, h + 9], [w - 62 + 3 * sw, h * 0.5], [w - 18 - 3 * sw, h * 0.78], [w - 27 + 6 * sw, h * 0.34]);
            return Map<int, double>([0, 1], (i, _) => c * c * c * P.Item1[i] + 3 * c * c * q * P.Item2[i] + 3 * c * q * q * P.Item3[i] + q * q * q * P.Item4[i]);
        }
        var q2 = Pos(1);
        var (ex, ey) = (q2[0], q2[1]);
        var q3 = Pos(0.94);
        var (bx, by) = (q3[0], q3[1]);
        var dir = Math.Atan2(ey - by, ex - bx);
        Halo(p, ex, ey - 4, 26 * K, [Tone.E9], 0.9);
        void Fin(int m, double L, double W, double spread, Tone[] T)
        {
            var c = Math.Cos(spread);
            var s = Math.Sin(spread);
            var D = dir + m * spread;
            var R = L * 0.6;
            Form(p, ex + Math.Cos(D) * L * 0.52, ey + Math.Sin(D) * L * 0.52, R, 0, (a, b, X, Y) =>
            {
                a = X - ex;
                b = Y - ey;
                var u = a * Math.Cos(dir) + b * Math.Sin(dir);
                var v = (b * Math.Cos(dir) - a * Math.Sin(dir)) * m;
                var U = u * c + v * s;
                var V0 = v * c - u * s;
                var q = U / L;
                if (q < 0 || q > 1.08 || Math.Abs(V0) > W * 1.7) return Tone.None;
                var V = V0 + Math.Sin(q * 2.6) * L * 0.1 + 0.8 * Math.Sin(n / 6.0 - q * 4) * q;
                var up = W * 1.15 * Math.Pow(Math.Sin(Math.PI * Clamp(q * 0.8 + 0.06)), 0.8);
                var lo = W * Math.Pow(Math.Sin(Math.PI * Clamp(q * 0.92 + 0.05)), 0.7);
                var hem = 0.8 * Math.Sin(U * 1.5);
                if (V < -up || V > lo + hem) return Tone.None;
                var ray = Math.Abs(Mod(V / (up + lo) * 6 + 0.3 * q, 1) - 0.5);
                if (V > lo + hem - 1.2 || q > 0.96) return Tone.E0;
                if (ray * (up + lo) / 6 < 0.42 && q > 0.12) return T[0];
                return Ramp(Clamp(0.12 + q * 0.8 - V / (up + lo) * 0.35), T, X, Y, 0.9);
            });
        }
        Tone[] FT = [Tone.E3, Tone.E3, Tone.E2, Tone.E2, Tone.E1];
        Fin(1, 21 * K, 6.4 * K, 0.98, FT);
        Fin(-1, 21 * K, 6.4 * K, 0.98, FT);
        Fin(1, 12 * K, 3 * K, 0.34, [Tone.E4, Tone.E3, Tone.E2]);
        Fin(-1, 12 * K, 3 * K, 0.34, [Tone.E4, Tone.E3, Tone.E2]);
        var shine = Mod(n * 0.9, 190) - 30;
        var key = $"tail {sway},{w},{h}";
        var TAIL = Once<(int, int, Tone, Tone, double)[]>(p, key, () =>
        {
            var S = new List<(int, int, Tone, Tone, double)>();
            var N = 48;
            var Q = new List<(double, double, double)>();
            double len = 0;
            for (var k = 0; k <= N; k++)
            {
                var q4 = Pos((double)k / N);
                var (x, y) = (q4[0], q4[1]);
                if (k != 0) len += Dist(x - Q[k - 1].Item1, y - Q[k - 1].Item2);
                Q.Add((x, y, len));
            }
            double Rad(double q) => (11.5 * Math.Pow(Math.Max(0, 1 - q), 0.72) + 2.3) * K;
            for (var y = Round(h * 0.3); y < h; y++)
            {
                for (var x = w - 76 + Math.Max(0, Round((h * 0.72 - y) * 0.9)); x < w - 8 - Math.Max(0, (y - h * 0.62) * 0.9); x++)
                {
                    double b = 1000000000;
                    var k = 0;
                    void See(int i)
                    {
                        var u = x - Q[i].Item1;
                        var v = y - Q[i].Item2;
                        var d = u * u + v * v;
                        if (d < b)
                        {
                            b = d;
                            k = i;
                        }
                    }
                    for (var i = 0; i <= N; i += 6) See(i);
                    if (b > 260) continue;
                    var c = k;
                    for (var i = Math.Max(0, c - 5); i <= Math.Min(N, c + 5); i++) See(i);
                    if (b > Square(12 * K) + 9) continue;
                    var A = Q[Math.Max(0, k - 1)];
                    var B = Q[Math.Min(N, k + 1)];
                    var L = Dist(B.Item1 - A.Item1, B.Item2 - A.Item2);
                    var tx = (B.Item1 - A.Item1) / L;
                    var ty = (B.Item2 - A.Item2) / L;
                    var l = Q[k].Item3 + (x - Q[k].Item1) * tx + (y - Q[k].Item2) * ty;
                    var v = (y - Q[k].Item2) * tx - (x - Q[k].Item1) * ty;
                    var q = l / len;
                    var r = Rad(q);
                    var f = v / r;
                    if (Math.Abs(f) > 1 || q > 1.01) continue;
                    // Scales lie over each other towards the fin. The light comes from the right, from the surface.
                    var H = 3.6;
                    var W = 5.6 - 1.4 * q;
                    var F = Math.Asin(Clamp(f, -1, 1)) * r * 0.9;
                    var sc = 0.5;
                    for (var j = Ceil(l / H) + 1; j > l / H - 3; j--)
                    {
                        var o = Mod(j, 2) / 2;
                        var c2 = Math.Abs(Mod(F / W + o, 1) - 0.5) * 2;
                        var z = (j * H - l) / (H * 1.7);
                        if (z >= 0 && z < 1 - 0.75 * c2 * c2)
                        {
                            sc = z > 0.99 - 0.75 * c2 * c2 - 0.32 ? -0.26 : 0.1 - z * 0.12;
                            break;
                        }
                    }
                    var g = q + (Grain(x, y) - 0.5) * 0.08;
                    Tone[] T = g < 0.24 ? [Tone.E7, Tone.E7, Tone.D4, Tone.E4, Tone.E3] : g < 0.48 ? [Tone.E7, Tone.D4, Tone.E4, Tone.E4, Tone.E2] : g < 0.7 ? [Tone.E4, Tone.E4, Tone.E3, Tone.E3, Tone.E1] : [Tone.E4, Tone.E3, Tone.E2, Tone.E2, Tone.E1];
                    S.Add((x, y, Ramp(Clamp(0.5 + f * 0.4 + sc, 0, 0.99), T, x, y, 0.45), sc > 0 && f > -0.4 ? (f > 0.3 ? Tone.E1 : Tone.E2) : Tone.None, l));
                }
            }
            return S.ToArray();
        });
        foreach (var (x, y, t, lit, l) in TAIL) p.Put(x, y, lit != Tone.None && Math.Abs(l - shine) < 5 ? lit : t);
        // Sand, a shell with a pearl, a starfish.
        for (var x = 0; x < w; x++)
        {
            var y0 = h - 4 * K + 1.6 * Math.Sin(x / 15.0 + 1);
            for (var y = Round(y0); y < h; y++) p.Put(x, y, y < y0 + 1 ? Tone.E0 : Grain(x, y) > 0.72 ? Tone.L8 : Tone.E1);
        }
        {
            var x = 57;
            var y = h - 5 * K;
            var r = 8.5 * K;
            var o = 0.1 * Math.Sin(n / 15.0);
            Form(p, x - 0.6 * r, y - 0.55 * r, r * 1.3, -0.62 - o, (u, v, X, Y) =>
            {
                var d = Dist(u / 1.05, v - r * 0.45) / r;
                if (d > 1 + 0.05 * Math.Cos(Math.Atan2(v - r * 0.45, u) * 14) || v > r * 0.45) return Tone.None;
                var rib = Mod(Math.Atan2(v - r * 0.45, u) * 4.4, 1) < 0.28;
                return d > 0.86 ? Tone.E0 : rib ? Tone.E3 : Ramp(Clamp(d * 0.9), [Tone.E4, Tone.E3, Tone.E2, Tone.E1], X, Y, 0.8);
            });
            p.Disc(x + 1.6, y - 1.4, 3.7 * K, Tone.E4);
            Ball(p, x + 1, y - 2, 3.3 * K, 3.3 * K, [Tone.E2, Tone.E1, Tone.E1, Tone.E0, Tone.E0], -0.6, -0.6);
            Form(p, x, y, r * 1.1, 0, (u, v, X, Y) =>
            {
                var e = Square(u / r) + Square(v / (r * 0.55));
                return v < -0.4 || e > 1 ? Tone.None : v < 1 ? Tone.E0 : Mod(u * 0.42, 1) < 0.3 ? Tone.E3 : Ramp(Clamp(0.8 - v / r), [Tone.E4, Tone.E3, Tone.E2, Tone.E1], X, Y, 0.6);
            });
            var g = Mod(n, 70);
            if (g < 18) Glint(p, x, y - 3 * K, 4 * Math.Sin(g / 18 * Math.PI), Tone.E0, Tone.E0);
        }
        StarAt(p, 97, h - 3, 4.6, 0.3, [Tone.None, Tone.D8, Tone.E8, Tone.E1, Tone.E0]);
        for (var i = 0; i < 17; i++)
        {
            var r = i % 4 == 0 ? 2.6 : i % 3 != 0 ? 0.6 : 1.5;
            var q = Mod(n * (0.35 + 0.3 * Bits(i, 3)) + Bits(i, 2) * (h + 10), h + 10);
            var x = Bits(i, 1) * w + 3 * Math.Sin(q / 8 + i);
            var y = h + 4 - q;
            var so = Softly(p, x, y, r);
            if (r < 1) p.Put(x, y, Tone.E0, so);
            else
            {
                for (var a = 0; a < 16; a++) p.Put(x + r * Math.Cos(a / 2.55), y + r * Math.Sin(a / 2.55), a > 9 && a < 14 ? Tone.E0 : Tone.E9, so);
                p.Put(x - r * 0.3, y - r * 0.4, Tone.E0, so);
            }
        }
    }

    // Slimy: slimes hop about under a ceiling of goo. One of them is the king.
    internal static void Slimeparty(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.76 : 1;
        Pixels(p, w, h, (x, y) =>
        {
            var q = (double)y / h * 0.8 - 0.08 + 0.08 * Sine(x / 15.0 + n / 43.0);
            return Ramp(Clamp(q), [Tone.None, Tone.E1, Tone.None, Tone.E2, Tone.E2], x, y, 1);
        });
        for (var i = 0; i < 12; i++)
        {
            var q = Mod(n * (0.12 + 0.1 * Bits(i, 3)) + Bits(i, 2) * (h + 16), h + 16);
            var r = 2 + Bits(i, 4) * 4;
            var x = Bits(i, 1) * w + 3 * Math.Sin(q / 9 + i);
            var y = h + 6 - q;
            var so = Softly(p, x, y, r);
            Form(p, x, y, r, 0, (u, v, _, _) =>
            {
                var d = Dist(u, v);
                return d > r ? Tone.None : d > r - 1 ? (u + v < 0 ? Tone.E1 : Tone.E2) : u < -r * 0.2 && v < -r * 0.2 && d > r * 0.45 ? Tone.E0 : Tone.None;
            }, so);
        }
        Frozen("goo", p, w, h, p =>
        {
            for (var i = 0; i < 9; i++)
            {
                var x = i * 18 + 4 * Bits(i, 5);
                var r = (12 + 7 * Bits(i, 6)) * K;
                Form(p, x, h - 2, r, 0, (u, v, X, Y) =>
                {
                    var d = Dist(u, v * 1.1) / r;
                    return d > 1 ? Tone.None : d > 1 - 1.3 / r ? Tone.E1 : Ramp(Clamp(0.55 - v / r * 0.5 - u / r * 0.2 - 0.3), [Tone.E3, Tone.E2, Tone.E2], X, Y, 1);
                });
            }
        });
        // The ceiling: thick drops hang down, swell and let go.
        var D = new List<(double, double, double, double)>();
        for (var i = 0; i < 14; i++)
        {
            var x = i * 10.6 - 1 + 3 * Bits(i, 7);
            var W = 3 + 2.6 * Bits(i, 8);
            var span = (4 + 15 * Bits(i, 9) + (x > 90 ? 6 : 0) - (x > 34 && x < 86 ? 6 * Bits(i, 9) : 0)) * K;
            var q = Mod(n + i * 37, 150);
            var grow = q < 110 ? q / 110 * 4 : q < 116 ? 4 - (q - 110) * 0.66 : 0;
            D.Add((x, W, span + grow, q));
            if (q > 109)
            {
                var t = q - 109;
                var y = span + 6 + t * t * 0.34;
                if (y < h)
                {
                    Form(p, x, y, 4, 0, (u, v, _, _) =>
                    {
                        var R = v > 0 ? Math.Sqrt(Math.Max(0, 6.2 - v * v)) : 2.5 * (1 + v / 4);
                        return Math.Abs(u) > R || v > 2.5 ? Tone.None : u < -0.4 && v < 1 ? Tone.E1 : u > 1 ? Tone.E5 : Tone.E4;
                    }, Softly(p, x, y, 2));
                }
            }
        }
        for (var x = 0; x < w; x++)
        {
            var y0 = 3.4 + 0.8 * Math.Sin(x / 9.0 + n / 20.0);
            double s = 0;
            var near = 9;
            foreach (var (c, W, L, _) in D)
            {
                var u = (x - c) / W;
                if (Math.Abs(u) < 1)
                {
                    var y = L + W * Math.Sqrt(1 - u * u);
                    if (y > y0)
                    {
                        y0 = y;
                        s = u;
                        near = 0;
                    }
                }
                else if (Math.Abs(u) < 1.9)
                {
                    var f = 3.4 + Square(1.9 - Math.Abs(u)) * 3.4;
                    if (f > y0)
                    {
                        y0 = f;
                        s = Math.Sign(u) * 0.5;
                    }
                }
            }
            y0 = Round(y0);
            for (var y = 0; y < y0; y++)
            {
                var e = y0 - y;
                p.Put(x, y, e < 2 ? (s > 0.1 ? Tone.E5 : Tone.E4) : near == 0 && s > -0.62 && s < -0.24 && y > 3 && e > 4 ? (y > y0 - 8 ? Tone.E0 : Tone.E1) : near == 0 && s > 0.55 ? Tone.E4 : Ramp(Clamp(0.8 - y / 26.0 - Math.Max(0, s) * 0.3), [Tone.E4, Tone.E3, Tone.E3, Tone.E2], x, y, 0.4));
            }
        }
        // The floor, a wet shine on it.
        for (var x = 0; x < w; x++)
        {
            var y0 = h - 6 * K + 1.3 * Math.Sin(x / 13.0 + 2);
            for (var y = Round(y0); y < h; y++)
                p.Put(x, y, y < y0 + 1 ? Tone.E1 : Mod(x + y * 7 + Round(2 * Math.Sin(n / 14.0 + y)), 31) < 6 ? Tone.E2 : Ramp(Clamp(1 - (y - y0) / 8), [Tone.E4, Tone.E3, Tone.E3], x, y, 1));
        }
        // One slime. sq: how flat it is. T from shade to light, then the shine.
        double Slime(double x, double foot, double r, double sq, Tone[] T, int i, string mood)
        {
            var H = r * 1.42 * (1 - sq);
            var W = r * (1 + sq * 0.7);
            double Wob(double v) => 0.5 * Math.Sin(n / 5.0 + v / 3 + i);
            for (var y = Floor(foot - H); y <= foot; y++)
            {
                var v = (foot - y) / H;
                var q = W * Math.Pow(Math.Max(0, 1 - Math.Pow(v, 2.5)), 0.52) * (v < 0.1 ? 0.93 : 1) + Wob(v * 9) * 0.4;
                for (var X2 = Round(x - q); X2 <= Round(x + q); X2++)
                {
                    var u = (X2 - x) / W;
                    var d = Dist(u, v * 0.9 - 0.3);
                    var edge = Math.Abs(X2 - x) > q - 1.1 || v > 0.96;
                    var l = 0.3 + v * 0.3 - u * 0.26 + (d > 0.66 ? -0.12 : 0.06) + (v < 0.28 && u > -0.2 ? 0.16 * (1 - v / 0.28) : 0);
                    p.Put(X2, y, edge ? (u < 0.1 && v > 0.25 ? T[3] : T[0]) : Ramp(Clamp(l + 0.12), T[0..4], X2, y, 0.8));
                }
            }
            var sx = x - W * 0.42;
            var sy = foot - H * 0.7;
            Form(p, sx, sy, r * 0.3, -0.6, (u, v, _, _) => Square(u / (r * 0.28)) + Square(v / (r * 0.14)) < 1 ? Tone.E0 : Tone.None);
            p.Put(sx - r * 0.18, sy + r * 0.36, Tone.E0);
            if (r > 6)
            {
                for (var k = 0; k < 3; k++)
                {
                    var q = Mod(n * 0.25 + k * 9 + i * 5, r * 0.8);
                    p.Put(x + W * (0.36 + 0.14 * k) * (k % 2 != 0 ? 1 : -1), foot - 2 - q, T[3]);
                }
            }
            var e = Math.Max(2, Round(r * 0.36));
            var Y = Round(foot - H * 0.42);
            var X = Round(x);
            var t = r > 6 ? 2 : 1;
            var shut = Mod(n + i * 27, 80) < 4 || mood == "joy";
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                var a = X + m * e - (m < 0 ? t - 1 : 0);
                var c = X + m * (e + (r > 6 ? 2 : 0));
                if (mood == "joy")
                {
                    p.Put(c - 1, Y + 1, Tone.E6);
                    p.Put(c, Y, Tone.E6);
                    p.Put(c + 1, Y + 1, Tone.E6);
                }
                else if (shut) p.Box(a, Y, t, 1, Tone.E6);
                else
                {
                    p.Box(a, Y - 1, t, t + 1, Tone.E6);
                    if (t > 1) p.Put(a, Y - 1, Tone.E0);
                }
                if (r > 5) p.Box(X + m * (e + 2) - (m < 0 ? 1 : 0), Y + 2, 2, 1, T[4]);
            }
            if (r > 6)
            {
                if (mood == "joy") p.Box(X, Y + 2, 1, 2, Tone.E6);
                else
                {
                    p.Put(X - 1, Y + 1, Tone.E6);
                    p.Box(X - 1, Y + 2, 3, 1, Tone.E6);
                    p.Put(X + 1, Y + 1, Tone.E6);
                }
                if (mood == "king") p.Put(X, Y + 3, Tone.E8);
            }
            else p.Box(X, Y + 1, 1, 1, Tone.E6);
            return foot - H;
        }
        Tone[] G = [Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E8];
        Tone[] B = [Tone.D9, Tone.E9, Tone.E9, Tone.L9, Tone.E8];
        Tone[] P = [Tone.D8, Tone.E8, Tone.E8, Tone.L8, Tone.D8];
        (double, double) Hop(int o, int per, int high)
        {
            var q = Mod(n + o, per);
            return q < 6 ? (0, 0.2 * Math.Sin(q / 6 * Math.PI)) : q < 18 ? (high * Math.Sin((q - 6) / 12 * Math.PI), -0.1) : q < 26 ? (0, 0.24 * Math.Cos((q - 18) / 8 * Math.PI * 1.5) * (1 - (q - 18) / 8)) : (0, 0.03 * Math.Sin(n / 6.0 + o));
        }
        void Shade(int x, int r)
        {
            for (var u = -r; u <= r; u++) p.Box(x + u, h - 3 - (Math.Abs(u) < r * 0.7 ? 1 : 0), 1, 2, Tone.E5);
        }
        {
            var (u, s) = Hop(20, 74, 6);
            var x = 12;
            Shade(x, 6);
            Slime(x, h - 3 - u, 6 * K, s, P, 1, "");
        }
        {
            var (u, s) = Hop(50, 58, 9);
            var x = 34;
            Shade(x, 5);
            Slime(x, h - 3 - u, 5 * K, s, G, 2, u != 0 ? "joy" : "");
        }
        {
            var s = 0.05 * Math.Sin(n / 9.0);
            var x = 62;
            Shade(x, 13);
            var t = Slime(x, h - 3, 12.5 * K, s, G, 3, "king");
            var y = Round(t) + 1;
            for (var u = -5; u <= 5; u++)
            {
                var z = ((ReadOnlySpan<int>)[5, 3, 2, 3, 4, 6, 4, 3, 2, 3, 5])[u + 5];
                p.Box(x + u, y - z, 1, z, u < -2 ? Tone.L7 : u > 2 ? Tone.D7 : Tone.E7);
            }
            p.Box(x - 5, y, 11, 1, Tone.D7);
            p.Put(x, y - 2, Tone.X);
            p.Put(x - 3, y - 1, Tone.E9);
            p.Put(x + 3, y - 1, Tone.E8);
        }
        {
            var x = w - 27;
            var a = 1.3 * Math.Sin(n / 12.0);
            double S(int i) => 0.06 * Math.Sin(n / 6.0 - i * 1.1);
            Shade(x, 13);
            var t1 = Slime(x, h - 3, 13 * K, S(0) + 0.06, B, 5, "");
            var t2 = Slime(x + a, t1 + 2.4, 9.6 * K, S(1) + 0.03, G, 6, "");
            var u = Hop(0, 66, 7).Item1;
            Slime(x + a * 2.2, t2 + 2 - u, 6.6 * K, S(2), P, 7, u != 0 ? "joy" : "");
        }
        {
            var (u, s) = Hop(35, 64, 11);
            var x = 90;
            Shade(x, 4);
            Slime(x, h - 2 - u, 4.6 * K, s, B, 8, u != 0 ? "joy" : "");
        }
        {
            var (u, s) = Hop(5, 82, 7);
            var x = w - 5;
            Shade(x, 6);
            Slime(x, h - 2 - u, 6 * K, s, G, 9, "");
        }
    }

    // Fairy Princess: a castle above the clouds. Fairies leave trails of glitter.
    internal static void Cloudcastle(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.74 : 1;
        var sx = w - 38;
        var sy = h * 0.52;
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1.06 - Dist((x - sx) / 92.0, (y - sy) / 58);
            return Ramp(Clamp(q), [Tone.E2, Tone.None, Tone.None, Tone.E1, Tone.L6, Tone.L6], x, y, 1);
        });
        Twinkle(p, n, w, h * 0.7, 26, [Tone.E0, Tone.E4, Tone.E3], 17);
        double B(int i) => 1.3 * Math.Sin(n / 27.0 + i * 1.8);
        void P((int, int, int)[] L, Tone[] T, int k, double lx = -0.5) => Puffs(p, Map<(int, int, int), (double, double, double)>(L, (q2, i) =>
        {
            var (x, y, r) = q2;
            return ((x < 0 ? w + x : x) + B(i + k), h - y * K + B(i + 2) * 0.35, r * (0.4 + 0.6 * K));
        }), T, lx, -0.8);
        foreach (var (x, y0, r, i) in (ReadOnlySpan<(int, double, int, int)>)[(96, 0.22, 7, 0), (30, 0.79, 11, 2)])
        {
            var y = y0 * h + 1.6 * Math.Sin(n / 19.0 + i);
            if (i != 0)
            {
                for (var v = 0; v < r * 1.1; v++)
                {
                    var W = r * Math.Pow(1 - v / (r * 1.1), 0.8) * (0.86 + 0.2 * Noise(v / 2.0, 4));
                    for (var u = -W; u <= W; u++) p.Put(x + u, y + v, v < 2 ? (u < 0 ? Tone.E1 : Tone.E2) : u < -W * 0.2 ? Tone.E3 : Tone.E4);
                }
                p.Box(x - 1, y - 7, 2, 8, Tone.E5);
                Puffs(p, [(x + 4, y - 9, 4.4), (x - 5, y - 9, 4.6), (x, y - 12, 5.4), (x, y - 8, 4)], [Tone.E4, Tone.E3, Tone.E2, Tone.E1], -0.5, -0.8);
                p.Box(x + 5, y + 1, 1, 9 + (n >> 2) % 2, Tone.E8);
                p.Box(x + 6, y + 1, 1, 7, Tone.E0);
            }
        }
        P([(6, 12, 9), (22, 7, 9), (-72, 11, 9), (-58, 15, 9), (44, 6, 8), (62, 8, 9)], [Tone.E3, Tone.E2, Tone.E2, Tone.E1], 0);
        // The castle. Every tower is round and lit from the left.
        void Tower(int x, double top, int r, int roof, int i, Tone[]? T = null, Tone[]? C = null, bool win = true)
        {
            T ??= [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0];
            C ??= [Tone.D9, Tone.E9, Tone.E9, Tone.E8, Tone.L8];
            top = h - top * K;
            var H = roof * K;
            var foot = h;
            for (var u = -r; u <= r; u++)
            {
                var l = 0.64 - u / (r + 0.6) * 0.52;
                for (var y = Round(top); y < foot; y++) p.Put(x + u, y, Ramp(Clamp(l - (y < top + 1.5 ? 0.25 : 0) - (y - top) / 130), T, x + u, y, 0.6));
            }
            for (var u = -r - 1; u <= r + 1; u++) p.Box(x + u, top - 1, 1, 2, u < 0 ? T[4] : T[2]);
            if (H != 0)
            {
                for (var v = 0; v <= H; v++)
                {
                    var q = v / H;
                    var W = (r + 1.6) * Math.Pow(q, 1.25);
                    for (var u = -W; u <= W; u++) p.Put(x + u, top - 1 - H + v, Ramp(Clamp(0.66 - u / (W + 0.7) * 0.5 - (Mod(v, 4) < 1 && v > 3 ? 0.18 : 0)), C, Round(x + u), v, 0.4));
                }
                var f = top - 2 - H;
                p.Box(x, f - 6, 1, 6, Tone.E5);
                for (var k = 0; k < 5; k++) p.Box(x + 1 + k, f - 6 + 0.9 * Math.Sin(n / 4.0 - k * 0.8 + i) * k / 4, 1, 3 - k * 0.5, k < 2 ? Tone.X : Tone.E3);
                p.Disc(x, f - 7, 0.8, Tone.E7);
            }
            else
                for (var u = -r - 1; u <= r + 1; u += 2) p.Box(x + u, top - 3, 1, 2, u < 0 ? T[4] : T[2]);
            if (win)
            {
                for (var y = top + 5; y < foot - 14 * K; y += 9 * K)
                {
                    var lit = Mod(Floor(n / 45.0) + i + Round(y), 5) > 0;
                    p.Box(x - 1, y, 2, 4, lit ? Tone.E6 : Tone.E5);
                    p.Box(x - 1, y - 1, 2, 1, Tone.E4);
                    if (lit) p.Put(x, y + 3, Tone.E7);
                }
            }
        }
        Tone[] F = [Tone.E3, Tone.E3, Tone.E2, Tone.E2, Tone.E1];
        Tone[] FC = [Tone.E4, Tone.E9, Tone.E8, Tone.E8, Tone.E8];
        Tower(w - 62, 24, 3, 9, 5, F, FC, false);
        Tower(w - 21, 46, 3, 10, 6, F, FC, false);
        Tower(w - 3, 40, 3, 11, 7, F, FC, false);
        Tower(w - 39, 40, 6, 18, 1);
        Tower(w - 12, 34, 5, 13, 2);
        Tower(w - 53, 27, 4, 11, 3);
        Tower(w - 27, 24, 11, 0, 4, [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0], [Tone.D9, Tone.E9, Tone.E9, Tone.E8, Tone.L8], false);
        {
            var x = w - 27;
            var y = h - 22 * K;
            p.Disc(x, y + 4, 4, Tone.E4);
            p.Disc(x, y + 4, 3, Tone.E6);
            p.Box(x, y + 1, 1, 7, Tone.E7);
            p.Box(x - 3, y + 4, 7, 1, Tone.E7);
        }
        P([(-66, 9, 9), (-50, 11, 9), (-36, 9, 10), (-20, 12, 9), (-4, 13, 11)], [Tone.E3, Tone.E2, Tone.E1, Tone.E0], 4);
        P([(2, 1, 10), (16, 0, 9), (32, -2, 9), (48, 0, 10), (66, -1, 9), (84, 1, 10), (-40, 0, 10), (-24, 1, 9), (-6, 2, 11)], [Tone.E2, Tone.E2, Tone.E1, Tone.E0, Tone.E0], 8);
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(w - 47, 0.1, 0), (w - 4, 0.24, 33), (46, 0.7, 60), (90, 0.6, 80)])
        {
            var q = Mod(n + o, 94);
            if (q < 22) Glint(p, x, y * h, 4.2 * Math.Sin(q / 22 * Math.PI), Tone.E0, Tone.E0);
        }
    }

    // Demonlord: a keep above a river of fire. Behind it stands a dark figure with horns, black against the red glow.
    internal static void Demonkeep(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.74 : 1;
        var dx = w - 30;
        var lava = h - Round(9 * K);
        // His robe reaches down to the rocks, however tall the bubble is.
        var dy = Math.Max(h * 0.42, lava - 33.4);
        // Smoke, lit from below and from behind.
        var S1 = Cloth(p, "smoke", 16, 8);
        var S2 = Cloth(p, "smoke 2", 8, 4);
        var S3 = Cloth(p, "fire", 8, 2);
        var S4 = Cloth(p, "crust", 16, 2);
        Pixels(p, w, lava, (x, y) =>
        {
            var s = At(S1, x + n * 0.22, y + n * 0.1) * 0.62 + At(S2, x - n * 0.13, y) * 0.24;
            var q = s * 0.9 + 0.36 * ((double)y / h) - 0.12 + 0.78 * Clamp(1 - Dist((x - dx) / 52.0, (y - dy) / 42));
            return Ramp(Clamp(q - 0.12), [Tone.None, Tone.E6, Tone.E6, Tone.E5, Tone.E5, Tone.E4], x, y, 0.8);
        });
        // The demon lord: only a dark shape with horns, without a face.
        {
            (double, double, double)[] HORN = [(5, -4.4, 2.9), (10, -5.6, 2.9), (15, -8.6, 2.6), (18.4, -13.6, 2.2), (19.4, -19.4, 1.6), (18, -25, 1), (16.4, -28, 0.5)];
            Stamp(p, $"lord {K}", dx + 1.2 * Math.Sin(n / 31.0), dy + 0.9 * Math.Sin(n / 13.0), 46 * K, (u, v) =>
            {
                u /= K * 0.92;
                v /= K;
                var U = Math.Abs(u);
                if (v > 40) return Tone.None;
                var horn = v < 0 && Some<(double, double, double)>(HORN[1..], (q2, i) =>
                {
                    var (x, y, r) = q2;
                    var (a, b, q) = HORN[i];
                    var t = Clamp(((U - a) * (x - a) + (v - b) * (y - b)) / (Square(x - a) + Square(y - b)));
                    return Dist(U - a - (x - a) * t, v - b - (y - b) * t) < q + (r - q) * t;
                });
                var head = Square(U / 6.4) + Square((v + 1.6) / 9.4) < 1 || (v > 0 && v < 10 && U < 6.3 - v * 0.42);
                var neck = v > 4 && v < 15 && U < 3.4 + Math.Max(0, v - 9) * 1.3;
                var plate = Tri3(U, v, (10, 13), (22.5, 3), (20.5, 18)) || Tri3(U, v, (13, 18), (26, 10.5), (21, 23));
                var robe = v > 10.5 + U * 0.15 && U < (v < 19 ? 21 : 18.5 + Math.Pow((v - 19) / 20, 1.7) * 11);
                if (!(horn || head || neck || plate || robe)) return Tone.None;
                return robe && v > 20 && Math.Abs(Mod(U + 2 - (v - 20) * 0.22, 7) - 3.5) < 0.5 && U > 4 ? Tone.E7 : Tone.E8;
            });
        }
        // Rocks and the keep. Lit at the edges by the fire below.
        void Spike(PopCanvas p, int x, double tall, int wide, int i, Tone[] T)
        {
            tall *= K;
            var foot = lava + 2;
            for (var v = 0; v < tall; v++)
            {
                var q = v / tall;
                var W = wide / 2.0 * Math.Pow(1 - q, 1.25) * (0.82 + 0.36 * Noise(v / 3.0, i * 7));
                var X = x + (Bits(i, 2) - 0.5) * 6 * q * q;
                for (var u = -W; u <= W; u++) p.Put(X + u, foot - v, u > W - 1 && q < 0.7 ? T[3] : Ramp(Clamp(0.72 - q * 1.1 + u / wide * 0.6), T, Round(X + u), foot - v, 0.9));
            }
        }
        Tone[] R1 = [Tone.E7, Tone.E6, Tone.E5, Tone.E5];
        Tone[] R2 = [Tone.E8, Tone.E8, Tone.E7, Tone.E4];
        Frozen("rocks", p, w, h, p =>
        {
            ReadOnlySpan<(int, int, int)> list = [(4, 20, 16), (23, 12, 14), (38, 17, 13), (58, 13, 15), (76, 18, 14), (w - 49, 13, 13), (w - 12, 15, 14)];
            for (var i = 0; i < list.Length; i++)
            {
                var (x, t, q) = list[i];
                Spike(p, x, t, q, i, R1);
            }
        });
        void Tower(int x, int top, int r, int roof, int i)
        {
            var t = h - top * K;
            var H = roof * K;
            for (var y = Round(t); y < lava + 2; y++)
            {
                var g = Clamp((y - lava + 16 * K) / (16 * K));
                for (var u = -r; u <= r; u++) p.Put(x + u, y, Ramp(Clamp(0.12 + g * 0.5 + (double)u / r * 0.24), [Tone.E8, Tone.E7, Tone.E6, Tone.E5, Tone.E4], x + u, y, 0.7));
            }
            for (var v = 0; v <= H; v++)
            {
                var q = v / H;
                var W = (r + 2) * Math.Pow(q, 1.6) + 0.3;
                for (var u = -W; u <= W; u++) p.Put(x + u, t - H + v, u > W - 1 ? Tone.E4 : u > 0 ? Tone.E7 : Tone.E8);
            }
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
            {
                p.Box(x + m * (r + 1), t - 3 * K, 1, 5 * K, m > 0 ? Tone.E4 : Tone.E8);
                p.Put(x + m * (r + 2), t - 4 * K, m > 0 ? Tone.E4 : Tone.E8);
            }
            for (var y = t + 4; y < lava - 5; y += 8 * K)
            {
                var f = 0.5 + 0.5 * Math.Sin(n / 5.0 + i * 2 + y);
                p.Box(x - 1, y, 2, 4 * K, f > 0.3 ? Tone.E2 : Tone.E3);
                p.Box(x - 1, y + 1, 1, 2, Tone.E1);
            }
        }
        // The keep stands to the left of him, one tower at the right edge.
        Tower(w - 3, 25, 3, 13, 2);
        Tower(59, 15, 3, 7, 1);
        Tower(77, 17, 3, 8, 3);
        Tower(68, 21, 4, 9, 5);
        p.Box(57, h - 13 * K, 23, 13 * K - 8, Tone.E7);
        for (var u = 0; u < 23; u += 3) p.Box(57 + u, h - 14.6 * K, 2, 2, Tone.E7);
        {
            var x = 68;
            var y = h - 9 * K;
            for (var u = -3; u <= 3; u++) p.Box(x + u, y - 6 * K + Math.Abs(u) * 0.9, 1, 6 * K - Math.Abs(u) * 0.9, Math.Abs(u) == 3 ? Tone.E4 : Math.Abs(u) > 1 ? Tone.E3 : Tone.E2);
            p.Box(x, y - 4 * K, 1, 4 * K, Tone.E1);
        }
        Tower(18, 21, 3, 9, 4);
        Frozen("rocks 2", p, w, h, p =>
        {
            ReadOnlySpan<(int, int, int)> list2 = [(45, 11, 12), (w - 50, 9, 10), (w - 14, 9, 12), (-2, 16, 14), (31, 9, 11)];
            for (var i = 0; i < list2.Length; i++)
            {
                var (x, t, q) = list2[i];
                Spike(p, x, t, q, i + 10, R2);
            }
        });
        // The river of fire, crust on top.
        for (var y = lava; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var z = (double)(y - lava) / (h - lava);
                var q = At(S3, (x + n * (0.2 + z * 0.14)) / (0.8 + z * 0.6), y * 1.1 + n / 19.0);
                var c = At(S4, x * 1.4 + n * 0.28, y * 1.6 + 9);
                p.Put(x, y, c > 0.7 ? (c < 0.74 ? Tone.E3 : Tone.E7) : q > 0.7 ? Tone.E0 : q > 0.5 ? Tone.E1 : q > 0.27 ? Tone.E2 : Tone.E3);
            }
        }
        for (var x = 0; x < w; x++)
        {
            if (Noise(x / 4.0 + n / 11.0, 3) > 0.4) p.Put(x, lava, Tone.E1);
        }
        Frozen("near rocks", p, w, h, p =>
        {
            ReadOnlySpan<(int, double, int)> list3 = [(-3, 11, 26), (13, 5, 16), (w + 2, 12, 30), (w - 16, 6, 18), (62, 4, 20), (45, 2.6, 12)];
            for (var i = 0; i < list3.Length; i++)
            {
                var (x, t, q) = list3[i];
                for (var u = -q / 2.0; u <= q / 2.0; u++)
                {
                    var H = t * K * Math.Pow(1 - Math.Abs(u) / (q / 2.0), 0.6) * (0.7 + 0.5 * Noise((x + u) / 3, i + 50));
                    for (var v = 0; v < H; v++) p.Put(x + u, h - 1 - v, v > H - 1.4 ? Tone.E4 : v > H - 3 ? Tone.E6 : Tone.E8);
                }
            }
        });
        for (var i = 0; i < 6; i++)
        {
            var q = Mod(n + i * 29, 84);
            var k = Floor((n + i * 29) / 84.0);
            var x = Bits(i, k) * w;
            if (q < 26)
            {
                var y = lava + 2 - 15 * K * Math.Sin(q / 26 * Math.PI) * (0.6 + 0.6 * Bits(i, k + 3));
                p.Box(x + q * 0.25, y, 2, 2, q < 13 ? Tone.E1 : Tone.E2);
                p.Put(x + q * 0.25, y + 3, Tone.E3);
            }
        }
        for (var i = 0; i < 40; i++)
        {
            var q = Mod(n * (0.6 + 0.8 * Bits(i, 3)) + i * 9, 92);
            var x = Bits(i, 1) * w + 6 * Math.Sin(q / 8 + i);
            var y = h - q * 0.9;
            if (Dist((x - dx) / 9, (y - dy) / 13) > K) p.Put(x, y, q > 64 ? Tone.E4 : q > 34 ? Tone.E3 : i % 3 != 0 ? Tone.E2 : Tone.E1);
        }
    }

    // Necromancer: a circle of runes in a graveyard. Souls rise out of it, and hands out of the ground.
    internal static void Soulcircle(PopCanvas p, int n, int w, int h)
    {
        var K = h < 60 ? 0.76 : 1;
        var cx = 74;
        var cy = h - 9 * K;
        var RX = 31;
        var RY = 6.6 * K;
        var beat = 0.5 + 0.5 * Math.Sin(n / 12.0);
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.92 - Dist((x - cx - 8) / 78.0, (y - cy + 10) / 58) + 0.1 * Sine(x / 11.0 + n / 31.0 + y / 13.0);
            return q > 0 ? Ramp(Clamp(q * 0.72), [Tone.None, Tone.E6, Tone.E5, Tone.E4], x, y, 1) : Tone.None;
        });
        Twinkle(p, n, w, h * 0.5, 22, [Tone.E8, Tone.E9, Tone.E4], 57);
        // A pale moon behind it all, then a dead wood in the fog.
        {
            var mx = w - 27;
            var my = h * 0.29;
            var r = 15 * K;
            Halo(p, mx, my, r * 1.9, [Tone.E5, Tone.E4]);
            Stamp(p, $"moon {h}", mx, my, r + 1, (u, v) =>
            {
                var d = Dist(u, v);
                if (d > r) return Tone.None;
                foreach (var (a, b, c) in (ReadOnlySpan<(double, double, double)>)[(-0.35, -0.3, 0.2), (0.3, 0.1, 0.27), (-0.2, 0.42, 0.18), (0.12, -0.62, 0.13), (-0.7, 0.1, 0.12)])
                {
                    if (Dist(u / r - a, v / r - b) < c) return Tone.E9;
                }
                return Ramp(Clamp(0.72 - (u + v) / r * 0.24 + 0.2 * (Noise(u / 3 + 9, v / 3 + 9) - 0.5)), [Tone.E4, Tone.E9, Tone.E8, Tone.E8], u + 40, v + 40, 0.8);
            });
        }
        void Tree(PopCanvas p, double x, double b, double l, double a, double r, Tone t, int i, int d = 0)
        {
            var s = a + 0;
            var X = x + Math.Cos(s) * l;
            var Y = b + Math.Sin(s) * l;
            var c = Ceil(l);
            for (var k = 0; k <= c; k++)
            {
                var q = (double)k / c;
                var W = r * (1 - q * 0.4);
                p.Box(x + (X - x) * q - W / 2 + Math.Sin(q * 5 + i) * 0.7, b + (Y - b) * q, Math.Max(1, W), 1, t);
            }
            if (d < 3)
            {
                Tree(p, X, Y, l * 0.68, a - 0.35 - 0.5 * Bits(i, d), r * 0.58, t, i * 2 + 1, d + 1);
                Tree(p, X, Y, l * 0.62, a + 0.45 + 0.4 * Bits(i, d + 4), r * 0.58, t, i * 2 + 2, d + 1);
                if (d == 1) Tree(p, x + (X - x) * 0.5, b + (Y - b) * 0.5, l * 0.5, a + (i % 2 != 0 ? 0.9 : -0.9), r * 0.4, t, i + 3, 3);
            }
        }
        Frozen("dead wood", p, w, h, p =>
        {
            Tree(p, 66, h - 12 * K, 9 * K, -1.5, 2, Tone.E5, 5);
            Tree(p, 11, h - 10 * K, 11 * K, -1.45, 2.4, Tone.E5, 2);
            Tree(p, w - 66, h - 12 * K, 8 * K, -1.7, 1.6, Tone.E5, 8);
            Bank(p, w, h, x => h - 15 * K + 3 * Math.Sin(x / 19 + 1) - 3 * Clamp((x - 110) / 28), [Tone.E6, Tone.E5, Tone.E5, Tone.E4], 9);
        });
        // Graves. They catch the green light on the side of the circle.
        void Grave(PopCanvas p, int x, double b, int W, double H, string kind, double a, bool lit, Tone[] T)
        {
            var C = Or(Math.Sign(cx - x), 1);
            Form(p, x, b - H / 2, H, a, (u, v, X, Y) =>
            {
                v += H / 2;
                var y = v;
                var A = Math.Abs(u);
                bool hit = false;
                if (kind == "cross") hit = (A < W * 0.2 && y > 0) || (A < W / 2.0 && Math.Abs(y - H * 0.32) < W * 0.19);
                else hit = A < W / 2.0 && y > (kind == "round" ? W / 2.0 - Math.Sqrt(Math.Max(0, W * W / 4.0 - u * u)) : A > W * 0.3 ? 2 : 0);
                if (!hit || y > H) return Tone.None;
                var e = u * C / (W / 2.0);
                if (kind != "cross" && W > 7 && y > H * 0.3 && y < H * 0.75 && A < W * 0.28 && Round(y) % 2 == 0) return T[0];
                return e > 0.62 && lit ? Tone.E2 : Ramp(Clamp(0.42 + e * 0.32 - y / H * 0.25), T, X, Y, 0.8);
            });
            for (var k = -2; k <= W / 2.0 + 2; k += 2) p.Box(x + k - W / 4.0, b - 1 - ((k & 2) != 0 ? 1 : 0), 1, 2, Tone.E4);
        }
        Tone[] F = [Tone.E6, Tone.E5, Tone.E4, Tone.E4];
        Tone[] N = [Tone.E7, Tone.E5, Tone.E9, Tone.E9, Tone.E8];
        Frozen("far graves", p, w, h, p =>
        {
            foreach (var (x, y, W, H, k, a) in (ReadOnlySpan<(int, int, int, int, string, double)>)[(27, 13, 5, 8, "round", -0.1), (44, 12, 5, 9, "cross", 0.1), (92, 13, 5, 8, "round", 0.08), (108, 14, 5, 9, "cross", -0.1), (w - 16, 16, 6, 10, "square", 0.12)])
                Grave(p, x, h - y * K, W, H * K, k, a, false, F);
            Bank(p, w, h, x => h - 9 * K + 1.6 * Math.Sin(x / 14 + 2), [Tone.E7, Tone.E7, Tone.E6, Tone.E5], 10);
        });
        // The circle: two rings with runes between them, and light that stands on it.
        var BE = Cloth(p, "beam", 4, 16);
        for (var y = Round(h * 0.06); y < cy; y++)
        {
            for (var x = cx - RX; x <= cx + RX; x++)
            {
                var u = (double)(x - cx) / RX;
                var up = (cy - y) / cy;
                var edge = 1 - Math.Abs(u);
                var q = (0.62 + 0.18 * beat) * (1 - up * 0.85) * (0.55 + 0.45 * Math.Abs(u)) * Clamp(edge * 7) * (0.72 + 0.6 * At(BE, x * 1.5, y + n * 1.8));
                if (q > 0.16 + Grain(x, y) * 0.62) p.Put(x, y, q > 0.58 ? Tone.E3 : Tone.E4);
            }
        }
        Form(p, cx, cy, RX + 2, 0, (u, v, _, _) =>
        {
            var d = Dist(u / RX, v / RY);
            var g = Math.Atan2(v / RY, u / RX) + n / 34.0;
            if (d > 1.05) return Tone.None;
            if (d > 0.93) return Tone.E1;
            if (d > 0.86) return Tone.E3;
            if (d > 0.68)
            {
                var k = Mod(g * 14 / 6.283, 1);
                var id = Floor(Mod(g * 14 / 6.283, 14));
                return k > 0.25 && k < 0.75 && Hash(id, Round(k * 5) + Round(d * 12)) > 0.38 ? Tone.E2 : Tone.E5;
            }
            if (d > 0.62) return Tone.E2;
            var a = Mod(g * 5 / 6.283 + 0.5, 1) - 0.5;
            var star = Math.Abs(d * Math.Cos(a * 6.283 / 5) - 0.4) < 0.05;
            return star ? Tone.E2 : d < 0.2 + 0.1 * beat ? Tone.E1 : Tone.E4;
        });
        (double, Action) Soul(double o, int i)
        {
            var span = 210;
            var q = Mod(n * 0.9 + o * span, span) / span;
            (double, double, double) At(double z)
            {
                var g = z * 9.5 + i * 2.1;
                var r = 16 + 52 * Math.Pow(z, 0.8);
                return (cx + 10 * z + r * Math.Cos(g), cy - 5 * K - z * (h * 0.9) + (3 + 7 * z) * Math.Sin(g), Math.Sin(g));
            }
            var (x, y, s) = At(q);
            var f = Clamp(Math.Min(q * 9, (1 - q) * 7));
            var R = (3 + 3.4 * q) * (0.4 + 0.6 * K) * (0.85 + 0.15 * s) * f;
            if (R < 0.8)
            {
                return (s, () =>
                {
                }
                );
            }
            return (s, () =>
            {
                var so = Softly(p, x, y, R);
                for (var k = 13; k > 0; k--)
                {
                    var (X, Y, _) = At(q - k * 0.0048);
                    var r = R * (1 - k / 14.0);
                    p.Disc(X, Y + k * 0.25, r, (k > 8 ? Tone.E4 : k > 4 ? Tone.E3 : Tone.E2) | so);
                }
                Ball(p, x, y, R, R * 1.08, s > -0.2 ? [Tone.E2, Tone.E1, Tone.E0, Tone.E0] : [Tone.E3, Tone.E2, Tone.E1, Tone.E1], -0.3, -0.6, so);
                if (R > 2.2)
                {
                    var X = Round(x);
                    var Y = Round(y);
                    var e = R > 4 ? 2 : 1;
                    var o = so != Tone.None ? Tone.None : Tone.E7;
                    if (o != Tone.None)
                    {
                        p.Box(X - 1 - e, Y - 1, e, 2 + ((e > 1) ? 1 : 0), o);
                        p.Box(X + 1, Y - 1, e, 2 + ((e > 1) ? 1 : 0), o);
                        p.Box(X - ((e > 1) ? 1 : 0), Y + 2 + ((e > 1) ? 1 : 0), e, 1 + (e > 1 ? 1 : 0), o);
                    }
                }
            }
            );
        }
        var souls = Map<int, (double, Action)>([0, 1, 2, 3, 4, 5, 6], (i, _) => Soul(i / 7.0, i));
        foreach (var (_, f) in Filter<(double, Action)>(souls, (q2, _) =>
        {
            var s = q2.Item1;
            return s < 0;
        })) f();
        foreach (var (_, f) in Filter<(double, Action)>(souls, (q3, _) =>
        {
            var s = q3.Item1;
            return s >= 0;
        })) f();
        // In front: big graves, and hands of bone.
        void Hand(int x, double a, double s, int o)
        {
            var q = Mod(n + o, 170);
            var up = q < 20 ? Smooth(q / 20) : q < 128 ? 1 : q < 148 ? 1 - Smooth((q - 128) / 20) : 0;
            if (up == 0) return;
            var b = h + 2 + (1 - up) * 22 * s;
            var C = Math.Cos(a);
            var S = Math.Sin(a);
            (double, double) At(double u, double v) => (x + (u * C - v * S) * s, b + (u * S + v * C) * s);
            void Bone(double u, double v, double U, double V, double r, Tone[] t)
            {
                var (A, B) = At(u, v);
                var (X, Y) = At(U, V);
                Limb(p, A, B, X, Y, r * s, r * s * 0.9, t, -0.6, -0.4);
            }
            Tone[] B = [Tone.E4, Tone.E9, Tone.E8, Tone.E0];
            Bone(-1.4, 2, -1.4, -9, 1, B);
            Bone(1.6, 2, 1.4, -9, 1, B);
            var (X, Y) = At(0, -11);
            Ball(p, X, Y, 3.4 * s, 2.7 * s, B, -0.6, -0.5);
            ReadOnlySpan<(double, double, double, double, double, double)> list = [(-3.4, -12, -7, -15, -6.4, -19), (-1.6, -13, -3, -18, -1.8, -22), (0.6, -13, 1, -18.6, 2.2, -22.6), (2.6, -12.6, 4.6, -17, 6.2, -20), (3, -10.4, 7, -11, 9, -13.6)];
            for (var i = 0; i < list.Length; i++)
            {
                var (u, v, U, V, uu, vv) = list[i];
                var c = 0.5 + 0.5 * Math.Sin(n / 7.0 + i * 0.7 + o);
                var ux = uu * (1 - c * 0.12);
                var vy = vv + c * 3;
                Bone(u, v, U, V, 0.85, B);
                Bone(U, V, ux, vy, 0.8, B);
                var (k, l) = At(U, V);
                p.Put(k, l, Tone.E9);
            }
        }
        Grave(p, 18, h - 1, 13, 18 * K, "round", -0.07, true, N);
        Grave(p, w - 6, h + 1, 12, 17 * K, "square", 0.09, true, N);
        Grave(p, 37, h + 1, 9, 13 * K, "cross", 0.1, true, N);
        Hand(w - 27, -0.12, 0.95 * K, 20);
        Hand(52, 0.16, 0.72 * K, 95);
        Hand(4, 0.25, 0.6 * K, 60);
        // A dead tree at the edge, with a crow that looks round.
        {
            (int, double)[][] lim = [[(w + 3, h), (w - 1, h * 0.7), (w - 4, h * 0.42), (w + 2, h * 0.16)], [(w - 3, h * 0.56), (w - 14, h * 0.44), (w - 28, h * 0.42), (w - 42, h * 0.33)], [(w - 32, h * 0.41), (w - 38, h * 0.42), (w - 46, h * 0.47)], [(w - 3, h * 0.34), (w - 10, h * 0.19), (w - 21, h * 0.11), (w - 24, h * 0.02)], [(w - 12, h * 0.46), (w - 22, h * 0.54), (w - 28, h * 0.54)]];
            for (var i = 0; i < lim.Length; i++)
            {
                var L = lim[i];
                Curve(p, Map<(int, double), (double, double)>(L, (q4, k) =>
                {
                    var (x, y) = q4;
                    return (x + (i != 0 ? 0.8 * Math.Sin(n / 21.0 + i) * k / 3 : 0), y);
                }), Tone.E7, q => i != 0 ? 2.3 - q * 2 : 7 - q * 3.6);
            }
            var X = w - 26;
            var Y = Round(h * 0.42) - 4;
            var m = Mod(Floor(n / 40.0), 3) != 0 ? -1 : 1;
            p.Box(X - 1, Y, 1, 3, Tone.E7);
            p.Box(X + 1, Y, 1, 3, Tone.E7);
            Ball(p, X, Y - 2, 4.4, 3, [Tone.E7], -0.5, -0.7);
            Limb(p, X + 2, Y - 1, X + 8, Y + 2, 2, 0.8, [Tone.E7]);
            Ball(p, X - 2, Y - 5, 2.7, 2.5, [Tone.E7], -0.5, -0.7);
            p.Box(X - 2 + m * 3.6, Y - 5, 2, 1, Tone.E7);
            if (Mod(n, 70) > 3) p.Put(X - 2 + m, Y - 5.5, Tone.E1);
        }
        for (var x = 0; x < w; x++)
        {
            var l = 1 + 3 * Hash(x, 5);
            var s = Round(0.8 * Math.Sin(n / 11.0 + x / 9.0));
            var c = Math.Abs(x - cx) < RX + 5 ? 0.4 : 1;
            p.Box(x, h - l * c, 1, l, Math.Abs(x - cx) < 48 && x % 3 == 0 ? Tone.E4 : Tone.E7);
            if (l * c > 3) p.Put(x + s, h - l - 1, Tone.E5);
        }
        for (var i = 0; i < 26; i++)
        {
            var q = Mod(n * (0.5 + 0.5 * Bits(i, 3)) + i * 11, 84);
            var x = cx + (Bits(i, 1) - 0.5) * 62 + 3 * Math.Sin(q / 8 + i);
            var y = h - 5 - q * 0.8;
            p.Put(x, y, q > 60 ? Tone.E4 : i % 3 != 0 ? Tone.E2 : Tone.E1);
        }
    }
}
