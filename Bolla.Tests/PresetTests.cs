using Bolla.Core;

namespace Bolla.Tests;

public class PresetTests
{
    private static readonly Profile Dressed = new()
    {
        Name = "Luna", Status = "hi", Bio = "text", Color = 1, Background = 2, BackgroundEnd = 3, Panel = 4, Text = 5, NameColor = 7,
        Bubble = 6, Glow = 8, Pattern = "sakura", PatternInBubbleColour = true, PatternColour = 9, ShortBubble = true, CropBottom = true,
    };

    [Fact]
    public void ALookIsColoursAndPopAndNothingElse()
    {
        var other = new Profile { Name = "Mochi", Status = "away", Bio = "other" };
        Look.Of(Dressed).ApplyTo(other);

        Assert.Equal(Look.Of(Dressed), Look.Of(other));
        Assert.Equal(("Mochi", "away", "other"), (other.Name, other.Status, other.Bio));
        // What is added to a profile and changes how it looks belongs here too.
        other = other.Copy();
        (other.Name, other.Status, other.Bio) = (Dressed.Name, Dressed.Status, Dressed.Bio);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(Dressed), System.Text.Json.JsonSerializer.Serialize(other));
    }

    [Fact]
    public void OneWithoutANameGetsTheLowestFreeNumber()
    {
        Assert.Equal("Preset 1", Preset.FreeName([]));
        Assert.Equal("Preset 2", Preset.FreeName([new("Preset 1", default), new("Preset 3", default)]));
        Assert.Equal(["Preset 2", "Preset 1", "Preset 3"], Preset.Repaired([new("", default), new("Preset 1", default), new(" \n", default)]).Select(preset => preset.Name));
    }

    [Fact]
    public void AtMostFiveAreKeptEachAsAProfileWouldBe()
    {
        var presets = Preset.Repaired([null, .. Enumerable.Range(0, 9).Select(i => new Preset(new string('x', 99), Look.Of(Dressed) with { Glow = 0xFF123456, Pattern = null! }))]);

        Assert.Equal(Preset.Most, presets.Count);
        Assert.All(presets, preset => Assert.Equal((Preset.MaxName, 0x123456u, ""), (preset.Name.Length, preset.Look.Glow, preset.Look.Pattern)));
        Assert.Empty(Preset.Repaired(null));
        // Once more changes nothing.
        Assert.Equal(presets, Preset.Repaired(presets));
    }
}
