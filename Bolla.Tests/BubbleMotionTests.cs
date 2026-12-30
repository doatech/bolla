using Bolla.Core;

namespace Bolla.Tests;

public class BubbleMotionTests
{
    private const float Max = 12f;

    [Fact]
    public void AppearsWithinTheDistanceAndLeavesOnlyBeyondTheMargin()
    {
        var motion = new BubbleMotion();
        Assert.Equal(BubbleLook.Hidden, motion.Update(12.1f, Max, 0));
        motion.Update(12f, Max, 1);
        Assert.Equal(BubbleLook.Settled, motion.Update(13.4f, Max, 2));
        motion.Update(13.6f, Max, 3);
        Assert.Equal(BubbleLook.Hidden, motion.Update(13.6f, Max, 3.4));
        Assert.Equal(BubbleLook.Hidden, motion.Update(12.5f, Max, 4));
    }

    [Fact]
    public void ThePictureComesFirstThenTheNameRollsOutALittleTooWide()
    {
        var motion = new BubbleMotion();
        var start = motion.Update(1f, Max, 10);
        Assert.InRange(start.Alpha, 0.1f, 0.5f);
        Assert.InRange(start.Size, 0.6f, 0.8f);
        Assert.Equal((0f, 0f), (motion.Update(1f, Max, 10.06).Open, motion.Update(1f, Max, 10.06).Name));
        var (widest, largest) = (0f, 0f);
        for (var t = 10.0; t < 10.5; t += 0.001)
        {
            var look = motion.Update(1f, Max, t);
            (widest, largest) = (MathF.Max(widest, look.Open), MathF.Max(largest, look.Size));
        }
        Assert.Equal(1.05f, widest, 2);
        Assert.Equal(1f, largest, 3);
    }

    [Fact]
    public void LooksTheSameAtAnyFrameRate()
    {
        var (slow, fast) = (new BubbleMotion(), new BubbleMotion());
        slow.Update(1f, Max, 0);
        for (var i = 0; i <= 100; i++) fast.Update(1f, Max, i / 1000.0);
        Assert.Equal(slow.Update(1f, Max, 0.1), fast.Update(1f, Max, 0.1));
    }

    [Fact]
    public void LeavingClosesOverTheNameAndThenThePictureGoesDown()
    {
        var motion = new BubbleMotion();
        motion.Update(1f, Max, 0);
        Assert.True(motion.Update(1f, Max, 1) == BubbleLook.Settled && motion.Clickable);
        var last = motion.Update(20f, Max, 1);
        Assert.Equal(BubbleLook.Settled, last);
        Assert.False(motion.Clickable);
        for (var t = 1.0; last.Alpha > 0f; t += 0.001)
        {
            var look = motion.Update(20f, Max, t);
            if (look.Alpha > 0f)
            {
                Assert.True(look.Open <= last.Open && look.Name <= last.Name && look.Size <= last.Size && look.Drop >= last.Drop);
                Assert.True(look.Open == 0f || look is { Alpha: 1f, Drop: < 0.1f });
                Assert.True(look.Drop > 0.3f || look.Alpha > 0.9f);
            }
            else Assert.InRange(last.Drop, 0.95f, 1f);
            last = look;
        }
    }

    [Fact]
    public void WithReducedMotionItIsThereOrGoneAtOnce()
    {
        var motion = new BubbleMotion();
        Assert.Equal(BubbleLook.Settled, motion.Update(1f, Max, 0, reduced: true));
        Assert.Equal(BubbleLook.Hidden, motion.Update(20f, Max, 1, reduced: true));
        // Turned on half-way.
        motion.Update(1f, Max, 2);
        Assert.Equal(BubbleLook.Settled, motion.Update(1f, Max, 2.05, reduced: true));
        motion.Update(20f, Max, 3);
        Assert.Equal(BubbleLook.Hidden, motion.Update(20f, Max, 3.05, reduced: true));
    }

    // From every moment of either way, also for one that has turned round before.
    [Fact]
    public void TurningRoundHalfWayDoesNotJump()
    {
        for (var first = 0.0; first < 0.45; first += 0.01)
        {
            for (var second = 0.0; second < 0.45; second += 0.01)
            {
                var motion = new BubbleMotion();
                motion.Update(1f, Max, 0);
                var opening = motion.Update(1f, Max, first);
                Assert.Equal(opening, motion.Update(20f, Max, first));
                var leaving = motion.Update(20f, Max, first + second);
                var back = motion.Update(1f, Max, first + second);
                if (leaving.Alpha > 0f) Assert.Equal(leaving, back);
                // What is still open does not close first.
                Assert.True(motion.Update(1f, Max, first + second + 0.03).Open >= leaving.Open);
                Assert.Equal(BubbleLook.Settled, motion.Update(1f, Max, first + second + 0.4));
            }
        }
    }
}

public class BubbleColoursTests
{
    [Fact]
    public void WithoutAnAccentColourItIsTheDefault() => Assert.Equal(BubbleColours.Default, BubbleColours.For(null, Profile.DefaultColor));

    [Fact]
    public void AnOwnColourWinsOverTheAccent()
    {
        Assert.Equal(BubbleColours.For(null, 0x2F7D4A), BubbleColours.For(0x2F7D4A, 0xB8336A));
        Assert.NotEqual(BubbleColours.Default, BubbleColours.For(Profile.DefaultColor, Profile.DefaultColor));
    }

    [Fact]
    public void TheNameIsReadableByDayAndByNight()
    {
        var random = new Random(4711);
        uint[] edges = [0x000000, 0xFFFFFF, 0x808080, 0xFF0000, 0x00FF00, 0x0000FF, 0xFFFF00, Profile.DefaultColor];
        foreach (var accent in edges.Concat(Enumerable.Range(0, 2000).Select(_ => (uint)random.Next(0x1000000))))
        {
            var (fill, ink) = BubbleColours.For(accent, Profile.DefaultColor);
            foreach (var opacity in new double[] { BubbleColours.Opacity, BubbleColours.CardOpacity })
            {
                Assert.True(Palette.Contrast(ink, Palette.Mix(0x000000, fill, opacity)) >= 4.5, $"{accent:X6} by night");
                Assert.True(Palette.Contrast(ink, Palette.Mix(0xFFFFFF, fill, opacity)) >= 4.5, $"{accent:X6} by day");
            }
        }
    }

    [Fact]
    public void TheCardIsNeverMoreSeeThroughThanItsBubble()
    {
        Assert.Equal(BubbleColours.CardOpacity, BubbleColours.OfCard(BubbleColours.Opacity), 5);
        Assert.Equal(0f, BubbleColours.OfCard(0f));
        Assert.Equal(1f, BubbleColours.OfCard(1f));
        for (var percent = 1; percent <= 100; percent++)
        {
            Assert.True(BubbleColours.OfCard(percent / 100f) >= percent / 100f);
            Assert.True(BubbleColours.OfCard(percent / 100f) > BubbleColours.OfCard((percent - 1) / 100f));
        }
    }

    [Fact]
    public void WhatIsWrittenGetsAnOutlineOnlyWhereTheColoursAreNotEnough()
    {
        Assert.Equal(0f, BubbleColours.Outline(1f));
        Assert.Equal(0f, BubbleColours.Outline(BubbleColours.Opacity));
        Assert.True(BubbleColours.Outline(0.7f) is > 0f and < 1f);
        Assert.Equal(1f, BubbleColours.Outline(0.2f));
        Assert.Equal(1f, BubbleColours.Outline(0f));
    }
}
