using System;

namespace Bolla.Core;

// The glow around a bubble the mouse is on, which shows that it can be clicked: it comes softly, gets a little weaker and stronger, and goes again.
// Depends only on time, not on the frame rate.
public sealed class HoverGlow
{
    private const double Coming = 0.2, Going = 0.25, Breath = 2.6;
    private const float Weakest = 0.45f;

    private bool on;
    private double since = double.NegativeInfinity;
    private float from;

    // From 0 to 1.
    public float Strength { get; private set; }

    // reduced: there or gone at once, and always as strong.
    public float Update(bool wanted, double now, bool reduced = false)
    {
        // Turned round half-way: go on from how it is now.
        if (wanted != on) (from, on, since) = (Strength, wanted, now);
        if (reduced) since = now - Breath;
        var to = !on ? 0f : reduced ? 1f : Weakest + (1f - Weakest) * (0.5f + 0.5f * (float)Math.Cos((now - since) / Breath * Math.Tau));
        return Strength = from + (to - from) * Ease.InOut((now - since) / (on ? Coming : Going));
    }
}
