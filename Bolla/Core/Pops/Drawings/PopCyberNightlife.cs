using System;
using System.Collections.Generic;
using static Bolla.Core.PopDraw;
using static Bolla.Core.Drawings.PopParts;

namespace Bolla.Core.Drawings;

internal static class PopCyberNightlife
{
    // The far edge of the ground, and where a point of it lies: z is how far below the edge it is.
    private static bool LineAt(Func<int, double> f, int a, int b) => Floor(f(a)) != Floor(f(b));

    // Distance to a piece of a line that gets thinner: below 0 is inside. Also how far along it is.
    private static (double, double) Limb(double u, double v, double ax, double ay, double bx, double by, double r, double R)
    {
        var X = bx - ax;
        var Y = by - ay;
        var t = Clamp(((u - ax) * X + (v - ay) * Y) / (X * X + Y * Y));
        return (Dist(u - ax - X * t, v - ay - Y * t) - r - (R - r) * t, t);
    }

    // Rounded box, half sizes a and b. Below 0 is inside.
    private static double Pill(double u, double v, double a, double b, double r) => Dist(Math.Max(0, Math.Abs(u) - a + r), Math.Max(0, Math.Abs(v) - b + r)) - r;

    private static readonly string[] DOLPHIN =
    [
        "...........aa.........",
        "..........aab.........",
        ".......aaaaaaaa.......",
        ".....aaaaaaaaaaaa.....",
        "....aabbbbbbbaaaaaa...",
        "...abbbbbbbbbbbakaaaa.",
        "..abbb.ccccccbbbbbbbbb",
        ".abbb....cbccccccccc..",
        "aabb......bb..........",
        "a.aa.......b..........",
        "...a..................",
    ];

    // The back of a low car, left half. o edge light, b body, d shade, g glass, r and R lights, k black, c chrome.
    private static readonly string[] CAR =
    [
        ".......oooooooooooooooooooooo.......",
        "......odggggggggggggggggggggdo......",
        ".....odgGgggggggGggGgggggggGgdo.....",
        "....odgGggggggggggggggggggggGgdo....",
        "...oddggggggggggGggGggggggggggddo...",
        ".oooooooooooooooooooooooooooooooooo.",
        "obbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbo",
        "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
        "bkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkkb",
        "bkrRRRrRRRrkkkkkkkkkkkkkkrRRRrRRRrkb",
        "bkrRRRrRRRrkkcwwwwwwwwckkrRRRrRRRrkb",
        "bkkkkkkkkkkkkcwwwwwwwwckkkkkkkkkkkkb",
        "bbddddddddddddkkkkkkkkddddddddddddbb",
        "ddddddddddddddddkkkkdddddddddddddddd",
        ".kkkkkkkddccddkkkkkkkkddccddkkkkkkk.",
        ".kkkkkk......................kkkkkk.",
        "..kkkk........................kkkk..",
    ];

    // The two faces on the big screen. r: a blush.
    private static readonly string[][] FACES = [["..####.....####..", ".######...######.", ".##..##...##..##.", ".##..##...##..##.", ".................", "rr.............rr", "..##.........##..", "..###.......###..", "...###########...", "....#########....", "......#####......"], ["..###.......###..", "..###.......###..", "..###.......###..", "..###.......###..", ".................", ".................", ".....#######.....", "...###########...", "..####.....####..", "..##.........##..", "................."]];

    // Polished metal: v from -1 at the top to 1 at the bottom mirrors a sky and a ground.
    private static Tone Chrome(double v, int x, int y) => v < 0.1 ? Ramp(Clamp((0.1 - v) / 1.1), [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0], x, y, 0.8) : Ramp(Clamp(1 - (v - 0.1) / 0.95), [Tone.E3, Tone.E2, Tone.E1, Tone.E0], x, y, 0.8);

    // Signs of an unknown writing, five by six and three by four.
    private static readonly (string[][], string[][], string[][]) DIGITS = ([[".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."], ["..#..", ".##..", "#.#..", "..#..", "..#..", "..#..", "#####"]], [[".##.", "#..#", "#..#", "#..#", ".##."], [".#..", "##..", ".#..", ".#..", "###."]], [["###", "#.#", "#.#", "###"], [".#.", "##.", ".#.", ".#."]]);

    // Cybergears: a gas mask with glowing goggles and tubes for hair, between machines that never stop.
    internal static void Gasmask(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var S = h < 60 ? 0.8 : 1;
        var M = 2.35 * S;
        var cx = w - 33;
        var cy = h * 0.43;
        var TAU = 2 * Math.PI;
        // Green light from behind, with slow smoke in it.
        var smoke = new List<double>();
        var sw = (w + 1) >> 1;
        for (var y = 0; y < h; y += 2)
            for (var x = 0; x < w; x += 2) smoke.Add(Noise(x / 13.0 + n / 60.0, y / 8.0 - n / 34.0) * 0.34 - 0.17);
        Pixels(p, w, h, (x, y) =>
        {
            var q = 1 - Dist((x - cx) / 62.0, (y - cy) / (44 * K));
            var g = 1 - Dist((x - 30) / 58.0, (y - h * 0.86) / (30 * K));
            var s = smoke[(y >> 1) * sw + (x >> 1)];
            return Ramp(Clamp(Math.Max(q * 0.98, g * 0.62) + s), [Tone.None, Tone.E4, Tone.E4, Tone.E3, Tone.E3, Tone.E2], x, y, 1.1);
        });
        // One gear with N teeth. Its light stays where it is while it turns: edges to the upper left shine, those below catch the green.
        // kind 0: spokes, 1: round holes, 2: a full plate with bolts. T: from dark to light. G: the green on the lower edge.
        void Gear(double x, double y, int N, double a, int kind, Tone[] T, Tone G, double m, Tone soft = Tone.None)
        {
            var r = N * m / 2;
            var top = r + m;
            var root = r - m * 1.15;
            var rim = root - m * 1.1;
            var hub = Math.Max(3.4 * S, r * 0.27);
            var k = kind != 0 ? 6 : 5;
            Form(p, x, y, top + 1, 0, (u, v, X, Y) =>
            {
                var d = Dist(u, v);
                if (d > top) return Tone.None;
                var g = Math.Atan2(v, u) - a;
                var c = Math.Abs(Mod(g * N / TAU + 0.5, 1) - 0.5);
                var W = 0.29 - 0.12 * (d - root) / (top - root);
                var one = N / TAU / Math.Max(1, d);
                if (d > root && c > W) return Tone.None;
                var L = -(u * 0.6 + v * 0.8) / Or(d, 1);
                var sheen = 0.1 * Math.Cos(2 * (Math.Atan2(v, u) + 2.2));
                Tone Edge(double l, Tone green) => l < -0.3 && G != Tone.None && green != Tone.None ? green : Ramp(Clamp(0.52 + l * 0.5), T, X, Y, 0.4);
                if (d > top - 1.15) return Edge(L + 0.12, G);
                if ((d > root && c > W - one) || (d > root - 1 && c > W + one)) return Edge(L * 0.5 + 0.12, Tone.None);
                if (d > rim) return Ramp(Clamp(0.54 + sheen + L * 0.1), T, X, Y, 0.7);
                if (d > rim - 1) return Edge(-L * 0.62, Tone.E3);
                if (d < hub) return d < hub * 0.36 ? Tone.K : d > hub - 1 ? Edge(L * 0.8, Tone.E3) : Ramp(Clamp(0.56 + sheen + L * 0.2), T, X, Y, 0.6);
                if (d < hub + 1) return T[0];
                var q = (Mod(g / TAU * k + 0.5, 1) - 0.5) * TAU / k;
                var side = Math.Abs(q) * d;
                if (kind == 0)
                {
                    var s = side - (1.5 * S + (d < hub + 3 ? (hub + 3 - d) * 0.5 : 0) + (d > rim - 3 ? (d - rim + 3) * 0.5 : 0));
                    return s > 0 ? Tone.None : s > -1 ? Edge(q > 0 == Math.Cos(g + a) > 0 ? -0.2 : 0.4, Tone.None) : Ramp(Clamp(0.36 + sheen), T, X, Y, 0.6);
                }
                var mid = (hub + rim) / 2;
                var e = Dist(d - mid, side);
                var R = kind == 1 ? (rim - hub) * 0.34 : 1.5 * S;
                if (kind == 1)
                {
                    if (e < R) return Tone.None;
                    return e < R + 1 ? Edge(-(d - mid) * L / R * 0.7, Tone.None) : Ramp(Clamp(0.3 + sheen + L * 0.08), T, X, Y, 0.7);
                }
                return e < R ? (e < R - 0.8 ? T[T.Length - 2] : T[1]) : Ramp(Clamp(0.28 + sheen + L * 0.1), T, X, Y, 0.7);
            }, soft);
        }
        // A train of gears that turn each other. Each next one sits at an angle b from an earlier one, touches it, and its teeth go into the gaps.
        (double, double, int, double, double)[] Train((double, double, int, double, double) first, (int, int, double)[] rest, Action<(double, double, int, double, double), int> draw)
        {
            List<(double, double, int, double, double)> G = [first];
            foreach (var (from, N, b) in rest)
            {
                var (x, y, F, a, m) = G[from];
                var d = (F + N) * m / 2;
                G.Add((x + d * Math.Cos(b), y + d * Math.Sin(b), N, b + Math.PI - TAU / N * (0.5 - F * (b - a) / TAU), m));
            }
            for (var i = 0; i < G.Count; i++)
            {
                var g = G[i];
                draw(g, i);
            }
            return G.ToArray();
        }
        Tone[] FAR = [Tone.K, Tone.E9, Tone.E8, Tone.E8];
        Tone[] MID = [Tone.E9, Tone.E9, Tone.E8, Tone.E7, Tone.E7, Tone.E6];
        Tone[] NEAR = [Tone.E9, Tone.E8, Tone.E7, Tone.E6, Tone.E5, Tone.E0];
        var t = n / 34.0;
        Train((46, h * 0.24, 17, -t * 0.55, M * 0.9), [(0, 11, 0.55), (0, 9, 2.7)], (q2, i) =>
        {
            var (x, y, N, a, m) = q2;
            Gear(x, y, N, a, i % 2, FAR, Tone.None, m, Softly(p, x, y, N));
        });
        Train((w - 1, h * 0.1, 16, -t * 0.8, M), [(0, 10, 2.62), (0, 13, 1.45)], (q3, i) =>
        {
            var (x, y, N, a, m) = q3;
            Gear(x, y, N, a, i == 1 ? 2 : 0, MID, Tone.E4, m);
        });
        // The shade of the near ones on what is behind, then the near ones.
        (int, int, double)[] lay = [(0, 10, 2.62), (1, 15, 2.8), (2, 9, 3.35), (0, 9, 0.92)];
        Train((cx, cy, 18, t, M), lay, (q4, _) =>
        {
            var (x, y, N, _, m) = q4;
            Form(p, x + 2, y + 3, N * m / 2 + 2, 0, (u, v, X, Y) =>
            {
                var d = Dist(u, v);
                var r = N * m / 2;
                return d < r + 1.5 && d > r * 0.72 && (d < r || Grain(X, Y) < 0.5) ? Tone.K : Tone.None;
            });
        });
        var G = Train((cx, cy, 18, t, M), lay, (q5, i) =>
        {
            var (x, y, N, a, m) = q5;
            Gear(x, y, N, a, ((ReadOnlySpan<int>)[0, 2, 1, 2, 1])[i], NEAR, Tone.E2, m);
        });
        // Where teeth meet, a small spark now and then.
        for (var i = 0; i < lay.Length; i++)
        {
            var (from, _, b) = lay[i];
            var q = Mod(n + i * 23, 88);
            if (q > 9) continue;
            var (x, y, F, _, m) = G[from];
            var X = x + F * m / 2 * Math.Cos(b);
            var Y = y + F * m / 2 * Math.Sin(b);
            for (var k = 0; k < 4; k++) p.Put(X + (k - 1.5) * q * 0.55, Y - q * (0.9 - Math.Abs(k - 1.5) * 0.2) + q * q * 0.09, q < 4 ? Tone.E0 : q < 7 ? Tone.E1 : Tone.E2);
        }
        // The warning strip along the ground, worn, with light that runs over it.
        var st = Round(6 * K);
        var run = Mod(n * 1.4, w + 90);
        for (var y = h - st; y < h; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var z = y - h + st;
                var on = Mod(x + z, 12) < 6;
                var worn = Noise(x / 3.0, y / 2.0 + 5) > 0.76;
                p.Put(x, y, z == 0 ? Tone.E6 : on && !worn ? (Math.Abs(x + z - run) < 7 ? Tone.E1 : z > st - 3 ? Tone.E3 : Tone.E2) : z == 1 ? Tone.E8 : Tone.K);
            }
        }
        for (var i = 0; i < 20; i++)
        {
            var q = Mod(n * (0.5 + 0.5 * Bits(i, 96)) + i * 11, 80);
            var x = Bits(i, 97) * w + 3 * Math.Sin(q / 7 + i);
            p.Put(x, h - 6 - q * 0.85, i % 4 == 0 ? Tone.E1 : q < 40 ? Tone.E2 : Tone.E3);
        }
    }

    // Synthwave: a huge striped sun goes down behind glass mountains. Light runs along the grid towards you.
    internal static void Sunsetgrid(PopCanvas p, int n, int w, int h)
    {
        var hz = Round(h * 0.67);
        var K = h / 73.0;
        var cx = w - 31;
        var R = Round(23 * K);
        var cy = hz - Round(10 * K);
        var T = Still<Tone>(p, "sunsetgrid", w, h, (x, y) =>
        {
            if (y >= hz) return Tone.None;
            var g = (double)y / hz * 0.72 - 0.12;
            var q = 0.95 - Dist((x - cx) / 62.0, (y - cy) / (44 * K));
            return Ramp(Clamp(Math.Max(g, q * 0.95)), [Tone.None, Tone.None, Tone.E6, Tone.E6, Tone.E5, Tone.E4], x, y, 1.1);
        });
        Pixels(p, w, hz, (x, y) => T[y * w + x]);
        Twinkle(p, n, w, hz * 0.72, 36, [Tone.E9, Tone.E0, Tone.E3, Tone.E5], 33);
        var s = Mod(n, 150);
        if (s < 16)
            for (var k = 0; k < 15; k++) p.Put(w + 4 - s * 6 + k, 3 + s * 1.2 - k * 0.2, k < 2 ? Tone.E9 : k < 6 ? Tone.E8 : Tone.E5);
        // The sun: from pale yellow to pink, cut by gaps that sink and grow.
        Tone[] ST = [Tone.E0, Tone.E0, Tone.E1, Tone.E1, Tone.E2, Tone.E2, Tone.E3, Tone.E3];
        var G = 6 * K;
        for (var y = cy - R; y < hz; y++)
        {
            var v = y - cy;
            var half = Math.Sqrt(R * R - v * v);
            var q = (double)(v + R) / (R + hz - cy);
            var cut = Clamp((q - 0.42) * 1.25) * G * 0.72;
            var gap = q > 0.42 && Mod(v - n / 9.0, G) < cut;
            for (var x = Ceil(cx - half); x <= cx + half; x++)
            {
                var t = gap ? Tone.None : Ramp(q * 0.98 + 0.05 * (x - cx) / R, ST, x, y, 1);
                p.Put(x, y, t is var o && o != Tone.None ? o : (q > 0.7 ? Tone.E5 : Tone.E6));
            }
            if (!gap) p.Put(cx - half, y, q < 0.5 ? Tone.E1 : Tone.E3);
        }
        foreach (var (o, y, l, v) in (ReadOnlySpan<(int, double, int, double)>)[(0, 0.44, 24, 0.07), (70, 0.3, 15, 0.05), (30, 0.56, 19, 0.09)])
        {
            var x = Mod(o + n * v, 74) + w - 88;
            p.Box(x, y * hz + 6, l, 1, Tone.E4);
            p.Box(x + 5, y * hz + 5, l * 0.5, 1, Tone.E3);
            p.Box(x - 5, y * hz + 7, l * 0.8, 1, Tone.E5);
        }
        // Peaks with a side in the light and one in the shade. Their edges glow.
        void Peak(int x, int a, int b, int t, int near, int i)
        {
            var top = hz - Round(t * K);
            for (var y = top; y < hz; y++)
            {
                var q = (double)(y - top) / (hz - top);
                var l = x - a * q;
                var r = x + b * q;
                var m = x + Math.Sin(q * 7 + i) * 1.6 * q + (b - a) * 0.1 * q;
                var sun = x < cx;
                for (var X = Round(l); X <= r; X++)
                {
                    var lit = sun ? X > m : X < m;
                    var d = sun ? (X - m) / (r - m + 1) : (m - X) / (m - l + 1);
                    var fold = Mod(Math.Abs(X - m) * 0.55 - q * 9 + i, 5) < 1.1;
                    p.Put(X, y, lit ? Ramp(Clamp(0.92 - q * 0.62 - d * 0.1 + (fold ? 0.18 : 0)), near != 0 ? [Tone.E6, Tone.E5, Tone.E4, Tone.E3] : [Tone.E6, Tone.E5, Tone.E5, Tone.E4], X, y, 0.8) : fold ? Tone.E6 : near != 0 ? Tone.K : Tone.E6);
                }
                p.Put(sun ? r : l, y, near != 0 ? Tone.E3 : Tone.E4);
                p.Put(m, y, near != 0 ? Tone.E4 : Tone.E5);
            }
        }
        Peak(8, 14, 20, 11, 0, 0);
        Peak(38, 20, 17, 13, 0, 1);
        Peak(70, 17, 15, 15, 0, 2);
        Peak(w - 12, 13, 24, 12, 0, 3);
        Peak(23, 17, 15, 8, 1, 4);
        Peak(55, 15, 17, 10, 1, 5);
        Peak(w - 53, 11, 12, 7, 1, 7);
        Peak(w - 6, 13, 18, 16, 1, 6);
        var vx = w * 0.56;
        var A = 3.4 * K;
        double D(int z) => 44 * K / (z + A) + n / 13.0;
        double X(int x, int z) => (x - vx) / (z + A) * 1.7 + 0.5;
        p.Box(0, hz, w, 1, Tone.E0);
        for (var y = hz + 1; y < h; y++)
        {
            var z = y - hz;
            var gap = Square(z + A) / 44 / K;
            var row = gap > 2.2 && LineAt(D, z, z + 1);
            var f = (double)z / (h - hz);
            for (var x = 0; x < w; x++)
            {
                var c = Floor(X(x, z));
                var col = z > 2 && (z > 5 || Mod(c, 2) != 0 || Math.Abs(x - vx) < 26) && (c != Floor(X(x - 1, z)) || c != Floor(X(x, z + 1)));
                var sun = Math.Abs(x - cx) < R * (0.85 - f * 0.25) + 3 * Math.Sin(z * 1.9 + n / 5.0);
                if (row || col) p.Put(x, y, sun ? (f < 0.4 ? Tone.E1 : Tone.E2) : f < 0.16 ? Tone.E5 : f < 0.42 ? Tone.E4 : Tone.E3);
                else
                {
                    var g = sun ? 0.95 - f * 0.75 : 0.42 - f * 0.6;
                    p.Put(x, y, g > Grain(x, y) * 0.9 ? (sun ? Tone.E4 : Tone.E5) : LineAt(D, z - 1, z) || LineAt(D, z + 1, z + 2) ? Tone.E6 : Tone.K);
                }
            }
        }
        foreach (var (i, o, v) in (ReadOnlySpan<(int, int, double)>)[(-4, 0, 1), (5, 26, 1.3), (-9, 44, 1.1), (1, 63, 0.9), (9, 80, 1.2)])
        {
            var q = Mod(n * v + o, 96) / 30;
            if (q > 1) continue;
            for (var k = 0; k < 6; k++)
            {
                var z = Math.Pow(Clamp(q - k * 0.025), 2) * (h - hz + 3);
                var x = vx + (i - 0.5) * (z + A) / 1.7;
                if (z > 1) p.Box(x, hz + z, 1, 1 + z / 8, k < 2 ? Tone.E9 : Tone.E8);
            }
        }
    }

    // Vaporwave: a marble terrace by a warm sea. Dolphins pass, and the columns have been here for ages.
    internal static void Marbleterrace(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var sea = Round(h * 0.6);
        var deck = Round(h * 0.74);
        var sx = w - 38;
        var sy = sea - 7 * K;
        var T = Still<Tone>(p, "marbleterrace", w, h, (x, y) =>
        {
            var q = 1.02 - Dist((x - sx) / 78.0, (y - sy) / (52 * K));
            return y < sea ? Ramp(Clamp(Math.Max(q, 0.5 - (double)y / sea * 0.62)), y < sea * 0.5 && q < 0.3 ? [Tone.None, Tone.None, Tone.E7, Tone.E7] : [Tone.None, Tone.None, Tone.F1, Tone.F1, Tone.E1, Tone.E8], x, y, 1.1) : Tone.None;
        });
        Pixels(p, w, sea, (x, y) => T[y * w + x]);
        {
            var R = 15 * K;
            Form(p, sx, sy, R, 0, (u, v, x, y) => Dist(u, v) > R || y >= sea ? Tone.None : v > -R * 0.1 && Mod(v - n / 11.0, 5 * K) < 1.1 + v / R ? Tone.E1 : Ramp(0.98 - (v + R) / R * 0.52, [Tone.E3, Tone.E2, Tone.E2, Tone.E8, Tone.E8, Tone.E0, Tone.E0], x, y, 1));
        }
        void C(int o, double y, double k, double v, Tone[] t)
        {
            var x = Mod(o + n * v, w + 60) - 30;
            Puffs(p, Map<(int, int, int), (double, double, double)>([(-15, 3, 5), (15, 3, 5), (2, -4, 8), (-7, -1, 7), (9, 0, 7), (-1, 3, 7)], (q2, i) =>
            {
                var (a, b, r) = q2;
                return (x + a * k, y * h + b * k + 0.4 * Math.Sin(n / 20.0 + i), r * k);
            }), t, -0.5, -0.75);
        }
        C(20, 0.05, 0.8, 0.03, [Tone.E2, Tone.E1, Tone.E1, Tone.E0]);
        C(120, 0.16, 0.9, 0.045, [Tone.E7, Tone.E2, Tone.E2, Tone.E1, Tone.E0, Tone.E0]);
        C(70, 0.5, 0.6, 0.06, [Tone.E2, Tone.E1, Tone.E0]);
        // The sea, with the light of the sun on it.
        for (var y = sea; y < deck; y++)
        {
            for (var x = 0; x < w; x++)
            {
                var z = y - sea;
                var q = Noise((x + n * 0.2 * (y % 2 != 0 ? 1 : -1)) / 6, y * 1.7 + n / 34.0);
                var m = Math.Abs(x - sx) < 8 + z * 1.2;
                p.Put(x, y, m && q > 0.42 ? (q > 0.6 ? Tone.E0 : Tone.E8) : q > 0.76 ? Tone.E0 : q > 0.46 ? Tone.E5 : z < 2 ? Tone.E5 : Tone.E6);
            }
        }
        // A dolphin jumps, and later one more, further off.
        void Jump(int at, int x0, double far)
        {
            var q = Mod(n + at, 132) / 30;
            if (q > 1.25) return;
            var x = x0 + q * 38;
            var y = deck - 1 - Math.Sin(Math.PI * Clamp(q)) * 17 * K;
            if (q < 1)
            {
                var a = -0.75 + q * 1.5;
                var c = Math.Cos(a);
                var s = Math.Sin(a);
                Form(p, x, y, 12, 0, (u, v, _, Y) =>
                {
                    if (Y >= deck - 1) return Tone.None;
                    var U = Round((u * c + v * s) / far + 10.5);
                    var V = Round((v * c - u * s) / far + 5);
                    var t = Get(DOLPHIN, V) != "" ? Get(DOLPHIN[V], U) : '\0';
                    return Or(t switch { 'a' => Tone.E9, 'b' => Tone.E4, 'c' => Tone.E0, 'k' => Tone.K, _ => Tone.None }, Tone.None);
                });
            }
            foreach (var (t, X) in (ReadOnlySpan<(int, int)>)[(0, x0 + 1), (1, x0 + 38)])
            {
                var g = (q - t) * 30;
                if (g > -1 && g < 8)
                    for (var i = 0; i < 9; i++) p.Put(X + (i - 4) * (0.5 + g * 0.22), deck - 2 - Math.Max(0, (g + 1) * (1.6 - Math.Abs(i - 4) * 0.2) - g * g * 0.2), i % 2 != 0 ? Tone.E0 : Tone.E5);
            }
        }
        Jump(0, w - 57, 1);
        Jump(70, 22, 0.8);
        // The terrace: polished tiles that mirror the light.
        var vx = w * 0.6;
        for (var y = deck; y < h; y++)
        {
            var z = y - deck;
            var d = 30 * K / (z + 6 * K);
            var far = z < 1;
            var f = (double)z / (h - deck);
            for (var x = 0; x < w; x++)
            {
                var i = Floor((x - vx) / (z + 6 * K) * 1 + 40) + Floor(d + 20);
                var on = Mod(i, 2);
                var sh = Math.Abs(x - sx + z * 0.4 + 4 * Math.Sin(n / 26.0 + y / 6.0)) < 9 + z * 0.5;
                p.Put(x, y, far ? Tone.E7 : on != 0 ? (sh ? Tone.E0 : Ramp(0.95 - f * 0.55, [Tone.E7, Tone.E7, Tone.E1, Tone.E1], x, y, 1)) : sh ? Tone.E7 : Ramp(0.15 + f * 0.8, [Tone.E2, Tone.E3, Tone.E3, Tone.E4], x, y, 0.9));
            }
        }
        p.Box(0, deck, w, 1, Tone.E0);
        p.Box(0, deck - 1, w, 1, Tone.E3);
        // Marble: grooves, light from the left.
        Tone[] M = [Tone.E9, Tone.E4, Tone.E3, Tone.E7, Tone.E1, Tone.E0, Tone.E0];
        void Slab(int x, int y, int wd, int t, double k)
        {
            for (var v = 0; v < t; v++)
                for (var u = 0; u < wd; u++) p.Put(x - wd / 2.0 + u, y + v, Ramp(0.95 - (double)u / wd * 0.72 - (double)v / t * k, M, u, v, 0.25));
        }
        void Column(int x, int foot, int wd, int tall, bool broken)
        {
            var top = foot - tall;
            for (var u = 0; u < wd; u++)
            {
                var q = (double)u / (wd - 1);
                var g = Mod(u, 3);
                var y0 = broken ? top + 3 * Noise(u / 2.2, x) * 2.2 + u * 0.35 : top;
                for (var y = Round(y0); y < foot; y++)
                    p.Put(x - wd / 2.0 + u, y, broken && y < y0 + 1 ? Tone.E0 : Ramp(0.92 - q * 0.8 - (g == 2 ? 0.26 : g == 1 ? 0.04 : -0.05) - (y > foot - 5 ? 0.08 : 0), M, u, y, 0.45));
            }
            Slab(x, foot, wd + 3, 2, 0);
            p.Box(x - wd / 2.0 - 1.5, foot + 2, wd + 3, 1, Tone.E4);
            Slab(x, foot + 3, wd + 6, 3, 0.3);
        }
        void Shadow(int x, int y, int wd, int l)
        {
            for (var k = 0; k < l; k++)
            {
                for (var u = 0; u < wd; u++)
                {
                    if ((u + k) % 2 != 0 || k < l * 0.6) p.Put(x + k * 1.5 + u, y + k * 0.42, Tone.D4);
                }
            }
        }
        var b1 = h - Round(8 * K);
        var b2 = h - Round(6 * K);
        Shadow(w - 60, b1 + 4, 12, 16);
        Shadow(20, b1 + 4, 10, 18);
        Column(w - 61, b1, 11, Round(21 * K), true);
        Column(22, b1, 10, Round(13 * K), true);
        Column(w - 15, b2, 15, h, false);
        // A polished ball that holds the whole sky.
        var bx = 51;
        var by = h - Round(9 * K);
        var br = 7 * (h < 60 ? 0.8 : 1);
        for (var k = 0; k < 13; k++)
        {
            for (var v = 0; v < 4; v++)
            {
                if (k < 9 || (k + v) % 2 != 0) p.Put(bx + 1 + k * 1.2 + v, by + br - 2 + v * 0.8 + k * 0.15, Tone.D4);
            }
        }
        Form(p, bx, by, br, 0, (u, v, x, y) =>
        {
            var d = Dist(u, v) / br;
            if (d > 1) return Tone.None;
            if (Dist(u + br * 0.38, v + br * 0.45) < br * 0.2) return Tone.E0;
            var q = v / br + 0.22 * Square(u / br);
            if (Math.Abs(q - 0.12) < 0.09) return Tone.E0;
            return q > 0 ? (d > 0.86 ? Tone.E9 : Mod(Floor(u * 0.55 / (0.35 + q)) + Floor(q * 5), 2) != 0 ? Tone.E4 : Tone.E3) : Ramp(Clamp(0.95 + q * 0.75 - u / br * 0.3 - (d > 0.8 ? 0.2 : 0)), [Tone.E4, Tone.E6, Tone.E5, Tone.E2, Tone.E1], x, y, 0.8);
        });
        // Palm leaves reach in from the corner.
        var wind = Math.Sin(n / 13.0);
        ReadOnlySpan<(double, int, int)> list = [(2.95, 34, 0), (1.75, 18, 1), (2.62, 33, 0), (2.2, 25, 1)];
        for (var i = 0; i < list.Length; i++)
        {
            var (a, l, far) = list[i];
            var g = a + wind * 0.04 + 0.03 * Math.Sin(n / 9.0 + i);
            (int, int) S = (w + 6, -4);
            for (var k = 4; k < l; k++)
            {
                var q = (double)k / l;
                var x = S.Item1 + Math.Cos(g) * k;
                var y = S.Item2 + Math.Sin(g) * k * 0.8 + q * q * 10;
                var L = 9 * Math.Pow(Math.Sin(Math.PI * (0.2 + q * 0.76)), 0.7);
                if (k % 3 == 0)
                {
                    var dn = 1.9 + q * 0.5 + wind * 0.05;
                    for (var m = 0; m < L; m++)
                    {
                        p.Put(x + Math.Cos(dn) * m, y + Math.Sin(dn) * m, m < L * 0.6 && far == 0 ? Tone.E6 : Tone.D6);
                        p.Put(x + 1 + Math.Cos(dn) * m, y + Math.Sin(dn) * m, far != 0 ? Tone.D6 : Tone.E5);
                        if (m < L * 0.5) p.Put(x - m * 0.9, y - m * 0.45, far != 0 ? Tone.D6 : Tone.E6);
                    }
                }
                p.Put(x, y, Tone.E9);
            }
        }
        for (var i = 0; i < 9; i++)
        {
            var q = Mod(n * 0.4 + i * 17, 96);
            var x = Bits(i, 61) * w;
            var y = h - q * 0.8;
            p.Put(x + 3 * Math.Sin(q / 9 + i), y, i % 2 != 0 ? Tone.E0 : Tone.E2);
        }
    }

    // Retrowave: along the coast after sunset. Palms fly by, the tail lights glow on the wet road.
    internal static void Nightdrive(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var hz = Round(h * 0.6);
        var vx = w * 0.6;
        var bend = 5 * Math.Sin(n / 61.0);
        var T = Still<Tone>(p, "nightdrive", w, h, (x, y) =>
        {
            if (y >= hz) return Tone.None;
            var q = (double)y / hz;
            var g = Math.Max(0, 1 - Math.Abs(x - vx - 14) / 105);
            return Ramp(Clamp(q * q * q * (0.5 + g * 0.62) + q * 0.12), [Tone.None, Tone.E6, Tone.E5, Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0], x, y, 1.1);
        });
        Pixels(p, w, hz, (x, y) => T[y * w + x]);
        Twinkle(p, n, w, hz * 0.62, 34, [Tone.E0, Tone.E1, Tone.E4, Tone.E5], 47);
        {
            var mx = w - 17;
            var my = 11 * K;
            Halo(p, mx, my, 12, [Tone.E6, Tone.E5]);
            Form(p, mx, my, 6, 0.5, (u, v, _, _) => Dist(u, v) < 5.2 && Dist(u - 2.4, v + 1) > 4.4 ? Tone.E0 : Tone.None);
        }
        ReadOnlySpan<(int, double, int, double)> list2 = [(10, 0.66, 30, 0.05), (84, 0.76, 38, 0.035), (120, 0.55, 22, 0.06), (50, 0.86, 26, 0.03)];
        for (var i = 0; i < list2.Length; i++)
        {
            var (o, y, l, v) = list2[i];
            var x = Mod(o + n * v, w + 50) - 40;
            p.Box(x, y * hz, l, 1, i % 2 != 0 ? Tone.E2 : Tone.E3);
            p.Box(x + 6, y * hz - 1, l * 0.5, 1, Tone.E4);
            p.Box(x - 6, y * hz + 1, l * 0.7, 1, i % 2 != 0 ? Tone.E1 : Tone.E2);
        }
        // The bay: hills on one side, a town with lights, the sea on the other.
        for (var x = 0; x < w; x++)
        {
            var t = Clamp((x - vx - 6) / 60);
            var H = (3 + 12 * t + 3 * Math.Sin(x / 7.0) * t + 2 * Noise(x / 3.0, 5)) * K;
            if (x > vx - 8)
            {
                p.Box(x, hz - H, 1, H, Tone.E5);
                p.Put(x, hz - H, Tone.E4);
                var H2 = H * 0.55 + 2 * Noise(x / 5.0, 9);
                p.Box(x, hz - H2, 1, H2, Tone.K);
            }
        }
        for (var i = 0; i < 26; i++)
        {
            var x = vx + 2 + Bits(i, 71) * (w - vx);
            var b = Mod(Floor(n / 14.0 + i * 3.7), 7);
            if (b != 0) p.Put(x, hz - 1 - Bits(i, 72) * 5 * K, i % 3 != 0 ? Tone.E1 : Tone.E0);
        }
        for (var i = 0; i < 12; i++)
        {
            var x = vx - 32 + i * 3;
            var t = (2 + Bits(i, 73) * 7 * (1 - Math.Abs(i - 5) / 8.0)) * K;
            p.Box(x, hz - t, 3, t, Tone.E5);
            if (Mod(Floor(n / 20.0 + i * 2.3), 5) != 0) p.Put(x + 1, hz - t + 1 + (i % 2), Tone.E0);
        }
        // Ground, road and sea.
        double W(double z) => 2 + z * 2.05;
        double Mid(double z) => vx + bend * Square(1 - z / (h - hz)) * 2 + (w * 0.53 - vx) * z / (h - hz);
        double D(double z) => 40 * K / (z + 1.2 * K) + n * 0.27;
        for (var y = hz; y < h; y++)
        {
            var z = y - hz + 0.5;
            var f = z / (h - hz);
            var m = Mid(z);
            var r = W(z);
            var d = D(z);
            var dash = Mod(d, 2) < 0.9;
            for (var x = 0; x < w; x++)
            {
                var u = (x - m) / r;
                var a = Math.Abs(u);
                Tone t = Tone.None;
                if (a < 1)
                    t = a > 0.93 - 0.5 / r ? Tone.E1 : a < Math.Max(0.035, 0.6 / r) && dash ? Tone.E0 : 0.72 - f * 0.9 - a * 0.25 > Grain(x, y) ? (f < 0.2 ? Tone.E3 : Tone.E4) : Noise(x / 5.0, y * 1.3 + n / 3.0) > 0.74 ? Tone.E5 : Tone.K;
                else if (u < 0 && a > 1.25 + f * 0.4)
                {
                    var q = Noise((x + n * 0.2 * (y % 2 != 0 ? 1 : -1)) / 7, y * 1.3 + n / 30.0);
                    t = q > 0.7 - (1 - f) * 0.2 ? (f < 0.3 ? Tone.E2 : Tone.E3) : q > 0.42 ? Tone.E4 : Tone.E5;
                }
                else t = a < 1.12 ? Tone.E5 : Bits(x, y) > 0.9 - f * 0.05 ? Tone.E4 : z > 7 * K && Mod(d, 1.4) < 0.7 ? Tone.E6 : Tone.K;
                p.Put(x, y, t);
            }
        }
        void Palm(double x, double y, double s, int i)
        {
            var H = 40 * s;
            var lean = (i % 2 != 0 ? -1 : 1) * 5 * s;
            var X = x + lean;
            var Y = y - H;
            for (var k = 0; k <= H; k++)
            {
                var q = k / H;
                var wd = Math.Max(1, (2.6 - q * 1.2) * s * 1.3);
                p.Box(x + lean * q * q - wd / 2, y - k, wd, 1, s > 0.5 && k % 4 == 0 ? Tone.E5 : Tone.K);
                if (s > 0.35) p.Put(x + lean * q * q + (x < vx ? wd / 2 - 0.5 : -wd / 2), y - k, Tone.E3);
            }
            var L = 19 * s;
            for (var f = 0; f < 7; f++)
            {
                var a = -0.55 + f / 6.0 * (Math.PI + 1.1) + 0.05 * Math.Sin(n / 7.0 + f);
                var c = Math.Cos(a);
                var g = -Math.Sin(a);
                for (var k = 0; k < L; k++)
                {
                    var q = k / L;
                    var fx = X + c * k;
                    var fy = Y + g * k * 0.8 + q * q * L * 0.55;
                    p.Put(fx, fy, Tone.K);
                    if (s > 0.25)
                    {
                        var d = Math.Sin(Math.PI * Clamp(0.1 + q * 0.9)) * 5 * s;
                        p.Box(fx, fy, 1, 1 + d * (k % 3 != 0 ? (k % 3 > 1 ? 0.45 : 1) : 0.12), Tone.K);
                        if (s > 0.5 && f > 1 && f < 6) p.Put(fx, fy - 0.6, k % 3 != 0 ? Tone.E4 : Tone.E3);
                    }
                }
            }
            if (s > 0.6)
            {
                p.Disc(X, Y + 2, 1.8, Tone.E4);
                p.Disc(X + 2, Y + 3, 1.4, Tone.K);
            }
        }
        var list = new List<(double, int)>();
        for (var i = 0; i < 7; i++) list.Add((Mod(i / 7.0 - n / 150.0, 1), i));
        foreach (var (q, i) in Sorted<(double, int)>(list, (a, b) => b.Item1 - a.Item1))
        {
            var z = (h - hz) * 0.09 / (q + 0.045) - 1;
            if (z < 0.8 || z > 70) continue;
            var s = Math.Min(1.5, z / 19) * K;
            var side = i % 2 != 0 ? 1 : -1;
            var x = Mid(Math.Min(z, h - hz)) + side * W(z) * 1.18;
            if (x > -24 && x < w + 24) Palm(x, hz + z, s, i);
        }
        // The car, its lights and their mirror image.
        var cw = CAR[0].Length;
        var by = h - Round(4 * K);
        var bob = Mod(n, 6) < 3 ? 0 : (n >> 3) % 3 == 0 ? 1 : 0;
        var cx = Round(Mid(h - hz - 6) - cw / 2.0 + 2.4 * Math.Sin(n / 23.0));
        var cy = by - CAR.Length + bob;
        var brake = Mod(n, 140) > 116;
        foreach (var (u, v) in (ReadOnlySpan<(int, int)>)[(7, 9), (cw - 8, 9)]) Halo(p, cx + u, cy + v, brake ? 17 : 13, [Tone.F8, Tone.D8], 0.8);
        for (var y = by - 2; y < h + 1; y++)
        {
            for (var x = cx; x < cx + cw; x++)
            {
                var u = Math.Min(x - cx, cx + cw - 1 - x);
                if (u > 1 && u < 12 && Grain(x, y) < 0.95 - (y - by) * 0.14 && Mod(y + (n >> 1), 3) != 0) p.Put(x + Math.Sin(y + n / 3.0), y, y % 2 != 0 ? Tone.E8 : Tone.D8);
            }
        }
        Paint(p, CAR, cx, cy, c2 => c2 switch { 'o' => Tone.E2, 'b' => Tone.E4, 'd' or 'c' => Tone.E5, 'g' => Tone.E6, 'G' => Tone.E3, 'r' => Tone.D8, 'R' => brake ? Tone.L8 : Tone.E8, 'k' => Tone.K, 'w' => Tone.E0, _ => Tone.None });
        for (var i = 0; i < 7; i++)
        {
            var q = Mod(n * 1.4 + i * 23, 60) / 60;
            var a = i * 0.9 + 3.3;
            var d = 8 + q * q * 90;
            var x = vx + Math.Cos(a) * d;
            var y = hz + Math.Abs(Math.Sin(a)) * d * 0.45;
            if (q > 0.3) p.Box(x, y, 1 + q * 4, 1, q > 0.6 ? Tone.E3 : Tone.E4);
        }
    }

    // Glitch: a heap of old screens in the dark. Each has its own fault, and one of them looks back.
    internal static void Screenheap(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var low = h < 60;
        // The face is happy for five seconds, a short glitch, sad for five seconds, a glitch again.
        var turn = Mod(n + 6, 92);
        var half = Mod(turn, 46);
        var mix = half < 40 ? 0 : (half - 39) / 7;
        var sad = turn >= 46 ? 1 : 0;
        Pixels(p, w, h, (x, y) =>
        {
            var q = ((double)x / w - 0.3) * 0.62 + ((double)y / h - 0.55) * 0.5 + 0.1 * Noise(x / 15.0, y / 9.0 + n / 40.0);
            return y % 3 == 2 ? Tone.F7 : q > 0 ? Ramp(Clamp(q), [Tone.None, Tone.E6, Tone.E6, Tone.E5], x, y, 1) : Tone.None;
        });
        foreach (var (x, y, b, i) in (ReadOnlySpan<(int, double, int, int)>)[(96, 0.3, 7, 0), (112, 0.12, 9, 1), (w - 4, 0.36, -8, 2), (66, 0.1, 8, 3)])
        {
            for (var k = 0; k <= y * h; k++)
            {
                var q = k / (y * h);
                var X = x + b * Math.Sin(q * 3) + 0.8 * q * Math.Sin(n / 17.0 + i);
                p.Box(X, k, 2, 1, Tone.K);
                p.Put(X, k, i % 2 != 0 ? Tone.E5 : Tone.E4);
            }
        }
        // What is on. u and v go from -1 to 1, X and Y are pixels.
        Func<string, Func<double, double, double, int, int, int, Tone>> show = c => c switch
        {
            "face" => (_, _, X, Y, sw, sh) =>
            {
                var r = Y >> 1;
                var c = n >> 1;
                var now = mix != 0 && Bits(r + 3, 41) < mix ? 1 - sad : sad;
                var j = mix != 0 ? Round((Bits(r, c) - 0.5) * 7 * Math.Sin(mix * Math.PI)) : 0;
                var F = FACES[now];
                var x = X - ((sw - 17) >> 1) + j;
                var y = Y - ((sh - F.Length + 1) >> 1) - (mix == 0 && Mod(n, 23) < 3 ? 1 : 0);
                char At(double a)
                {
                    var l = Get(F, y);
                    return l != "" && Get(l, (int)a) != '\0' && Get(l, (int)a) != '.' ? l[(int)a] : '\0';
                }
                var g = mix != 0 ? 2 : 1;
                var t = At(x);
                if (t != '\0') return t == '#' ? Tone.E0 : Tone.E2;
                bool Ink(double a) => At(a) == '#';
                return Ink(x + g) && (mix != 0 || !(Ink(x - 1) || Ink(x - 2))) ? Tone.E1 : Ink(x - g) && (mix != 0 || !(Ink(x + 1) || Ink(x + 2))) ? Tone.E2 : Y % 2 != 0 ? Tone.D9 : Tone.E9;
            }
            ,
            "bars" => (u, v, _, Y, _, _) =>
            {
                var k = Mod(Floor((u + 1) * 3.5) + (Bits(Y >> 1, n >> 2) > 0.86 ? 2 : 0), 7);
                return v > 0.55 ? ((ReadOnlySpan<Tone>)[Tone.E9, Tone.K, Tone.E2, Tone.K, Tone.E1, Tone.K, Tone.E3])[(int)k] : ((ReadOnlySpan<Tone>)[Tone.E0, Tone.E8, Tone.E1, Tone.L1, Tone.E2, Tone.D2, Tone.E9])[(int)k];
            }
            ,
            "snow" => (_, v, X, Y, _, _) =>
            {
                var b = Bits(X + (n >> 1) * 7, Y + (n >> 1) * 3);
                var band = Math.Abs(Mod(v * 0.5 + n / 40.0, 1) - 0.5) < 0.09;
                return b > (band ? 0.35 : 0.68) ? Tone.E0 : b > 0.42 ? Tone.E3 : b > 0.2 ? Tone.E4 : Tone.E6;
            }
            ,
            "wave" => (u, v, X, Y, _, _) =>
            {
                double F(double o) => 0.5 * Math.Sin(u * 5 + n / 4.0 + o) * Math.Cos(u * 1.6) + 0.12 * Math.Sin(u * 17 + n / 2.0);
                return Math.Abs(v - F(0)) < 0.13 ? Tone.L1 : Math.Abs(v - F(0.7)) < 0.11 ? Tone.E2 : X % 5 == 0 || Y % 5 == 0 ? Tone.D3 == Tone.None ? Tone.None : Tone.E5 : Tone.E6;
            }
            ,
            "warn" => (u, v, _, Y, _, _) =>
            {
                var on = Mod(n, 24) < 17;
                var U = Math.Abs(u);
                if (v > -0.72 && v < 0.62 && U < (v + 0.76) * 0.52) return U < 0.1 && ((v > -0.34 && v < 0.2) || (v > 0.34 && v < 0.5)) ? Tone.K : on ? Tone.E8 : Tone.D8;
                return Y % 2 != 0 ? Tone.D2 : Tone.E2;
            }
            ,
            "sort" => (_, v, X, Y, _, _) =>
            {
                var l = Bits((int)X >> 1, 5) * 1.5 - 0.8 + 0.35 * Math.Sin(n / 9.0 + X * 0.7);
                var d = v - l;
                return d < 0 ? Tone.E6 : d < 0.12 ? Tone.E0 : Ramp(Clamp(0.95 - d * 0.75), [Tone.K, Tone.D9, Tone.E9, Tone.E2, Tone.L2, Tone.E8], X, Y, 1);
            }
            ,
            "hole" => (u, v, _, _, _, _) =>
            {
                var d = Math.Log(Dist(u, v * 0.8) + 0.05) * 2.6 - n / 9.0;
                var k = Mod(d, 3);
                return Dist(u, v) < 0.12 ? Tone.E0 : k < 1 ? Tone.E1 : k < 1.5 ? Tone.E6 : k < 2.4 ? Tone.E2 : Tone.K;
            }
            ,
            _ => (_, _, _, _, _, _) => Tone.None
        };
        // One set: x and y the middle of its foot. The case has light on top and a side in the shade.
        (int, double, int, Tone) Set(int x, double y, int wd, int t, string kind, int i, int tone)
        {
            y = Round(y);
            var L = Round(x - wd / 2.0);
            var T0 = y - t;
            var G = kind switch { "face" => Tone.D9, "bars" or "snow" => Tone.E4, "wave" or "hole" => Tone.D1, "warn" or "sort" => Tone.D2, _ => Tone.None };
            (Tone, Tone, Tone, Tone) C = tone != 0 ? (Tone.E4, Tone.E5, Tone.E6, Tone.E3) : (Tone.E5, Tone.E6, Tone.K, Tone.E4);
            var dial = wd > 21 ? 5 : 0;
            var sl = L + 2;
            var st = T0 + 2;
            var sw = wd - 4 - dial;
            var sh = t - 5;
            if (i % 2 == 0)
            {
                foreach (var (a, b) in (ReadOnlySpan<(int, int)>)[(-6, -7), (5, -8)])
                {
                    p.Line(L + wd * 0.45, T0, L + wd * 0.45 + a, T0 + b, Tone.E3);
                    p.Put(L + wd * 0.45 + a, T0 + b, Tone.E0);
                }
            }
            p.Box(L + wd, T0 + 1, 3, t - 1, C.Item3);
            for (var k = 2; k < t - 2; k += 2) p.Put(L + wd + 1, T0 + k + 1, Tone.K);
            p.Box(L, T0, wd, t, C.Item1);
            p.Box(L, T0, wd, 1, C.Item4);
            p.Box(L, T0, 1, t, C.Item4);
            p.Box(L, y - 1, wd, 1, C.Item2);
            p.Box(L + 1, y, 3, 1, Tone.K);
            p.Box(L + wd - 4, y, 3, 1, Tone.K);
            p.Box(sl - 1, st - 1, sw + 2, sh + 2, Tone.K);
            var roll = kind != "face" && Mod(n + i * 37, 130) < 10 ? Mod(n + i * 37, 130) / 10 * sh : 0;
            for (var v = 0; v < sh; v++)
            {
                var tear = Bits(v + i * 9, n >> 2) > 0.93 ? 2 : 0;
                for (var u = 0; u < sw; u++)
                {
                    if ((u == 0 || u == sw - 1) && (v == 0 || v == sh - 1)) continue;
                    var V = Mod(v + roll, sh);
                    var U = Mod(u + tear, sw);
                    var c = show(kind)((U + 0.5) / sw * 2 - 1, (V + 0.5) / sh * 2 - 1, U, Floor(V), sw, sh);
                    if (u + v < 3 || (u + v == 5 && v < 4)) c = Tone.E0;
                    p.Put(sl + u, st + v, c);
                }
            }
            if (dial != 0)
            {
                p.Box(L + wd - 5, T0 + 3, 3, 3, C.Item3);
                p.Put(L + wd - 4, T0 + 3 + Mod(n >> 3, 3), Tone.E0);
                for (var k = 8; k < t - 3; k += 2) p.Box(L + wd - 5, T0 + k, 3, 1, C.Item3);
            }
            p.Put(L + wd - 2, y - 2, Mod(n + i * 9, 26) < 18 ? (i % 3 != 0 ? Tone.E1 : Tone.E2) : Tone.K);
            return (sl, y, sw, G);
        }
        void Shine((int, double, int, Tone) q2)
        {
            var (x, y, sw, t) = q2;
            for (var v = 0; v < 5; v++)
            {
                for (var u = -v; u < sw + v; u++)
                {
                    if (Grain(x + u, y + v) > 0.35 + v * 0.13) p.Put(x + u, y + 1 + v, t);
                }
            }
        }
        double Y(int v) => h - v * K;
        int S(int v) => Math.Max(9, Round(v * (h < 60 ? 0.78 : 1)));
        // The heap: small ones up both sides, the one with the face low in the middle.
        // In the short bubble the face stands on the right, where no writing is.
        var fx = low ? w - 24 : 58;
        Halo(p, fx, Y(12), 44, [Tone.E6, Tone.E5], 0.62);
        if (!low) Halo(p, w - 12, Y(34), 32, [Tone.E6, Tone.E5], 1.2);
        if (low)
        {
            Set(w - 6, Y(52), 18, S(13), "snow", 1, 0);
            Set(w - 26, Y(46), 16, S(13), "hole", 6, 0);
            Set(w - 44, Y(34), 15, S(14), "bars", 5, 0);
            Set(w - 49, Y(13), 18, S(15), "snow", 11, 0);
            Set(64, Y(12), 18, S(15), "hole", 3, 0);
        }
        else
        {
            Set(w - 8, Y(56), 18, S(13), "snow", 1, 0);
            Set(w - 27, Y(45), 16, S(12), "wave", 6, 0);
            Set(w - 6, Y(38), 21, S(15), "hole", 3, 0);
            Set(w - 32, Y(27), 20, S(15), "bars", 5, 0);
            Set(w - 9, Y(18), 22, S(17), "warn", 7, 0);
        }
        Set(3, Y(56), 15, S(13), "wave", 9, 0);
        Set(1, Y(38), 17, S(14), "sort", 3, 0);
        Set(4, Y(18), 20, S(14), "snow", 5, 0);
        Set(26, Y(11), 17, S(13), "hole", 9, 0);
        if (!low) Set(w - 49, Y(13), 18, S(13), "snow", 11, 0);
        if (low)
        {
            Set(54, Y(-1), 21, S(17), "sort", 8, 1);
            Set(75, Y(-2), 18, S(16), "bars", 9, 1);
        }
        Set(fx, Y(low ? -2 : 0), 34, low ? 24 : 26, "face", 13, 1);
        Shine((fx - 13, Y(0), 27, Tone.D9));
        Set(11, Y(-1), 23, S(16), "bars", 2, 1);
        Set(33, Y(-4), 15, S(13), "warn", 5, 1);
        Set(w - (low ? 45 : 54), Y(-3), low ? 14 : 16, S(14), "wave", 7, 1);
        if (!low)
        {
            Set(w - 34, Y(-1), 21, S(17), "sort", 8, 1);
            Set(w - 10, Y(-2), 24, S(16), "bars", 9, 1);
        }
        // Pieces of picture that lost their place. They leave in colours, but not over the face.
        for (var i = 0; i < 9; i++)
        {
            var o = n + i * 29;
            var c2 = Floor(o / 44.0);
            var q = Mod(o, 44);
            if (q > 7 + Bits(i, c2) * 9) continue;
            var y = Bits(i + 9, c2) * h;
            var x = Bits(i + 19, c2) * w - 12;
            var l = 6 + Bits(i + 29, c2) * 26;
            var t = i % 3 != 0 ? 1 : 2;
            var so = Softly(p, x + l / 2, y, 4);
            if (y > h - 30 && x + l + 24 > fx - 18 && x - 5 < fx + 20) continue;
            for (var k = 0; k < t; k++) p.Line(x, y + k, x + l, y + k, Tone.E0 | so);
            p.Line(x - 5, y + t, x + l * 0.4, y + t, Tone.E1 | so);
            p.Line(x + l * 0.5, y - 1, x + l + 6, y - 1, Tone.E2 | so);
            if (i % 2 != 0)
                for (var k = 0; k < 4; k++) p.Box(x + l + 4 + k * 5, y + t + 1, 3, 2, (k % 2 != 0 ? Tone.E1 : Tone.E2) | so);
        }
    }

    // Y2K: discs, chrome stars, a flip phone, a pocket pet and see-through butterflies float in a glossy blue nowhere.
    internal static void Chromepop(PopCanvas p, int n, int w, int h)
    {
        var K = h / 73.0;
        var cx = w * 0.66;
        var cy = h * 0.52;
        // Deep at the edges and bright behind the phone, with rings that spread and a field of dots.
        Pixels(p, w, h, (x, y) =>
        {
            var d = Dist(x - cx, (y - cy) * 1.05);
            var r = Mod(d - n / 6.0, 30);
            var q = 1.06 - d / 92;
            var X = Floor(x / 7.0);
            var Y = Floor((y + (X % 2) * 3) / 7.0);
            var dot = ((double)(Y * 7) / h - 0.5) * 1.5 - (double)(X * 7) / w * 0.6 + 0.38 + 0.12 * Math.Sin(n / 9.0 + X * 0.8);
            if (dot > 0.12 && y > h * 0.58 && Dist(x % 7 - 3, (y + (X % 2) * 3) % 7 - 3) < Math.Min(2.3, dot * 3.4)) return Tone.L8;
            if (d > 24 && r < 3) return r < 1.2 ? Tone.E1 : Grain(x, y) > 0.4 ? Tone.E1 : Tone.None;
            var v = (double)y / h * 0.55 + d / 210 - 0.22;
            return q > 0.42 ? Ramp(Clamp((q - 0.42) * 1.7), [Tone.None, Tone.F1, Tone.F1, Tone.E1], x, y, 1) : v > 0 ? Ramp(Clamp(v * 1.35), [Tone.None, Tone.F2, Tone.F8, Tone.F8, Tone.E8], x, y, 1) : Tone.None;
        });
        // A disc: a rainbow that turns with it, a hole, light in the shape of two wedges.
        void Disc(int x, double y, double r, double a, double sq, int i)
        {
            var so = r > 9 ? Tone.None : Softly(p, x, y, r);
            Form(p, x + 1.5, y + 2.5, r, a, (u, v, _, _) => Dist(u, v / sq) > r ? Tone.None : Tone.F3, so);
            Form(p, x, y, r, a, (u, v, X, Y) =>
            {
                v /= sq;
                var d = Dist(u, v) / r;
                if (d > 1) return Tone.None;
                if (d < 0.13) return Tone.None;
                if (d < 0.2) return Tone.E3;
                if (d < 0.33) return d < 0.27 ? Tone.E1 : Tone.E2;
                if (d > 1 - 1.1 / r) return u + v < 0 ? Tone.E0 : Tone.E3;
                var g = Math.Atan2(v, u) + n / 24.0 + i;
                var k = Mod(g, Math.PI);
                var l = Math.Abs(k - Math.PI / 2);
                if (l < 0.13) return Tone.E0;
                return l > 1.02 ? Ramp(Clamp(0.2 + d * 0.5), [Tone.E2, Tone.E1, Tone.E2], X, Y, 1) : Ramp(Clamp(l / 1.02 + (d - 0.6) * 0.35), [Tone.E1, Tone.E9, Tone.E7, Tone.E2, Tone.E8, Tone.E5, Tone.E8], X, Y, 1);
            }, so);
        }
        void Spark(int x, double y, double r, double a, Tone so = Tone.None)
        {
            Form(p, x + 1.4, y + 2, r, a, (u, v, _, _) => Math.Pow(Math.Abs(u) / r, 0.62) + Math.Pow(Math.Abs(v) / r, 0.62) < 0.98 ? Tone.F3 : Tone.None, so);
            Form(p, x, y, r, a, (u, v, X, Y) =>
            {
                var q = Math.Pow(Math.Abs(u) / r, 0.62) + Math.Pow(Math.Abs(v) / r, 0.62);
                if (q > 1) return Tone.None;
                var l = (u < 0 == v < 0 ? (v < 0 ? 0.92 : 0.12) : v < 0 ? 0.62 : 0.4) + (Math.Abs(u) > Math.Abs(v) ? 0.12 : -0.05);
                return Dist(u, v) < r * 0.13 ? Tone.E0 : Ramp(Clamp(l), [Tone.E4, Tone.E3, Tone.E2, Tone.E1, Tone.E0, Tone.E0], X, Y, 0.4);
            }, so);
        }
        void Pump(int x, double y, double r, double a, Tone so = Tone.None)
        {
            Form(p, x + 1.5, y + 2, r * 1.2, a, (u, v, _, _) => InHeart(u / r, v / r) ? Tone.F3 : Tone.None, so);
            Form(p, x, y, r * 1.2, a, (u, v, X, Y) =>
            {
                u /= r;
                v /= r;
                if (!InHeart(u, v)) return Tone.None;
                if (Dist(u + 0.44, (v + 0.4) * 1.2) < 0.17) return Tone.S;
                var rim = !InHeart(u * 1.22, v * 1.22);
                return rim ? (u + v < -0.3 ? Tone.E2 : Tone.E3) : Chrome(v * 1.05 + 0.16 * Math.Cos(u * 5), X, Y);
            }, so);
        }
        void Glass(int x, double y, double r, Tone so) => Form(p, x, y, r, 0, (u, v, X, Y) =>
        {
            var d = Dist(u, v) / r;
            if (d > 1) return Tone.None;
            if (Dist(u + r * 0.36, v + r * 0.42) < r * 0.2) return Tone.E0;
            if (d > 1 - 1.1 / r) return u + v < 0 ? Tone.E0 : Tone.E2;
            return d > 0.7 ? (Grain(X, Y) < (d - 0.6) * 2.2 ? (u + v > 0 ? Tone.E8 : Tone.E7) : Tone.E1) : Tone.None;
        }, so);
        double B(int i, double a = 2) => a * Math.Sin(n / 15.0 + i * 1.7);
        Glass(64, h * 0.08 + B(1), 5, Softly(p, 64, h * 0.08, 5));
        Disc(16, h * 0.84 + B(0), 12 * K, 0.35, 0.8, 0);
        Disc(w - 9, h * 0.21 + B(5, 1.4), 15 * K, -0.4, 0.82, 2);
        // The phone: screen above, keys below, a charm on a string.
        {
            var x = w - 44 + B(2, 1);
            var y = h * (h < 60 ? 0.62 : 0.72) + B(3, 1.4);
            var a = 0.42 + 0.06 * Math.Sin(n / 19.0);
            var S = h < 60 ? 0.6 : 0.72;
            var ring = Mod(n, 120) > 84 && Mod(n, 120) < 108;
            var A = a + (ring ? 0.05 * (n % 2 != 0 ? 1 : -1) : 0);
            var c = Math.Cos(A);
            var s = Math.Sin(A);
            (double, double) At(int u, int v) => (x + (u * c - v * s) * S, y + (u * s + v * c) * S);
            Form(p, x + 3, y + 4, 27 * S, A, (u, v, _, _) => Pill(u / S, v / S, 9.5, 23, 4) < 0 ? Tone.F3 : Tone.None);
            Form(p, x, y, 27 * S, A, (u, v, X, Y) =>
            {
                u /= S;
                v /= S;
                var d = v < 0 ? Pill(u, v + 12, 9.5, 11.6, 4) : Pill(u, v - 12, 9.5, 11.4, 4);
                if (Math.Abs(v) < 1.6 && Math.Abs(u) < 7.4) return Math.Abs(u) > 4.5 ? Tone.E6 : v < 0 ? Tone.E1 : Tone.E3;
                if (d > 0) return Tone.None;
                if (d > -1.2) return u + v * 0.5 < (v < 0 ? -8 : 4) ? Tone.E0 : u > 0 ? Tone.E6 : Tone.E5;
                if (v < 0)
                {
                    var D = Pill(u, v + 12.4, 6.6, 7.6, 1.2);
                    if (D < 0)
                    {
                        var X1 = Round(u);
                        var Y1 = Round(v + 12.4);
                        if (u + v < -23) return Tone.E0;
                        if (ring)
                        {
                            var e = Dist(u, v + 12.4);
                            return Mod(e - n / 2.0, 4) < 1.4 ? Tone.E0 : Tone.E6;
                        }
                        if (Y1 < -5) return X1 > 2 && X1 < 6 ? Tone.E7 : X1 < -3 ? Tone.E7 : Tone.E4;
                        return InHeart(u / 3.6, (v + 11.6) / 3.6) ? (Mod(n, 20) < 4 ? Tone.E0 : Tone.E5) : Y1 > 5 ? Tone.E7 : Ramp(Clamp(0.5 + v / 60 + (Mod(X1 + Y1 + (n >> 2), 6) < 2 ? 0.3 : 0)), [Tone.E4, Tone.E3, Tone.E3], X, Y, 0.5);
                    }
                    return D < 1.1 ? Tone.E6 : Tone.E5;
                }
                if (v > 3 && v < 8.4 && Dist(u / 4.4, (v - 5.7) / 2.6) < 1) return Dist(u / 2.2, (v - 5.7) / 1.3) < 1 ? Tone.E0 : Tone.E1;
                if (v > 9.4 && v < 21.4)
                {
                    var k = Mod(u + 7.5, 5);
                    var m = Mod(v - 9.4, 3);
                    return k > 0.7 && k < 4.2 && m < 2 && Math.Abs(u) < 7.4 ? (m < 1 ? Tone.E0 : Tone.E8) : Tone.E6;
                }
                return Tone.E5;
            });
            var (sx, sy) = At(8, -21);
            (double, double) T = (sx + 5 + B(4, 1.5), sy + 9);
            Curve(p, [(sx, sy), (sx + 4, sy + 1), (T.Item1, T.Item2 - 4)], Tone.E6);
            StarAt(p, T.Item1, T.Item2, 4, 0.2 * Math.Sin(n / 7.0), [Tone.None, Tone.D9, Tone.E9, Tone.L9, Tone.E0]);
            if (ring)
            {
                foreach (var (u, v, m) in (ReadOnlySpan<(int, int, int)>)[(-15, -20, 1), (15, -23, -1)])
                {
                    var (X, Y) = At(u, v);
                    for (var k = 0; k < 2; k++)
                        for (var i = -3; i < 4; i++) p.Put(X - m * (k * 3 - i * i * 0.18), Y + i, Tone.E6);
                }
            }
        }
        Spark(w - 36, h * 0.19 + B(6), 12 * K, 0.12 * Math.Sin(n / 20.0));
        Pump(66, h * 0.83 + B(7, 1.4), 10.5 * K, -0.2 + 0.08 * Math.Sin(n / 14.0));
        Spark(41, h * 0.79 + B(8, 1.5), 11 * K, 0.2 * Math.Sin(n / 17.0));
        Spark(w - 28, h * 0.91 + B(9, 1.6), 7, 0.1);
        Spark(83, h * 0.7 + B(13, 1.6), 5, 0);
        Glass(w - 35, h * 0.44 + B(10), 5 * K, Tone.None);
        Glass(w - 57, h * 0.95 + B(11), 4, Tone.None);
        Glass(30, h * 0.99 + B(12), 4, Tone.None);
        // A virtual-pet toy: an egg on a key ring, a lit screen with a heart, three buttons. Straight up, so its edges are clean.
        {
            var x = Round(w - 14 + B(15, 1));
            var y = Round(h * (h < 60 ? 0.7 : 0.715) + B(16, 1.5));
            var A = 11.5;
            var UP = 15.4;
            var DN = 12.4;
            double Egg(double u, double v) => Dist(u / A, v / (v < 0 ? UP : DN));
            Form(p, x + 3, y + 4, 16, 0, (u, v, _, _) => Egg(u, v) < 1 ? Tone.F3 : Tone.None);
            ReadOnlySpan<(int, int)> list = [(-5, -21), (-7, -22), (-9, -22), (-11, -21), (-13, -19)];
            for (var i = 0; i < list.Length; i++)
            {
                var (u, v) = list[i];
                p.Box(x + u, y + v, 2, 2, i % 2 != 0 ? Tone.E6 : Tone.E9);
            }
            Form(p, x, y - 19, 4, 0, (u, v, _, _) =>
            {
                var d = Dist(u, v);
                return d > 3.6 || d < 2.1 ? Tone.None : u + v < -2 ? Tone.E2 : u + v < 2 ? Tone.E3 : Tone.E4;
            });
            Form(p, x, y, 16, 0, (u, v, X, Y) =>
            {
                var d = Egg(u, v);
                if (d > 1) return Math.Abs(u) < 2 && v < -13 && v > -18 ? (u < 0 ? Tone.E7 : Tone.D7) : Tone.None;
                var D = Math.Max(Math.Abs(u) - 5, Math.Abs(v + 1.5) - 4.5);
                var corner = Math.Abs(u) == 6 && Math.Abs(v + 1.5) == 5.5;
                if (D <= 0) return v == -6 ? Tone.D9 : Ramp(Clamp(0.95 - (v + 6) / 12 + 0.06 * Math.Sin(n / 9.0)), [Tone.E9, Tone.E9, Tone.E9, Tone.L9, Tone.E0], X, Y, 0.8);
                if (D == 1 && !corner) return u + v < -2 ? Tone.E5 : Tone.E6;
                foreach (var k in (ReadOnlySpan<int>)[-4, 0, 4])
                {
                    var U = u - k;
                    var V = v - (k != 0 ? 7 : 8);
                    if (Math.Abs(U) < 2 && V >= -1 && V < 1) return V < 0 ? (k != 0 ? Tone.L9 : Tone.E5) : k != 0 ? Tone.E9 : Tone.E6;
                    if (Math.Abs(U) < 2 && V == 1) return Tone.E3;
                }
                if ((u == -7 && (v == -9 || v == -8)) || (u == -6 && (v == -10 || v == -11)) || (u == -5 && v == -12)) return Tone.E0;
                return Ramp(Clamp(0.66 - (u / A * 0.62 + v / 12.5 * 0.7) * 0.52 - (d > 0.9 && u + v > 0 ? 0.14 : 0)), [Tone.E3, Tone.D7, Tone.D7, Tone.E7, Tone.E7, Tone.E7, Tone.L7], X, Y, 0.6);
            });
            // On the screen: a heart that beats slowly, then a star. Little signs above.
            var q = Mod(n, 160);
            var big = Mod(n, 16) < 5;
            string[] pic = q < 80 ? (big ? [".##.##.", "#######", "#######", ".#####.", "..###..", "...#..."] : [".......", ".##.##.", ".#####.", "..###..", "...#...", "......."]) : (big ? ["...#...", "..###..", "#######", ".#####.", ".##.##.", "......."] : [".......", "...#...", ".#####.", "..###..", "..#.#..", "......."]);
            var so = Tone.None;
            for (var v = 0; v < pic.Length; v++)
            {
                var l = pic[v];
                for (var u = 0; u < 7; u++)
                {
                    if (l[u] == '#') p.Put(x - 3 + u, y - 3 + v, q < 80 ? (u + v < 4 ? Tone.E5 : Tone.E6) : Tone.E4, so);
                }
            }
            ReadOnlySpan<int> list2 = [-4, -1, 1, 4];
            for (var i = 0; i < list2.Length; i++)
            {
                var u = list2[i];
                p.Put(x + u, y - 5, Mod(n >> 4, 4) == i ? Tone.E6 : Tone.E3);
            }
        }
        foreach (var (o, r, v, y, i) in (ReadOnlySpan<(int, int, double, double, int)>)[(0, 9, 0.55, 0.8, 0), (70, 7, 0.62, 0.9, 1), (112, 6, 0.7, 0.12, 2)])
        {
            var span = w + 40;
            var q = Mod(n * v + o * 1.3, span);
            var x = q - 16;
            var Y = y * h + 6 * Math.Sin(q / 13 + i) + 2 * Math.Sin(n / 4.0 + i);
            var so = Softly(p, x, Y, r);
            Tone[] T = i % 2 != 0 ? [Tone.E3, Tone.E8, Tone.E1, Tone.E4] : [Tone.E6, Tone.E5, Tone.L5, Tone.E4];
            Butterfly(p, x, Y, r, 0.45 + 0.2 * Math.Sin(q / 17), 0.45 + 0.55 * Math.Abs(Math.Sin(n / 4.0 + i)), T, so);
        }
        foreach (var (x, y, o) in (ReadOnlySpan<(int, double, int)>)[(96, 0.22, 0), (80, 0.7, 32), (w - 8, 0.44, 60), (24, 0.68, 84), (w - 44, 0.74, 20), (w - 12, 0.92, 48)])
        {
            var q = Mod(n + o, 98);
            var r = q < 20 ? Round(3.6 * Math.Sin(q / 20 * Math.PI)) : 0;
            if (r != 0) Glint(p, x, y * h, r, Tone.E0, Tone.E0);
        }
    }

    // Matrix: the code comes down as rain. It splashes into a dark pool, and someone walks through it under an umbrella.
    internal static void Coderain(PopCanvas p, int n, int w, int h)
    {
        // Dark green, a little lighter in bands that drift slowly.
        var band = new List<double>();
        for (var x = 0; x < w; x++) band.Add(0.76 + 0.2 * Math.Sin(x / 15.0 + n / 70.0) + 0.12 * Math.Sin(x / 6.1 - n / 90.0));
        Pixels(p, w, h, (x, y) => Ramp(Clamp(band[x] - Math.Abs((double)y / h - 0.42) * 0.55), [Tone.E7, Tone.None, Tone.E6, Tone.E6, Tone.E6, Tone.F5], x, y, 1.2));
        // Every column has its own size: near ones are large and bright, far ones small and dim. They stand side by side, so all digits stay clear.
        (string[][] G, int Cw, int Ch, Tone[] T, double V, int Len)[] LOOK = [(DIGITS.Item1, 7, 9, [Tone.E0, Tone.E1, Tone.E1, Tone.E2, Tone.E2, Tone.E2, Tone.E3, Tone.E3, Tone.E4, Tone.E5], 0.4, 9), (DIGITS.Item2, 6, 7, [Tone.E0, Tone.E2, Tone.E2, Tone.E3, Tone.E3, Tone.E3, Tone.E4, Tone.E4, Tone.E5], 0.27, 11), (DIGITS.Item3, 5, 6, [Tone.E2, Tone.E3, Tone.E4, Tone.E4, Tone.E4, Tone.E4, Tone.E5, Tone.E5], 0.15, 11)];
        var cols = new List<(int, int, int)>();
        for (int x = 1, i = 0; x < w - 2; i++)
        {
            var k = ((ReadOnlySpan<int>)[0, 2, 1, 2, 0, 1, 2])[i % 7];
            cols.Add((x, k, i));
            x += LOOK[k].Cw;
        }
        var glow = new List<(double, double, int, int)>();
        var digits = new List<(string[], int, int, Tone)>();
        foreach (var (x, k, i) in cols)
        {
            var q = LOOK[k];
            var g = q.G;
            var ch = q.Ch;
            var T = q.T;
            var v = q.V;
            var len = q.Len;
            var rows = Ceil((double)h / ch) + 1;
            var L = len + Floor(Bits(i, 5) * 4);
            var gap = 2 + Floor(Bits(i, 9) * 4);
            var span = L + gap;
            var top = -Floor(Bits(i, 8) * ch);
            var run = n * v * (0.72 + 0.56 * Bits(i, 6)) + Bits(i, 7) * span;
            var head = Floor(run);
            for (var j = 0; j < rows; j++)
            {
                var back = Mod(head - j, span);
                var drop = Floor((double)(head - j) / span);
                if (back >= L) continue;
                // A digit stays what it is for some seconds. Only the first one of a trail is restless.
                var id = Bits(j * 31 + i * 7 + drop * 3, back == 0 ? 90 + (n >> 2) : Floor((n + Bits(j, i) * 90) / 90)) < 0.5 ? 0 : 1;
                var q2 = back / (L - 1);
                var t = back == 0 ? T[0] : T[1 + Math.Min(T.Length - 2, Floor(q2 * (T.Length - 1)))];
                var y = top + j * ch;
                digits.Add((g[id], x, y, t));
                if (back == 0 && k < 2) glow.Add((x + (k != 0 ? 1.5 : 2), y + (k != 0 ? 2.5 : 3), k != 0 ? 6 : 9, k));
            }
        }
        foreach (var (x, y, r, k) in glow) Halo(p, x, y, r, k != 0 ? [Tone.F5, Tone.E5] : [Tone.F5, Tone.E5, Tone.E4], 1.15);
        foreach (var (g, x, y, t) in digits)
        {
            for (var v = 0; v < g.Length; v++)
            {
                for (var u = 0; u < g[v].Length; u++)
                {
                    if (g[v][u] == '#') p.Put(x + u, y + v, t);
                }
            }
        }
    }
}
