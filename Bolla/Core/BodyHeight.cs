using System;
using System.Collections.Generic;

namespace Bolla.Core;

// A character as it is drawn. In yalms, foot to head: Drawn with everything other plugins do to it, Natural as the game knows it, or as
// the model is made for someone of another race than the game knows them by (OtherRace). Scaled: with another height, or the whole body
// larger or smaller. Standing: not sitting, lying or riding. Kind: the race and sex that are drawn.
public readonly record struct DrawnBody(float Drawn, float Natural, bool OtherRace, bool Scaled, bool Standing, int Kind);

// The game keeps a name at a height that it takes from the race, the size and the mount. What other plugins change only shows in the
// drawing: another race or height, a scaled body. This moves the height by as much. It takes the lengths of the bones and not where the
// head is, so that nobody's bubble goes up and down with their animation.
public sealed class BodyHeight
{
    // Ignored: an animation may stretch a bone, and then nobody's bubble should move.
    private const float Ignored = 0.12f, Learn = 0.002f, LeastRoom = 0.1f, MostRoom = 1.2f, Smallest = 0.1f, Largest = 20f;

    public const int Kinds = 32;
    // From the head to the name, seen on those who are drawn with their own race. [Kinds] is anyone's. 0 when not seen yet.
    private readonly float[] rooms = new float[Kinds + 1];

    // standing: where this player's name was when they last stood, 0 when they were not seen standing.
    public float Above(float name, in DrawnBody body, ref float standing)
    {
        if (body.Standing) standing = name;
        if (!(body.Natural is > Smallest and < Largest && body.Drawn is > Smallest and < Largest)) return name;
        var known = body.Kind is >= 0 and < Kinds;
        if (!body.OtherRace)
        {
            if (body.Standing && name - body.Natural is > LeastRoom and < MostRoom and var room)
            {
                See(ref rooms[Kinds], room);
                if (known) See(ref rooms[body.Kind], room);
            }
            var by = body.Drawn - body.Natural;
            return body.Scaled || MathF.Abs(by) > Ignored ? name + by : name;
        }
        // How far a seat or a mount moves someone is only in the name's height.
        if (standing == 0f) return name;
        var usual = known && rooms[body.Kind] > 0f ? rooms[body.Kind] : rooms[Kinds] > 0f ? rooms[Kinds] : 0.45f;
        return body.Drawn + usual + (name - standing);
    }

    private static void See(ref float room, float seen) => room += room > 0f ? (seen - room) * Learn : seen;

    // The bones whose distances to their parents make up the height: from the head and from the foot to where the two meet.
    // Null when they don't.
    public static int[]? Bones(ReadOnlySpan<short> parents, int head, int foot)
    {
        var (up, down) = (Path(parents, head), Path(parents, foot));
        var top = up.FindIndex(down.Contains);
        return top < 0 ? null : [.. up.GetRange(0, top), .. down.GetRange(0, down.IndexOf(up[top]))];
    }

    private static List<int> Path(ReadOnlySpan<short> parents, int bone)
    {
        var path = new List<int>();
        for (; bone >= 0 && bone < parents.Length && path.Count < parents.Length; bone = parents[bone]) path.Add(bone);
        return path;
    }
}
