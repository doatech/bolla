using System;
using System.Collections.Generic;

namespace Bolla.Core;

// What the backgrounds are drawn with. Everything is in doubles, and the same step always gives the same picture.
// Without a tone nothing is drawn. soft: for what lies under the writing, see PopCanvas.Over.
internal static class PopDraw
{
    // ---- Numbers

    // Halves go up, unlike in Math.Round.
    public static int Round(double value) => (int)Math.Floor(value + 0.5);
    public static int Floor(double value) => (int)Math.Floor(value);
    public static int Ceil(double value) => (int)Math.Ceiling(value);
    public static double Square(double value) => value * value;
    public static double Dist(double x, double y) => Math.Sqrt(x * x + y * y);
    public static double Clamp(double value, double low = 0, double high = 1) => Math.Max(low, Math.Min(high, value));
    public static double Smooth(double value) => value * value * (3 - 2 * value);

    // Never negative.
    public static double Mod(double value, double by)
    {
        // Rounded like the drawings were made, where a point is exactly on an edge.
        var rest = Rest(value, by) + by;
        return rest >= by ? rest - by < by ? rest - by : 0 : rest;
    }

    // The same as value % by, which is slow.
    private static double Rest(double value, double by)
    {
        if (Math.Abs(value) < by) return value;
        var times = Math.Truncate(value / by);
        var rest = Math.FusedMultiplyAdd(-times, by, value);
        // The division was rounded up to the next whole number.
        if (rest != 0 && rest < 0 != value < 0) rest = Math.FusedMultiplyAdd(-(times - Math.Sign(value)), by, value);
        return rest;
    }

    // For whole numbers.
    public static double Mod(int value, int by)
    {
        var rest = value % by;
        return rest < 0 ? rest + by : rest;
    }

    public static double ModFast(double value, double by) => value - by * Math.Floor(value / by);

    // From 0 to 1, all over the place, but always the same for the same numbers.
    public static double Hash(double i, double k)
    {
        var value = Math.Sin(i * 127.1 + k * 311.7) * 43758.5453;
        return value - Math.Floor(value);
    }

    public static double Bits(double i, double k) => Hash(i + 0.5, k + 0.25);

    // Down from 1 to 0 and up again, once every 2.
    public static double Zigzag(double value) => Math.Abs(Mod(value, 2) - 1);

    public static double Wave(double x, double length, double height) => height * Math.Sin(x * 2 * Math.PI / length);

    // Quick, but only in 256 steps.
    public static double Sine(double angle) => sines[Floor(angle * 40.7437) & 255];

    // Soft hills from 0 to 1.
    public static double Noise(double x, double y)
    {
        var (left, top) = (Floor(x), Floor(y));
        var (u, v) = (Smooth(x - left), Smooth(y - top));
        // Nearly always one of the known ones.
        if ((uint)(left + Before) < Known - 1 && (uint)(top + Before) < Known - 1)
        {
            var at = (top + Before) * Known + left + Before;
            return (hashes[at] * (1 - u) + hashes[at + 1] * u) * (1 - v) + (hashes[at + Known] * (1 - u) + hashes[at + Known + 1] * u) * v;
        }
        return (Hash(left, top) * (1 - u) + Hash(left + 1, top) * u) * (1 - v) + (Hash(left, top + 1) * (1 - u) + Hash(left + 1, top + 1) * u) * v;
    }

    // The same, but it repeats every 64, and is quicker.
    public static double NoiseWrapped(double x, double y)
    {
        var (left, top) = (Floor(x), Floor(y));
        var (u, v) = (Smooth(x - left), Smooth(y - top));
        return (Corner(left, top) * (1 - u) + Corner(left + 1, top) * u) * (1 - v) + (Corner(left, top + 1) * (1 - u) + Corner(left + 1, top + 1) * u) * v;
    }

    public static double Corner(int x, int y) => corners[(y & 63) << 6 | x & 63];

    // Between 0 and 1, evenly spread over every 4 by 4 pixels. Where two tones meet it mixes them.
    public static double Grain(int x, int y) => grains[(y & 3) << 2 | x & 3];

    public static double Grain(double x, double y) => Grain((int)x, (int)y);

    // Of the whole numbers from -Before on in both directions.
    private const int Known = 128, Before = 24;
    private static readonly double[] hashes = Make<double>(Known * Known, i => Hash(i % Known - Before, i / Known - Before));
    private static readonly double[] sines = Make<double>(256, i => Math.Sin(i / 128.0 * Math.PI));
    private static readonly double[] corners = Make<double>(64 * 64, i => Hash(i & 63, i >> 6));
    private static readonly double[] grains = Map<int, double>([0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5], (value, _) => (value + 0.5) / 16);

    // ---- Lists

    // Nothing outside of the list.
    public static T Get<T>(T[] list, int i) => (uint)i < (uint)list.Length ? list[i] : default!;
    public static string Get(string[] list, int i) => (uint)i < (uint)list.Length ? list[i] : "";
    public static char Get(string text, int i) => (uint)i < (uint)text.Length ? text[i] : '\0';

    public static T[] Make<T>(int count, Func<int, T> make)
    {
        var made = new T[count];
        for (var i = 0; i < count; i++) made[i] = make(i);
        return made;
    }

    public static TTo[] Map<TFrom, TTo>(ReadOnlySpan<TFrom> list, Func<TFrom, int, TTo> make)
    {
        var made = new TTo[list.Length];
        for (var i = 0; i < made.Length; i++) made[i] = make(list[i], i);
        return made;
    }

    public static T[] Filter<T>(ReadOnlySpan<T> list, Func<T, int, bool> wanted)
    {
        var made = new List<T>();
        for (var i = 0; i < list.Length; i++)
        {
            if (wanted(list[i], i)) made.Add(list[i]);
        }
        return [.. made];
    }

    public static int FirstIndex<T>(ReadOnlySpan<T> list, Func<T, int, bool> wanted)
    {
        for (var i = 0; i < list.Length; i++)
        {
            if (wanted(list[i], i)) return i;
        }
        return -1;
    }

    public static bool Some<T>(ReadOnlySpan<T> list, Func<T, int, bool> wanted) => FirstIndex(list, wanted) >= 0;

    public static TTo Reduce<TFrom, TTo>(ReadOnlySpan<TFrom> list, TTo start, Func<TTo, TFrom, TTo> next)
    {
        foreach (var each in list) start = next(start, each);
        return start;
    }

    public static double Least(ReadOnlySpan<double> list) => Reduce(list, double.MaxValue, Math.Min);
    public static double Most(ReadOnlySpan<double> list) => Reduce(list, double.MinValue, Math.Max);
    public static int Least(ReadOnlySpan<int> list) => Reduce(list, int.MaxValue, Math.Min);
    public static int Most(ReadOnlySpan<int> list) => Reduce(list, int.MinValue, Math.Max);

    // In place. Equal ones stay in their order.
    public static T[] Sorted<T>(T[] list, Func<T, T, double> order)
    {
        for (var i = 1; i < list.Length; i++)
        {
            for (var k = i; k > 0 && order(list[k - 1], list[k]) > 0; k--) (list[k - 1], list[k]) = (list[k], list[k - 1]);
        }
        return list;
    }

    public static List<T> Sorted<T>(List<T> list, Func<T, T, double> order)
    {
        var sorted = Sorted(list.ToArray(), order);
        list.Clear();
        list.AddRange(sorted);
        return list;
    }

    public static T[] Joined<T>(T[] list, params T[] more) => [.. list, .. more];

    public static T[] Filled<T>(T[] list, T value)
    {
        Array.Fill(list, value);
        return list;
    }

    // ---- Tones

    public static Tone Or(Tone tone, Tone other) => tone != Tone.None ? tone : other;
    public static double Or(double value, double other) => value != 0 ? value : other;
    public static int Or(int value, int other) => value != 0 ? value : other;

    // The one of the same kind that is so many further on.
    public static Tone Nth(Tone tone, int more) => tone + (byte)more;

    // From one of E0 to E9: the next one, and at most this one.
    public static Tone NextE(Tone tone, int most) => Nth(Tone.E0, Math.Min(most, tone - Tone.E0 + 1));
    public static Tone LightOf(Tone tone) => Nth(Tone.L0, tone - Tone.E0);

    // From 0 to 1, the tones from the first to the last one.
    public static Tone Ramp(double value, ReadOnlySpan<Tone> tones, int x, int y, double grain = 0.7) =>
        tones[Math.Clamp(Floor(value * tones.Length + (Grain(x, y) - 0.5) * grain), 0, tones.Length - 1)];

    public static Tone Ramp(double value, ReadOnlySpan<Tone> tones, double x, double y, double grain = 0.7) => Ramp(value, tones, (int)x, (int)y, grain);

    private static Tone At(ReadOnlySpan<Tone> tones, int i) => i < tones.Length ? tones[i] : Tone.None;

    // ---- Shapes

    // Asks for the tone of every pixel around a point. u and v: from there, turned by the angle.
    public static void Form(PopCanvas p, double x, double y, double radius, double angle, Func<double, double, int, int, Tone> tone, Tone soft = Tone.None)
    {
        var (sin, cos) = Math.SinCos(angle);
        var (left, top, right, bottom) = (Ceil(x - radius), Ceil(y - radius), Floor(x + radius), Floor(y + radius));
        if (!p.IsMoved) (left, top, right, bottom) = (Math.Max(left, 0), Math.Max(top, 0), Math.Min(right, p.Width - 1), Math.Min(bottom, p.Height - 1));
        for (var v = top; v <= bottom; v++)
        {
            for (var u = left; u <= right; u++)
            {
                var (across, down) = (u - x, v - y);
                var found = tone(across * cos + down * sin, down * cos - across * sin, u, v);
                if (found != Tone.None) p.Put(u, v, found, soft);
            }
        }
    }

    public static void Pixels(PopCanvas p, int width, int height, Func<int, int, Tone> tone)
    {
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var found = tone(x, y);
                if (found != Tone.None) p.Put(x, y, found);
            }
        }
    }

    public static void Pixels(PopCanvas p, double width, double height, Func<int, int, Tone> tone) => Pixels(p, Ceil(width), Ceil(height), tone);

    public static Tone Softly(PopCanvas p, double x, double y, double radius) => p.Over(x - radius, y - radius, radius * 2, radius * 2);

    // A picture with a letter for each pixel, and what the letters stand for. lean: how far down it goes from one column to the next.
    public static void Paint(PopCanvas p, string[] rows, double x, double y, Func<char, Tone> tones, double lean = 0)
    {
        var (left, top, width) = (Round(x), Round(y), rows[0].Length);
        var soft = p.Over(left, top, width, rows.Length);
        for (var v = 0; v < rows.Length; v++)
        {
            for (var u = 0; u < width; u++)
            {
                if (rows[v][u] != '.') p.Put(left + u, top + v + Round((u - width / 2.0) * lean), tones(rows[v][u]), soft);
            }
        }
    }

    public static void Oval(PopCanvas p, double x, double y, double across, double down, Tone tone)
    {
        for (var v = Ceil(y - down); v <= y + down; v++)
        {
            for (var u = Ceil(x - across); u <= x + across; u++)
            {
                if (Square((u - x) / across) + Square((v - y) / down) <= 1) p.Put(u, v, tone);
            }
        }
    }

    public static void Poly(PopCanvas p, ReadOnlySpan<(double X, double Y)> points, Tone tone)
    {
        var (top, bottom) = (double.MaxValue, double.MinValue);
        foreach (var (_, y) in points) (top, bottom) = (Math.Min(top, y), Math.Max(bottom, y));
        Span<double> edges = stackalloc double[points.Length];
        for (var y = Round(top); y <= bottom; y++)
        {
            var count = 0;
            for (var i = 0; i < points.Length; i++)
            {
                var ((x1, y1), (x2, y2)) = (points[i], points[(i + 1) % points.Length]);
                if (y1 <= y && y2 > y || y2 <= y && y1 > y) edges[count++] = x1 + (y - y1) * (x2 - x1) / (y2 - y1);
            }
            edges[..count].Sort();
            for (var i = 0; i + 1 < count; i += 2)
            {
                var left = Round(edges[i]);
                p.Box(left, y, Math.Max(1, Round(edges[i + 1]) - left + 1), 1, tone);
            }
        }
    }

    // A line through the points. wide: how wide it is, from 0 at its start to 1 at its end. edge: a light along it.
    public static void Curve(PopCanvas p, ReadOnlySpan<(double X, double Y)> points, Tone tone, Func<double, double>? wide = null, Tone edge = Tone.None)
    {
        for (var i = 0; i + 1 < points.Length; i++)
        {
            var ((x, y), (toX, toY)) = (points[i], points[i + 1]);
            var count = Math.Max(1, Ceil(Dist(toX - x, toY - y) * 1.3));
            for (var k = 0; k <= count; k++)
            {
                var width = wide?.Invoke((i + (double)k / count) / (points.Length - 1)) ?? 1;
                var (u, v) = (x + (toX - x) * k / count, y + (toY - y) * k / count);
                if (width <= 1) p.Put(u, v, tone);
                else
                {
                    p.Disc(u, v, width / 2, tone);
                    if (edge != Tone.None) p.Put(u - width * 0.25, v - width * 0.3, edge);
                }
            }
        }
    }

    // A cross of light. middle: the tone of its centre.
    public static void Glint(PopCanvas p, double x, double y, double radius, Tone tone, Tone middle = Tone.None)
    {
        var (left, top, r) = (Round(x), Round(y), Round(radius));
        for (var i = -r; i <= r; i++)
        {
            p.Put(left + i, top, tone);
            p.Put(left, top + i, tone);
        }
        if (r > 2)
        {
            p.Put(left - 1, top - 1, tone);
            p.Put(left + 1, top - 1, tone);
            p.Put(left - 1, top + 1, tone);
            p.Put(left + 1, top + 1, tone);
        }
        p.Put(left, top, Or(middle, tone));
    }

    // Stars or lights that come and go. The tones go from bright to faint.
    public static void Twinkle(PopCanvas p, double n, double w, double h, double count, ReadOnlySpan<Tone> tones, double seed = 0, double left = 0)
    {
        for (var i = 0; i < count; i++)
        {
            var time = Mod(n + Bits(i, seed) * 90, 90);
            if (time >= 60) continue;
            var (x, y) = (left + Bits(i, seed + 1) * (w - left), Bits(i, seed + 2) * h);
            var away = Math.Abs(time - 30);
            var tone = tones[Math.Min(tones.Length - 1, Floor(away / 30 * tones.Length))];
            p.Put(x, y, tone);
            if (i % 7 == 0 && away < 9) Glint(p, x, y, away < 5 ? 2 : 1, tone);
        }
    }

    // A glow. The tones go from its edge to its middle.
    public static void Halo(PopCanvas p, double x, double y, double radius, ReadOnlySpan<Tone> tones, double flat = 1)
    {
        var count = tones.Length + 1;
        var (left, top, right, bottom) = Around(p, x, y, radius);
        for (var v = top; v <= bottom; v++)
        {
            for (var u = left; u <= right; u++)
            {
                var near = 1 - Dist(u - x, (v - y) / flat) / radius;
                if (near <= 0) continue;
                var tone = Math.Min(count - 1, Floor(near * count + (Grain(u, v) - 0.5))) - 1;
                if (tone >= 0) p.Put(u, v, tones[tone]);
            }
        }
    }

    // A round thing in the light. The tones go from shade to light. lightX and lightY: where the light comes from.
    public static void Ball(PopCanvas p, double x, double y, double across, double down, ReadOnlySpan<Tone> tones, double lightX = -0.5, double lightY = -0.6, Tone soft = Tone.None)
    {
        var (left, top, right, bottom) = Around(p, x, y, Math.Max(across, down));
        for (var v = top; v <= bottom; v++)
        {
            for (var u = left; u <= right; u++)
            {
                var (a, b) = ((u - x) / across, (v - y) / down);
                if (a * a + b * b > 1) continue;
                var tone = Ramp(0.5 + 0.55 * (a * lightX + b * lightY) + 0.12 * (1 - a * a - b * b), tones, u, v);
                if (tone != Tone.None) p.Put(u, v, tone, soft);
            }
        }
    }

    // Puffs from back to front, each lit at its upper edge.
    public static void Puffs(PopCanvas p, ReadOnlySpan<(double X, double Y, double Radius)> puffs, ReadOnlySpan<Tone> tones, double lightX, double lightY)
    {
        foreach (var (x, y, radius) in puffs)
        {
            var (left, top, right, bottom) = Around(p, x, y, radius);
            for (var v = top; v <= bottom; v++)
            {
                for (var u = left; u <= right; u++)
                {
                    var (across, down) = (u - x, v - y);
                    var away = Dist(across, down) / radius;
                    if (away > 1) continue;
                    var light = 0.36 + 0.66 * away * away * Math.Max(-0.22, (across * lightX + down * lightY) / (away * radius + 0.01)) - Math.Max(0, down / radius) * 0.16;
                    var tone = Ramp(light, tones, u, v);
                    if (tone != Tone.None) p.Put(u, v, tone);
                }
            }
        }
    }

    private static (int Left, int Top, int Right, int Bottom) Around(PopCanvas p, double x, double y, double radius)
    {
        var (left, top, right, bottom) = (Ceil(x - radius), Ceil(y - radius), Floor(x + radius), Floor(y + radius));
        return p.IsMoved ? (left, top, right, bottom) : (Math.Max(left, 0), Math.Max(top, 0), Math.Min(right, p.Width - 1), Math.Min(bottom, p.Height - 1));
    }

    public static bool InHeart(double x, double y)
    {
        (x, y) = (x * 1.18, 0.12 - y * 1.12);
        var away = x * x + y * y - 0.92;
        return away * away * away - x * x * y * y * y * 1.25 <= 0;
    }

    // A shiny heart. tones: edge, shade, colour, light, shine.
    public static void HeartAt(PopCanvas p, double x, double y, double radius, double angle, ReadOnlySpan<Tone> tones, Tone soft = Tone.None)
    {
        var (edge, dark, middle, light, shine) = (At(tones, 0), At(tones, 1), At(tones, 2), At(tones, 3), At(tones, 4));
        Form(p, x, y, radius * 1.2, angle, (u, v, px, py) =>
        {
            (u, v) = (u / radius, v / radius);
            if (!InHeart(u, v)) return Tone.None;
            var more = 1 + 1.25 / radius;
            if (edge != Tone.None && !InHeart(u * more, v * more)) return edge;
            if (radius > 5 && Dist(u + 0.45, (v + 0.38) * 1.3) < 0.17) return shine;
            var lit = -u * 0.45 - v * 0.6;
            return lit > 0.32 ? light : lit < -0.3 + (Grain(px, py) - 0.5) * 0.15 ? dark : middle;
        }, soft);
    }

    // A plump star, tones as for the heart.
    public static void StarAt(PopCanvas p, double x, double y, double radius, double angle, ReadOnlySpan<Tone> tones, Tone soft = Tone.None)
    {
        var (edge, dark, middle, light, shine) = (At(tones, 0), At(tones, 1), At(tones, 2), At(tones, 3), At(tones, 4));
        Form(p, x, y, radius + 1, angle, (u, v, _, _) =>
        {
            var away = Dist(u, v);
            var end = radius * (0.76 + 0.24 * Math.Cos(5 * Math.Atan2(u, -v)));
            if (away > end) return Tone.None;
            if (edge != Tone.None && away > end - 1.2) return edge;
            var lit = (-u * 0.5 - v * 0.7) / radius;
            return radius > 5 && Dist(u + radius * 0.22, v + radius * 0.3) < radius * 0.14 ? shine : lit > 0.22 ? light : lit < -0.22 ? dark : middle;
        }, soft);
    }

    // open: from 0 with closed wings to 1. tones: edge, wing, the inside of the wing, body.
    public static void Butterfly(PopCanvas p, double x, double y, double radius, double angle, double open, ReadOnlySpan<Tone> tones, Tone soft = Tone.None)
    {
        var (edge, wing, inner, body) = (At(tones, 0), At(tones, 1), At(tones, 2), At(tones, 3));
        Form(p, x, y, radius * 1.15, angle, (u, v, _, _) =>
        {
            if (Math.Abs(u) < (radius > 9 ? 1 : 0.5) && v > -radius * 0.3 && v < radius * 0.45) return body;
            var (across, down) = (Math.Abs(u) / radius / Math.Max(0.12, open), v / radius);
            var turn = Math.Atan2(down - 0.02, across);
            if (turn is < -1.42 or > 1.40) return Tone.None;
            var away = Dist(across, down - 0.02);
            var isTop = turn < 0.12;
            var along = isTop ? (turn + 1.42) / 1.54 : (turn - 0.12) / 1.28;
            var end = isTop ? 1.12 * Math.Pow(Math.Sin(Math.PI * (0.16 + 0.76 * along)), 0.55) : 0.84 * Math.Pow(Math.Sin(Math.PI * (0.14 + 0.78 * along)), 0.5);
            var part = away / end;
            if (part > 1) return Tone.None;
            if (part > 1 - 1.35 / radius / end || radius > 5 && along > 0.94 && isTop && away > 0.3) return edge;
            if (radius > 8)
            {
                var vein = along * (isTop ? 5 : 4);
                if (part is > 0.72 and < 0.84 && Mod(vein, 1) > 0.35) return edge;
                if (Math.Abs(Mod(vein + 0.5, 1) - 0.5) * end * away < 0.045 && part > 0.35) return edge;
            }
            return part > 0.5 ? wing : inner;
        }, soft);
    }

    // From its stalk to its tip. tones: vein and lower edge, colour, light.
    public static void LeafAt(PopCanvas p, double x, double y, double length, double angle, ReadOnlySpan<Tone> tones, Tone soft = Tone.None)
    {
        var (dark, middle, light) = (At(tones, 0), At(tones, 1), At(tones, 2));
        Form(p, x + Math.Cos(angle) * length / 2, y + Math.Sin(angle) * length / 2, length / 2 + 1, angle, (u, v, _, _) =>
        {
            var away = Math.Abs(v);
            // It is never wider than this.
            if (away > length * 0.24) return Tone.None;
            var along = Clamp(u / length + 0.5);
            var width = length * 0.42 * Math.Pow(along, 0.7) * Math.Pow(1 - along, 0.95) * 1.6;
            return away > width ? Tone.None : away < 0.5 ? dark : v < 0 ? light : width - away < 1 ? dark : middle;
        }, soft);
    }

    // ---- Parts that never move, worked out once for a size and kept by the canvas

    public static T[] Still<T>(PopCanvas p, string key, int width, int height, Func<int, int, T> make) =>
        p.Keep(key, width, height, () => Make(width * height, i => make(i % width, i / width)));

    public static T Once<T>(PopCanvas p, string key, Func<T> make) where T : class => p.Keep(key, 0, 0, make);

    // A picture of its own, as its tones.
    public static Tone[] Plate(PopCanvas p, string key, int width, int height, Action<PopCanvas> draw) => p.Keep(key, width, height, () =>
    {
        var part = PopCanvas.Part(width, height);
        draw(part);
        return part.Pixels.ToArray();
    });

    // Such a picture on this one. low: where its lower part ends.
    public static void Lay(PopCanvas p, Tone[] plate, int width, int height, double x = 0, double y = 0, double low = 999)
    {
        var end = Math.Min(height, low - y);
        for (var v = 0; v < end; v++)
        {
            for (var u = 0; u < width; u++)
            {
                var tone = plate[v * width + u];
                if (tone != Tone.None) p.Put(x + u, y + v, tone);
            }
        }
    }

    public static void Frozen(string key, PopCanvas p, double width, double height, Action<PopCanvas> draw)
    {
        var (w, h) = (Ceil(width), Ceil(height));
        Lay(p, Plate(p, key, w, h, draw), w, h);
    }

    // A small shape that is at another place every time.
    public static void Stamp(PopCanvas p, string key, double x, double y, double radius, Func<double, double, Tone> tone, Tone soft = Tone.None)
    {
        var r = Ceil(radius);
        var width = r * 2 + 1;
        var stamp = p.Keep(key, 0, 0, () => Make(width * width, i => i % width - r is var u && u <= radius && i / width - r is var v && v <= radius ? tone(u, v) : Tone.None));
        // The first one that was drawn stays, even if this one is a little larger.
        width = (int)Math.Sqrt(stamp.Length);
        var (left, top) = (Round(x) - width / 2, Round(y) - width / 2);
        for (var i = 0; i < stamp.Length; i++)
        {
            if (stamp[i] != Tone.None) p.Put(left + i % width, top + i / width, stamp[i], soft);
        }
    }

    // Noise for a cloth of 128 by 64, with one wave every so many pixels. It goes on without a seam.
    public static double[] Cloth(PopCanvas p, string key, int across, int down) => Still(p, "noise " + key, 128, 64, (x, y) =>
    {
        var (left, top) = (Math.Floor((double)x / across), Math.Floor((double)y / down));
        var (u, v) = (Smooth((double)x / across - left), Smooth((double)y / down - top));
        return (At(left, top) * (1 - u) + At(left + 1, top) * u) * (1 - v) + (At(left, top + 1) * (1 - u) + At(left + 1, top + 1) * u) * v;

        double At(double column, double row) => Hash(Mod(column, 128.0 / across) + 3, Mod(row, 64.0 / down) + 7);
    });

    // Once more so many pixels beside its place, all in one tone. For a thin edge around it.
    public static void Shifted(PopCanvas p, int right, int down, Tone tone, Action<PopCanvas> draw) => p.Shifted(right, down, tone, draw);

    // twice: two times the middle that it is mirrored at.
    public static void Mirrored(PopCanvas p, double twice, Action<PopCanvas> draw) => p.Mirrored(twice, draw);
}
