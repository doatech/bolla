using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopXivModdingScene
{
    // A thick line with round ends, one tone from fn(t, x, y) or fixed.
    private static void Limb(PopCanvas p, double x, double y, double X, double Y, double r, Tone t, Tone soft = Tone.None)
    {
        var c = Or(Ceil(Dist(X - x, Y - y) * 1.5), 1);
        for (var i = 0; i <= c; i++)
        {
            var q = (double)i / c;
            var cx = x + (X - x) * q;
            var cy = y + (Y - y) * q;
            for (var v = -r; v <= r; v++)
            {
                for (var u = -r; u <= r; u++)
                {
                    if (u * u + v * v <= r * r + 0.3) p.Put(cx + u, cy + v, t, soft);
                }
            }
        }
    }

    // Letters z that rise from someone asleep.
    private static void Snore(PopCanvas p, int n, int x, int y, int o, Tone t, Tone faint)
    {
        for (var i = 0; i < 2; i++)
        {
            var q = Mod(n + o + i * 45, 90);
            if (q < 66) p.Art("zed", x + q * 0.12 + 2 * Math.Sin(q / 9), y - q * 0.3, q > 50 ? faint : t);
        }
    }

    private static void Bokeh_(PopCanvas p, int n, int w, int h)
    {
        foreach (var (x, y, r, i) in (ReadOnlySpan<(int, double, int, int)>)[(16, 0.62, 7, 0), (52, 0.68, 5, 2), (80, 0.6, 8, 4), (102, 0.22, 7, 1), (128, 0.36, 9, 3), (122, 0.08, 5, 5)])
        {
            var X = x + 2 * Math.Sin(n / 37.0 + i);
            var Y = y * h + 1.5 * Math.Sin(n / 29.0 + i * 2);
            Form(p, X, Y, r, 0, (u, v, a, b) =>
            {
                var d = Dist(u, v);
                return d > r ? Tone.None : d > r - 1 ? Tone.F7 : (a + b) % 2 != 0 ? Tone.F7 : Tone.None;
            });
        }
    }

    private static readonly string[] CROWN =
    [
        "...............r...............",
        "..w...........rRr...........w..",
        ".wyw....w.....rrr.....w....wyo.",
        "..y....wyw.....y.....wyo....o..",
        "..yy....y.....wyo.....y....oo..",
        "..wyy..wyo....wyo....wyo..oyo..",
        "..wyyy.wyyvvvwyyyovVVwyoo.oyo..",
        "...wyyyyyyvvvwyRyovVVyyyoooyo..",
        "...wyyyyyyyvwyRrRyoVyyyyyoooo..",
        "...wyyyyyyyyyyyryyyyyyyyyoooo..",
        "...wyyyyyyyyyyyyyyyyyyyyooooo..",
        "...wwwwwwwwwwwwwwwwwwwwyyyooo..",
        "....obbooRroobbbooRroobboood...",
        "....obbooRroobbbooRroobboood...",
        "....wwwwwwwwwwwwwwwwwwyyyooo...",
    ];

    private static string[] AFK(string key) => key switch { "cat" => [".h........h.", ".Hh......hh.", ".HHhhhhhhhd.", ".HHHHhhhhhd.", "HHHHHhhhhhdd", "HHfHfffhfhdd", "HhfffffffFhd", "HhfkkffkkFhd", "hhpffffffphd", ".hhfffffFhd.", ".hhhFFFFhhd.", "..hcCCcccd..", "..cCCcccccd.", "..fcCCcccdF.", "..fdCCccddF.", "...wwwwwww..", "...wwwWWWW..", "....ff.fF...", "....ff.fF...", "....bb.bb..."], "knight" => ["....hhhhhh....", "...hHHHhhhd...", "..hHHHhhhhhd..", "..hHffffffhd..", "..hfkkffkkFd..", "..hffffffFFd..", "..hhHhhhhhhd..", ".cChHHhhhhdcd.", "cCCchHHhhdcccd", "cCCcchhhdccccd", "cCcccgggcccccd", "fFccccccccccfF", "ffcccccccccdFF", ".cCCccddcCCccd", "cCCccd.cCCcccd", "bbbbb..bbbbbb."], "flat" => ["....hhh................", "..hhHHhh...ccc.........", ".hHHHfffh.cCCcccc......", ".hHHffkfffCCccccccww...", "hhHhfffpfFcccccccwwwwbb", ".hhhhFFFfffcccddwwWWWbb"], "small" => [".....rr.....", "....rRrr....", "...rRRrrd...", "..rRRRrrrd..", "..rRRrrrrd..", "rrgggggggddd", ".hhffffffhd.", ".hfkkffkkFd.", ".hpffffffpd.", "..hfffffFd..", "..cCCcccd...", ".fcCcccccdF.", "..cCccccd...", "..ccccccd...", "...ff.fF....", "...bb.bb...."], "tall" => ["...hhhhh....", "..hHHHhhd...", ".hHHHhhhhd..", ".hHfffffhd..", "fHffffffFhf.", ".HfkkfkkFhd.", ".HffffffFhd.", ".HhffffFhhd.", ".HhhFFFhhhd.", ".HhcCccchhd.", ".HcCCccccdd.", ".hfffcfffFd.", ".hcffffFFcd.", "..cCCcccd...", "..gggggggg..", "..cCCcccd...", "..cCCcccd...", "..cCc.ccd...", "..CCc.ccd...", "..CCc.ccd...", "..bbb.bbb..."], _ => [] };

    // Limsa AFKer: noon at the white harbour. Everybody on the pier is asleep, and a gull has noticed.
    internal static void Afkpier(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var sea = low ? 28 : 43;
        var pier = h - (low ? 6 : 9);
        Pixels(p, w, sea, (x, y) => Ramp(Clamp((double)y / sea * 0.95 + 0.06 * Math.Sin(x / 17.0)), [Tone.None, Tone.None, Tone.L4, Tone.F0], x, y, 1));
        double B(int i) => 1.1 * Math.Sin(n / 31.0 + i * 1.8);
        Tone[] C = [Tone.E2, Tone.F0, Tone.E0, Tone.E0];
        foreach (var (o, y, r, v) in (ReadOnlySpan<(int, double, int, double)>)[(6, 0.2, 5, 0.05), (70, 0.1, 6, 0.04), (118, 0.24, 7, 0.06)])
        {
            var x = Mod(o + n * v, w + 50) - 25;
            Puffs(p, [(x - r * 1.6, y * h + 2, r * 0.6), (x + r * 1.5, y * h + 2, r * 0.7), (x - r * 0.5, y * h, r), (x + r * 0.7, y * h + 1, r * 0.8)], C, -0.5, -0.8);
        }
        Puffs(p, Map<(int, int, int), (double, double, double)>([(4, 2, 8), (17, 0, 7), (31, 3, 8), (58, 4, 8), (72, 1, 8), (84, 3, 7)], (q, i) =>
        {
            var (x, y, r) = q;
            return (x + B(i), sea + y, r);
        }), C, -0.5, -0.8);
        // The town: round white towers on rock, joined by bridges.
        var K = low ? 0.66 : 1;
        void Tower(int x, int r, double tall, int foot, bool near)
        {
            tall *= K;
            Tone[] T = near ? [Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0] : [Tone.E3, Tone.E2, Tone.E2, Tone.F0];
            var y = foot - tall;
            for (var v = Round(y); v < foot; v++)
            {
                for (var u = -r; u <= r; u++)
                {
                    var top = v - y;
                    p.Put(x + u, v, Ramp(Clamp(0.78 - ((double)u / r) * 0.46), T, x + u, v));
                    if (near && top > 5 && Mod(Round(top), 7) == 1 && Math.Abs(u) < r - 1 && Mod(u + r, 3) == 1)
                    {
                        p.Put(x + u, v, Tone.E6);
                        p.Put(x + u, v + 1, Tone.E6);
                    }
                }
            }
            for (var u = -r - 1; u <= r + 1; u++)
            {
                p.Put(x + u, y, u < 1 ? Tone.E0 : Tone.E2);
                p.Put(x + u, y + 1, u < 0 ? Tone.E1 : Tone.E3);
                if (Mod(u + r, 2) == 0) p.Put(x + u, y - 1, u < 2 ? Tone.E0 : Tone.E2);
            }
        }
        Tower(w - 47, 3, 13, sea, false);
        Tower(w - 9, 5, 36, sea, false);
        Tower(w - 27, 3, 31, sea, false);
        void Bridge(int x0, int x1, int y)
        {
            for (var x = x0; x <= x1; x++)
            {
                p.Box(x, y, 1, 2, Tone.E0);
                var a = Mod(x - x0, 7) - 3;
                p.Box(x, y + 2, 1, Round(4 - Math.Sqrt(Math.Max(0, 9 - a * a)) + (Math.Abs(a) > 2 ? 3 : 0)), Tone.E2);
            }
        }
        Bridge(w - 40, w - 20, sea - Round(13 * K));
        Tower(w - 38, 4, 20, sea, true);
        Bridge(w - 20, w, sea - Round(19 * K));
        Tower(w - 19, 5, 27, sea, true);
        Tower(w - 1, 6, 24, sea, true);
        {
            var x = w - 19;
            var y = sea - Round(28 * K);
            p.Box(x - 2, y - 4, 5, 4, Tone.E1);
            p.Box(x - 2, y - 4, 2, 4, Tone.E0);
            p.Box(x - 3, y - 5, 7, 1, Tone.Z);
            p.Box(x - 1, y - 6, 3, 1, Tone.Z);
            p.Box(x, y - 11, 1, 5, Tone.E3);
            for (var i = 0; i < 6; i++) p.Box(x + 1 + i, y - 11 + Round(0.8 * Math.Sin(n / 3.0 - i * 0.9) + 0.3), 1, 3 - (i > 4 ? 1 : 0), Tone.Z);
        }
        for (var x = w - 54; x < w; x++)
        {
            var t = 3 + 3.5 * Noise(x / 5.0, 4) * Clamp((x - w + 56) / 14.0);
            p.Box(x, sea - t, 1, t, Tone.E8);
            p.Box(x, sea - t, 1, 2 + 1.6 * Noise(x / 2.0, 9), Noise(x / 6.0, 12) > 0.35 ? Tone.E7 : Tone.E1);
            p.Put(x, sea - 1, Tone.E9);
        }
        // The sea, with the sun on it.
        for (var y = sea; y < pier + 2; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = (double)(y - sea) / (pier - sea);
                var l = Math.Sin(x / (2.5 + v * 5) + n / 7.0 + y * 2.3) + 0.5 * Math.Sin(x / 11.0 - n / 12.0 + y);
                var sun = Math.Abs(x - 34) < 14 + v * 22;
                var m = x > w - 48 && v < 0.55;
                p.Put(x, y, y == sea ? Tone.E0 : l > (sun ? 0.75 : 1.32) ? Tone.E0 : l > 0.85 ? Tone.E4 : m && l < 0.5 && l > -0.8 && Noise(x / 4.0, 3) > 0.4 ? Tone.E2 : Ramp(Clamp(v * 0.95 + 0.08), [Tone.E4, Tone.E5, Tone.E5, Tone.E6], x, y, 1));
            }
        }
        // A ship comes by, slowly.
        {
            var x = Mod(n * 0.16 + 62, w + 40) - 20;
            var y = sea + (low ? 5 : 11) + 0.7 * Math.Sin(n / 9.0);
            for (var u = -8; u <= 8; u++)
            {
                var d = 3 - Math.Max(0, Math.Abs(u) - 5) * 0.8;
                p.Box(x + u, y - (u > 6 ? 1 : 0), 1, d, u < 0 ? Tone.E8 : Tone.D8);
                p.Put(x + u, y - (u > 6 ? 1 : 0), Tone.E7);
            }
            p.Box(x - 3, y - 9, 1, 9, Tone.E8);
            p.Box(x + 3, y - 8, 1, 8, Tone.E8);
            foreach (var (a, c, tall, wide) in (ReadOnlySpan<(int, int, int, int)>)[(-3, -9, 8, 5), (3, -8, 7, 4)])
            {
                for (var v = 0; v < tall; v++)
                {
                    var q = wide * Math.Sin(Math.PI * (0.22 + 0.6 * v / tall));
                    p.Box(x + a + 1, y + c + v, q, 1, v % 4 == 3 ? Tone.E1 : Tone.E0);
                    p.Put(x + a + q, y + c + v, Tone.E2);
                    p.Put(x + a - 1, y + c + v, Tone.E1);
                }
            }
            for (var i = 0; i < 9; i++) p.Put(x - 10 - i * 1.5, y + 3 + (i + (n >> 2)) % 2, Tone.E0);
        }
        for (var y = pier; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - pier;
                var a = (x - w / 2.0) * (1 - v * 0.035) + w / 2.0;
                var c = Mod(a, 13);
                p.Put(x, y, v == 0 ? Tone.L7 : v == 5 ? Tone.E9 : v > 5 ? (c < 1.2 ? Tone.E9 : v == 6 ? Tone.E7 : Tone.E8) : c < 1 ? Tone.E8 : Noise(x / 7.0, y * 3) > 0.62 ? Tone.D7 : Tone.E7);
            }
        }
        Func<char, Tone> skin = c2 => c2 switch { 'f' => Tone.L7, 'F' => Tone.E7, 'k' => Tone.E9, _ => Tone.None };
        Func<char, Tone> On(Func<char, Tone> q) => (c3 => Or(q(c3), c3 switch { 'p' => Tone.Z, 'w' => Tone.E0, 'W' => Tone.E2, 'b' => Tone.D8, 'g' => Tone.L7, _ => skin(c3) }));
        int Nod(int i) => Mod(n + i * 23, 70) < 8 ? 1 : 0;
        var foot = pier + (low ? 5 : 4);
        void Stand(string k, int x, int i, Func<char, Tone> map, int o = 0)
        {
            var R = AFK(k);
            var y = foot - R.Length + 1 + o;
            Oval(p, x + R[0].Length / 2.0, foot + o, R[0].Length / 2.0, 1.3, Tone.E8);
            var cut = Math.Min(11, R.Length - 3);
            var d = Nod(i);
            var m = On(map);
            if (k == "flat")
            {
                Paint(p, Map<string, string>(R, (r, _) => r), x, y, m);
                return;
            }
            Paint(p, R[cut..], x, y + cut, m);
            Paint(p, R[0..cut], x, y + d, m);
        }
        Stand("flat", 3, 0, c4 => c4 switch { 'h' => Tone.E8, 'H' => Tone.E7, 'd' => Tone.D8, 'c' => Tone.E6, 'C' => Tone.E5, _ => Tone.None });
        Stand("cat", 33, 1, c5 => c5 switch { 'h' => Tone.Z, 'H' => Tone.E7, 'd' => Tone.D8, 'c' => Tone.E0, 'C' => Tone.S, 'w' or 'W' => Tone.E6, _ => Tone.None });
        Stand("knight", 52, 2, c6 => c6 switch { 'h' => Tone.E9, 'H' => Tone.E8, 'd' => Tone.D3, 'c' => Tone.E3, 'C' => Tone.E2, _ => Tone.None });
        Stand("small", 74, 3, c7 => c7 switch { 'r' => Tone.Z, 'R' => Tone.L7, 'g' => Tone.E8, 'h' => Tone.E1, 'd' => Tone.D8, 'c' => Tone.E6, 'C' => Tone.E5, _ => Tone.None }, 1);
        {
            var y = foot - 21 + Nod(3);
            var t = Mod(n, 120);
            var up = t > 100 && t < 112;
            Paint(p, up ? ["w...w...", "gw..wg..", ".gwwwo..", "..www..."] : t > 50 && t < 74 ? ["..ww....", ".owwggk.", "..wwgg..", "...o...."] : ["....ww..", "kgggwwo.", ".wwwww..", "...o...."], 77, y - (up ? 1 : 0), c8 => c8 switch { 'w' => Tone.E0, 'g' => Tone.E2, 'k' => Tone.E9, 'o' => Tone.E7, _ => Tone.None });
        }
        Stand("tall", 93, 4, c9 => c9 switch { 'h' => Tone.E2, 'H' => Tone.E0, 'd' => Tone.E3, 'c' => Tone.E9, 'C' => Tone.D3, 'g' => Tone.Z, _ => Tone.None }, -1);
        Stand("cat", 112, 5, c10 => c10 switch { 'h' or 'w' or 'W' => Tone.E9, 'H' => Tone.D3, 'd' => Tone.K, 'c' => Tone.E5, 'C' => Tone.E4, _ => Tone.None });
        ReadOnlySpan<(int, int)> list = [(13, 9), (40, 22), (60, 18), (82, 18), (100, 22), (119, 22)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, up) = list[i];
            Snore(p, n, x, foot - up, i * 37, i % 2 != 0 ? Tone.E6 : Tone.E9, Tone.E5);
        }
    }

    // Venue Rat: a night that never ends. Beams, a mirror ball, speakers and a floor that lights up on the beat.
    internal static void Ratrave(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var floor = h - (low ? 11 : 17);
        var bx = 107;
        var by = low ? 11 : 15;
        var R = low ? 8 : 10;
        var beat = Math.Abs(Math.Sin(n / 5.1));
        // The room and its beams, all in one go.
        var B = Map<(int, double, int, int), (int, double, int)>([(30, 0.55, 0, 0), (62, 0.38, 2, 1), (98, 0.44, 4, 0), (132, 0.5, 1, 1)], (q, _) =>
        {
            var (x, s, o, k) = q;
            return (x, Math.Tan(s * Math.Sin(n / 21.0 + o)), k);
        });
        Pixels(p, w, floor, (x, y) =>
        {
            var q = 0.3 * (1 - Math.Abs((double)y / floor - 0.75)) + 0.16 * Clamp((x - 60) / 70.0);
            double c = 0;
            foreach (var (X, a, k) in B)
            {
                var d = Math.Abs(x - X - a * (y + 6)) / (2.5 + y * 0.15);
                if (d < 1)
                {
                    var l = (1 - d * 0.6) * (1 - (double)y / floor * 0.62) * 0.75;
                    if (l > c)
                    {
                        c = l;
                        q = Math.Max(q, 0) + (k != 0 ? 2 : 0);
                    }
                }
            }
            var m = q >= 2;
            if (c > 0) return Ramp(Clamp(c + (q % 2) * 0.35), m ? [Tone.None, Tone.E6, Tone.E5, Tone.D2, Tone.E2] : [Tone.None, Tone.E6, Tone.E5, Tone.E4, Tone.E3], x, y, 1);
            return Ramp(q, [Tone.None, Tone.E6, Tone.E6, Tone.E5], x, y, 1);
        });
        // Spots of light from the ball wander over the wall.
        for (var i = 0; i < 26; i++)
        {
            var a = Bits(i, 1) * 6.28 + n / 46.0;
            var r = 22 + Bits(i, 2) * 84;
            var x = bx + r * Math.Cos(a) * 1.1;
            var y = by + r * Math.Sin(a) * 0.55;
            if (y < floor - 2 && y > 0)
            {
                p.Box(x, y, 2, 1, i % 3 != 0 ? Tone.E4 : Tone.E2);
                if (i % 4 == 0) p.Box(x, y, 2, 2, Tone.E3);
            }
        }
        // The ball: small mirrors that turn.
        p.Box(bx, 0, 1, by - R, Tone.E9);
        p.Box(bx - 2, by - R - 1, 5, 2, Tone.E8);
        Halo(p, bx, by, R * 2.1, [Tone.E5, Tone.E4]);
        Form(p, bx, by, R, 0, (u, v, x, y) =>
        {
            var d = Dist(u, v);
            if (d > R) return Tone.None;
            var lat = Math.Asin(Clamp(v / R, -1, 1));
            var row = Floor(lat * 3.2 + 20);
            var c = Math.Cos(lat);
            var lon = Math.Asin(Clamp(u / R / Math.Max(0.2, c), -1, 1)) * 2.8 + n / 9.0;
            var col = Floor(lon);
            var l = 0.52 - (u + v) / R * 0.34 + (Bits(Mod(col, 20), row) - 0.5) * 0.3 + ((col + row) % 2 != 0 ? 0.17 : -0.17);
            if (Mod(lat * 3.2, 1) < 0.26) return l > 0.55 ? Tone.E4 : Tone.E5;
            return Bits(Mod(col, 20), row + 9) > 0.86 ? Tone.E7 : Ramp(Clamp(l), [Tone.E5, Tone.E4, Tone.E2, Tone.E3, Tone.E1, Tone.E0], x, y, 0.4);
        });
        {
            var q = Mod(n, 48);
            if (q < 16) Glint(p, bx - 4, by - 4, q < 4 || q > 12 ? 2 : 5, Tone.E0, Tone.S);
            if (q > 24 && q < 34) Glint(p, bx + 5, by + 2, q < 27 || q > 31 ? 1 : 3, Tone.E0, Tone.S);
        }
        // The crowd at the back, two rows, only shapes against the light. The front row is lit from the ball.
        void Fan(double x, double y, double r, Tone t, bool rim, int arms, double i)
        {
            var m = x < bx ? 1 : -1;
            var s = Math.Sin(n / 5.1 + i);
            if ((arms & 1) != 0) Limb(p, x - r - 0.5, y + r + 3, x - r - 2 + s, y - r - 2, 0.6, t);
            if ((arms & 2) != 0) Limb(p, x + r + 0.5, y + r + 3, x + r + 2 + s, y - r - 1, 0.6, t);
            for (var v = 0; y + r + v < floor; v++)
            {
                var q = Math.Min(r + 1.8, r * 0.5 + 0.4 + v * 1.3);
                p.Box(x - q, y + r + v, q * 2 + 1, 1, t);
                if (rim && v > 0 && v < 5) p.Put(x + m * q, y + r + v, Tone.E4);
            }
            p.Disc(x, y, r, t);
            if (rim)
            {
                for (var a = -4; a < 5; a++)
                {
                    var g = -Math.PI / 2 + m * 0.75 + a * 0.2;
                    p.Put(x + r * Math.Cos(g), y + r * Math.Sin(g), Math.Abs(a) < 2 ? Tone.E3 : Tone.E4);
                }
            }
        }
        for (var i = 0; i < 15; i++)
            Fan(i * 10 + Bits(i, 3) * 3 - 2, floor - 10 - Bits(i, 5) * 3 - Math.Abs(Math.Sin(n / 5.1 + Bits(i, 4) * 1.6)) * 1.6, 2, Tone.E5, false, ((ReadOnlySpan<int>)[0, 1, 2, 3])[i * 7 % 4], i);
        for (var i = 0; i < 11; i++)
            Fan(i * 13.4 + Bits(i, 13) * 4 + 1, floor - 6 - Bits(i, 15) * 3 - Math.Abs(Math.Sin(n / 5.1 + Bits(i, 14) * 1.2)) * 2.2, 2.6, Tone.E6, true, ((ReadOnlySpan<int>)[3, 0, 2, 0, 1])[i % 5], i * 1.7);
        // The floor: tiles run to a point behind the crowd. Pools of light from the beams wander over them, the widest one is under the ball.
        Func<Tone, Tone> UP = c2 => c2 switch { Tone.E6 => Tone.E5, Tone.E5 => Tone.E4, Tone.E4 => Tone.E3, Tone.E3 => Tone.L3, Tone.E2 => Tone.E1, Tone.E1 => Tone.L1, _ => Tone.None };
        (double, double, int, double)[] pool = [(bx - 4 + 3 * Math.Sin(n / 19.0), 0.55, 24, 0.62), (40 + 24 * Math.Sin(n / 21.0), 0.4, 15, 0.5)];
        for (var y = floor; y < h; y++)
        {
            var v = y - floor;
            var z = 26 / (v + 3.2);
            int Q(int k) => Floor(17 / (k + 3.6) * 1.5);
            var row = Q(v);
            var rowE = Q(v + 1) != row;
            for (var x = 0; x < w; x++)
            {
                var X = (x - 74) * z * 0.105 / 1.5 + 60.5;
                var c = Floor(X);
                var e = Mod(X, 1) < 0.075 * z * 0.5 + 0.02;
                if (v == 0)
                {
                    p.Put(x, y, Tone.E3);
                    continue;
                }
                Tone t = Tone.None;
                if (e || rowE) t = Tone.E6;
                else
                {
                    var g = Bits(c, row + 7 * Floor(n / 16.0 + Bits(c, row)));
                    var on = g > 0.52;
                    t = on ? (g > 0.8 ? (v < 4 || beat < 0.5 ? Tone.E2 : Tone.E1) : g > 0.68 ? Tone.E3 : Tone.E4) : (g < 0.2 ? Tone.E6 : Tone.E5);
                }
                double l = 0;
                foreach (var (a, b, wide, f) in pool)
                {
                    var d = Dist((x - a) / wide, ((double)v / (h - floor) - b) / 0.5);
                    if (d < 1) l = Math.Max(l, (1 - d) * f * 1.7);
                }
                p.Put(x, y, l > Grain(x, y) ? UP(t) : t);
            }
        }
        // Speakers at both ends of the floor. The cones breathe with the beat, the side to the ball is lit.
        void Box_(int x, int y, int wide, int tall, int m, double two)
        {
            Oval(p, x + wide / 2.0, y + tall, wide * 0.62, 1.6, Tone.E6);
            for (var v = 0; v < tall; v++)
            {
                for (var u = 0; u < wide; u++)
                {
                    var near = m > 0 ? u : wide - 1 - u;
                    p.Put(x + u, y + v, v == 0 ? (near > wide * 0.3 ? Tone.E8 : Tone.E9) : near == wide - 1 ? Tone.E9 : Ramp(Clamp(0.15 + (double)near / wide * 0.5 - (double)v / tall * 0.22), [Tone.K, Tone.E6, Tone.E6, Tone.E5], x + u, y + v));
                }
            }
            void Cone(double cx, double cy, double r) => Form(p, cx, cy, r + 0.4, 0, (u, v, _, _) =>
            {
                var d = Dist(u, v) / r;
                var l = (u * m - v * 1.2) / r;
                if (d > 1.06) return Tone.None;
                if (d > 0.82) return l > 0.5 ? Tone.E8 : l > -0.4 ? Tone.E9 : Tone.E5;
                if (d < 0.3 + 0.1 * (1 - beat)) return l > 0.05 ? Tone.E1 : Tone.E2;
                return d > 0.56 + 0.06 * (1 - beat) ? (l > 0.2 ? Tone.K : Tone.E5) : l > 0 ? Tone.E6 : Tone.E4;
            });
            var cx = x + (wide - 1) / 2.0;
            var r = wide * 0.36;
            Cone(cx, y + tall - r - 2, r);
            Cone(cx, y + tall - r * 2 - 2 - r * 0.62 - 1, r * 0.58);
            p.Put(x + (m > 0 ? 2 : wide - 3), y + 2, Tone.E7);
        }
        if (low) Box_(w - 19, h - 19, 13, 17, -1, default);
        else
        {
            Box_(6, h - 24, 16, 21, 1, default);
            Box_(w - 23, h - 26, 17, 23, -1, default);
        }
        for (var i = 0; i < 22; i++)
        {
            var q = Mod(n * (0.5 + 0.3 * Bits(i, 6)) + Bits(i, 7) * (h + 8), h + 8);
            var x = Bits(i, 8) * w + 4 * Math.Sin(q / 8 + i);
            var t = ((ReadOnlySpan<Tone>)[Tone.E1, Tone.E7, Tone.E3, Tone.E0])[i % 4];
            if (Mod(n + i * 3, 10) < 6) p.Box(x, q - 4, 2, 1, t);
            else p.Put(x, q - 4, t);
        }
    }

    // Fairy Tale: a story that stands up from its book, while the quill still writes it.
    internal static void Popupbook(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.68 : 1;
        var sp = 66;
        var foot = h - (low ? 5 : 8);
        Pixels(p, w, h, (x, y) =>
        {
            var q = 0.98 - Dist((x - 92) / 76.0, (y - h * 0.62) / 50);
            var g = Noise(x / 6.0, y / 5.0);
            return q > 0.02 ? Ramp(Clamp(q * 0.9), [Tone.None, Tone.E0, Tone.E0], x, y, 1) : g > 0.72 && (x + y) % 2 != 0 ? Tone.F1 : Tone.None;
        });
        // Page edge: how high the open book is at x.
        double Top(double x)
        {
            var u = Math.Abs(x - sp);
            var W = x < sp ? 62 : 68;
            var t = Clamp(u / W);
            return foot - (low ? 4 : 7) * Math.Pow(Math.Sin(Math.PI * Math.Pow(t, 0.55)), 0.8) + (t > 0.9 ? (t - 0.9) * 14 : 0) + (u < 3 ? 3 - u : 0);
        }
        // Paper cut: a layer from a function of heights, with a white edge and a shadow to the right.
        void Cut(double x0, int x1, Func<double, double> fn, Tone t, Tone sh, Tone lit)
        {
            for (var x = x0; x <= x1; x++)
            {
                var y = fn(x);
                var b = Top(x) + 2;
                if (y > b) continue;
                p.Box(x, y, 1, b - y, x - y > 0 && fn(x - 2) > y + 1.5 ? lit : t);
                p.Put(x, y, Tone.E0);
                if (fn(x - 1) > y + 1) p.Box(x, y, 1, Math.Min(b, fn(x - 1)) - y, Tone.E0);
                if (fn(x + 1) > y + 1) p.Box(x + 1, y + 2, 1, Math.Min(b, fn(x + 1)) - y, sh);
            }
        }
        double Grow(int o) => 1 + 0.025 * Math.Sin(n / 14.0 + o);
        double Ridge(double x, (int, double, double)[] peaks)
        {
            double y = 999;
            foreach (var (cx, t, s) in peaks) y = Math.Min(y, foot - t * K + Math.Abs(x - cx) * s);
            return y;
        }
        Cut(8, w - 8, x => Ridge(x, Map<(int, int, double), (int, double, double)>([(24, 16, 0.7), (44, 20, 0.8), (82, 27, 0.9), (98, 33, 1.1), (128, 30, 1)], (q2, i) =>
        {
            var (c, t, s) = q2;
            return (c, t * Grow(i), s);
        })) + Round(Noise(x / 3, 1) * 2), Tone.E6, Tone.F6, Tone.F6);
        // Clouds on paper strips that swing.
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(86, 0.1, 0), (126, 0.18, 2), (60, 0.04, 4)])
        {
            var X = x + 3 * Math.Sin(n / 23.0 + o);
            var Y = y * h + 2;
            foreach (var (a, b, r) in (ReadOnlySpan<(int, int, int)>)[(-4, 1, 3), (0, -1, 4), (5, 1, 3)]) p.Disc(X + a + 1, Y + b + 1, r, Tone.E1);
            foreach (var (a, b, r) in (ReadOnlySpan<(int, int, int)>)[(-4, 1, 3), (0, -1, 4), (5, 1, 3)]) p.Disc(X + a, Y + b, r, Tone.E0);
            p.Box(X - 7, Y + 3, 16, 3, Tone.None);
        }
        Cut(14, w - 6, x => foot - (9 + 4 * Math.Sin(x / 11 + 1) + 2.4 * Math.Abs(Math.Sin(x / 2.6))) * K, Tone.F9, Tone.E1, Tone.L9);
        var cx = 100;
        var cb = Round(Top(cx) + 1);
        int Wall(int x, int wide, int tall, int roof)
        {
            tall = Round(tall * K * Grow(0));
            var y = cb - tall;
            p.Box(x + wide, y + 2, 2, tall - 2, Tone.E2);
            p.Box(x, y, wide, tall, Tone.E1);
            p.Box(x, y, 1, tall, Tone.E0);
            p.Box(x + wide - 2, y, 2, tall, Tone.E2);
            if (roof != 0)
            {
                var H = Round(roof * K);
                for (var v = 0; v < H; v++)
                {
                    var q = (double)(v + 1) / H * (wide / 2.0 + 1.5);
                    var m = x + wide / 2.0;
                    p.Box(m - q, y - H + v, q * 2, 1, Tone.E5);
                    p.Box(m - q, y - H + v, Math.Max(1, q * 0.7), 1, Tone.L5);
                    p.Put(m - q, y - H + v, Tone.E0);
                }
            }
            else
            {
                for (var u = 0; u < wide; u += 3)
                {
                    p.Box(x + u, y - 2, 2, 2, u > wide - 4 ? Tone.E2 : Tone.E1);
                    p.Put(x + u, y - 2, Tone.E0);
                }
            }
            for (var v = 4; v < tall - 5; v += 6) p.Box(x + (wide >> 1) - 1, y + v, 2, 3, Mod(n + v * 9 + x, 90) < 70 ? Tone.E8 : Tone.E3);
            return y;
        }
        Wall(cx + 2, 8, 30, 10);
        Wall(cx - 10, 7, 25, 9);
        Wall(cx + 13, 7, 23, 9);
        Wall(cx - 6, 21, 14, 0);
        p.Box(cx + 2, cb - 7 * K, 6, 7 * K, Tone.E4);
        p.Box(cx + 3, cb - 7 * K - 1, 4, 1, Tone.E4);
        {
            var y = cb - Round(30 * K * Grow(0)) - Round(10 * K);
            p.Box(cx + 6, y - 5, 1, 5, Tone.E3);
            for (var i = 0; i < 5; i++) p.Box(cx + 7 + i, y - 5 + Round(0.7 * Math.Sin(n / 3.0 - i)), 1, 3 - (i > 3 ? 1 : 0), Tone.E7);
        }
        ReadOnlySpan<(int, int, int)> list = [(30, 9, 0), (46, 12, 1), (57, 8, 2), (79, 10, 3), (124, 13, 4), (132, 9, 5)];
        for (var at = 0; at < list.Length; at++)
        {
            var (x, q3, i) = list[at];
            double tall = q3;
            var b = Top(x) + 2;
            var s = Math.Sin(n / 13.0 + i) * 0.9;
            tall *= K;
            p.Box(x, b - 3, 2, 4, Tone.E3);
            for (var v = 0; v < tall; v++)
            {
                var q = 1 + Mod(v, 5) * 0.55 + v / tall * 3;
                var X = x + 0.5 + s * (1 - v / tall);
                p.Box(X - q + 1, b - 2 - tall + v, q * 2 + 1, 1, Tone.E2);
                p.Box(X - q, b - 3 - tall + v, q * 2 + 1, 1, Tone.E9);
                p.Box(X - q, b - 3 - tall + v, Math.Max(1, q * 0.8), 1, Tone.L9);
                p.Put(X - q, b - 3 - tall + v, Tone.E0);
            }
        }
        // The book: covers, a stack of pages, the open page with its lines.
        for (var x = 1; x < w - 1; x++)
        {
            var y = Round(Top(x));
            var u = Math.Abs(x - sp);
            var right = x > sp;
            if (x < 4 || x > w - 5)
            {
                p.Box(x, foot + 1, 1, h, Tone.E7);
                continue;
            }
            p.Box(x, y, 1, h - y, Tone.E0);
            p.Put(x, y, Tone.S);
            if (u < 13)
            {
                for (var v = y + 1; v < h - 2; v++)
                {
                    var q = 1 - u / 13.0 + (right ? 0.12 : -0.1);
                    if (q > Grain(x, v)) p.Put(x, v, q > 0.62 + Grain(x, v) * 0.3 ? Tone.E2 : Tone.E1);
                }
            }
            for (var k = 0; k < 3; k++) p.Put(x, y + (low ? 4 : 8) + k * 2, k == 1 ? Tone.E2 : Tone.E1);
            p.Box(x, h - 2, 1, 2, x % 9 != 0 ? Tone.D7 : Tone.E7);
        }
        // The quill writes along the left page.
        var span = 150;
        var wq = Mod(n, span);
        double Line(double i, double x) => Top(x) + 2 + i * (low ? 1.4 : 2);
        var done = Clamp(wq / 120) * 3;
        if (!low)
        {
            for (var i = 0; i < 3; i++)
            {
                for (var x = 10 + i * 2; x < 56; x++)
                {
                    var t = (x - 10 - i * 2) / 45.0;
                    if (i + t < done && (wq < 132 || Grain(x, i * 2) > (wq - 132) / 16) && Noise(x / 2.4, i * 7 + 2) > 0.34) p.Put(x, Line(i, x) + (Noise(x * 1.3, i) > 0.6 ? -0.5 : 0), Tone.E3);
                }
            }
        }
        for (var i = 0; i < 2; i++)
        {
            for (var x = 80; x < 128; x++)
            {
                if (Noise(x / 2.6, i * 5 + 31) > 0.4) p.Put(x, Line(i + 0.6, x), Tone.F3);
            }
        }
        {
            var i = Math.Min(2, Floor(done));
            var t = Math.Min(1, done - i);
            var rest = wq >= 120;
            var x = rest ? 58 - 42 * Smooth((wq - 120) / 30) : 10 + i * 2 + t * 45;
            var y = Line(rest ? 2 - 2 * Smooth((wq - 120) / 30) : i, x) - (rest ? 3 * Math.Sin((wq - 120) / 30 * Math.PI) : Math.Abs(Math.Sin(n * 0.9)) * 0.9);
            var lean = 0.55 + 0.08 * Math.Sin(n / 2.0);
            for (var k = 0; k < (low ? 17 : 24); k++)
            {
                var X = x + k * lean + k * k * 0.012;
                var Y = y - k * 0.86;
                var q = k < 5 ? 0 : Math.Sin((k - 5) / 19.0 * Math.PI * 0.92) * 3.4 + 0.6;
                var so = Tone.None;
                if (k > 4)
                {
                    p.Box(X - q, Y, q, 1, Tone.E6);
                    p.Box(X, Y, q * 0.8 + 1, 1, Tone.E5);
                    if (k % 5 != 3) p.Put(X - q, Y, Tone.E0, so);
                }
                p.Put(X, Y, k < 3 ? Tone.E4 : k < 6 ? Tone.E8 : Tone.E0, so);
            }
        }
        // Letters and sparks leave the page.
        for (var i = 0; i < 13; i++)
        {
            var q = Mod(n * 0.55 + i * 11.3, 78);
            var x = 70 + Bits(i, 1) * 64 + 4 * Math.Sin(q / 9 + i);
            var y = foot - 8 - q * 0.8;
            if (q < 66)
            {
                if (i % 3 == 0) Glint(p, x, y, Mod(n + i * 4, 14) < 7 ? 1 : 2, Tone.E8, Tone.E0);
                else p.Put(x, y, i % 2 != 0 ? Tone.E8 : Tone.E7);
            }
        }
    }

    // Sprout: morning in the seedbed. Below, a seed still sleeps, and above the first leaves open.
    internal static void Sproutbed(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.66 : 1;
        double Gy(double x) => h - (low ? 8 : 15) + 1.6 * Math.Sin(x / 15 + 1) + 0.8 * Math.Sin(x / 5.3);
        // Haze, rays from the upper left, far hills.
        var A = Still<(int, double)>(p, "sun", w, h, (x, y) => (Round(Math.Atan2(y + 16, x - 18) * 120), 0.42 - Dist(x - 18, y + 16) / 150 * 0.55 + (double)y / h * 0.22));
        var ray = Make<double>(380, i => 0.17 * (Math.Sin(i / 120.0 * 17 + n / 60.0) + 0.6 * Math.Sin(i / 120.0 * 31 - n / 47.0)));
        Pixels(p, w, h - 14 * K, (x, y) =>
        {
            var (a, b) = A[y * w + x];
            var q = b + ray[a];
            return q > 0.12 ? Ramp(Clamp(q), [Tone.None, Tone.F8, Tone.F7, Tone.E7, Tone.E7], x, y, 1) : Tone.None;
        });
        for (var x = 0; x < w; x++)
        {
            p.Col(x, h - 24 * K - 6 * Math.Sin(x / 21.0 + 2) - 2 * Math.Sin(x / 7.0), Tone.F0);
            p.Col(x, h - 17 * K - 5 * Math.Sin(x / 16.0) - 1.2 * Noise(x / 2.0, 3), Tone.F2);
        }
        Bokeh_(p, n, w, h);
        // The ground, cut open: crumbs, stones, roots.
        var G = Still<Tone>(p, "soil", w, 24, (x, y) =>
        {
            var k = Noise(x / 3.4, y / 2.2);
            var k2 = Noise(x / 11.0 + 9, y / 5.0);
            if (k > 0.86) return Tone.E6;
            if (k < 0.12) return Tone.D5;
            return Ramp(Clamp(0.92 - y / 17.0 + (k2 - 0.5) * 0.4), [Tone.D5, Tone.E5, Tone.E5, Tone.E4, Tone.E4], x, y, 0.9);
        });
        for (var x = 0; x < w; x++)
        {
            var y0 = Round(Gy(x));
            for (var y = y0; y < h; y++) p.Put(x, y, y == y0 ? Tone.E6 : G[Math.Min(23, y - y0) * w + x]);
        }
        if (!low)
        {
            foreach (var (x, d, a, b) in (ReadOnlySpan<(int, int, double, int)>)[(30, 11, 3.4, 2), (128, 10, 3, 2)])
                Ball(p, x, Gy(x) + d, a, b, Map<Tone, Tone>([Tone.E9, Tone.L5, Tone.E1], (_, i) => ((ReadOnlySpan<Tone>)[Tone.E5, Tone.E6, Tone.L6])[i]), -0.4, -0.8);
        }
        // Leaf: from its stalk outwards, lit from above, with a rib.
        void Leaf(double x, double y, double len, double wide, double a, Tone[] T, Tone so)
        {
            var c = Math.Cos(a);
            var s = Math.Sin(a);
            Form(p, x + c * len / 2, y + s * len / 2, len * 0.56 + 1, a, (u, v, X, Y) =>
            {
                var q = u / len + 0.5;
                if (q < 0 || q > 1) return Tone.None;
                var W = wide * Math.Pow(Math.Sin(Math.PI * Math.Pow(q, 0.82)), 0.75) * (q > 0.86 ? (1 - q) / 0.14 * 0.5 + 0.5 : 1);
                if (Math.Abs(v) > W) return Tone.None;
                if (Math.Abs(v) < 0.55 && q < 0.86 && len > 7) return T[1];
                var up = c > 0 ? -v : v;
                var vein = len > 11 && Mod(u - Math.Abs(v) * 0.9, 4) < 0.9;
                return Ramp(Clamp(0.52 + up / wide * 0.34 - (Math.Abs(v) > W - 1 && up < 0 ? 0.2 : 0) + (vein ? 0.2 : 0) + (q - 0.5) * 0.12), T, X, Y, 0.7);
            }, so);
        }
        Tone[] T = [Tone.E3, Tone.E2, Tone.E0, Tone.E0, Tone.E1, Tone.L1];
        Tone[] F = [Tone.E2, Tone.E2, Tone.E0, Tone.E1];
        // A whole sprout: g from 0, still a seed, to 1.
        (double, double, double, double) Sprout(int x, double tall, double len, int i, double g, double face)
        {
            tall *= K * Smooth(Clamp(g * 1.6));
            len *= (low ? 0.75 : 1) * Smooth(Clamp(g * 1.7 - 0.6));
            var y0 = Gy(x) + 1;
            var s = (0.06 + 0.05 * Math.Sin(n / 23.0)) * Math.Sin(n / 12.0 + i * 1.7) + (i % 2 != 0 ? 0.06 : -0.05);
            (double, double) P(double t) => (x + Math.Sin(s * 2) * tall * t * t + (1 - t) * Math.Sin(t * 5 + i) * 0.8, y0 - tall * t);
            if (g <= 0) return default;
            p.Disc(x, y0, len * 0.22 + 1.5, Tone.E4);
            p.Box(x - len * 0.2 - 1, y0 - 1, len * 0.3 + 1, 1, Tone.E6);
            if (!low)
            {
                for (var r = -1; r < 2; r++)
                    for (var k = 0; k < Math.Min(9, len * 0.6); k++) p.Put(x + r * k * 0.7 + Math.Sin(k + i + r) * 0.8, y0 + 2 + k * (r != 0 ? 0.6 : 1), Tone.L6);
            }
            var so = tall < 14 ? Tone.None : Tone.None;
            for (var k = 0; k <= tall; k++)
            {
                var (X2, Y2) = P(k / tall);
                var q = len > 10 ? 1 : 0;
                p.Box(X2 - q, Y2, 1 + q, 1, Tone.E0);
                p.Put(X2 + 1, Y2, Tone.E2);
                if (q != 0) p.Put(X2 - 1, Y2, Tone.E1);
            }
            if (len < 1) return default;
            var (X, Y) = P(1);
            var b = 0.09 * Math.Sin(n / 10.0 + i);
            Tone[] t = len > 8 ? T : F;
            Leaf(X, Y, len, len * 0.36, -2.62 + s * 2 + b, t, so);
            Leaf(X, Y, len * 0.94, len * 0.36, -0.5 + s * 2 - b, t, so);
            if (len > 9) Leaf(X, Y + 0.5, len * 0.42, len * 0.17, -1.5 + s * 2, [Tone.E2, Tone.E0, Tone.E1, Tone.L1], so);
            return (X, Y, len, s);
        }
        var c = Mod(n, 230) / 230;
        Sprout(12, 5, 7, 6, 1, default);
        Sprout(27, 7, 8, 3, 1, default);
        Sprout(66, 6, 8, 1, 1, default);
        Sprout(88, 9, 10, 4, 1, default);
        Sprout(131, 9, 11, 5, 1, default);
        Sprout(46, 8, 9, 2, c < 0.12 ? 0 : Clamp((c - 0.12) * 2.2) - Clamp((c - 0.95) / 0.05), default);
        if (c < 0.2)
        {
            for (var k = 0; k < 6; k++)
            {
                var q = c * 230 - 27;
                if (q > 0 && q < 13) p.Box(46 + (k - 2.5) * q * 0.45, Gy(46) - q * 1.1 + q * q * 0.11, 2, 1, k % 2 != 0 ? Tone.E4 : Tone.E6);
            }
        }
        var (X, Y, L, S0) = Sprout(110, 17, 20, 0, 1, default);
        // A drop runs down the big leaf and falls.
        {
            var q = Mod(n, 88);
            var a = -2.62 + S0 * 2 + 0.09 * Math.Sin(n / 10.0);
            if (q < 60)
            {
                var t = 0.35 + Smooth(q / 60) * 0.57;
                var x = X + Math.Cos(a) * L * t;
                var y = Y + Math.Sin(a) * L * t - 1.5;
                p.Disc(x, y, 1.6, Tone.E9);
                p.Put(x - 1, y - 1, Tone.S);
                p.Put(x + 1, y + 1, Tone.D9);
            }
            else if (q < 78)
            {
                var x = X + Math.Cos(a) * L - 1;
                var y = Y + Math.Sin(a) * L + Square(q - 60) * 0.16;
                if (y < Gy(x))
                {
                    p.Box(x, y, 2, 3, Tone.E9);
                    p.Put(x, y, Tone.S);
                }
                else if (q < 77)
                    for (var k = -1; k < 2; k++) p.Put(x + k * 3, Gy(x) - 3 + Math.Abs(k), Tone.E9);
            }
        }
        Glint(p, X + 9, Y - 7, Mod(n, 70) < 12 ? 2.6 * Math.Sin(Mod(n, 70) / 12 * Math.PI) : 0, Tone.E7, Tone.S);
        {
            var q = n / 31.0;
            var x = 96 + 34 * Math.Sin(q);
            var y = (low ? 8 : 17) + 8 * Math.Sin(q * 2.3);
            Butterfly(p, x, y, 6.5, 0.5 * Math.Cos(q), 0.45 + 0.5 * Math.Abs(Math.Sin(n / 2.3)), [Tone.E6, Tone.E7, Tone.E8, Tone.E5], Softly(p, x, y, 5));
        }
        for (var i = 0; i < 22; i++)
        {
            var q = Mod(n * (0.25 + 0.25 * Bits(i, 3)) + i * 9, h);
            var x = Bits(i, 1) * w + 5 * Math.Sin(q / 11 + i);
            var y = h - 14 - q;
            if (Mod(n + i * 9, 32) < 22) p.Put(x, y, i % 3 != 0 ? Tone.E7 : Tone.E8, Softly(p, x, y, 1));
        }
    }

    // Mentor: behind the curtain, in the light, on velvet. A few sprouts look up to it.
    internal static void Throneroom(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.72 : 0.7;
        var cx = low ? w - 34 : 69;
        var cy = h - (low ? 15 : 11);
        // Curtains: folds that breathe, light from above falls on the crown.
        var D = Still<(double, double)>(p, "folds", w, h, (x, y) =>
        {
            var pull = Math.Pow(Clamp((y - h * 0.05) / h), 1.3) * 0.32;
            var X = cx + (x - cx) * (1 - pull);
            var f = X / 5.7 + 0.5 * Math.Sin(X / 13);
            var beam = 1 - Math.Abs(x - cx + (h * 0.7 - y) * 0.42) / (9 + y * 0.34);
            return (f, 0.4 - (1 - (double)y / h) * 0.12 + Clamp(beam) * 0.4 - Math.Abs(x - cx) / 170.0 * 0.3);
        });
        Tone[] DT = [Tone.E9, Tone.E8, Tone.E8, Tone.None, Tone.E7, Tone.E6, Tone.L6];
        var sway = Make<double>(h, y => 0.3 * Math.Sin(n / 19.0 + y / 15.0));
        Pixels(p, w, h, (x, y) =>
        {
            var (f, b) = D[y * w + x];
            return Ramp(Clamp(b + 0.27 * Math.Cos(f + (x < cx - 2 ? sway[y] : -sway[y]))), DT, x, y, 0.8);
        });
        // A swag along the top with a gold fringe.
        for (var x = 0; x < w; x++)
        {
            var g = 34;
            var u = Mod(x + 11, g) / g;
            var d = (low ? 3 : 4) + (low ? 3 : 5) * Math.Sin(Math.PI * u) + 0.5 * Math.Sin(n / 15.0 + x / 19.0);
            for (var y = 0; y <= d; y++)
                p.Put(x, y, d - y < 1 ? Tone.E1 : Ramp(Clamp(0.5 + 0.36 * Math.Cos((y + 1) / (d + 1) * 9 + u * 1.5) - Math.Abs(u - 0.42) * 0.5), [Tone.D5, Tone.E5, Tone.E4, Tone.E4, Tone.L4], x, y, 0.5));
            if (x % 2 != 0) p.Box(x, d + 1, 1, 2, x % 4 == 1 ? Tone.E2 : Tone.E3);
            if (u < 1.0 / g)
            {
                p.Box(x - 1, 0, 3, d + 5, Tone.E2);
                p.Box(x - 1, 0, 1, d + 5, Tone.E1);
                p.Box(x - 2, d + 4, 5, 2, Tone.E1);
                p.Box(x - 2, d + 6, 5, 3, Tone.E3);
                p.Put(x - 1, d + 6, Tone.E2);
                p.Put(x + 1, d + 6, Tone.E2);
            }
        }
        Halo(p, cx, cy - (low ? 13 * K : 6), low ? 31 * K : 27, [Tone.E7, Tone.E6, Tone.E6, Tone.L6], 0.9);
        // A step of stone, with a red carpet.
        for (var y = h - (low ? 4 : 7); y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var v = y - h + (low ? 4 : 7);
                var red = Math.Abs(x - cx) < 30 * K + v * 1.5;
                p.Put(x, y, v == 0 ? (red ? Tone.L4 : Tone.E6) : red ? (Math.Abs(x - cx) > 30 * K - 3 + v * 1.5 ? Tone.E1 : v > 3 ? Tone.E5 : Tone.E4) : v == 3 || Mod(x + (v > 3 ? 9 : 0), 19) == 0 ? Tone.E9 : v < 3 ? Tone.E7 : Tone.E8);
            }
        }
        // The cushion: fat, with dents, gold cord and tassels.
        var ck = cy + 6 * K;
        var cw = 27 * K;
        var ch = 9 * K;
        Oval(p, cx, h - (low ? 3 : 5), cw + 2, 2.4, Tone.E5);
        Form(p, cx, ck, cw + 1, 0, (u, v, x, y) =>
        {
            var U = Math.Abs(u) / cw;
            var H = ch * (1 - 0.24 * Math.Pow(Math.Sin(U * 3.1), 2)) * Math.Pow(Math.Max(0, 1 - Math.Pow(U, 5)), 0.5);
            var s = v / H;
            if (Math.Abs(s) > 1 || U > 1) return Tone.None;
            if (Math.Abs(v - 1.5 * K) < 0.8) return Mod(x, 3) != 0 ? Tone.E1 : Tone.E3;
            var fold = v < 0 ? Math.Sin(u * 0.55) * 0.09 * (1 + s) : 0;
            return Ramp(Clamp(0.56 - s * 0.42 - u / cw * 0.14 + fold - (Dist(u / 15 / K, (v + ch * 0.62) / 3) < 1 ? 0.32 : 0)), [Tone.D5, Tone.E5, Tone.E5, Tone.E4, Tone.E4, Tone.L4], x, y);
        });
        foreach (var m in (ReadOnlySpan<int>)[-1, 1])
        {
            var x = cx + m * (cw + 0.5);
            var y = ck + 1;
            var s = Math.Sin(n / 11.0 + m) * 1;
            p.Disc(x, y, 1.7, Tone.E1);
            p.Put(x - 1, y - 1, Tone.E0);
            for (var k = 0; k < 7 * K; k++) p.Box(x - 1.5 - k * 0.12 + s * k / 7, y + 2 + k, 3 + k * 0.25, 1, k == 0 ? Tone.E3 : k % 2 != 0 ? Tone.E2 : Tone.E1);
        }
        // The crown: a band seen a little from above, five points at the front, the far side behind.
        var by = cy - 1 + 0.7 * Math.Sin(n / 17.0);
        var R = low ? 16 * K : 15;
        var tilt = 0.17;
        var H = low ? 24 * K : 12.5;
        var st = 0.66;
        var sh = Mod(n * 1.1, 120) - 50;
        double Peak(double g) => Math.Pow(1 - Math.Abs(Mod(g / st, 1) - 0.5) * 2, 1.15);
        void Wall(bool front)
        {
            for (var x = Ceil(cx - R - 3); x <= cx + R + 3; x++)
            {
                for (var s = 0; s < 1; s++)
                {
                    var foot = (x - cx) / R;
                    if (Math.Abs(foot) > 1.13) continue;
                    for (var y = Floor(by - H - 5); y <= by + R * tilt + 1; y++)
                    {
                        var up0 = Clamp((by - y) / H, -0.3, 1.2);
                        var q = (x - cx) / (R * (1 + 0.13 * Math.Max(0, up0)));
                        if (Math.Abs(q) > 1) continue;
                        var g = Math.Asin(q);
                        var c = Math.Cos(g) * (front ? 1 : -1);
                        var yb = by + R * tilt * c;
                        var up = (yb - y) / H;
                        if (up < 0) continue;
                        var G = front ? g : Math.PI - g;
                        var P = Peak(G + st / 2);
                        var top = 0.4 + 0.58 * P * (front ? 1 : 0.62);
                        if (up > top) continue;
                        var l = front ? 0.62 - q * 0.36 + 0.16 * Math.Cos(q * 9) : 0.3 + q * 0.18;
                        if (!front)
                        {
                            p.Put(x, y, Ramp(Clamp(l), [Tone.E3, Tone.E3, Tone.E2], x, y));
                            continue;
                        }
                        var shine = Math.Abs(x - cx + (y - by) * 0.6 - sh) < 2.4;
                        if (up < 0.27)
                        {
                            if (up < 0.05 || up > 0.215)
                            {
                                p.Put(x, y, shine ? Tone.S : q > 0.55 ? Tone.E2 : Tone.E0);
                                continue;
                            }
                            p.Put(x, y, Ramp(Clamp(l - 0.14), [Tone.E3, Tone.E2, Tone.E2, Tone.E1], x, y));
                            continue;
                        }
                        if (up > top - 0.075)
                        {
                            p.Put(x, y, q > 0.6 ? Tone.E1 : Tone.E0);
                            continue;
                        }
                        p.Put(x, y, shine ? Tone.E0 : Ramp(Clamp(l), [Tone.E3, Tone.E2, Tone.E1, Tone.E1, Tone.E0], x, y));
                    }
                }
            }
        }
        // Low in the middle there is only room for a small one.
        if (!low)
        {
            Func<char, Tone> M = c2 => c2 switch { 'w' => Tone.E0, 'y' => Tone.E1, 'o' => Tone.E2, 'd' => Tone.E3, 'r' or 'v' => Tone.E4, 'R' => Tone.L4, 'V' => Tone.E5, 'b' => Tone.E6, _ => Tone.None };
            var x0 = cx - 15;
            var y0 = Round(by) - 14;
            for (var v = 0; v < CROWN.Length; v++)
            {
                var r = CROWN[v];
                for (var u = 0; u < 31; u++)
                {
                    if (r[u] != '.')
                    {
                        var g = Math.Abs(u - 15 + v * 0.6 - sh * 0.6) < 1.8 && "yow".Contains(r[u]);
                        p.Put(x0 + u, y0 + v + Round(2 * (1 - Square((u - 15) / 15.0))), g ? (r[u] == 'o' ? Tone.E1 : r[u] == 'y' ? Tone.E0 : Tone.S) : M(r[u]));
                    }
                }
            }
        }
        else
        {
            Wall(false);
            Form(p, cx, by - H / 3, R * 0.88, 0, (u, v, x, y) => Dist(u / R / 0.88, v / H / 0.36) < 1 ? Ramp(Clamp(0.62 - (u + v * 1.4) / 26 / K + 0.12 * Math.Sin(u)), [Tone.D5, Tone.E5, Tone.E4, Tone.E4], x, y) : Tone.None);
            Wall(true);
            foreach (var i in (ReadOnlySpan<int>)[-2, -1, 0, 1, 2])
            {
                var g = i * st;
                var q = Math.Sin(g);
                var x = cx + q * R * (Math.Abs(i) > 1 ? 1.07 : 1.13);
                var y = by + R * tilt * Math.Cos(g) - H - 0.8 * K;
                var r = (i != 0 ? 2.3 : 2.9) * K;
                if (Math.Abs(i) > 1) p.Box(x - (i < 0 ? 0 : 1), y, 2, H * 0.6, i < 0 ? Tone.E0 : Tone.E2);
                Ball(p, x, y, r, r, i != 0 ? [Tone.E2, Tone.E1, Tone.E0, Tone.S] : [Tone.D4, Tone.E4, Tone.E4, Tone.L4], -0.5, -0.6);
                if (i == 0) p.Put(x - 1, y - 1, Tone.S);
            }
            ReadOnlySpan<(double, Tone)> list = [(-0.86, Tone.E6), (-0.42, Tone.E4), (0.02, Tone.E6), (0.46, Tone.E4), (0.88, Tone.E6)];
            for (var i = 0; i < list.Length; i++)
            {
                var (q, t) = list[i];
                var g = Math.Asin(Clamp(q, -1, 1));
                var x = cx + q * R;
                var y = by + R * tilt * Math.Cos(g) - 0.135 * H;
                var wx = Math.Abs(q) > 0.7 ? 0.8 : 1.8 * K;
                p.Box(x - wx, y - 1, wx * 2, 2, t);
                p.Put(x - wx, y - 1, Tone.S);
                if (i == 2)
                {
                    Form(p, cx, by + R * tilt - H * 0.52, 4 * K, 0, (u, v, _, _) =>
                    {
                        var d = Math.Abs(u) / 2.6 / K + Math.Abs(v) / 3.9 / K;
                        return d > 1 ? Tone.None : u + v < -0.8 ? (d < 0.5 ? Tone.S : Tone.L4) : u > 0.6 ? Tone.E5 : Tone.E4;
                    });
                }
                else if (Math.Abs(q) < 0.6) p.Disc(cx + q * R * 1.08, y - H * 0.3, 1.1 * K, Tone.E6);
            }
        }
        foreach (var (u, v, o) in ((int, int, int)[])(low ? [(-15, -17, 0), (9, -20, 34), (17, -4, 62), (-6, -3, 88)] : [(-19, -16, 0), (10, -15, 34), (21, -2, 62), (-10, -3, 88)]))
        {
            var q = Mod(n + o, 110);
            if (q < 18) Glint(p, cx + u * K, by + v * K, 5 * Math.Sin(q / 18 * Math.PI), Tone.E0, Tone.S);
        }
        foreach (var (x, i, s) in ((int, int, double)[])(low ? [(13, 0, 1), (29, 1, 0.8), (46, 2, 1.1), (62, 3, 0.85)] : [(11, 0, 1), (26, 1, 0.8), (40, 2, 1.05), (96, 3, 1), (111, 4, 0.8), (126, 5, 1.1)]))
        {
            var m0 = x < cx ? 1 : -1;
            var y = h - (low ? 1 : 3);
            var j = Mod(n + i * 17, 74) < 10 ? Math.Sin(Mod(n + i * 17, 74) / 10 * Math.PI) * 2.4 : 0;
            var b = Math.Sin(n / 9.0 + i);
            var Y = y - j;
            Oval(p, x, y, 6 * s, 1.4, Tone.E9);
            Ball(p, x, Y - 4.6 * s, 6.2 * s, 5 * s, [Tone.E7, Tone.E6, Tone.L6, Tone.L6, Tone.E0], 0.6 * m0, -0.6);
            p.Box(x, Y - 12 * s, 1, 3 * s, Tone.Z);
            foreach (var m in (ReadOnlySpan<int>)[-1, 1])
                Form(p, x + m * 3.4 * s + b * 0.4, Y - 13.4 * s, 5 * s, m * -0.45 + b * 0.06, (u, v, _, _) => Dist(u / 3.8 / s, v / 2.1 / s) < 1 ? (Math.Abs(v) < 0.5 && u * m < 2 ? Tone.Z : v < 0 ? Tone.Y : Tone.Z) : Tone.None);
            var X = x - (m0 < 0 ? 4 : 0);
            var E = Round(Y - 6 * s);
            p.Box(X, E, 1, 2, Tone.E9);
            p.Box(X + 4, E, 1, 2, Tone.E9);
            p.Box(X + 1, E + 2, 3, 1, Tone.E9);
            p.Box(m0 > 0 ? X - 2 : X + 5, E + 2, 2, 1, Tone.E4);
        }
        for (var i = 0; i < 20; i++)
        {
            var q = Mod(n * (0.2 + 0.2 * Bits(i, 3)) + i * 13, h + 6);
            var x = cx - 34 + Bits(i, 1) * 60 + 3 * Math.Sin(q / 9 + i);
            var y = q;
            if (Mod(n + i * 7, 26) < 18) p.Put(x - (h * 0.7 - y) * 0.3, y, i % 3 != 0 ? Tone.E1 : Tone.E0);
        }
    }

    // Healer: a green cross over a circle of light. With every heal it swells, and the next bar fills up again.
    internal static void Healtubes(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        // A circle of light on the ground, seen from the side.
        var X = w - 23;
        var Y = low ? h - 11.0 : Math.Max(h * 0.76, 57);
        var R = low ? 7.5 : Math.Min(13, 8 + (h - 60) * 0.12);
        Pixels(p, w, h, (x, y) =>
        {
            var d = Dist((x - X) / 66.0, (y - Y) / 48);
            var rays = Math.Sin(Math.Atan2(y - Y, x - X) * 8 + n / 40.0) * 0.07 * Clamp(d * 2 - 0.4);
            var q = Math.Max(0.98 - d + rays, ((double)y / h - 0.62) * 0.9);
            return q > 0.1 ? Ramp(Clamp(q * 0.95), [Tone.None, Tone.F1, Tone.E1, Tone.L1, Tone.E0], x, y, 1) : Tone.None;
        });
        var ground = Y + R + 2;
        foreach (var (r, count, turn) in (ReadOnlySpan<(double, int, double)>)[(R * 1.5, 26, 1), (R * 2.2, 38, -0.7)])
        {
            for (var i = 0; i < count * 5; i++)
            {
                var g = i / (count * 5.0) * 2 * Math.PI + turn * n / 70;
                if (i % 5 < 3) p.Put(X + r * Math.Cos(g), ground + r * Math.Sin(g) * 0.26, i % 5 == 1 ? Tone.E0 : Tone.E2);
            }
        }
        // Small crosses rise in even rows, and fade before the top.
        double Arm(double u, double v, double r)
        {
            (u, v) = (Math.Abs(u), Math.Abs(v));
            var a = r * 0.42;
            return Math.Min(Dist(Math.Max(0, u - r + 1.5), Math.Max(0, v - a + 1.5)), Dist(Math.Max(0, u - a + 1.5), Math.Max(0, v - r + 1.5))) - 1.5;
        }
        for (var i = 0; i < 4; i++)
        {
            var x = 13 + i * 22;
            var q = Mod(n * 0.3 + i % 2 * (h + 20) / 2.0 + i * 5, h + 20);
            var y = h + 8 - q;
            Form(p, x, Round(y), 4, 0, (u, v, a, b) => Math.Abs(u) > 1 && Math.Abs(v) > 1 || (q > h * 0.6 && (a + b) % 2 != 0) ? Tone.None : u + v > 1 ? Tone.F3 : Tone.F2, Softly(p, x, y, 5));
        }
        // The large one floats over the circle, and swells a little with every heal.
        var time = Mod(n, 60);
        var swell = time < 12 ? Math.Sin(time / 12 * Math.PI) : 0;
        var cy = Y - 1 + 1.4 * Math.Sin(n / 13.0);
        var size = R + swell;
        Oval(p, X, ground, R * 0.9, 2, Tone.F3);
        Halo(p, X, cy, R * 1.8, [Tone.E1, Tone.E1]);
        Form(p, X, cy, size + 2, 0, (u, v, x, y) =>
        {
            var d = Arm(u, v, size);
            if (d > 0) return Tone.None;
            if (Arm(u - 1.2, v - 1.2, size) > 0) return Tone.E0;
            if (Arm(u + 1.2, v + 1.2, size) > 0) return Tone.E4;
            return Ramp(Clamp(0.56 - (u + v * 1.4) / size * 0.32), [Tone.E4, Tone.E3, Tone.E3, Tone.E2, Tone.E2], x, y, 0.8);
        });
        if (swell > 0) for (var i = 0; i < 12; i++) p.Put(X + Math.Cos(i * Math.PI / 6) * (R + 3 + time), cy + Math.Sin(i * Math.PI / 6) * (R + 3 + time) * 0.8, Tone.E2);
        // The party's bars: one under the other, all the same. With every heal the next one fills up again.
        var bars = h < 44 ? 1 : low ? 2 : 3;
        for (var i = 0; i < bars; i++)
        {
            const int left = 98, wide = 34, r = 3;
            var y = 8 + i * (low ? 10 : 12);
            var q = Mod(n - i * 60, bars * 60);
            var full = q < 14 ? 0.3 + 0.7 * Smooth(q / 14) : 1 - 0.7 * Smooth(Clamp((q - 14) / (bars * 60 - 24)));
            var hurt = full < 0.45;
            Tone[] T = hurt ? [Tone.E6, Tone.E6, Tone.E5, Tone.E5, Tone.E7] : [Tone.E4, Tone.E3, Tone.E2, Tone.E2, Tone.E1];
            for (var v = -r; v <= r + 1; v++)
            {
                var cut = Math.Abs(v) == r || v == r + 1 ? 2 : Math.Abs(v) == r - 1 ? 1 : 0;
                for (var u = cut; u < wide - cut; u++)
                {
                    var isIn = u < 2 + (wide - 4) * full;
                    p.Put(left + u, y + v, v == r + 1 ? Tone.F3
                        : v == -r || u == cut ? (isIn ? T[4] : Tone.E8)
                        : v == r || u == wide - cut - 1 ? (isIn ? T[0] : Tone.E9)
                        : v == -r + 1 && u > 7 && u < wide - 5 ? Tone.S
                        : isIn ? Ramp(0.52 - v / 7.0, T, left + u, y + v, 0.8) : Tone.E8);
                }
            }
            HeartAt(p, left - 1, y + 1.2, 5, 0, [Tone.None, Tone.F3, Tone.F3, Tone.F3, Tone.F3]);
            HeartAt(p, left - 2, y, 5, 0, hurt ? [Tone.None, Tone.E6, Tone.E5, Tone.E7, Tone.S] : [Tone.None, Tone.E4, Tone.E3, Tone.E2, Tone.S]);
            if (q is > 6 and < 20) Glint(p, left + wide - 5, y - 1, 3 * Math.Sin((q - 6) / 14 * Math.PI), Tone.E0, Tone.S);
        }
    }

    // Parse Goblin: up the ladder of colours. The last step is gold.
    internal static void Parseladder(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.7 : 1;
        var foot = h + 2;
        var gx = w - 19;
        // Paper of the chart, lit by the gold.
        Pixels(p, w, h, (x, y) =>
        {
            var d = Dist((x - gx) / 76.0, (y - h * 0.3) / 58);
            var q = 0.95 - d + 0.05 * Math.Sin(n / 9.0);
            var line = y % 12 == 6 || (x + (n >> 3)) % 16 == 3;
            var t = q > 0 ? Ramp(Clamp(q * 0.8), [Tone.None, Tone.F3, Tone.F3, Tone.D2, Tone.F8], x, y, 1) : Tone.None;
            return line ? (t != Tone.None && t != Tone.F3 ? t : (x + y) % 2 != 0 ? Tone.F3 : Or(t, Tone.F4)) : t;
        });
        // Two old curves, and the one that counts.
        double CurveAt(double x, int i) => i == 2 ? h * (0.7 - 0.56 * Math.Pow(Clamp(x / (w - 14)), 1.5)) + 3.2 * Math.Sin(x / 7) * (1 - x / w) + 1.4 * Math.Sin(x / 3.1) : h * (0.52 + i * 0.14) + 7 * Math.Sin((x + n * 0.2) / 13 + i * 2) + 3 * Math.Sin((x + n * 0.2) / 5 + i);
        var front = Mod(n * 1.3, w + 50);
        for (var i = 0; i < 2; i++)
        {
            for (var x = 0; x < w; x++)
            {
                var y = CurveAt(x, i);
                var Y = CurveAt(x + 1, i);
                p.Box(x, Math.Min(y, Y), 1, Math.Max(1, Math.Abs(Y - y)), i != 0 ? Tone.F5 : Tone.F6);
            }
        }
        for (var x = 0; x < Math.Min(w, front); x++)
        {
            if (front > w + 24 && Grain(x, x >> 2) < (front - w - 24) / 26) continue;
            var y = CurveAt(x, 2);
            var Y = CurveAt(x + 1, 2);
            var so = Softly(p, x, y, 1);
            for (var k = 2; k < 9; k++)
            {
                if (Grain(x, Round(y + k)) > k / 8.0) p.Put(x, y + k, Tone.F2);
            }
            p.Box(x, Math.Min(y, Y), 1, Math.Max(1, Math.Abs(Y - y)), front - x < 10 ? Tone.E1 : Tone.E0);
        }
        if (front < w)
        {
            Halo(p, front, CurveAt(front, 2), 6, [Tone.E2, Tone.E0]);
            p.Disc(front, CurveAt(front, 2), 1.4, Tone.S);
        }
        // The steps: a front, a side in the shade, a lit top.
        (Tone, Tone, Tone)[] T = [(Tone.D4, Tone.E4, Tone.L4), (Tone.E2, Tone.E0, Tone.E1), (Tone.D5, Tone.E5, Tone.L5), (Tone.D6, Tone.E6, Tone.L6), (Tone.D7, Tone.E7, Tone.L7), (Tone.E6, Tone.Z, Tone.E9), (Tone.D8, Tone.E8, Tone.E9)];
        int Step(int x, int wide, int tall, int k, double o)
        {
            var (D, M, L) = T[k];
            var y = Round(foot - tall * K - 0.9 * Math.Sin(n / 11.0 + o));
            var s = 4;
            for (var u = 0; u < s; u++) p.Box(x + wide + u, y - u - 1, 1, foot - y, D);
            for (var u = 0; u < s; u++) p.Box(x + u, y - u - 1, wide, 1, L);
            for (var v = y; v < h; v++)
            {
                for (var u = 0; u < wide; u++)
                {
                    var c = u < 1 ? L : (v - y) % 5 == 4 ? D : Ramp(Clamp(0.92 - (v - y) / (tall * K) * 0.62 - (double)u / wide * 0.3), k == 5 ? [M, M, M, M] : [D, M, M, M], x + u, v);
                    p.Put(x + u, v, c);
                }
            }
            var q = Mod(n - x * 0.5, 80);
            if (q < 24)
                for (var v = 0; v < 4; v++) p.Box(x + 1, y + (24 - q) * 1.6 + v, wide - 1, 1, L);
            return y;
        }
        ReadOnlySpan<(int, int, int)> list = [(-4, 7, 0), (12, 12, 0), (28, 15, 1), (44, 19, 2), (60, 23, 3)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, t, k) = list[i];
            Step(x, 11, t, k, i * 1.3);
        }
        Step(76, 12, 26, 4, 5);
        Step(93, 14, 40, 5, 6.5);
        var y6 = Step(w - 24, 18, 54, 6, 8);
        {
            var q = Mod(n, 66);
            if (q < 18) Glint(p, w - 20, y6, 5 * Math.Sin(q / 18 * Math.PI), Tone.E9, Tone.S);
        }
        // Numbers fly up: only the best ones.
        Func<char, string[]> D9 = c2 => c2 switch { '9' => ["###", "#.#", "###", "..#", "##."], '1' => [".#.", "##.", ".#.", ".#.", "###"], '0' => ["###", "#.#", "#.#", "#.#", "###"], '8' => ["###", "#.#", "###", "#.#", "###"], '5' => ["###", "#..", "##.", "..#", "##."], _ => [] };
        foreach (var (t, x, o, c) in (ReadOnlySpan<(string, int, int, Tone)>)[("98", 62, 0, Tone.E6), ("99", 84, 45, Tone.E7), ("100", w - 22, 90, Tone.E8), ("95", 30, 105, Tone.E5), ("50", 14, 60, Tone.E4)])
        {
            var q = Mod(n + o, 135);
            if (q < 40)
            {
                var y = (x > 110 ? y6 - 4 : x > 80 ? 48 : h - 24 - x * 0.08) - q * 0.42;
                var so = Softly(p, x + 4, y + 2, 3);
                var list2 = (char[])([.. t]);
                for (var i = 0; i < list2.Length; i++)
                {
                    var k = list2[i];
                    var list3 = D9(k);
                    for (var v = 0; v < list3.Length; v++)
                    {
                        var r = list3[v];
                        var list4 = (char[])([.. r]);
                        for (var u = 0; u < list4.Length; u++)
                        {
                            var z = list4[u];
                            if (z == '#' && (q < 32 || (u + v + q) % 2 != 0)) p.Put(x + i * 4 + u, y + v, q < 5 ? Tone.S : v < 2 ? LightOf(c) : c, so);
                        }
                    }
                }
            }
        }
    }

    // Ultimate Legend: beams of light fall over the hills, on the swords of those who made it. Embers rise. The released scene, with more light in it.
    internal static void Laststand(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.72 : 1;
        // Four beams from the upper right. Each breathes and sways on its own.
        var B = Map<(double, int), (double, double, double)>([(13, 0), (11.8, 1), (8.8, 2), (12.9, 3)], (q, _) =>
        {
            var (b, i) = q;
            return (w - 10 - i * 27 + 4 * Math.Sin(n / 40.0 + i * 2), b, 0.62 + 0.38 * Math.Sin(n / 28.0 + i * 1.7));
        });
        double Beam(double x, double y)
        {
            double l = 0;
            foreach (var (o, b, f) in B)
            {
                var q = (x - o + y * 0.55) / (b + y * 0.12);
                if (q > -0.08 && q < 1.08)
                {
                    var e = Math.Min(1, Math.Min(q + 0.08, 1.08 - q) * 5) * (0.74 + 0.26 * q) * f;
                    if (e > l) l = e;
                }
            }
            return l;
        }
        // The three ridges, as they always were.
        double[] Ridge(double up, int len, double amp)
        {
            up *= K;
            return Make<double>(w + 2, x => h - up + Wave(x + up / K * 5, len * 2, amp * K) + Wave(x, len * 0.7, amp * 0.3 * K));
        }
        double[][] R = [Ridge(18, 31, 4), Ridge(11, 23, 3), Ridge(5, 41, 1.5)];
        var sky = Still<double>(p, "beamsky", w, h, (x, y) => 0.1 + Clamp((x - 20) / 118.0) * 0.16 * (1 - (double)y / h) + Clamp((double)y / h - 0.35) * 0.42);
        Pixels(p, w, h, (x, y) =>
        {
            if (y < R[0][x])
            {
                var l2 = Beam(x, y);
                return l2 > 0.05 ? Ramp(Clamp(l2 * (0.96 - (double)y / h * 0.34) + 0.06), [Tone.None, Tone.E8, Tone.E7, Tone.E6, Tone.E5, Tone.E5], x, y, 1) : Ramp(sky[y * w + x], [Tone.None, Tone.E8, Tone.E7], x, y, 1);
            }
            var i = y >= R[2][x] ? 2 : y >= R[1][x] ? 1 : 0;
            var r = R[i];
            var d = y - r[x];
            var slope = r[x] - r[x + 1];
            var hit = Beam(x, r[x]);
            // Light on the crest, more where it turns to the beams and where one lands.
            if (d < 1) return i == 0 ? (hit > 0.5 ? Tone.E5 : Tone.E6) : i == 1 ? (hit > 0.35 ? Tone.E4 : Tone.D4) : Tone.E4;
            var l = 0.46 - d / (i != 0 ? 11 : 15) - slope * 0.7 + hit * 0.42 * Clamp(1.2 - d / 10);
            return Ramp(Clamp(l), i == 0 ? [Tone.E8, Tone.E7, Tone.E7, Tone.E6] : i == 1 ? [Tone.E9, Tone.E9, Tone.E9, Tone.D4, Tone.E4] : [Tone.E9, Tone.D4, Tone.D4, Tone.E4, Tone.E4], x, y, 1);
        });
        for (var i = 0; i < 5; i++)
        {
            var x = Mod(i * 37 + n * 0.09, w + 40) - 20;
            var y = h - (low ? 9 : 13) - i % 2 * 2;
            for (var u = -15; u < 16; u++)
            {
                for (var v = -1; v < 2; v++)
                {
                    if (1 - Math.Abs(u) / 15.0 - Math.Abs(v) * 0.4 > Grain(x + u, y + v)) p.Put(x + u, y + v, Tone.E7);
                }
            }
        }
        // The swords, point up. Their light comes from the right, their shadow falls to the left.
        string[] blade = [".....y.....", ".....W.....", .. Filled(new string[low ? 2 : 4], "....gWy...."), .. Filled(new string[low ? 3 : 8], "...GgWyg..."), "...dGWgG...", ".y..gWy..y.", "gyyyyWyyyyW", ".dGGgggggG.", "....dGg....", "....Ggy....", "....dGg....", "...dGgyg...", "....dGg...."];
        var H = blade.Length;
        ReadOnlySpan<int> list = [27, 61, 90, 123];
        for (var i = 0; i < list.Length; i++)
        {
            var x = list[i];
            var y = h - H;
            var q = Mod(n + i * 37, 148);
            var glow = 0.8 + 0.2 * Math.Sin(n / 13.0 + i * 1.6);
            Form(p, x, y + H * 0.42, 16, 0, (u, v, X, Y) =>
            {
                var g = (1 - Dist(u / 9, v / 15)) * glow;
                return g > 0 && g * 1.15 > Grain(X, Y) ? (g > 0.5 ? Tone.E4 : Tone.D4) : Tone.None;
            });
            for (var k = 0; k < 13; k++) p.Box(x - 3 - k, h - 2 + (k > 6 ? 1 : 0), 1, 1, Tone.E9);
            Paint(p, blade, x - 5, y, c => c switch { 'W' => Tone.E0, 'y' => Tone.E1, 'g' => Tone.E2, 'G' => Tone.E3, 'd' => Tone.D4, _ => Tone.None });
            // A gleam runs up the blade and stops at the point.
            if (q < 16)
            {
                var Y = h - 9 - q / 16 * (H - 10);
                p.Box(x, Y, 2, 2, Tone.E0);
            }
            else if (q < 30) Glint(p, x, y + 1, 4.4 * Math.Sin((q - 16) / 14 * Math.PI), Tone.E1, Tone.E0);
        }
        for (var i = 0; i < 26; i++)
        {
            var y = Mod(Bits(i, 21) * h + n * 0.12, h - 18);
            var x = Mod(Bits(i, 22) * w - n * 0.07, w);
            if (Mod(n + i * 11, 60) < 40 && Beam(x, y) > 0.35) p.Put(x, y, Tone.E4);
        }
        // Embers rise, large and bright near the ground, small and dim above.
        for (var i = 0; i < w * h / 260.0; i++)
        {
            var l = Mod(Bits(i, 1) * h + n * (0.5 + 0.5 * Bits(i, 3)), h);
            var x = Bits(i, 2) * w + 3 * Math.Sin(l / 7 + i);
            var y = h - l;
            var so = Softly(p, x, y, 1);
            if (i % 4 == 0 && l < h * 0.6)
            {
                if (so == Tone.None) Halo(p, x + 0.5, y + 0.5, 4, [Tone.E4, Tone.E3]);
                p.Box(x, y, 2, 2, Tone.E2);
                p.Put(x + 1, y, Tone.E0, so);
            }
            else p.Put(x, y, l > h * 0.8 ? Tone.E4 : l > h * 0.6 ? Tone.E3 : l > h * 0.4 || i % 3 == 0 ? Tone.E2 : Tone.E1, so);
        }
    }

    private static readonly string[] FLOAT = ["..k..", "..k..", ".lrr.", "lrrrd", "lrrrd", "ddddd", "wwwsb", "wwwsb", "wwsbb", ".sbb.", "..k.."];

    // Fisher: one line, a calm boat, and all day.
    internal static void Bigcatch(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.72 : 1;
        var sea = low ? 15 : 22;
        double Wave_(int x) => sea + 0.9 * Math.Sin(x / 7.0 + n / 9.0) + 0.5 * Math.Sin(x / 3.1 - n / 7.0);
        var rays = Make<double>(w + h, i =>
        {
            var a = (i - h * 0.6) / 9;
            var r = Math.Sin(a + n / 50.0) + 0.6 * Math.Sin(a * 2.3 - n / 37.0);
            return r > 0.5 ? (r - 0.4) * 0.26 : 0;
        });
        var sur = Make<double>(w, x => Wave_(x));
        // Air above, pale over the sea. Then a white edge, and water with rays, darker the deeper.
        Pixels(p, w, sea + 2, (x, y) => Ramp((double)y / sea, [Tone.F1, Tone.F1, Tone.E1, Tone.E1, Tone.E0], x, y, 1));
        double Soft(int i) => 1.1 * Math.Sin(n / 33.0 + i * 2);
        Puffs(p, Map<(int, int, int), (double, double, double)>([(8, 0, 6), (20, -2, 5), (58, -1, 5), (70, -3, 7), (126, -1, 5), (135, -3, 6)], (q, i) =>
        {
            var (x, y, r) = q;
            return (x + Soft(i), sea + y, r);
        }), [Tone.F1, Tone.E1, Tone.E0, Tone.E0], -0.5, -0.8);
        Pixels(p, w, h, (x, y) =>
        {
            var s = sur[x];
            if (y < s) return Tone.None;
            if (y < s + 1.6) return Tone.E0;
            var v = (y - s) / (h - sea);
            var l = v * 0.92 + 0.1 - rays[Round(x - y * 0.55 + h * 0.6)] * (1 - v * 0.75);
            return y < s + 3 ? Tone.E3 : Ramp(Clamp(l), [Tone.E1, Tone.F2, Tone.None, Tone.E2, Tone.E2, Tone.E2, Tone.E3, Tone.E3, Tone.E3, Tone.E4], x, y, 1);
        });
        for (var i = 0; i < 9; i++)
        {
            var x = Mod(i * 17 + n * 0.2, w + 12) - 6;
            var y = sea + 3 + Bits(i, 3) * 4;
            p.Box(x, y, 3 + Bits(i, 1) * 5, 1, Tone.E1);
        }
        // Far: a school that turns together.
        for (var i = 0; i < 16; i++)
        {
            var t = n / 44.0;
            var x = 60 + 46 * Math.Cos(t) + (Bits(i, 1) - 0.5) * 30;
            var y = h * 0.66 + 5 * Math.Sin(t * 2) + (Bits(i, 2) - 0.5) * 13;
            var m = Math.Sin(t) > 0 ? -1 : 1;
            var k = Mod(n + i, 4) < 2 ? 0 : 1;
            p.Box(x - 1, y, 3, 1, Tone.E3);
            p.Put(x, y - 1, Tone.E2);
            p.Put(x - m * 2, y + (k != 0 ? -1 : 0), Tone.E3);
        }
        for (var x = 0; x < w; x++)
        {
            var y = h - (low ? 2 : 4) - 3 * Noise(x / 9.0, 3) - 7 * K * Math.Exp(-Square((x - 12) / 12.0));
            p.Box(x, y, 1, h - y, Tone.E5);
            p.Put(x, y, Tone.E4);
            if (Noise(x / 2.0, 7) > 0.6) p.Put(x, y + 1, Tone.E4);
        }
        ReadOnlySpan<(int, int, int)> list = [(6, 17, 0), (12, 12, 1), (19, 20, 2), (27, 10, 3), (92, 8, 4), (133, 15, 5), (126, 9, 6), (46, 7, 7), (51, 13, 8), (57, 9, 9), (102, 6, 10), (70, 5, 11)];
        for (var at = 0; at < list.Length; at++)
        {
            var (x, q2, i) = list[at];
            double t = q2;
            t *= K;
            for (var v = 0; v < t; v++)
            {
                var X = x + 2.4 * Math.Sin(v / 5.0 - n / 10.0 + i) * v / t;
                p.Box(X, h - 3 - v, v < t * 0.6 ? 2 : 1, 1, i % 2 != 0 ? Tone.E4 : Tone.D3);
                if (v % 4 == 2) p.Box(X + (v % 8 < 4 ? 1 : -2), h - 3 - v, 3, 1, i % 2 != 0 ? Tone.E4 : Tone.D3);
                p.Put(X, h - 3 - v, v > t * 0.6 ? Tone.E2 : Tone.E3);
            }
        }
        // Stones on the ground, lit from above.
        if (!low)
        {
            foreach (var (x, a, b) in (ReadOnlySpan<(int, int, int)>)[(36, 6, 6), (30, 4, 4), (78, 5, 5), (112, 8, 8), (121, 6, 5)])
                Ball(p, x, h, a, b, [Tone.E5, Tone.E5, Tone.E5, Tone.E4, Tone.E3, Tone.E2], -0.4, -0.8);
        }
        // Small bright fish go their own way.
        void Small(double x, double y, double r, int m, (Tone, Tone, Tone) T, int i)
        {
            var so = Softly(p, x, y, r);
            var g = Math.Sin(n / 2.4 + i) * 0.35;
            Form(p, x, y, r * 1.7, 0.1 * Math.Sin(n / 11.0 + i), (u, v, _, _) =>
            {
                u = u * m / r;
                v /= r;
                if (u < -0.8)
                {
                    var t = -u - 0.8;
                    return t < 0.75 && Math.Abs(v - g * t) < 0.12 + t * 0.75 ? (t > 0.5 ? T.Item3 : T.Item2) : Tone.None;
                }
                var e = Square(u / 1.05) + Square(v / 0.66);
                if (e > 1) return u < 0.35 && u > -0.4 && v < 0 && v > -0.92 ? T.Item1 : Tone.None;
                if (Dist(u - 0.58, v + 0.12) < 0.17) return Tone.K;
                if (Math.Abs(u - 0.2) < 0.13 || Math.Abs(u + 0.36) < 0.1) return Tone.E0;
                return v < -0.3 ? T.Item3 : v > 0.34 ? T.Item1 : T.Item2;
            }, so);
        }
        ReadOnlySpan<(int, double, double, double, int, int)> list2 = [(0, 0.55, 5.2, 0.42, 1, 0), (90, 0.86, 4.4, 0.36, -1, 1), (60, 0.44, 4.4, 0.5, -1, 0), (120, 0.72, 5, 0.33, 1, 1)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (o, y, r, v, m, k) = list2[i];
            var x = Mod(o + n * v, w + 30) - 15;
            Small(m > 0 ? x : w - x, y * h + 2 * Math.Sin(n / 13.0 + i), r * K, m, k != 0 ? (Tone.E8, Tone.E7, Tone.E9) : (Tone.D6, Tone.E6, Tone.E7), i);
        }
        // Boat, angler with a straw hat, rod and line.
        var bx = w - 24;
        var by = sea + 1 + 0.9 * Math.Sin(n / 12.0);
        var tilt = 0.05 * Math.Sin(n / 12.0 + 1);
        for (var u = -18; u <= 18; u++)
        {
            var y = by + u * tilt;
            var d = 7 - Math.Pow(Math.Abs(u) / 18.0, 4) * 7;
            p.Box(bx + u, y - 3 - (Math.Abs(u) > 15 ? 1 : 0), 1, d + 2, u < -8 ? Tone.L8 : Tone.E8);
            p.Put(bx + u, y - 3 - (Math.Abs(u) > 15 ? 1 : 0), Tone.E7);
            if (d > 3)
            {
                p.Put(bx + u, y, Tone.D8);
                p.Put(bx + u, y - 1, Tone.E7);
            }
            p.Put(bx + u, y + d - 1, Tone.D8);
        }
        for (var u = -20; u <= 20; u++)
        {
            p.Put(bx + u, Wave_(bx + u) + 1, Mod(u + (n >> 2), 7) < 4 ? Tone.E0 : Tone.E1);
            for (var v = 2; v < 7; v++)
            {
                if (Mod(u + v * 3 + (n >> 2), 6) < 3 && Math.Abs(u) < 17 - v) p.Put(bx + u, sea + v + 3, Tone.E3);
            }
        }
        var ax = bx + 3;
        var ay = by - 4;
        Paint(p, Map<string, string>([".....yy......", "...yyYYy.....", "..yYYYYyy....", "yyyyyyyyyyyy.", "..hffffh.....", "..fkffkh.....", "..ffffFh.....", "...FFFh......", "..rRRRrr.....", ".fRRRRrrd....", "ffRRRrrrd....", "..RRRrrrd....", "..bbbbbbb...."], (r, _) => r), ax - 6, ay - 12, c => c switch { 'y' or 'F' => Tone.E7, 'Y' => Tone.E9, 'h' => Tone.D8, 'f' => Tone.L7, 'k' => Tone.K, 'r' => Tone.E6, 'R' => Tone.L6, 'd' => Tone.D6, 'b' => Tone.E4, _ => Tone.None });
        var tx = 88;
        var ty = (low ? 3 : 5) + 0.6 * Math.Sin(n / 10.0);
        var hxx = ax - 6;
        var hyy = ay - 3;
        for (var i = 0; i <= 24; i++)
        {
            var t = i / 24.0;
            var x = hxx + (tx - hxx) * t;
            var y = hyy + (ty - hyy) * Math.Pow(t, 0.9);
            p.Put(x, y, i % 6 == 5 ? Tone.E7 : Tone.D8);
            if (i < 5) p.Put(x, y + 1, Tone.E8);
        }
        // The float: one, upright in the water, half red and half white, at the end of the line.
        var fx = tx - 1;
        var bob = Round(Wave_(fx) + 0.4 * Math.Sin(n / 8.0));
        for (var y = ty; y < bob - 8; y++) p.Put(fx, y, Tone.E0);
        for (var v = 0; v < FLOAT.Length; v++)
        {
            for (var u = 0; u < 5; u++)
                p.Put(fx - 2 + u, bob - 8 + v, FLOAT[v][u] switch { 'k' => Tone.K, 'r' => Tone.E6, 'l' => Tone.L6, 'd' => Tone.D6, 'w' => Tone.E0, 's' => Tone.E1, 'b' => Tone.E3, _ => Tone.None });
        }
        for (var i = 1; i < 3; i++)
        {
            var r = Mod(n / 3.0 + i * 6, 12);
            p.Put(fx - 3 - r, bob + 1, Tone.E0);
            p.Put(fx + 3 + r, bob + 1, Tone.E0);
        }
        for (var i = 0; i < 15; i++)
        {
            var t = Mod(n * (0.5 + 0.3 * Bits(i, 3)) + i * 11, h - sea);
            var x = Bits(i, 1) * w + 2 * Math.Sin(t / 6 + i);
            var y = h - 4 - t;
            if (y > sea + 3)
            {
                if (i % 3 == 0)
                {
                    p.Put(x - 1, y, Tone.E1);
                    p.Put(x + 1, y, Tone.E1);
                    p.Put(x, y - 1, Tone.E0);
                    p.Put(x, y + 1, Tone.E1);
                }
                else p.Put(x, y, Tone.E1, Softly(p, x, y, 1));
            }
        }
    }

    // Gil Addicted: a cave full of gold coins, and more of them fall.
    internal static void Goldhoard(PopCanvas p, int n, int w, int h)
    {
        var low = h < 60;
        var K = low ? 0.7 : 1;
        var W = w;
        double Top(double x) => h - (low ? 7 : 12) - 13 * K * Math.Exp(-Square((x - 4) / 15)) - (low ? 25 * K * Math.Exp(-Square((x - (w - 14)) / 27)) + 3 * K * Math.Exp(-Square((x - 62) / 12)) : 19 * Math.Exp(-Square((x - w + 2) / 19)) + 4 * Math.Exp(-Square((x - 82) / 11)) + 5 * Math.Exp(-Square((x - 42) / 12))) + 1.2 * Math.Sin(x / 4);
        // The cave, with light that falls in from above.
        Pixels(p, w, h, (x, y) =>
        {
            var k = Noise(x / 9.0, y / 7.0);
            var b = 1 - Math.Abs(x - 84 - y * 0.36) / (9 + y * 0.42);
            var a = 1 - Dist((x - w + 22) / 74.0, (y - h * 0.72) / 46);
            var l = 0.36 + (k - 0.5) * 0.4 + Clamp(b) * 0.3 * (1 - (double)y / h * 0.35) + Clamp(a) * 0.42 - Clamp(0.5 - (double)y / h) * 0.18;
            return Ramp(Clamp(l), [Tone.E5, Tone.E5, Tone.None, Tone.None, Tone.E4, Tone.E3], x, y, 1);
        });
        for (var i = 0; i < 13; i++)
        {
            var x = i * 11.4 + Bits(i, 1) * 6;
            var t = (4 + Bits(i, 2) * 9) * K;
            var r = 2.4 + Bits(i, 3) * 2;
            for (var v = 0; v < t; v++)
            {
                var q = r * (1 - v / t);
                p.Box(x - q, v, q * 2, 1, Tone.E5);
                p.Put(x - q, v, Tone.E4, Softly(p, x, v, 2));
            }
        }
        // Coins in the air, turning.
        void Coin(double x, double y, double r, double turn, Tone so = Tone.None)
        {
            var c = Math.Cos(turn);
            var s = Math.Abs(c);
            var rx = Math.Max(0.9, r * s);
            Form(p, x, y, r + 1, 0, (u, v, X, Y) =>
            {
                var d = Dist(u / rx, v / r);
                if (d > 1)
                {
                    var e = Dist((u - (c > 0 ? 1 : -1) * (1 - s) * 1.4) / rx, v / r);
                    return e < 1 ? Tone.E3 : Tone.None;
                }
                if (d > 1 - 1.1 / Math.Max(rx, 2)) return u + v < 0 ? Tone.E0 : Tone.E2;
                if (r > 3 && s > 0.45)
                {
                    var a = Math.Abs(u / rx);
                    var b = Math.Abs(v / r);
                    if (a + b < 0.42) return a + b < 0.2 ? Tone.E1 : Tone.E3;
                }
                return Ramp(0.62 - (u + v) / r * 0.28 + c * 0.1, [Tone.E2, Tone.E1, Tone.E1, Tone.E0], X, Y);
            }, so);
        }
        ReadOnlySpan<(int, int, double, double)> list = [(66, 0, 3.6, 0.9), (97, 40, 4.6, 0.8), (30, 70, 3.4, 1), (80, 96, 4.4, 0.85), (48, 24, 4.2, 0.95), (126, 82, 3.6, 1), (12, 52, 4, 0.9), (90, 120, 3, 1.1)];
        for (var i = 0; i < list.Length; i++)
        {
            var (x, o, r, v) = list[i];
            var span = 128;
            var q = Mod(n * v + o, span);
            var y = -8 + q * 0.95 * (0.55 + q / 180);
            var gy = Top(x) + 2;
            if (y < gy) Coin(x + 2 * Math.Sin(q / 13 + i), y, r * (low ? 0.85 : 1), q / 5 + i, Softly(p, x, y, r));
            else if (y < gy + 9)
            {
                var t = y - gy;
                for (var k = -2; k < 3; k++)
                {
                    if (k != 0) p.Put(x + k * t * 0.7, gy - 3 - Math.Abs(k) * 0.5 - t * 0.6 + t * t * 0.09, k % 2 != 0 ? Tone.E0 : Tone.E1);
                }
            }
        }
        // The gold: coins over coins, worked out once. A gleam goes over them.
        var T = Still<Tone>(p, "gold", w, h, (x, y) =>
        {
            var Y0 = Top(x);
            if (y < Y0 - 2) return Tone.None;
            for (var j = Floor((h - y) / 3.5) - 2; j < (h - y) / 3.5 + 3; j++)
            {
                if (j < -1) continue;
                for (var i = Floor(x / 9.4) - 1; i <= x / 9.4 + 1; i++)
                {
                    var cx = (i + 0.5 + ((j & 1) != 0 ? 0.5 : 0) + (Bits(i, j) - 0.5) * 0.4) * 9.4;
                    var cy = h - j * 3.5 + (Bits(i + 50, j) - 0.5) * 2;
                    if (cy < Top(cx) + 0.6) continue;
                    var a = (Bits(i, j + 70) - 0.5) * 0.7;
                    var u = (x - cx) * Math.Cos(a) + (y - cy) * Math.Sin(a);
                    var v = (y - cy) * Math.Cos(a) - (x - cx) * Math.Sin(a);
                    var rx = 5 + Bits(i + 9, j) * 0.8;
                    var ry = 2.3 + Bits(i, j + 30) * 1.1;
                    var d = Dist(u / rx, v / ry);
                    var deep = Clamp((cy - Top(cx)) / 26);
                    var z = Bits(i + 3, j + 5) * 0.34;
                    if (d <= 1)
                        return d > 0.74 ? (v < 0 && u < rx * 0.4 ? (deep < 0.45 ? Tone.E0 : Tone.E1) : u > rx * 0.5 || v > 0.6 ? Tone.E2 : Tone.E1) : ry > 2.7 && d < 0.24 ? Tone.E3 : Ramp(Clamp(1.02 - deep * 0.46 - z * 1.3 - (x < 50 ? 0.12 : 0)), [Tone.E4, Tone.E3, Tone.E2, Tone.E2, Tone.E1], x, y, 0.5);
                    if (Dist(u / rx, (v - 1.4) / ry) <= 1) return deep > 0.45 ? Tone.E4 : Tone.E3;
                }
            }
            return y > Y0 + 1 ? Tone.E4 : Tone.None;
        });
        var at = Mod(n * 1.5, w + 90) - 30;
        Func<Tone, Tone> UP = c2 => c2 switch { Tone.E4 => Tone.E3, Tone.E3 => Tone.E2, Tone.E2 => Tone.E1, Tone.E1 => Tone.E0, Tone.E0 => Tone.S, _ => Tone.None };
        Pixels(p, w, h, (x, y) =>
        {
            var t = Get(T, y * W + x);
            if (t == Tone.None) return Tone.None;
            return 1 - Math.Abs(x - y * 0.5 + 18 - at) / 10 > Grain(x, y) ? UP(t) : t;
        });
        for (var i = 0; i < 9; i++)
        {
            var t = Mod(n + i * 14.3, 62);
            var c = Floor((n + i * 14.3) / 62);
            var x = Bits(i, c + 2) * w;
            var y = Top(x) + 2 + Bits(i + 7, c) * 12;
            if (t < 14) Glint(p, x, y, (i % 3 != 0 ? 2.4 : 4) * Math.Sin(t / 14 * Math.PI), Tone.E0, Tone.S);
        }
        for (var i = 0; i < 14; i++)
        {
            var t = Mod(n * (0.2 + 0.2 * Bits(i, 3)) + i * 9, 60);
            var x = 78 + Bits(i, 1) * 40 + t * 0.2;
            var y = 4 + t * 0.8;
            if (Mod(n + i * 7, 24) < 16 && y < Top(x)) p.Put(x, y, i % 3 != 0 ? Tone.E2 : Tone.E1, Softly(p, x, y, 1));
        }
    }
}
