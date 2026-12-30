using System;

namespace Bolla.Core;

// How a bubble looks at one moment. Size: 1 is its normal size. Open: from only the picture (0) to as wide as the name needs (1).
// Name: how visible the name is. Glow: the golden shine while it appears. Drop: how far it has gone down towards the head, up to 1.
public readonly record struct BubbleLook(float Alpha, float Size, float Open, float Name, float Glow, float Drop = 0f)
{
    public static readonly BubbleLook Hidden = new(0f, 0f, 0f, 0f, 0f), Settled = new(1f, 1f, 1f, 1f, 0f);
}

// When the bubble above one player shows, and how it pops up and goes away. Depends only on time, not on the frame rate.
public sealed class BubbleMotion
{
    // Gone only this much further out than where it appeared, so it can't flicker for someone standing at the edge.
    public const float LeaveMargin = 1.5f;
    // Leaving is the other way round: it closes over the name until only the picture is left, which then goes down. The two overlap a little.
    private const double Closing = 0.2, Overlap = 0.05, Falling = 0.24, Rising = 0.2;

    // Faint and small; the picture alone; the name rolls out; a little too wide; settled.
    private static readonly (double At, BubbleLook Look)[] Appearing =
    [
        (0, new BubbleLook(0.25f, 0.76f, 0f, 0f, 1f)),
        (0.07, new BubbleLook(0.8f, 1f, 0f, 0f, 1f)),
        (0.13, new BubbleLook(1f, 1f, 0.55f, 0.3f, 0.8f)),
        (0.2, new BubbleLook(1f, 1f, 1.05f, 1f, 0.45f)),
        (0.33, BubbleLook.Settled),
    ];

    private bool shown;
    private double since = double.NegativeInfinity;
    private BubbleLook from = BubbleLook.Hidden;
    // The step of Appearing it began with.
    private int first = 1;

    public BubbleLook Look { get; private set; } = BubbleLook.Hidden;

    // Only then does it take the mouse.
    public bool Clickable => shown && Look.Alpha > 0.6f;

    // reduced: there or gone at once, without the way in between.
    public BubbleLook Update(float distance, float maxDistance, double now, bool reduced = false)
    {
        var inRange = distance <= (shown ? maxDistance + LeaveMargin : maxDistance);
        if (inRange != shown)
        {
            // Turned round half-way: go on from how it looks now.
            var current = At(now);
            from = inRange && current.Alpha <= 0f ? Appearing[0].Look : current;
            (shown, since) = (inRange, now);
            // One that is still partly open opens from there, instead of closing first.
            for (first = 1; inRange && first < Appearing.Length - 1 && Appearing[first].Look.Open < from.Open;) first++;
        }
        if (reduced) since = double.NegativeInfinity;
        return Look = At(now);
    }

    private BubbleLook At(double now)
    {
        var t = now - since;
        return shown ? Arriving(t) : Leaving(t);
    }

    private BubbleLook Arriving(double t)
    {
        var drop = from.Drop * (1f - Ease.InOut(t / Rising));
        t += Appearing[first - 1].At;
        for (var i = first; i < Appearing.Length; i++)
        {
            var (start, end) = (Appearing[i - 1].At, Appearing[i].At);
            if (t < end) return Blend(i == first ? from : Appearing[i - 1].Look, Appearing[i].Look, (t - start) / (end - start)) with { Drop = drop };
        }
        return BubbleLook.Settled with { Drop = drop };
    }

    private BubbleLook Leaving(double t)
    {
        // Less to close takes less time.
        var closing = Closing * Math.Min(1f, from.Open);
        var fallen = (float)Math.Clamp((t - Math.Max(0, closing - Overlap)) / Falling, 0, 1);
        if (fallen >= 1f) return BubbleLook.Hidden;
        var left = closing > 0 ? 1f - Ease.InOut(t / closing) : 0f;
        // Faster and faster, and visible for most of the way.
        var fall = fallen * fallen;
        return new BubbleLook(from.Alpha * (1f - Ease.InOut((fallen - 0.6) * 2.5)), from.Size * (1f - 0.55f * fall), from.Open * left, from.Name * left,
            from.Glow * (1f - Ease.InOut(t / Closing)), from.Drop + (1f - from.Drop) * fall);
    }

    private static BubbleLook Blend(BubbleLook a, BubbleLook b, double amount)
    {
        var t = Ease.InOut(amount);
        float Mix(float x, float y) => x + (y - x) * t;
        return new BubbleLook(Mix(a.Alpha, b.Alpha), Mix(a.Size, b.Size), Mix(a.Open, b.Open), Mix(a.Name, b.Name), Mix(a.Glow, b.Glow));
    }
}
