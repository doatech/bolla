using Bolla.Core;

namespace Bolla.Tests;

public class ShrinkTests
{
    // One colour stays that colour, at every size and up to the edge.
    [Theory]
    [InlineData(80, 32)]
    [InlineData(93, 37)]
    [InlineData(320, 128)]
    [InlineData(400, 160)]
    public void AnEvenPictureStaysTheSame(int width, int height)
    {
        var picture = Picture(320, 128, (_, _) => 200);
        var small = Shrink.To(picture, 320, 128, width, height);
        Assert.Equal(width * height * 4, small.Length);
        for (var i = 0; i < small.Length; i++) Assert.InRange(small[i], (i % 4 == 3 ? 200 : 40) - 1, (i % 4 == 3 ? 200 : 40) + 1);
    }

    // The colour of a letter does not mix with what is hidden around it, and it stays where it was.
    [Fact]
    public void EdgesAreClean()
    {
        var picture = Picture(320, 128, (x, y) => x is >= 80 and < 240 && y is >= 32 and < 96 ? (byte)255 : (byte)0);
        for (var i = 0; i < picture.Length; i += 4)
            if (picture[i + 3] == 0) picture[i] = 255;
        var small = Shrink.To(picture, 320, 128, 80, 32);
        for (var i = 0; i < small.Length; i += 4)
        {
            var (x, y) = (i / 4 % 80, i / 4 / 80);
            var inside = x is >= 20 and < 60 && y is >= 8 and < 24;
            Assert.True(inside ? small[i + 3] > 235 : small[i + 3] < 20, $"{x}, {y}: {small[i + 3]}");
            if (inside) Assert.InRange(small[i], 38, 42);
        }
    }

    private static byte[] Picture(int width, int height, Func<int, int, byte> alpha)
    {
        var picture = new byte[width * height * 4];
        for (var i = 0; i < picture.Length; i++) picture[i] = i % 4 == 3 ? alpha(i / 4 % width, i / 4 / width) : (byte)40;
        return picture;
    }
}
