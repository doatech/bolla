using Bolla.Core;

namespace Bolla.Tests;

public class HsvTests
{
    [Fact]
    public void EveryColourComesBackTheSame()
    {
        for (var rgb = 0u; rgb <= 0xFFFFFF; rgb += 977) Assert.Equal(rgb, Hsv.Of(rgb).ToRgb());
        foreach (var rgb in new uint[] { 0xFFFFFF, 0xFF0000, 0x00FF00, 0x0000FF, 0xFF00FF, 0xFDFCFE }) Assert.Equal(rgb, Hsv.Of(rgb).ToRgb());
    }

    [Theory]
    [InlineData("#57419E", 0x57419Eu)]
    [InlineData(" 57419e ", 0x57419Eu)]
    [InlineData("#000000", 0u)]
    public void ReadsWhatIsTyped(string text, uint rgb) => Assert.Equal(rgb, Rgb.Parse(text));

    [Theory]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("#57419")]
    [InlineData("#57419E0")]
    [InlineData("+57419")]
    [InlineData("#GGGGGG")]
    [InlineData("0x5741")]
    public void AnythingElseIsNoColour(string text) => Assert.Null(Rgb.Parse(text));
}
