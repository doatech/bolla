using System;
using System.Globalization;

namespace Bolla.Core;

public static class Rgb
{
    // What a player types for a colour: six digits, with or without the #.
    public static uint? Parse(ReadOnlySpan<char> text)
    {
        text = text.Trim().TrimStart('#');
        return text.Length == 6 && uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb) ? rgb : null;
    }

    // Profile.Color is 0xRRGGBB; ImGui packs colours as 0xAABBGGRR.
    public static uint ToAbgr(uint rgb, float alpha = 1f)
    {
        var a = (uint)Math.Clamp(MathF.Round(alpha * 255f), 0f, 255f);
        return a << 24 | (rgb & 0xFF) << 16 | (rgb & 0xFF00) | (rgb >> 16 & 0xFF);
    }
}
