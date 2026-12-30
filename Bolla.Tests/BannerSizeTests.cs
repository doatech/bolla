using System.Numerics;
using Bolla.Core;

namespace Bolla.Tests;

public class BannerSizeTests
{
    // As Pictures does it: whatever is left has to be at least as large as it is shown, unless it came smaller.
    [Fact]
    public void NeverSmallerThanShown()
    {
        var random = new Random(3);
        for (var i = 0; i < 20_000; i++)
        {
            var came = new Vector2(random.Next(1, 2049), random.Next(1, 2049));
            var (width, zoom) = (random.Next(200, 2600), random.Next(100, 301));
            var enough = BannerSize.Enough(BannerSize.Step(width, new PictureFrame(zoom)));
            var kept = came;
            while (MathF.Floor(kept.X / 2f) >= enough.X && MathF.Floor(kept.Y / 2f) >= enough.Y) kept = new(MathF.Floor(kept.X / 2f), MathF.Floor(kept.Y / 2f));
            if (kept == came) continue;
            Assert.True(kept.X >= width * zoom / 100f && kept.Y >= width * BannerSize.Ratio * zoom / 100f, $"{came} kept as {kept} for {width} at {zoom} %");
        }
    }

    [Fact]
    public void ANormalWindowTakesAQuarter()
    {
        var enough = BannerSize.Enough(BannerSize.Step(580f, null));
        Assert.True(640f >= enough.X && 640f >= enough.Y && 320f < enough.X);
    }

    [Fact]
    public void EveryStepIsReached() =>
        Assert.Equal([1, 1, 2, 2, BannerSize.Steps, BannerSize.Steps], new[] { (580f, 100), (640f, 100), (641f, 100), (400f, 250), (580f, 200), (1200f, 100) }.Select(shown => BannerSize.Step(shown.Item1, new PictureFrame(shown.Item2))));
}
