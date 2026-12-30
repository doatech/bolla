using System;
using System.Collections.Generic;
using System.Linq;

namespace Bolla.Core;

// The colours a background is painted in, on a bubble of this colour. All 0xRRGGBB.
// own: its own ones, and always for a flag. Otherwise all of them are shades of the bubble's.
public sealed class PopTones
{
    private const uint White = 0xFFFFFF, Cream = 0xFFFAF3, Night = 0x0D0A14, Shadow = 0x1A1026;
    // Of the name against what is right behind it.
    private const double SoftContrast = 5.6, FlagContrast = 4.6;

    private readonly uint[] colours = new uint[2 * (int)Tone.Soft];

    public PopTones(PopBackground background, BubbleColours bubble, bool own)
    {
        var (fill, ink) = (bubble.Fill, bubble.Ink);
        // Also for the tones that this background doesn't have.
        Array.Fill(colours, fill);
        (Lightest, Darkest) = (fill, fill);
        if (background.IsFlag)
        {
            for (byte i = 0; i < background.Further.Length; i++)
            {
                var (cloth, first, isDark) = Cloth(background.Further[i], ink);
                for (var k = 0; k < cloth.Length; k++)
                {
                    // Where it can't be read, the writing has the nearest tone behind it on which it can.
                    var isReadable = isDark ? k >= first : k <= first;
                    Set(clothTones[k] + i, cloth[k], first < 0 ? fill : cloth[isReadable ? k : first]);
                }
            }
            return;
        }

        // Away from the colour of the text, so that it only gets easier to read. A bubble that is nearly black or white has no room there.
        var dark = IsDark(ink);
        var far = dark ? White : Night;
        var room = Palette.Contrast(fill, far) > 1.9;
        var (a, b, c, light) = room
            ? (Mix(far, 0.16), Mix(far, 0.3), Mix(far, 0.46), dark ? Mix(White, 0.85) : Mix(Cream, 0.62))
            : (Mix(ink, 0.07), Mix(ink, 0.13), Mix(ink, 0.24), Mix(ink, dark ? 0.42 : 0.62));
        (this[Tone.A], this[Tone.B], this[Tone.C]) = (a, b, c);
        if (own)
        {
            var (x, y, z) = (Mixed(background.X), Mixed(background.Y), Mixed(background.Z));
            (this[Tone.X], this[Tone.Y], this[Tone.Z], this[Tone.Yx]) = (x, y, z, Palette.Mix(y, x, 0.5));
            (this[Tone.U], this[Tone.U2], this[Tone.U3]) = (Mix(x, 0.24), Mix(x, 0.42), Mix(x, 0.62));
            (this[Tone.V], this[Tone.V2], this[Tone.V3]) = (Mix(y, 0.24), Mix(y, 0.42), Mix(y, 0.66));
            this[Tone.S] = Mixed(dark ? White : Cream);
            this[Tone.K] = Palette.Mix(Mix(x, 0.12), Night, dark ? 0.82 : 0.6);
        }
        else
        {
            (this[Tone.X], this[Tone.Y], this[Tone.S], this[Tone.Yx]) = (c, light, light, Palette.Mix(c, light, 0.5));
            this[Tone.Z] = this[Tone.V3] = Palette.Mix(b, light, 0.4);
            (this[Tone.U], this[Tone.U2], this[Tone.U3], this[Tone.V], this[Tone.V2]) = (a, b, c, a, b);
            this[Tone.K] = Mix(Night, dark ? 0.72 : 0.6);
        }

        for (byte i = 0; i < background.Further.Length; i++)
        {
            var colour = own ? Mixed(background.Further[i]) : Shade(background.Further[i]);
            (this[Tone.E0 + i], this[Tone.F0 + i]) = (colour, Mix(colour, 0.4));
            (this[Tone.D0 + i], this[Tone.L0 + i]) = (Palette.Mix(colour, Shadow, 0.26), Palette.Mix(colour, White, 0.4));
        }

        for (var tone = Tone.A; tone < Tone.B0; tone++)
        {
            var amount = 0.5;
            while (amount > 0.05 && Palette.Contrast(ink, Mix(this[tone], amount)) < SoftContrast) amount -= 0.03;
            Set(tone, this[tone], Mix(this[tone], amount));
        }

        uint Mix(uint to, double amount) => Palette.Mix(fill, to, amount);
        // About as bright as the colour is.
        uint Shade(uint colour) => (int)(Brightness(colour) * 4.6) switch { 0 => a, 1 => b, 2 => c, _ => light };
        uint Mixed(uint colour) => Palette.Mix(colour, fill, PopBackground.Softness);
    }

    // The extremes of what can be right behind something written.
    public uint Lightest { get; private set; }
    public uint Darkest { get; private set; }

    // The bubble's own for Tone.None.
    public uint Of(Tone tone) => colours[(int)tone];

    private uint this[Tone tone]
    {
        get => colours[(int)tone];
        set => colours[(int)tone] = value;
    }

    private void Set(Tone tone, uint colour, uint soft)
    {
        (this[tone], this[tone | Tone.Soft]) = (colour, soft);
        if (Palette.Contrast(soft, 0x000000) > Palette.Contrast(Lightest, 0x000000)) Lightest = soft;
        if (Palette.Contrast(soft, 0x000000) < Palette.Contrast(Darkest, 0x000000)) Darkest = soft;
    }

    private static bool IsDark(uint ink) => Palette.Contrast(0x000000, ink) < Palette.Contrast(White, ink);

    private static double Brightness(uint colour) => 0.2126 * Part(colour, 16) + 0.7152 * Part(colour, 8) + 0.0722 * Part(colour, 0);
    private static double Part(uint colour, int shift) => Math.Pow((colour >> shift & 255) / 255.0, 2.2);

    // ---- Flags, as satin. The writing on them can be read because it always lies on a lit part of the cloth.

    // From shade to light. E is exactly the flag's colour.
    private static readonly Tone[] clothTones = [Tone.B0, Tone.D0, Tone.E0, Tone.L0, Tone.M0, Tone.H0];

    // For each stripe from top to bottom, how far into the light it has to be behind writing in this colour. isDark: the writing.
    internal static (int[] First, bool IsDark) Light(IReadOnlyList<uint> stripes, uint ink)
    {
        var first = stripes.Select(stripe => Cloth(stripe, ink).First).ToArray();
        // A flag with a black stripe behind the name gets more light on the others too, so that they stay as far apart as they are.
        if (IsDark(ink) && Brightness(stripes[0]) < 0.02) first = [.. first.Select(tone => tone >= 0 ? Math.Max(tone, 3) : tone)];
        return (first, IsDark(ink));
    }

    // The six tones of a stripe. First: the first one, or the last one under light writing, on which that can be read. -1 without one.
    private static (uint[] Tones, int First, bool IsDark) Cloth(uint colour, uint ink)
    {
        var isDark = IsDark(ink);
        var (light, shade) = (Lit(colour), Shaded(colour));
        var most = 0.42;
        while (isDark && most < 1 && !IsReadable(Palette.Mix(colour, light, most))) most += 0.02;
        uint[] tones = [Palette.Mix(colour, shade, 0.85), Palette.Mix(colour, shade, 0.42), colour, Palette.Mix(colour, light, most * 0.33), Palette.Mix(colour, light, most * 0.67), Palette.Mix(colour, light, most)];
        return (tones, isDark ? Array.FindIndex(tones, IsReadable) : Array.FindLastIndex(tones, IsReadable), isDark);

        bool IsReadable(uint tone) => Palette.Contrast(ink, tone) >= FlagContrast;
    }

    // The colour at full strength, with white. A purple gets violet light, or it would turn pink.
    private static uint Lit(uint colour)
    {
        var (red, green, blue) = (colour >> 16, colour >> 8 & 255, colour & 255);
        var most = Math.Max(Math.Max(red, green), Math.Max(blue, 1));
        if (blue >= most * 0.85 && red >= most * 0.5 && green < most * 0.5) return 0xBE78FF;
        return most < 12 ? White : Palette.Mix(Rgb((double)red / most * 255, (double)green / most * 255, (double)blue / most * 255), White, 0.55);
    }

    // It keeps its colour: a yellow gets golden, a blue deeper, a white a little lavender, and nothing turns grey.
    private static uint Shaded(uint colour)
    {
        var (red, green, blue) = (Deep(16), Deep(8), Deep(0));
        var warm = Math.Max(0, Math.Min(red, green) - blue) / 255;
        return Rgb(red * 0.62, green * 0.58 * (1 - 0.24 * warm), blue * 0.7);

        double Deep(int shift) => Math.Pow((colour >> shift & 255) / 255.0, 1.3) * 255;
    }

    private static uint Rgb(double red, double green, double blue) => (uint)PopDraw.Round(red) << 16 | (uint)PopDraw.Round(green) << 8 | (uint)PopDraw.Round(blue);
}
