using System;
using System.Globalization;

namespace Bolla.Core;

// A picture from the game's files: 4 bytes a pixel, blue, green, red, alpha.
public sealed record CrestLayer(byte[] Pixels, int Width, int Height);

// The game's Free Company crest: a shield filled with a pattern in two colours, and an emblem on it. The icons are 0 when there is none.
// Bit layout: github.com/MnFeN/ACT_Tech_Guide, HousingFreeCompanyCrest.
public readonly record struct Crest(uint PatternIcon, uint ShieldIcon, uint EmblemIcon, uint Dark, uint Light)
{
    // How large the game's pictures are.
    private const int Full = 128;

    private static readonly uint[] Colours =
    [
        0xF8F8F8, 0xDCDAD1, 0x71706C, 0x323232, 0xF8E015, 0x9B8025, 0xF78627, 0x80410A,
        0xE26764, 0xAD352C, 0x9469A5, 0x6F3A80, 0x67A3C3, 0x274B78, 0x81AE16, 0x23711F,
    ];

    // All bits set is what the game holds when a company never made one.
    public static string ToHex(ulong data) => data is 0 or ulong.MaxValue ? "" : data.ToString("x16", CultureInfo.InvariantCulture);

    public static Crest? Read(string hex)
    {
        if (hex.Length != 16 || !ulong.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var data)) return null;
        uint Bits(int from, uint mask) => (uint)(data >> from) & mask;
        var (emblem, shield) = (Bits(0, 0xFF), Bits(14, 0xFF));
        return new Crest(
            90200 + Bits(8, 0x3F),
            shield == 0 ? 0 : 90400 + shield,
            emblem == 0 ? 0 : 91000 + 500 * Bits(22, 0xF) + emblem,
            Colours[Bits(36, 0xF)],
            Colours[Bits(32, 0xF)]);
    }

    // The layers as one square picture, same byte order. size: 128 or a half, a quarter and so on of it. Each of its pixels is the average of
    // all it stands for: ImGui would skip most of them and leave the crest ragged.
    // The pattern is grey, from the one colour in black to the other in white. The shield is white where the pattern goes, with a black rim.
    public byte[] Draw(CrestLayer? pattern, CrestLayer? shield, CrestLayer? emblem, int size)
    {
        var result = new byte[size * size * 4];
        var step = Full / size;
        Span<float> sum = stackalloc float[4], pixel = stackalloc float[4];
        for (var i = 0; i < size * size; i++)
        {
            sum.Clear();
            for (var j = 0; j < step * step; j++)
            {
                var (x, y) = (i % size * step + j % step, i / size * step + j / step);
                pixel.Clear();
                if (pattern is not null && shield is not null)
                {
                    var form = At(shield, x, y);
                    var (grey, alpha) = (At(pattern, x, y)[0] / 255f, form[3] / 255f);
                    for (var c = 0; c < 3; c++)
                    {
                        float dark = Dark >> 8 * c & 0xFF, light = Light >> 8 * c & 0xFF;
                        pixel[c] = (dark + (light - dark) * grey) * form[c] / 255f * alpha;
                    }
                    pixel[3] = alpha;
                }
                if (emblem is not null)
                {
                    var top = At(emblem, x, y);
                    var alpha = top[3] / 255f;
                    for (var c = 0; c < 3; c++) pixel[c] = top[c] * alpha + pixel[c] * (1f - alpha);
                    pixel[3] = alpha + pixel[3] * (1f - alpha);
                }
                for (var c = 0; c < 4; c++) sum[c] += pixel[c];
            }
            if (sum[3] <= 0f) continue;
            for (var c = 0; c < 3; c++) result[i * 4 + c] = (byte)MathF.Round(sum[c] / sum[3]);
            result[i * 4 + 3] = (byte)MathF.Round(sum[3] / (step * step) * 255f);
        }
        return result;
    }

    private static ReadOnlySpan<byte> At(CrestLayer layer, int x, int y) =>
        layer.Pixels.AsSpan((y * layer.Height / Full * layer.Width + x * layer.Width / Full) * 4, 4);
}
