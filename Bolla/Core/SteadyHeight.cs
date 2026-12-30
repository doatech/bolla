using System;

namespace Bolla.Core;

// Where a head is above its character, without the small movements: breathing and the bob of running. Follows large changes (sitting,
// mounting) at once. A small one that lasts, such as a character that was made a little taller, moves the average, which is followed slowly.
public sealed class SteadyHeight
{
    // In yalms. Above Large it can't be a bob. Above Deadband it isn't one when it stays there for longer than a step, HoldTime.
    private const float Large = 0.3f, Deadband = 0.12f, Drift = 0.025f;
    // In seconds. FollowTime and SettleTime: how long it goes on after a large change and after the average moved.
    private const float TimeConstant = 0.08f, AverageTime = 1.5f, HoldTime = 0.25f, FollowTime = 0.5f, SettleTime = 5f;

    private float target, average;
    private float off, follow, settle;
    private bool seeded;

    public float Value { get; private set; }

    // measured = null when there is no new measurement this frame; the value keeps easing to the last target.
    public float Update(float? measured, float deltaTime)
    {
        deltaTime = MathF.Max(0f, deltaTime);
        if (measured is { } m)
        {
            if (!seeded)
            {
                seeded = true;
                target = average = Value = m;
                return Value;
            }
            Aim(m, deltaTime);
        }
        if (!seeded) return Value;

        Value += (target - Value) * Eased(deltaTime, TimeConstant);
        return Value;
    }

    private void Aim(float m, float deltaTime)
    {
        var by = m - average;
        // Counts up while it is too high, and down while it is too low.
        off = MathF.Abs(by) <= Deadband ? 0f : (off * by > 0f ? off : 0f) + MathF.CopySign(deltaTime, by);
        if (MathF.Abs(by) > Large || MathF.Abs(off) > HoldTime) (follow, settle, off) = (FollowTime, 0f, 0f);
        if (follow > 0f)
        {
            follow -= deltaTime;
            target = average = m;
            return;
        }
        average += by * Eased(deltaTime, AverageTime);
        settle -= deltaTime;
        if (MathF.Abs(average - target) > Drift) settle = SettleTime;
        if (settle > 0f) target = average;
    }

    private static float Eased(float deltaTime, float time) => 1f - MathF.Exp(-deltaTime / time);
}
