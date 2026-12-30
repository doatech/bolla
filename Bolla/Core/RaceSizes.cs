using System;
using System.Buffers.Binary;

namespace Bolla.Core;

// How large a character of a tribe is drawn at a point of the height slider, from the game's file of what a character can look like.
public static class RaceSizes
{
    public const string File = "chara/xls/charamake/human.cmp";
    // The colours come first, then eight races of ten entries, of which the first two are the tribes. An entry is 14 numbers, that begin
    // with the smallest and largest man, the same for his tail, and the smallest and largest woman.
    private const int Start = 0x2C800, Races = 8, Entries = 10, Entry = 14 * sizeof(float), Woman = 4 * sizeof(float);

    // Null when the file isn't as expected.
    public static float? Of(ReadOnlySpan<byte> file, int tribe, int sex, int height)
    {
        if (file.Length != Start + Races * Entries * Entry || tribe is < 1 or > Races * 2 || sex is < 0 or > 1 || height is < 0 or > 100) return null;
        var at = file[(Start + ((tribe - 1) / 2 * Entries + (tribe - 1) % 2) * Entry + sex * Woman)..];
        var (least, most) = (BinaryPrimitives.ReadSingleLittleEndian(at), BinaryPrimitives.ReadSingleLittleEndian(at[sizeof(float)..]));
        return least is > 0.2f and < 3f && most is > 0.2f and < 3f ? least + (most - least) * height / 100f : null;
    }
}
