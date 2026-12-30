using System;
using System.Numerics;

namespace Bolla.Core;

// Which part of a picture shows in its circle or banner. Zoom in percent of the smallest size that fills it. X and Y in thousandths, from
// one end of the picture to the other: whatever the shape of picture and frame, it never shows anything beside the picture.
public sealed record PictureFrame(int Zoom = PictureFrame.Smallest, int X = PictureFrame.Middle, int Y = PictureFrame.Middle)
{
    public const int Smallest = 100, Largest = 300, Middle = 500, End = 1000;

    // Null when it is what a picture without a frame shows.
    internal static PictureFrame? Normalized(PictureFrame? frame, string picture)
    {
        if (frame is null || picture.Length == 0) return null;
        var kept = new PictureFrame(Math.Clamp(frame.Zoom, Smallest, Largest), Math.Clamp(frame.X, 0, End), Math.Clamp(frame.Y, 0, End));
        return kept == new PictureFrame() ? null : kept;
    }

    // The part of the picture that fills a box of any shape, in shares of its width and height.
    public static (Vector2 From, Vector2 To) Part(Vector2 picture, Vector2 box, PictureFrame? frame)
    {
        if (picture.X <= 0f || picture.Y <= 0f) return (Vector2.Zero, Vector2.One);
        var ratio = box.X / box.Y / (picture.X / picture.Y);
        var keep = ratio < 1f ? new Vector2(ratio, 1f) : new Vector2(1f, 1f / ratio);
        if (frame is null) return ((Vector2.One - keep) / 2f, (Vector2.One + keep) / 2f);
        keep /= frame.Zoom / (float)Smallest;
        var from = (Vector2.One - keep) * new Vector2(frame.X, frame.Y) / End;
        return (from, from + keep);
    }

    // After it was dragged this far, in the units of the box. The picture stays under the mouse.
    public PictureFrame Dragged(Vector2 by, Vector2 picture, Vector2 box)
    {
        var (from, to) = Part(picture, box, this);
        var left = (Vector2.One - (to - from)) / (to - from) * box;
        return this with { X = Along(X, by.X, left.X), Y = Along(Y, by.Y, left.Y) };
    }

    private static int Along(int at, float by, float left) => left < 0.5f ? at : Math.Clamp((int)MathF.Round(at - by / left * End), 0, End);
}
