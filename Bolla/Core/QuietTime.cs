namespace Bolla.Core;

// Unknown: there can't be any now, or it is too early to say.
public enum BubblesNear { Unknown, None, Some }

// Whether to tell the player that there are no bubbles near: only after a while without one, so that it doesn't come and go with the players,
// and so that the server has been asked about those around first. Until then it stays as it was.
public sealed class QuietTime
{
    internal const long DelayMs = 8000;

    private long? since;
    private BubblesNear now;

    // expected: bubbles could show now, and the server answers.
    public BubblesNear Update(bool expected, bool anyone, long time)
    {
        if (!expected || anyone)
        {
            since = null;
            return now = expected ? BubblesNear.Some : BubblesNear.Unknown;
        }
        since ??= time;
        return time - since >= DelayMs ? now = BubblesNear.None : now;
    }
}
