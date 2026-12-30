using System;

namespace Bolla.Core;

// A pattern of pixels in three tones, moving slowly. Made once as a picture of rows, each as wide as the bubble or wider: at any moment it is
// one or a few of them, from a place within the row. It holds only how strong each pixel is, and the bubble gives it its colour.
public sealed class PopPattern
{
    // In the pattern's own pixels. Each of them is Enlarged pixels wide in the picture, so that it stays sharp when it is stretched.
    public const int Width = 138, Height = 23, Enlarged = 4;

    // Lie on top of each other. Row: of the picture. From: where in it.
    public readonly record struct Layer(int Row, int From);

    private const float Soft = 0.12f, Middle = 0.26f, Strong = 0.55f;
    // Grass and stars repeat after so many pictures.
    private const int Pictures = 12;

    public static readonly PopPattern[] All =
    [
        new("waves", "Waves", 3, 26, DrawWaves, (n, layer) => new(layer, layer switch { 0 => n / 4 % 26, 1 => (20 - n * 3 / 8 % 20) % 20, _ => n / 2 % 16 })) { Layers = 3 },
        new("stars", "Stars", Pictures, 0, DrawStars, (n, _) => new(n / 4 % Pictures, 0)),
        new("meadow", "Meadow", Pictures, 0, DrawMeadow, (n, _) => new(n / 5 % Pictures, 0)),
        new("scales", "Scales", 2, 90, DrawScales, (n, _) => new(n / 5 % 2, n / 10 % 9 * 10)),
    ];

    private readonly Action<Painter, int> draw;
    private readonly Func<int, int, Layer> at;

    private PopPattern(string id, string name, int rows, int more, Action<Painter, int> draw, Func<int, int, Layer> at) =>
        (Id, Name, Rows, RowWidth, this.draw, this.at) = (id, name, rows, Width + more, draw, at);

    public string Id { get; }
    public string Name { get; }
    public int Rows { get; }
    public int RowWidth { get; }
    public int Layers { get; private init; } = 1;

    // step: see Pops.StepsPerSecond.
    public Layer At(int step, int layer) => at(step, layer);

    // White, blue first and alpha last. RowWidth by Rows * Height, enlarged.
    public byte[] Draw()
    {
        var pixels = new uint[RowWidth * Rows * Height];
        for (var row = 0; row < Rows; row++) draw(new Painter(pixels, RowWidth, row), row);
        var (wide, bytes) = (RowWidth * Enlarged, new byte[pixels.Length * Enlarged * Enlarged * 4]);
        for (var i = 0; i < bytes.Length / 4; i++)
            BitConverter.TryWriteBytes(bytes.AsSpan(i * 4), pixels[i / wide / Enlarged * RowWidth + i % wide / Enlarged]);
        return bytes;
    }

    // Later pixels replace earlier ones.
    private readonly struct Painter(uint[] pixels, int width, int row)
    {
        public int Width => width;

        public void Rect(int x, int y, int w, int h, float alpha)
        {
            var white = (uint)MathF.Round(alpha * 255f) << 24 | 0xFFFFFF;
            for (var v = Math.Max(y, 0); v < Math.Min(y + h, Height); v++)
            {
                for (var u = Math.Max(x, 0); u < Math.Min(x + w, width); u++) pixels[(row * Height + v) * width + u] = white;
            }
        }
    }

    // The row is one of three waves, each a little higher than the next. Together, one over the other, they come to the three tones.
    private static void DrawWaves(Painter paint, int wave)
    {
        var (top, length, swing, alpha) = wave switch { 0 => (4, 26, 3f, Soft), 1 => (8, 20, 2.2f, 0.16f), _ => (12, 16, 1.6f, 0.18f) };
        for (var x = 0; x < paint.Width; x++) paint.Rect(x, top + Round(swing * MathF.Sin(x * MathF.Tau / length)), 1, Height, alpha);
    }

    private static void DrawStars(Painter paint, int picture)
    {
        const int count = 26;
        for (var i = 0; i < count; i++)
        {
            var (x, y, phase) = (Round((i + 0.2f + i * 7 % 5 / 10f) * (Width - 5) / count), (i * 7 + i / 4 * 3) % (Height - 5) + 1, (picture * 4 + i * 11) % 48);
            if (i % 4 > 0)
            {
                paint.Rect(x, y, 1, 1, phase < 24 ? Middle : Soft);
                continue;
            }
            var (size, alpha) = phase < 20 ? (2, Strong) : (1, Middle);
            paint.Rect(x + 2 - size, y + 2, 2 * size + 1, 1, alpha);
            paint.Rect(x + 2, y + 2 - size, 1, 2 * size + 1, alpha);
        }
    }

    // Hills, and in front of them grass and flowers that bend in the wind.
    private static void DrawMeadow(Painter paint, int picture)
    {
        ReadOnlySpan<int> blades = [3, 5, 2, 6, 4, 2, 5, 3], stems = [9, 11, 8, 10];
        for (var x = 0; x < Width; x++) paint.Rect(x, 6 + Round(2f * MathF.Sin(x / 9f) + 1.5f * MathF.Sin(x / 4f + 2f)), 1, Height, Soft);
        for (var x = 0; x < Width; x++)
        {
            var (blade, bend) = (blades[(x * 5 + x / 8) % 8], Round(MathF.Sin(picture * MathF.Tau / Pictures + x / 14f)));
            paint.Rect(x, Height - blade + 1, 1, blade, Middle);
            paint.Rect(x + (blade > 3 ? bend : 0), Height - blade, 1, 1, Middle);
            if (x % 17 != 6) continue;
            var stem = stems[x / 17 % 4];
            paint.Rect(x, Height - stem + 2, 1, stem, Middle);
            paint.Rect(x + bend, Height - stem, 2, 2, Strong);
        }
    }

    // Light runs over them, two scales wide each second picture: that is the same as the first one, moved.
    private static void DrawScales(Painter paint, int picture)
    {
        for (var row = 0; row * 5 < Height + 5; row++)
        {
            for (var i = -1; i * 10 < paint.Width + 10; i++)
            {
                var (x, y, light) = (i * 10 + row % 2 * 5, row * 5, (i * 2 + row % 2 + row + picture + 18) % 18);
                var alpha = light == 0 ? Strong : light is < 3 or 17 ? Middle : Soft;
                paint.Rect(x + 1, y, 8, 1, alpha);
                paint.Rect(x, y + 1, 1, 2, alpha);
                paint.Rect(x + 9, y + 1, 1, 2, alpha);
                paint.Rect(x + 1, y + 3, 1, 1, alpha);
                paint.Rect(x + 8, y + 3, 1, 1, alpha);
                paint.Rect(x + 2, y + 4, 2, 1, alpha);
                paint.Rect(x + 6, y + 4, 2, 1, alpha);
                paint.Rect(x + 4, y + 5, 2, 1, alpha);
                if (alpha == Soft) continue;
                paint.Rect(x + 3, y + 1, 4, 1, alpha);
                paint.Rect(x + 4, y + 2, 2, 1, alpha);
            }
        }
    }

    private static int Round(float value) => (int)MathF.Round(value);
}
