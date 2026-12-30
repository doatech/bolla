using Bolla.Core;

namespace Bolla.Tests;

public class WideTextTests
{
    [Theory]
    [InlineData("")]
    [InlineData("Luna Stardust")]
    [InlineData("e\u0301 ʚɞ ୨୧ ♡")]
    [InlineData("🎀 𝓛𝓾𝓷𝓪 🎀")]
    [InlineData("𓆩♡𓆪 𐔌՞. .՞𐦯 𖤐 𑁍 𑣲 𐐪")]
    [InlineData("👩‍💻 👍🏽 ☀️ 🇬🇧")]
    [InlineData("❤\uFE0F ♥\uFE0F ❤ a\uFE0F \uFE0F ⭐\uFE0F")]
    [InlineData("𠀀𒈙\uE234\uF8FF")] // without a picture, or from the range itself
    public void AFieldGivesBackWhatItWasGiven(string text)
    {
        var field = WideText.ToField(text);
        Assert.DoesNotContain(field, char.IsSurrogate);
        Assert.Equal(text, WideText.FromField(field));
        if (!WideText.Needs(text) && text.All(c => c < '\uE000')) Assert.Same(text, field);
    }

    [Fact]
    public void EveryWideCharacterIsOne()
    {
        Assert.Equal(7, WideText.ToField("a🎀b𝓛c𓆩d").Length);
        Assert.Equal(3, WideText.ToField("🎀🎀𝓛").Distinct().Count() + 1);
    }

    // The same sign can be a letter or an emoji.
    [Fact]
    public void ASignThatIsMeantAsAnEmojiIsAnotherOne()
    {
        Span<char> into = stackalloc char[8];
        Assert.Equal(3, WideText.Show("❤❤\uFE0Fa", into));
        Assert.Equal('❤', into[0]);
        Assert.NotInRange(into[1], '\0', '\uE0FF');
        Assert.Equal('a', into[2]);
        Assert.Equal(3, WideText.ToField("❤❤\uFE0Fa").Length);
        // Only those that have a picture.
        Assert.Equal(2, WideText.Show("a\uFE0F", into));
    }

    // As ImGui has them while they are typed: two characters.
    [Fact]
    public void FindsPairsInAField() => Assert.Equal(2, WideText.Pairs("❤\uFE0Fab\uFE0F☀\uFE0F" + WideText.ToField("❤\uFE0F")));

    [Theory]
    [InlineData("a🎀", 1, false)]
    [InlineData("a🎀", 2, true)]
    [InlineData("a🎀", 3, false)]
    [InlineData("❤\uFE0F", 0, false)]
    [InlineData("❤\uFE0F", 1, true)]
    [InlineData("🕊\uFE0F", 1, true)]
    [InlineData("🕊\uFE0F", 2, false)] // nothing is lost but the U+FE0F
    public void KnowsWhereNotToCut(string text, int at, bool splits) => Assert.Equal(splits, WideText.Splits(text, at));

    [Theory]
    [InlineData("", "")]
    [InlineData("Luna", "L")]
    [InlineData("🎀 Luna", "🎀")]
    [InlineData("❤\uFE0FLuna", "❤\uFE0F")]
    public void TheInitialIsWhole(string name, string initial) => Assert.Equal(initial, WideText.Initial(name).ToString());

    [Fact]
    public void DrawingNeverKeepsHalves()
    {
        Span<char> into = stackalloc char[16];
        var length = WideText.Show("a🎀\uD83Db\uDC00", into);
        Assert.Equal(5, length);
        Assert.Equal("a\uFFFDb\uFFFD", string.Concat(into[..1], into[2..5]));
        Assert.Equal(WideText.ToField("🎀")[0], into[1]);
    }

    // Someone else's character from the range is not one of ours.
    [Fact]
    public void AStrangersPrivateCharacterIsUnknown()
    {
        Assert.True(WideText.Needs("a\uF004"));
        Span<char> into = stackalloc char[2];
        Assert.Equal(2, WideText.Show("a\uF004", into));
        Assert.Equal("a\uFFFD", into.ToString());
    }

    // Others write what they want: showing it must not use up the places a field needs.
    [Fact]
    public void ManyUnknownOnesDoNotBreakAField()
    {
        Span<char> into = stackalloc char[2];
        for (var code = 0x20000; code < 0x20400; code++) Assert.Equal(1, WideText.Show(char.ConvertFromUtf32(code), into));
        Assert.Equal("𠀁", WideText.FromField(WideText.ToField("𠀁")));
    }

    // Typical ones from the pages players copy symbols from.
    [Theory]
    [InlineData("ᯓᡣ𐭩")]
    [InlineData("𓇢𓆸 𓏸𓈒 𓍢ִ໋🌷͙֒ 𓆝 𓆟 𓆞")]
    [InlineData("𔓕 𐰁 𖣂 𐑺 𖦹 🜲 𑣲")]
    public void WhatPlayersCopyHasAPicture(string text)
    {
        Span<char> into = stackalloc char[64];
        Assert.DoesNotContain('\uFFFD', into[..WideText.Show(text, into)].ToString());
    }

    // Each has a place of its own, and there is room left for others.
    [Fact]
    public void EveryPlaceLeadsBack()
    {
        Span<char> into = stackalloc char[2];
        var places = new HashSet<char>();
        for (var code = 0x10000; code < 0x110000; code++)
        {
            var text = char.ConvertFromUtf32(code);
            WideText.Show(text, into);
            if (into[0] == '\uFFFD') continue;
            Assert.True(places.Add(into[0]) && WideText.FromField(into[..1].ToString()) == text, $"U+{code:X}");
        }
        Assert.InRange(places.Count, 4000, 0xF8FF - 0xE100 - 500);
    }
}
