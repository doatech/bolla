using System;

namespace Bolla.Core;

// A picture made for the exact number of pixels it gets on screen. ImGui only stretches one, which leaves thin lines soft.
// 4 bytes a pixel, with the alpha last, before and after.
public static class Shrink
{
    // How much more every pixel stands out from those around it. More than this makes lines look like chains.
    private const float Sharper = 0.5f;

    public static byte[] To(ReadOnlySpan<byte> picture, int width, int height, int newWidth, int newHeight)
    {
        // Colours count as much as they are visible, or the hidden ones around the letters would show at the edges.
        var from = new float[width * height * 4];
        for (var i = 0; i < from.Length; i++) from[i] = i % 4 == 3 ? picture[i] : picture[i] * picture[i | 3] / 255f;
        var small = Columns(Columns(from, width, height, newWidth), height, newWidth, newHeight);

        var result = new byte[small.Length];
        Span<float> pixel = stackalloc float[4];
        for (var y = 0; y < newHeight; y++)
        {
            for (var x = 0; x < newWidth; x++)
            {
                for (var c = 0; c < 4; c++)
                {
                    float At(int px, int py) => small[(Math.Clamp(py, 0, newHeight - 1) * newWidth + Math.Clamp(px, 0, newWidth - 1)) * 4 + c];
                    var around = (At(x - 1, y) + At(x + 1, y) + At(x, y - 1) + At(x, y + 1)) / 4f;
                    pixel[c] = At(x, y) + Sharper * (At(x, y) - around);
                }
                if (pixel[3] < 0.5f) continue;
                var to = (y * newWidth + x) * 4;
                for (var c = 0; c < 3; c++) result[to + c] = (byte)MathF.Round(Math.Clamp(pixel[c] / pixel[3] * 255f, 0f, 255f));
                result[to + 3] = (byte)MathF.Round(MathF.Min(pixel[3], 255f));
            }
        }
        return result;
    }

    // Every row at its new width, written as a column: doing it twice gives both directions.
    private static float[] Columns(float[] from, int width, int height, int newWidth)
    {
        var to = new float[newWidth * height * 4];
        var step = (float)width / newWidth;
        var reach = 3f * MathF.Max(step, 1f);
        for (var x = 0; x < newWidth; x++)
        {
            var middle = (x + 0.5f) * step - 0.5f;
            var (first, last) = (Math.Max((int)MathF.Ceiling(middle - reach), 0), Math.Min((int)MathF.Floor(middle + reach), width - 1));
            var total = 0f;
            for (var i = first; i <= last; i++) total += Lanczos((i - middle) * 3f / reach);
            for (var i = first; i <= last; i++)
            {
                var weight = Lanczos((i - middle) * 3f / reach) / total;
                for (var y = 0; y < height; y++)
                {
                    for (var c = 0; c < 4; c++) to[(x * height + y) * 4 + c] += from[(y * width + i) * 4 + c] * weight;
                }
            }
        }
        return to;
    }

    private static float Lanczos(float t)
    {
        t = MathF.Abs(t) * MathF.PI;
        return t < 1e-4f ? 1f : t >= 3f * MathF.PI ? 0f : 3f * MathF.Sin(t) * MathF.Sin(t / 3f) / (t * t);
    }
}
