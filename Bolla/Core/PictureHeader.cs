using System;
using System.Buffers.Binary;

namespace Bolla.Core;

// Checks a downloaded file before a decoder sees it: which format it really is, that it does not move, and how large it would unpack.
// Reads any input without throwing.
public static class PictureHeader
{
    // A small file can hold hundreds of thousands of scans, each as slow to decode as a whole picture. Real ones have about ten.
    private const int MaxJpegScans = 64;

    // The size in pixels, or null when it is not a complete still PNG, JPEG or WebP.
    public static (uint Width, uint Height)? Read(ReadOnlySpan<byte> data) =>
        data.StartsWith((ReadOnlySpan<byte>)[0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]) ? Png(data)
        : data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? Jpeg(data)
        : data.Length >= 12 && data.StartsWith("RIFF"u8) && data[8..].StartsWith("WEBP"u8) ? WebP(data)
        : null;

    // Whether it has 16 bits for each colour, which would take twice the memory of the graphics card and look the same. Only for what Read took.
    public static bool IsDeep(ReadOnlySpan<byte> data) => data.Length > 24 && data[0] == 0x89 && data[24] == 16;

    private static (uint, uint)? Png(ReadOnlySpan<byte> data)
    {
        (uint, uint)? size = null;
        var hasPixels = false;
        // Each chunk: length, type, content, checksum.
        for (var rest = data[8..]; rest.Length >= 12;)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(rest);
            if (length > rest.Length - 12) return null;
            var type = rest.Slice(4, 4);
            var content = rest.Slice(8, (int)length);
            if (type.SequenceEqual("IHDR"u8))
            {
                if (size is not null || length != 13) return null;
                size = (BinaryPrimitives.ReadUInt32BigEndian(content), BinaryPrimitives.ReadUInt32BigEndian(content[4..]));
            }
            else if (size is null || type.SequenceEqual("acTL"u8) || type.SequenceEqual("fcTL"u8) || type.SequenceEqual("fdAT"u8)) return null;
            else if (type.SequenceEqual("IDAT"u8)) hasPixels = true;
            else if (type.SequenceEqual("IEND"u8)) return hasPixels ? size : null;
            rest = rest[(12 + (int)length)..];
        }
        return null;
    }

    private static (uint, uint)? Jpeg(ReadOnlySpan<byte> data)
    {
        (uint, uint)? size = null;
        for (var rest = data[2..]; rest.Length >= 4;)
        {
            if (rest[0] != 0xFF) return null;
            var marker = rest[1];
            if (marker == 0xFF) // padding
            {
                rest = rest[1..];
                continue;
            }
            var length = BinaryPrimitives.ReadUInt16BigEndian(rest[2..]); // counts itself, not the marker
            // Markers without a length, or the end of the picture, have no place before the pixels.
            if (marker is 0x00 or 0x01 or >= 0xD0 and <= 0xD9 || length < 2 || length > rest.Length - 2) return null;
            if (marker == 0xDA) return size is not null && rest.Count((ReadOnlySpan<byte>)[0xFF, 0xDA]) <= MaxJpegScans ? size : null;
            if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                // Baseline, extended and progressive; nothing on the web uses the others.
                if (marker > 0xC2 || size is not null || length < 8) return null;
                size = (BinaryPrimitives.ReadUInt16BigEndian(rest[7..]), BinaryPrimitives.ReadUInt16BigEndian(rest[5..]));
            }
            rest = rest[(2 + length)..];
        }
        return null;
    }

    private static (uint, uint)? WebP(ReadOnlySpan<byte> data)
    {
        var riff = BinaryPrimitives.ReadUInt32LittleEndian(data[4..]);
        if (riff > data.Length - 8 || riff < 4) return null;
        (uint, uint)? canvas = null, size = null;
        // Each chunk: type, length, content, padded to an even length.
        for (var rest = data.Slice(12, (int)riff - 4); rest.Length >= 8;)
        {
            var type = rest[..4];
            var length = BinaryPrimitives.ReadUInt32LittleEndian(rest[4..]);
            if (length > rest.Length - 8) return null;
            var content = rest.Slice(8, (int)length);
            if (type.SequenceEqual("ANIM"u8) || type.SequenceEqual("ANMF"u8)) return null;
            if (type.SequenceEqual("VP8X"u8))
            {
                const int animated = 0x02;
                if (canvas is not null || size is not null || length < 10 || (content[0] & animated) != 0) return null;
                canvas = (1 + UInt24(content[4..]), 1 + UInt24(content[7..]));
            }
            else if (type.SequenceEqual("VP8 "u8) || type.SequenceEqual("VP8L"u8))
            {
                if (size is not null) return null;
                size = type[3] == 'L' ? Lossless(content) : Lossy(content);
                if (size is null) return null;
            }
            rest = rest[Math.Min(rest.Length, 8 + (int)length + (int)(length & 1))..];
        }
        // Two different answers: whichever one a decoder believes, it is not a picture we want.
        return canvas is null || canvas == size ? size : null;
    }

    private static (uint, uint)? Lossy(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 10 || (frame[0] & 1) != 0 || !frame[3..].StartsWith((ReadOnlySpan<byte>)[0x9D, 0x01, 0x2A])) return null;
        // The top two bits of each are a scaling hint.
        return (BinaryPrimitives.ReadUInt16LittleEndian(frame[6..]) & 0x3FFFu, BinaryPrimitives.ReadUInt16LittleEndian(frame[8..]) & 0x3FFFu);
    }

    private static (uint, uint)? Lossless(ReadOnlySpan<byte> frame)
    {
        if (frame.Length < 5 || frame[0] != 0x2F) return null;
        var bits = BinaryPrimitives.ReadUInt32LittleEndian(frame[1..]);
        return (1 + (bits & 0x3FFF), 1 + (bits >> 14 & 0x3FFF));
    }

    private static uint UInt24(ReadOnlySpan<byte> b) => (uint)(b[0] | b[1] << 8 | b[2] << 16);
}
