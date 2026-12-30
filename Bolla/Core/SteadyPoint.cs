using System;
using System.Numerics;

namespace Bolla.Core;

// Backlash follower per axis: ignores movement within Radius of the output, then drags the output along
// at exactly Radius behind. No time constant, so it behaves the same at any frame rate.
public sealed class SteadyPoint
{
    public const float Radius = 1.25f; // pixels

    private bool seeded;

    public Vector2 Value { get; private set; }

    public Vector2 Update(Vector2 raw)
    {
        Value = seeded ? new Vector2(Follow(Value.X, raw.X), Follow(Value.Y, raw.Y)) : raw;
        seeded = true;
        return Value;
    }

    private static float Follow(float output, float raw)
    {
        var delta = raw - output;
        return MathF.Abs(delta) <= Radius ? output : raw - MathF.CopySign(Radius, delta);
    }
}
