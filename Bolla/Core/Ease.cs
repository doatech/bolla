using System;

namespace Bolla.Core;

// For what moves from one place or look to another: it starts and ends gently.
public static class Ease
{
    // amount: how much of the time is over, 0 to 1. Anything beyond counts as the end that is nearer.
    public static float InOut(double amount)
    {
        var t = (float)Math.Clamp(amount, 0, 1);
        return t * t * (3f - 2f * t);
    }
}
