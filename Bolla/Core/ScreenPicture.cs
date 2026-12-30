using System;

namespace Bolla.Core;

// A picture of the screen, with four bytes for each pixel: blue, green, red and one that doesn't count. Pitch: the bytes from one row to the next.
public sealed record ScreenPicture(int Width, int Height, int Pitch, byte[] Bytes)
{
    // The square around a pixel, row by row, as 0xRRGGBB. Beyond the edge the last pixel goes on.
    public void Around(int x, int y, int size, Span<uint> colours)
    {
        for (var i = 0; i < size * size; i++)
        {
            var column = Math.Clamp(x + i % size - size / 2, 0, Width - 1);
            var row = Math.Clamp(y + i / size - size / 2, 0, Height - 1);
            var at = row * Pitch + column * 4;
            colours[i] = (uint)(Bytes[at + 2] << 16 | Bytes[at + 1] << 8 | Bytes[at]);
        }
    }
}
