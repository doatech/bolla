using System;
using System.Collections.Generic;

namespace Bolla.Core;

// What a pixel of a background is painted in. A, B and C: the bubble's colour, from close to it to strong. X, Y and Z: the colours of the background,
// U, U2 and U3 are X from soft to strong, V, V2 and V3 the same of Y, and Yx is between both. S is light, K dark.
// E0 to E9 are the further colours of a background, F0 to F9 the same faded, D0 to D9 in the shade and L0 to L9 in the light.
// The cloth of a flag has six steps from shade to light: B0, D0, E0, L0, M0 and H0 for its first stripe, and so on.
// Which colour each one is: PopTones.
[Flags]
public enum Tone : byte
{
    // Nothing: the bubble shows.
    None,
    A, B, C, X, Y, Z, U, U2, U3, V, V2, V3, Yx, S, K,
    E0, E1, E2, E3, E4, E5, E6, E7, E8, E9,
    F0, F1, F2, F3, F4, F5, F6, F7, F8, F9,
    D0, D1, D2, D3, D4, D5, D6, D7, D8, D9,
    L0, L1, L2, L3, L4, L5, L6, L7, L8, L9,
    B0, B1, B2, B3, B4, B5, B6,
    M0, M1, M2, M3, M4, M5, M6,
    H0, H1, H2, H3, H4, H5, H6,
    // Added to another one where something is written: closer to the bubble's colour.
    Soft = 0x80,
}

// Where something is written on a background, in its pixels.
public readonly record struct PopText(double Left, double Top, double Right, double Bottom);

// The grid of pixels a background is painted on. Later pixels replace earlier ones. All of it is reused for the next picture.
public sealed class PopCanvas
{
    private Tone[] pixels = [];
    private readonly List<PopText> texts = [];
    // The parts of a picture that never move, worked out once for a size.
    private readonly Dictionary<(string Key, int Width, int Height), object> kept = [];
    private object? keptFor;
    // How many pixels something is drawn beside its place, all in one tone. For a thin edge around it.
    private int right, down;
    private Tone only;
    // Twice the middle that something is mirrored at.
    private double? mirror;
    // A part that is laid over another one later. Nothing on it is taken away again.
    private bool isPart;

    public int Width { get; private set; }
    public int Height { get; private set; }
    // Row after row.
    public ReadOnlySpan<Tone> Pixels => pixels.AsSpan(0, Width * Height);
    internal IReadOnlyList<PopText> Texts => texts;
    internal bool IsMoved => mirror is not null || only != Tone.None;

    public void Clear(int width, int height, ReadOnlySpan<PopText> written)
    {
        var same = (width, height) == (Width, Height);
        (Width, Height) = (width, height);
        if (pixels.Length < width * height) pixels = new Tone[width * height];
        pixels.AsSpan(0, width * height).Clear();
        if (!same) kept.Clear();
        texts.Clear();
        foreach (var text in written)
        {
            if (text.Right > text.Left) texts.Add(text);
        }
    }

    // What is kept belongs to this one.
    internal void For(object picture)
    {
        // More than any background needs, in case the names of its parts go on changing.
        if (keptFor != picture || kept.Count > 300) kept.Clear();
        keptFor = picture;
    }

    internal T Keep<T>(string key, int width, int height, Func<T> make) where T : class
    {
        if (kept.TryGetValue((key, width, height), out var known)) return (T)known;
        var made = make();
        kept[(key, width, height)] = made;
        return made;
    }

    internal static PopCanvas Part(int width, int height)
    {
        var part = new PopCanvas { isPart = true };
        part.Clear(width, height, []);
        return part;
    }

    public void Put(double x, double y, Tone tone, Tone soft = Tone.None)
    {
        if (mirror is { } twice) x = twice - PopDraw.Round(x);
        Set(PopDraw.Round(x), PopDraw.Round(y), tone, soft);
    }

    public void Put(int x, int y, Tone tone, Tone soft = Tone.None)
    {
        if (mirror is { } twice) Set(PopDraw.Round(twice - x), y, tone, soft);
        else Set(x, y, tone, soft);
    }

    private void Set(int x, int y, Tone tone, Tone soft = Tone.None)
    {
        if (only != Tone.None) (x, y, tone) = (x + right, y + down, only);
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
        if (tone == Tone.None)
        {
            if (!isPart) pixels[y * Width + x] = Tone.None;
        }
        else pixels[y * Width + x] = tone | soft;
    }

    public void Box(double x, double y, double width, double height, Tone tone)
    {
        var (left, top, across) = (PopDraw.Round(x), PopDraw.Round(y), PopDraw.Round(width));
        if (mirror is { } twice) left = PopDraw.Round(twice - left - across + 1);
        var (end, bottom) = (left + across, top + PopDraw.Round(height));
        if (only == Tone.None) (left, top, end, bottom) = (Math.Max(left, 0), Math.Max(top, 0), Math.Min(end, Width), Math.Min(bottom, Height));
        for (var v = top; v < bottom; v++)
        {
            for (var u = left; u < end; u++) Set(u, v, tone);
        }
    }

    // From y down to the bottom.
    public void Col(double x, double y, Tone tone)
    {
        var column = PopDraw.Round(x);
        for (var v = Math.Max(0, PopDraw.Round(y)); v < Height; v++) Set(column, v, tone);
    }

    public void Disc(double x, double y, double radius, Tone tone)
    {
        if (mirror is { } twice) x = twice - x;
        for (var v = PopDraw.Ceil(y - radius); v <= y + radius; v++)
        {
            for (var u = PopDraw.Ceil(x - radius); u <= x + radius; u++)
            {
                if ((u - x) * (u - x) + (v - y) * (v - y) <= radius * radius) Set(u, v, tone);
            }
        }
    }

    public void Ring(double x, double y, double radius, Tone tone)
    {
        for (var i = 0; i < radius * 7; i++)
        {
            var angle = i / (radius * 7) * 2 * Math.PI;
            Put(x + radius * Math.Cos(angle), y + radius * Math.Sin(angle), tone);
        }
    }

    public void Line(double x, double y, double toX, double toY, Tone tone)
    {
        if (mirror is { } twice) (x, toX) = (twice - x, twice - toX);
        var length = Math.Max(1, PopDraw.Ceil(Math.Max(Math.Abs(toX - x), Math.Abs(toY - y))));
        for (var i = 0; i <= length; i++) Set(PopDraw.Round(x + (toX - x) * i / length), PopDraw.Round(y + (toY - y) * i / length), tone);
    }

    public void Frame(double x, double y, double width, double height, Tone tone)
    {
        Box(x, y, width, 1, tone);
        Box(x, y + height - 1, width, 1, tone);
        Box(x, y, 1, height, tone);
        Box(x + width - 1, y, 1, height, tone);
    }

    // Soft where it touches the writing.
    public Tone Over(double x, double y, double width, double height)
    {
        foreach (var text in texts)
        {
            if (x < text.Right && x + width > text.Left && y < text.Bottom && y + height > text.Top) return Tone.Soft;
        }
        return Tone.None;
    }

    // A small picture in one tone. One that touches the writing is soft all over.
    public void Art(string id, double x, double y, Tone tone)
    {
        var rows = PopPictures.Get(id);
        var (left, top) = (PopDraw.Round(x), PopDraw.Round(y));
        var soft = Over(left, top, rows[0].Length, rows.Length);
        for (var v = 0; v < rows.Length; v++)
        {
            for (var u = 0; u < rows[v].Length; u++)
            {
                if (rows[v][u] != '.') Set(left + u, top + v, tone, soft);
            }
        }
    }

    // Draws it once more so many pixels beside its place, all in this tone.
    internal void Shifted(int right, int down, Tone tone, Action<PopCanvas> draw)
    {
        (this.right, this.down, only) = (right, down, tone);
        draw(this);
        only = Tone.None;
    }

    internal void Mirrored(double twice, Action<PopCanvas> draw)
    {
        mirror = twice;
        draw(this);
        mirror = null;
    }

    // What is behind the writing gets soft, with every other pixel around it on the way there.
    public void SoftenText()
    {
        foreach (var text in texts)
        {
            for (var y = Math.Max(0, (int)Math.Floor(text.Top - 4)); y < Math.Min(Height, text.Bottom + 4); y++)
            {
                for (var x = Math.Max(0, (int)Math.Floor(text.Left - 4)); x < Math.Min(Width, text.Right + 4); x++)
                {
                    if (pixels[y * Width + x] == Tone.None || !(Within(1) || (x + y) % 2 > 0 && Within(4))) continue;
                    pixels[y * Width + x] |= Tone.Soft;

                    bool Within(int more) => x > text.Left - more && x < text.Right + more && y > text.Top - more && y < text.Bottom + more;
                }
            }
        }
    }
}
