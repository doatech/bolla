using System;
using Bolla.Core;
using Xunit;

namespace Bolla.Tests;

public class InkTests
{
    private readonly Random random = new(4711);
    private uint Colour() => (uint)random.Next(0x1000000);

    [Theory]
    [InlineData("online"), InlineData("busy"), InlineData("away"), InlineData("party"), InlineData("rp"), InlineData("camera"), InlineData("something new"), InlineData(null)]
    public void AStatusIsReadableEverywhereAndKeepsItsHue(string? state)
    {
        var own = StatusColour.Of(state);
        for (var i = 0; i < 500; i++)
        {
            var bubble = BubbleColours.For(Colour(), Profile.DefaultColor);
            var ink = Check(own, bubble.Surface, bubble.Surface);
            // By day and by night the bubble is a little lighter or darker than what the colour was made for.
            foreach (var world in new uint[] { 0x000000, 0xFFFFFF })
                Assert.True(Palette.Contrast(ink, Palette.Mix(world, bubble.Fill, BubbleColours.Opacity)) >= 3, $"{ink:X6} on bubble {bubble.Fill:X6} in front of {world:X6}");
            var p = SomePalette(i);
            Check(own, p.Lightest, p.Darkest);
        }
    }

    [Fact]
    public void APickedColourIsReadableOnTheWindowTheCardAndAFieldAndKeepsItsHue()
    {
        for (var i = 0; i < 3000; i++)
        {
            var (own, p) = (Colour(), SomePalette(i));
            Check(own, p.Lightest, p.Darkest);
            Check(own, p.Card, p.Card);
            Check(own, p.Field, p.Field);
        }
    }

    private Palette SomePalette(int i) => Palette.For(new Profile { Background = Colour(), BackgroundEnd = i % 2 == 0 ? Colour() : null, Panel = i % 3 == 0 ? Colour() : null });

    private static uint Check(uint own, uint light, uint dark)
    {
        var ink = Ink.On(own, light, dark);
        Assert.True(IsReadable(ink), $"{own:X6} as {ink:X6} on {light:X6} to {dark:X6}");
        if (IsReadable(own)) Assert.Equal(own, ink);
        var ((chroma, hue), (before, wanted)) = (Oklch.Of(ink), Oklch.Of(own));
        // Nearly grey ones have no hue to speak of.
        if (before < 0.02) Assert.InRange(chroma, 0.0, 0.025);
        else if (chroma > 0.04) Assert.True(Math.Abs(Math.IEEERemainder(hue - wanted, 360.0)) <= 6.0, $"{own:X6} as {ink:X6}");
        return ink;

        bool IsReadable(uint c) => Palette.Contrast(c, light) >= Palette.MinContrast && Palette.Contrast(c, dark) >= Palette.MinContrast;
    }
}
