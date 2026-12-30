using System;
using System.Numerics;
using Bolla.Core;
using Xunit;

namespace Bolla.Tests;

public class PictureFrameTests
{
    private const string Link = "https://i.postimg.cc/AbCdE123/picture.png";
    private static readonly Vector2 Wide = new(600f, 200f), Box = new(100f, 100f);

    [Fact]
    public void Without_a_frame_the_middle_shows()
    {
        AssertClose((new Vector2(1f / 3f, 0f), new Vector2(2f / 3f, 1f)), PictureFrame.Part(Wide, Box, null));
        AssertClose(PictureFrame.Part(Wide, Box, null), PictureFrame.Part(Wide, Box, new PictureFrame()));
        Assert.Null(new Profile { Avatar = Link, AvatarFrame = new PictureFrame() }.Normalized().AvatarFrame);
    }

    [Fact]
    public void Shows_nothing_beside_the_picture_and_never_stretches_it()
    {
        var random = new Random(7);
        for (var i = 0; i < 5_000; i++)
        {
            var picture = new Vector2(random.Next(1, 2048), random.Next(1, 2048));
            var box = new Vector2(random.Next(1, 900), random.Next(1, 900));
            var frame = new PictureFrame(random.Next(100, 301), random.Next(0, 1001), random.Next(0, 1001));
            for (var drag = 0; drag < 2; drag++, frame = frame.Dragged(new Vector2(random.Next(-900, 900), random.Next(-900, 900)), picture, box))
            {
                var (from, to) = PictureFrame.Part(picture, box, frame);
                Assert.True(from.X >= -1e-5f && from.Y >= -1e-5f && to.X <= 1f + 1e-5f && to.Y <= 1f + 1e-5f && to.X > from.X && to.Y > from.Y, $"{picture} {box} {frame}");
                var shown = (to - from) * picture;
                Assert.Equal(1.0, shown.X / shown.Y / (box.X / box.Y), 2);
            }
        }
    }

    [Fact]
    public void Follows_the_mouse()
    {
        // At twice its size it is 600 wide: 500 more than the box, and 100 more in height.
        var frame = new PictureFrame(200);
        Assert.Equal(new PictureFrame(200, 400, 250), frame.Dragged(new Vector2(50f, 25f), Wide, Box));
        Assert.Equal(new PictureFrame(200, 0, 1000), frame.Dragged(new Vector2(9000f, -9000f), Wide, Box));
        // Without a zoom this one can only go sideways.
        Assert.Equal(new PictureFrame(100, 250, 500), new PictureFrame().Dragged(new Vector2(50f, 25f), Wide, Box));
    }

    [Fact]
    public void Takes_no_frame_that_the_server_refuses()
    {
        var profile = new Profile { Avatar = Link, Banner = "nothing", AvatarFrame = new(9000, -5, 2000), BannerFrame = new(200, 1, 2) }.Normalized();
        Assert.Equal((new PictureFrame(300, 0, 1000), null), (profile.AvatarFrame, profile.BannerFrame));
    }

    private static void AssertClose((Vector2 From, Vector2 To) a, (Vector2 From, Vector2 To) b) =>
        Assert.True(Vector2.Distance(a.From, b.From) + Vector2.Distance(a.To, b.To) < 1e-5f);
}
