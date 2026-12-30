using System;
using System.IO;
using System.IO.Compression;
using System.Numerics;

namespace Bolla.Core;

// The pictures of the emoji in Fonts/Emoji.txt, in its order: all on one sheet, and once more at half the size for small text.
// In the file each has a few colours of its own (red, green, blue, alpha; the first is clear) and for every pixel the number of one. All
// colours come first, then all pixels.
public sealed record EmojiSheet(int Count)
{
    public const int Side = 40, SmallSide = Side / 2;
    private const int Colours = 32;
    // One clear pixel around each, so that nothing of the next one gets into its edge.
    private const int Cell = Side + 2, SmallCell = SmallSide + 2;
    private const int PerRow = 60, SmallPerRow = PerRow * Cell / SmallCell;

    public int Width => PerRow * Cell;
    public int Height => SmallTop + Rows(Count, SmallPerRow) * SmallCell;

    private int SmallTop => Rows(Count, PerRow) * Cell;

    // Pixels: red, green, blue, alpha.
    public static (EmojiSheet Sheet, byte[] Pixels) Read(Stream file)
    {
        using var unpacked = new MemoryStream();
        using (var packed = new BrotliStream(file, CompressionMode.Decompress)) packed.CopyTo(unpacked);
        ReadOnlySpan<byte> data = unpacked.GetBuffer().AsSpan(0, (int)unpacked.Length);
        var sheet = new EmojiSheet(data.Length / (Colours * 4 + Side * Side));
        var all = new byte[sheet.Width * sheet.Height * 4];
        var (large, small) = (new byte[Side * Side * 4], new byte[SmallSide * SmallSide * 4]);
        for (var i = 0; i < sheet.Count; i++)
        {
            var colours = data.Slice(i * Colours * 4, Colours * 4);
            var pixels = data.Slice(sheet.Count * Colours * 4 + i * Side * Side, Side * Side);
            for (var n = 0; n < pixels.Length; n++) colours.Slice(pixels[n] * 4, 4).CopyTo(large.AsSpan(n * 4));
            Halve(large, small);
            Put(all, sheet.Width, large, Side, Place(i));
            Put(all, sheet.Width, small, SmallSide, sheet.SmallPlace(i));
        }
        return (sheet, all);
    }

    // Where one is, as ImGui counts it: from 0 to 1.
    public (Vector2 From, Vector2 To) Find(int index, bool small)
    {
        var (x, y) = small ? SmallPlace(index) : Place(index);
        var (whole, side) = (new Vector2(Width, Height), small ? SmallSide : Side);
        return (new Vector2(x, y) / whole, new Vector2(x + side, y + side) / whole);
    }

    private static int Rows(int count, int perRow) => (count + perRow - 1) / perRow;

    private static (int X, int Y) Place(int index) => (index % PerRow * Cell + 1, index / PerRow * Cell + 1);

    private (int X, int Y) SmallPlace(int index) => (index % SmallPerRow * SmallCell + 1, SmallTop + index / SmallPerRow * SmallCell + 1);

    private static void Halve(ReadOnlySpan<byte> from, Span<byte> into)
    {
        into.Clear();
        for (var y = 0; y < SmallSide; y++)
        {
            for (var x = 0; x < SmallSide; x++)
            {
                var sum = Vector4.Zero;
                for (var n = 0; n < 4; n++) Add(ref sum, from.Slice(((y * 2 + n / 2) * Side + x * 2 + n % 2) * 4, 4));
                Write(sum, (byte)(sum.W / 4f + 0.5f), into[((y * SmallSide + x) * 4)..]);
            }
        }
    }

    // A clear pixel gets the colour of those around it: the sheet is drawn at any size, and black would get into the edge.
    private static void Put(Span<byte> all, int width, ReadOnlySpan<byte> picture, int side, (int X, int Y) at)
    {
        for (var y = -1; y <= side; y++)
        {
            for (var x = -1; x <= side; x++)
            {
                var into = all.Slice(((at.Y + y) * width + at.X + x) * 4, 4);
                if (x >= 0 && y >= 0 && x < side && y < side && picture[(y * side + x) * 4 + 3] > 0)
                {
                    picture.Slice((y * side + x) * 4, 4).CopyTo(into);
                    continue;
                }
                var sum = Vector4.Zero;
                for (var v = Math.Max(0, y - 1); v <= Math.Min(side - 1, y + 1); v++)
                    for (var u = Math.Max(0, x - 1); u <= Math.Min(side - 1, x + 1); u++) Add(ref sum, picture.Slice((v * side + u) * 4, 4));
                Write(sum, 0, into);
            }
        }
    }

    // What is more solid counts for more.
    private static void Add(ref Vector4 sum, ReadOnlySpan<byte> colour) =>
        sum += new Vector4(colour[0] * colour[3], colour[1] * colour[3], colour[2] * colour[3], colour[3]);

    private static void Write(Vector4 sum, byte alpha, Span<byte> into)
    {
        if (sum.W <= 0f) return;
        (into[0], into[1], into[2], into[3]) = ((byte)(sum.X / sum.W + 0.5f), (byte)(sum.Y / sum.W + 0.5f), (byte)(sum.Z / sum.W + 0.5f), alpha);
    }
}
