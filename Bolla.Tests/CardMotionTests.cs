using Bolla.Core;

namespace Bolla.Tests;

public class CardMotionTests
{
    [Fact]
    public void GrowsALittleTooLargeAndSettles()
    {
        var motion = new CardMotion();
        Assert.Equal(CardLook.Closed, motion.Update(false, 0));
        Assert.Equal(CardLook.Closed, motion.Update(true, 1));
        var largest = 0f;
        for (var t = 1.0; t < 1.27; t += 0.001) largest = MathF.Max(largest, motion.Update(true, t).Grown);
        Assert.Equal(1.04f, largest, 3);
        Assert.Equal(CardLook.Open, motion.Update(true, 1.27));
    }

    [Fact]
    public void ClosesWithoutGoingBeyondTheBubble()
    {
        var motion = new CardMotion();
        motion.Update(true, 0);
        var last = motion.Update(true, 1);
        Assert.Equal(last, motion.Update(false, 1));
        for (var t = 1.0; t < 1.19; t += 0.001)
        {
            var look = motion.Update(false, t);
            Assert.True(look.Grown <= last.Grown && look.Rest <= last.Rest && look is { Grown: >= 0f, Rest: >= 0f });
            last = look;
        }
        Assert.Equal(CardLook.Closed, last);
    }

    [Fact]
    public void WithReducedMotionItIsOpenOrClosedAtOnce()
    {
        var motion = new CardMotion();
        Assert.Equal(CardLook.Open, motion.Update(true, 0, reduced: true));
        Assert.Equal(CardLook.Closed, motion.Update(false, 1, reduced: true));
        motion.Update(true, 2);
        Assert.Equal(CardLook.Open, motion.Update(true, 2.05, reduced: true));
        motion.Update(false, 3);
        Assert.Equal(CardLook.Closed, motion.Update(false, 3.05, reduced: true));
    }

    // From every moment of either way, also for one that has turned round before.
    [Fact]
    public void TurningRoundHalfWayDoesNotJump()
    {
        for (var first = 0.0; first < 0.3; first += 0.01)
        {
            for (var second = 0.0; second < 0.25; second += 0.01)
            {
                var motion = new CardMotion();
                motion.Update(true, 0);
                var opening = motion.Update(true, first);
                Assert.Equal(opening, motion.Update(false, first));
                var closing = motion.Update(false, first + second);
                Assert.Equal(closing, motion.Update(true, first + second));
                var last = closing;
                for (var t = 0.001; t < 0.3; t += 0.001)
                {
                    var look = motion.Update(true, first + second + t);
                    Assert.True(MathF.Abs(look.Grown - last.Grown) < 0.02f && look.Rest >= last.Rest, $"{first} {second} {t}");
                    last = look;
                }
                Assert.Equal(CardLook.Open, last);
            }
        }
    }
}
