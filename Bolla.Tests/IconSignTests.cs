using System.Numerics;
using Bolla.Core;

namespace Bolla.Tests;

public class IconSignTests
{
    [Fact]
    public void TheShadowDoesNotCount()
    {
        // A sign of 20 by 10 in the upper left, and a black shadow that goes on below it.
        var middle = IconSign.Middle(Icon((x, y) => x is >= 4 and < 24 && y is >= 2 and < 12 ? (byte)220 : (byte)0, (x, y) => x is >= 2 and < 28 && y < 30), 40, 40);
        AssertClose(new Vector2(14f, 7f) / 40f, middle);
    }

    [Fact]
    public void TheHeavySideCountsMore()
    {
        // A triangle that stands on its tip: its middle is above that of the box around it.
        var middle = IconSign.Middle(Icon((x, y) => y is >= 5 and < 35 && Math.Abs(x + 0.5f - 20f) < (35 - y) / 2f ? (byte)255 : (byte)0, (_, _) => false), 40, 40);
        AssertClose(new Vector2(20f, 15f) / 40f, middle);
    }

    [Fact]
    public void HolesAndGapsAreFilled()
    {
        // Two bars side by side, with nothing between them.
        var middle = IconSign.Middle(Icon((x, y) => x is >= 10 and < 13 or >= 27 and < 30 && y is >= 10 and < 20 ? (byte)200 : (byte)0, (_, _) => false), 40, 40);
        Assert.NotNull(middle);
        Assert.InRange(middle.Value.X, 0.25f, 0.75f);
    }

    [Fact]
    public void NothingBrightHasNoMiddle()
    {
        Assert.Null(IconSign.Middle(Icon((_, _) => 0, (_, _) => true), 40, 40));
        Assert.Null(IconSign.Middle([], 0, 0));
    }

    private static byte[] Icon(Func<int, int, byte> light, Func<int, int, bool> shadow)
    {
        var pixels = new byte[40 * 40 * 4];
        for (var i = 0; i < 40 * 40; i++)
        {
            var (x, y) = (i % 40, i / 40);
            var bright = light(x, y);
            for (var c = 0; c < 3; c++) pixels[i * 4 + c] = bright;
            pixels[i * 4 + 3] = bright > 0 ? (byte)255 : shadow(x, y) ? (byte)180 : (byte)0;
        }
        return pixels;
    }

    private static void AssertClose(Vector2 expected, Vector2? actual)
    {
        Assert.NotNull(actual);
        Assert.True(Vector2.Distance(expected, actual.Value) < 0.01f, $"{actual} instead of {expected}");
    }
}
