using System.Numerics;
using Bolla.Core;

namespace Bolla.Tests;

public class BubbleGlowTests
{
    [Fact]
    public void TheGlowComesSoftlyPulsesSlowlyAndGoesAgain()
    {
        var glow = new HoverGlow();
        Assert.Equal(0f, glow.Update(false, 10));
        Assert.Equal(0f, glow.Update(true, 11));
        Assert.InRange(glow.Update(true, 11.1), 0.1f, 0.9f);

        var seen = Enumerable.Range(0, 261).Select(i => glow.Update(true, 11.3 + i / 100.0)).ToList();
        Assert.InRange(seen.Min(), 0.44f, 0.46f);
        Assert.InRange(seen.Max(), 0.97f, 1f);
        // No jump from one frame to the next.
        Assert.All(seen.Zip(seen.Skip(1)), pair => Assert.InRange(MathF.Abs(pair.First - pair.Second), 0f, 0.02f));

        var last = glow.Strength;
        Assert.Equal(last, glow.Update(false, 14));
        Assert.Equal(0f, glow.Update(false, 14.3));
    }

    [Fact]
    public void WithReducedMotionTheGlowIsThereAtOnceAndStays()
    {
        var glow = new HoverGlow();
        Assert.All(Enumerable.Range(0, 30), i => Assert.Equal(1f, glow.Update(true, 5 + i / 10.0, reduced: true)));
        // Turned off while the mouse is on it.
        Assert.InRange(glow.Update(true, 8.1), 0.4f, 1f);
        Assert.Equal(0f, glow.Update(false, 9, reduced: true));
    }

    [Fact]
    public void LittleBubblesStartAtTheEdgeAndAreGoneInHalfASecond()
    {
        var size = new Vector2(120f, 32f);
        for (var click = 0; click < 200; click++)
        {
            var there = 0;
            for (var i = 0; i < LittleBubbles.Most; i++)
            {
                Assert.Equal(0f, LittleBubbles.Of(click, i, 0, size).Radius);
                Assert.Equal(0f, LittleBubbles.Of(click, i, LittleBubbles.Length, size).Radius);
                var seen = Enumerable.Range(1, 499).Select(ms => LittleBubbles.Of(click, i, ms / 1000.0, size)).Where(bubble => bubble.Radius > 0f).ToList();
                if (seen.Count == 0) continue;
                there++;
                Assert.InRange(seen.Count, 275, 421);
                Assert.All(seen, bubble => Assert.True(bubble.Visible is >= 0f and <= 1f && bubble.Radius < 10f && MathF.Abs(bubble.At.X) < 90f && MathF.Abs(bubble.At.Y) < 57f, $"{click} {i} {bubble}"));
                Assert.InRange(MathF.Max(MathF.Abs(seen[0].At.X) / 60f, MathF.Abs(seen[0].At.Y) / 16f), 0.97f, 1.06f);
            }
            Assert.InRange(there, LittleBubbles.Fewest, LittleBubbles.Most);
        }
    }

    [Fact]
    public void EveryClickHasOtherLittleBubbles()
    {
        List<Vector2> Places(int click) => [.. Enumerable.Range(0, LittleBubbles.Most).Select(i => LittleBubbles.Of(click, i, 0.25, new Vector2(120f, 32f)).At)];
        Assert.Equal(Places(7), Places(7));
        Assert.Equal(100, Enumerable.Range(0, 100).Select(click => string.Join(' ', Places(click))).Distinct().Count());
        // As many as there can be, and as few.
        var counts = Enumerable.Range(0, 200).Select(click => Enumerable.Range(0, LittleBubbles.Most).Count(i => Enumerable.Range(1, 49).Any(t => LittleBubbles.Of(click, i, t / 100.0, new Vector2(120f, 32f)).Radius > 0f))).ToHashSet();
        Assert.Equal(LittleBubbles.Most - LittleBubbles.Fewest + 1, counts.Count);
    }

    [Fact]
    public void TheGlowGoesWithTheBubbleUntilOneIsPicked()
    {
        Assert.Equal(0xFF5FA8u, BubbleColours.GlowOf(0xFF5FA8, 0x2F9D8A));
        // Lighter than a dark bubble, and still its colour.
        var glow = BubbleColours.GlowOf(null, 0x0B3D34);
        Assert.True((glow >> 8 & 0xFF) > 0x80 && (glow >> 8 & 0xFF) > (glow >> 16 & 0xFF));
    }
}
