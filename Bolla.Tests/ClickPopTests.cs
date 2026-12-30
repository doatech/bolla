using System.Numerics;
using Bolla.Core;

namespace Bolla.Tests;

public class ClickPopTests
{
    [Fact]
    public void ShrinksSpringsBackAndEndsExactlyAsBefore()
    {
        var pop = new ClickPop();
        pop.Start(10);
        Assert.Equal(Vector2.One, pop.At(10));
        var sizes = Enumerable.Range(0, 231).Select(ms => pop.At(10 + ms / 1000.0)).ToList();
        Assert.True(sizes.Min(size => size.X) is < 0.97f and > 0.9f);
        Assert.True(sizes.Min(size => size.Y) is < 0.9f and > 0.8f);
        Assert.True(sizes.Max(size => size.Y) is > 1.02f and < 1.1f);
        // Smooth: no jump from one frame to the next, even at 1000 frames a second.
        for (var i = 1; i < sizes.Count; i++) Assert.True(Vector2.Distance(sizes[i], sizes[i - 1]) < 0.006f);
        Assert.Equal(Vector2.One, pop.At(10 + ClickPop.Length));
        Assert.Equal(Vector2.One, pop.At(500));
        Assert.InRange(ClickPop.Length, 0.15, 0.25);
    }

    [Fact]
    public void ASecondClickStartsItAgain()
    {
        var pop = new ClickPop();
        pop.Start(1);
        pop.Start(1.1);
        Assert.Equal(pop.At(1.16), Later(1.16));
        static Vector2 Later(double now)
        {
            var other = new ClickPop();
            other.Start(1.1);
            return other.At(now);
        }
    }
}
