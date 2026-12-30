using System;
using static Bolla.Core.Oklch;

namespace Bolla.Core;

public enum Vibe { Pastel, Bold, Monochrome, Neon, Sunset, Earthy }

// Random colours that go together. A vibe says how light and how colourful they are, and how far apart on the colour wheel.
// Worked out in OKLCH (lightness, chroma, hue), where the same numbers look equally light and strong in every hue.
public sealed class Surprise(Random random)
{
    // Steps of this size never come back to a hue that was just there, and cover the wheel evenly however often one rolls.
    private const double GoldenAngle = 137.508;

    private double turn = random.NextDouble() * 360.0;
    private Vibe? last;

    // Without a vibe any of them, but not the same one twice in a row.
    public Theme Next(Vibe? wanted = null)
    {
        var vibe = wanted ?? Another();
        last = vibe;
        turn = (turn + GoldenAngle + Between(-12.0, 12.0)) % 360.0;
        // Dark yellow is brown and dark lime is olive, so the strong dark vibes keep to the part of the wheel without them. The others have all of it.
        var (from, to) = vibe switch { Vibe.Bold => (150.0, 395.0), Vibe.Neon => (200.0, 355.0), _ => (0.0, 720.0) };
        var hue = vibe is Vibe.Bold or Vibe.Neon ? from + (to - from) * turn / 360.0 : turn + 180.0;
        // The second colour is a neighbour of the first: from one side of the wheel to the other, a fade goes through grey.
        var apart = (random.Next(2) == 0 ? -1.0 : 1.0) * Between(35.0, 75.0);
        var near = hue + apart < from || hue + apart > to ? hue - apart : hue + apart;
        var opposite = hue + 180.0 + Between(-30.0, 30.0);
        switch (vibe)
        {
            case Vibe.Pastel:
                return new(Colour(0.50, 0.15, near), Colour(Between(0.91, 0.95), Between(0.035, 0.055), hue), Colour(0.985, 0.008, hue), Colour(Between(0.84, 0.89), Between(0.06, 0.09), near));
            case Vibe.Bold:
                return new(Colour(0.87, 0.16, opposite), Colour(Between(0.45, 0.51), Between(0.17, 0.23), hue), BackgroundEnd: Colour(Between(0.30, 0.38), Between(0.14, 0.19), near));
            case Vibe.Monochrome:
                var strength = Between(0.0, 0.05);
                return random.Next(2) == 0
                    ? new(Colour(0.40, strength * 1.6, hue), Colour(0.97, strength * 0.3, hue), BackgroundEnd: Colour(Between(0.80, 0.86), strength, hue))
                    : new(Colour(0.88, strength * 1.2, hue), Colour(Between(0.36, 0.42), strength, hue), BackgroundEnd: Colour(Between(0.15, 0.19), strength * 0.6, hue));
            case Vibe.Neon:
                return new(Colour(0.84, 0.21, opposite), Colour(0.17, 0.035, hue), BackgroundEnd: Colour(Between(0.31, 0.37), Between(0.15, 0.20), near), NameColor: Colour(0.86, 0.17, near));
            case Vibe.Sunset:
                // Always from a purple or pink sky down to a red or orange one.
                var dusk = turn / 360.0;
                return new(Colour(0.88, 0.14, 70.0 + 30.0 * dusk), Colour(Between(0.32, 0.40), 0.14, 285.0 + 50.0 * dusk), BackgroundEnd: Colour(Between(0.50, 0.54), 0.17, 15.0 + 35.0 * dusk));
            default:
                // Wood, sand, moss and clay.
                var (earth, other) = (40.0 + 95.0 * turn / 360.0, 40.0 + 95.0 * random.NextDouble());
                return random.Next(2) == 0
                    ? new(Colour(0.45, 0.09, other), Colour(Between(0.92, 0.95), 0.025, earth), Colour(0.98, 0.010, earth), Colour(Between(0.80, 0.86), 0.055, other))
                    : new(Colour(0.84, 0.09, other), Colour(Between(0.36, 0.42), 0.05, earth), BackgroundEnd: Colour(Between(0.22, 0.27), 0.035, other));
        }
    }

    private Vibe Another()
    {
        var all = Enum.GetValues<Vibe>().Length;
        return last is { } before ? (Vibe)(((int)before + random.Next(1, all)) % all) : (Vibe)random.Next(all);
    }

    private double Between(double from, double to) => from + (to - from) * random.NextDouble();
}
