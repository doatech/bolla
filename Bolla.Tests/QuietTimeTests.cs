using Bolla.Core;

namespace Bolla.Tests;

public class QuietTimeTests
{
    [Fact]
    public void SaysSoOnlyAfterAWhileWithoutABubble()
    {
        var quiet = new QuietTime();
        Assert.Equal(BubblesNear.Unknown, quiet.Update(true, false, 1000));
        Assert.Equal(BubblesNear.Unknown, quiet.Update(true, false, 999 + QuietTime.DelayMs));
        Assert.Equal(BubblesNear.None, quiet.Update(true, false, 1000 + QuietTime.DelayMs));

        // At once with a bubble. When that is gone, the wait starts again.
        Assert.Equal(BubblesNear.Some, quiet.Update(true, true, 20_000));
        Assert.Equal(BubblesNear.Some, quiet.Update(true, false, 20_250));
        Assert.Equal(BubblesNear.Some, quiet.Update(true, false, 20_249 + QuietTime.DelayMs));
        Assert.Equal(BubblesNear.None, quiet.Update(true, false, 20_250 + QuietTime.DelayMs));
    }

    [Fact]
    public void DoesNotGuessWhileThereCanBeNone()
    {
        var quiet = new QuietTime();
        quiet.Update(true, true, 1000);
        Assert.Equal(BubblesNear.Unknown, quiet.Update(false, false, 1250));
        Assert.Equal(BubblesNear.Unknown, quiet.Update(false, true, 1500));
        Assert.Equal(BubblesNear.Unknown, quiet.Update(true, false, 1750));
        Assert.Equal(BubblesNear.None, quiet.Update(true, false, 1750 + QuietTime.DelayMs));
    }
}
