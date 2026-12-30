using System.Numerics;

namespace Bolla.Core;

// How large a banner is kept, by how large it is shown. In steps, so that it isn't made again with every pixel a window gets wider or a picture is zoomed.
public static class BannerSize
{
    // Its height, as a share of its width. A wide window has it lower.
    public const float Ratio = 0.42f;
    // The last step is for the picture as it came.
    public const int Steps = 3;

    // width: of its box, in pixels of the screen.
    public static int Step(float width, PictureFrame? frame) =>
        (width * (frame?.Zoom ?? PictureFrame.Smallest) / PictureFrame.Smallest) switch { <= 640f => 1, <= 1024f => 2, _ => Steps };

    // The size of the largest box of a step.
    public static Vector2 Enough(int step) => new Vector2(1f, Ratio) * (step switch { 1 => 640f, 2 => 1024f, _ => float.PositiveInfinity });
}
