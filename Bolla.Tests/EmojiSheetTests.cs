using System.Runtime.CompilerServices;
using Bolla.Core;

namespace Bolla.Tests;

public class EmojiSheetTests
{
    private static readonly List<string> Emoji = [.. EmojiList.Read(new StreamReader(File("Emoji.txt"))).SelectMany(group => group.All).Select(emoji => emoji.Text)];
    private static readonly (EmojiSheet Sheet, byte[] Pixels) Read = EmojiSheet.Read(System.IO.File.OpenRead(File("Emoji.bin")));

    private static string File(string name, [CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "..", "Bolla", "Ui", "Fonts", name);

    // The average of what is there of it.
    private static (int Red, int Green, int Blue, int Solid) Look(string emoji, bool small)
    {
        var (sheet, pixels) = Read;
        var (from, to) = sheet.Find(Emoji.IndexOf(emoji), small);
        var (x, y, side) = ((int)MathF.Round(from.X * sheet.Width), (int)MathF.Round(from.Y * sheet.Height), (int)MathF.Round((to.X - from.X) * sheet.Width));
        Assert.Equal(small ? EmojiSheet.SmallSide : EmojiSheet.Side, side);
        var (red, green, blue, solid) = (0, 0, 0, 0);
        for (var i = 0; i < side * side; i++)
        {
            var at = ((y + i / side) * sheet.Width + x + i % side) * 4;
            if (pixels[at + 3] < 128) continue;
            (red, green, blue, solid) = (red + pixels[at], green + pixels[at + 1], blue + pixels[at + 2], solid + 1);
        }
        return (red / solid, green / solid, blue / solid, solid);
    }

    [Fact]
    public void HasOneForEachInTheList()
    {
        Assert.Equal(Emoji.Count, Read.Sheet.Count);
        Assert.All(Emoji, emoji => Assert.True(Look(emoji, false).Solid > 50 && Look(emoji, true).Solid > 10, emoji));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheyAreWhereTheyShouldBe(bool small)
    {
        Assert.True(Look("❤\uFE0F", small) is { Red: > 180, Green: < 90, Blue: < 90 });
        Assert.True(Look("💚", small) is { Red: < 160, Green: > 140, Blue: < 100 });
        Assert.True(Look("💙", small) is { Red: < 120, Blue: > 180 });
        Assert.True(Look("😀", small) is { Red: > 200, Green: > 140, Blue: < 120 });
        // A circle in a square, with nothing of the one before it in the corners.
        Assert.InRange(Look("😀", small).Solid / (small ? 400f : 1600f), 0.6f, 0.8f);
    }

    // Drawn larger or smaller, the pixels at the edge are mixed with the clear ones next to them.
    [Fact]
    public void NoBlackAtTheEdges()
    {
        var (sheet, pixels) = Read;
        var black = 0;
        for (var i = 0; i < pixels.Length - 8; i += 4)
        {
            if (pixels[i + 3] == 255 && pixels[i + 7] == 0 && pixels[i] > 150 && pixels[i + 4] + pixels[i + 5] + pixels[i + 6] < 30) black++;
        }
        Assert.Equal(0, black);
    }
}
