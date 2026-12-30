using System;

namespace Bolla.Core;

// How far a bubble has grown into its card. Grown: from the bubble (0) to the card (1), and a little beyond on the way there.
// Rest: how visible what only the card has is, such as the status.
public readonly record struct CardLook(float Grown, float Rest)
{
    public static readonly CardLook Closed = new(0f, 0f), Open = new(1f, 1f);
}

// How the card opens from its bubble and closes into it again, in the manner of BubbleMotion. Depends only on time, not on the frame rate.
// The window opens and closes in the same way. beyond: how much too large it gets.
public sealed class CardMotion(float beyond = 0.04f)
{
    // Grows a little too large, and settles.
    private const double Growing = 0.16, Settling = 0.1, Closing = 0.18;

    private bool open;
    private double since = double.NegativeInfinity;
    private CardLook from = CardLook.Closed;

    public CardLook Look { get; private set; } = CardLook.Closed;

    // reduced: open or closed at once, without the way in between.
    public CardLook Update(bool wanted, double now, bool reduced = false)
    {
        // Turned round half-way: go on from how it looks now.
        if (wanted != open) (from, open, since) = (At(now), wanted, now);
        if (reduced) since = double.NegativeInfinity;
        return Look = At(now);
    }

    private CardLook At(double now)
    {
        var t = now - since;
        if (!open)
        {
            // What only the card has is gone first.
            return new CardLook(from.Grown * (1f - Ease.InOut(t / Closing)), from.Rest * (1f - Ease.InOut(t / (Closing * 0.6))));
        }
        // Less to grow takes less time, and goes less far beyond.
        var left = MathF.Max(0f, 1f - from.Grown);
        var (growing, largest) = (Growing * left, MathF.Max(from.Grown, 1f + beyond * left));
        if (t >= growing + Settling) return CardLook.Open;
        var grown = t < growing ? Mix(from.Grown, largest, Ease.InOut(t / growing)) : Mix(largest, 1f, Ease.InOut((t - growing) / Settling));
        return new CardLook(grown, Mix(from.Rest, 1f, Ease.InOut((t - growing * 0.4) / (growing * 0.6 + Settling))));
    }

    private static float Mix(float a, float b, float t) => a + (b - a) * t;
}
