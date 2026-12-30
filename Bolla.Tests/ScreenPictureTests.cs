using Bolla.Core;

namespace Bolla.Tests;

public class ScreenPictureTests
{
    // Each pixel is 0xCCRR00: its column and its row. The rows are longer than the picture is wide, as they come from the graphics card.
    private static ScreenPicture Picture(int width, int height)
    {
        var pitch = width * 4 + 12;
        var bytes = new byte[pitch * height];
        Array.Fill(bytes, (byte)0xEE);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++) (bytes[y * pitch + x * 4], bytes[y * pitch + x * 4 + 1], bytes[y * pitch + x * 4 + 2]) = (0, (byte)y, (byte)x);
        }
        return new(width, height, pitch, bytes);
    }

    [Fact]
    public void ThePixelIsInTheMiddle()
    {
        var colours = new uint[9];
        Picture(8, 6).Around(3, 2, 3, colours);
        Assert.Equal([0x020100, 0x030100, 0x040100, 0x020200, 0x030200, 0x040200, 0x020300, 0x030300, 0x040300], colours);
    }

    [Fact]
    public void TheEdgeGoesOnBeyondThePicture()
    {
        var colours = new uint[9];
        Picture(8, 6).Around(0, 0, 3, colours);
        Assert.Equal([0x000000, 0x000000, 0x010000, 0x000000, 0x000000, 0x010000, 0x000100, 0x000100, 0x010100], colours);
        Picture(8, 6).Around(8, 6, 3, colours);
        Assert.All(colours, colour => Assert.Equal(0x070500u, colour));
    }
}
