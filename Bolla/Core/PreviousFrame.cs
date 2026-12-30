using System.Numerics;

namespace Bolla.Core;

// Hands back where something was one frame ago. In a recording of the player's own character, its position was one frame
// ahead of the camera and the name plate. That it is the same for other players is assumed, not measured.
public sealed class PreviousFrame
{
    private Vector3 last;
    private int? lastFrame;

    // Without a value from the frame just before, for example the first time, this is the newest one.
    public Vector3 Update(Vector3 newest, int frame)
    {
        var before = lastFrame == frame - 1 ? last : newest;
        (last, lastFrame) = (newest, frame);
        return before;
    }
}
