using System.Runtime.CompilerServices;
using Bolla.Core;

namespace Bolla.Tests;

public class EmojiListTests
{
    private static readonly IReadOnlyList<EmojiGroup> All = EmojiList.Read(new StreamReader(ListFile()));

    private static string ListFile([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "..", "Bolla", "Ui", "Fonts", "Emoji.txt");

    [Fact]
    public void ReadsTheGroupsInOrder()
    {
        var groups = EmojiList.Read(new StringReader("# 😀 Smileys\n😀 grinning face, happy\n\n# 🍕 Food and drink\n🍇 grapes, fruit\n🍕 pizza, cheese slice\n"));
        Assert.Equal(["Smileys", "Food and drink"], groups.Select(group => group.Name));
        Assert.Equal(["🍇", "🍕"], groups[1].All.Select(emoji => emoji.Text));
        Assert.Equal("grinning face", groups[0].All[0].Name);
    }

    [Theory]
    [InlineData("pizza", "🍕")]
    [InlineData("  PIZ ", "🍕")]
    [InlineData("cat hear", "😻")] // in any order
    public void FindsByTheBeginningOfWords(string search, string first) => Assert.Equal(first, EmojiList.Find(All, search)[0].Text);

    [Fact]
    public void FindsNothing() => Assert.Empty(EmojiList.Find(All, "qqqq"));

    // One without a fixed place has no picture in the font.
    [Fact]
    public void EveryEmojiCanBeDrawn()
    {
        Assert.Equal(8, All.Count);
        Span<char> into = stackalloc char[16];
        foreach (var emoji in All.SelectMany(group => group.All))
        {
            var length = WideText.Show(emoji.Text, into);
            Assert.True(length == 1 && !into[..length].Contains('\uFFFD'), emoji.Text);
        }
    }
}
