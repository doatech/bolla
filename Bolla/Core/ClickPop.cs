using System;
using System.Numerics;

namespace Bolla.Core;

// How a bubble answers a click: it shrinks a little and springs back, a bit flatter on the way in and a bit taller on the way out.
// Depends only on time, not on the frame rate.
public sealed class ClickPop
{
    public const double Length = 0.23;

    // Of its normal width and height.
    private static readonly (double At, Vector2 Size)[] Steps =
    [
        (0, Vector2.One),
        (0.06, new Vector2(0.95f, 0.87f)),
        (0.13, new Vector2(1.01f, 1.05f)),
        (0.18, new Vector2(1.012f, 0.985f)),
        (Length, Vector2.One),
    ];

    private double since = double.NegativeInfinity;

    public void Start(double now) => since = now;

    public Vector2 At(double now)
    {
        var t = now - since;
        for (var i = 1; i < Steps.Length; i++)
        {
            var (from, to) = (Steps[i - 1], Steps[i]);
            if (t >= to.At) continue;
            return Vector2.Lerp(from.Size, to.Size, Ease.InOut((t - from.At) / (to.At - from.At)));
        }
        return Vector2.One;
    }
}
