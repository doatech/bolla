using Bolla.Core;

namespace Bolla.Tests;

public class PopsTests
{
    public static readonly TheoryData<string> Patterns = [.. PopPattern.All.Select(pattern => pattern.Id)];
    public static readonly TheoryData<string> Backgrounds = [.. All.Select(background => background.Id)];
    private static IEnumerable<PopBackground> All => PopBackground.Groups.SelectMany(group => group.Backgrounds);

    [Theory]
    [InlineData("waves", "waves")]
    [InlineData("fromanewerone", "fromanewerone")]
    [InlineData("Waves", "")]
    [InlineData("waves\n", "")]
    [InlineData("abcdefghijklmnopq", "")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void OnlyAPlainWordIsKept(string? id, string kept) => Assert.Equal(kept, new Profile { Pattern = id! }.Normalized().Pattern);

    [Fact]
    public void EachIsFoundByAnIdThatTheServerTakes()
    {
        Assert.All(PopPattern.All, pattern => Assert.Equal((pattern, pattern.Id, null), (Pops.Pattern(pattern.Id), Pops.Normalized(pattern.Id), Pops.Background(pattern.Id))));
        Assert.All(All, background => Assert.Equal((background, background.Id, null), (Pops.Background(background.Id), Pops.Normalized(background.Id), Pops.Pattern(background.Id))));
        Assert.Equal(126, All.Select(background => background.Name).Distinct().Count());
        foreach (var id in (string[])["", "fromanewerone"])
        {
            Assert.Null(Pops.Pattern(id));
            Assert.Null(Pops.Background(id));
        }
    }

    [Fact]
    public void ABackgroundColoursTheOpenedBubbleUnlessThePlayerWantsTheirs()
    {
        var profile = new Profile { Pattern = "sakura", Bubble = 0x123456 };
        Assert.Equal(Pops.Background("sakura")!.Bubble, Pops.ColoursOf(profile));
        profile.PatternInBubbleColour = true;
        Assert.Null(Pops.ColoursOf(profile));
        Assert.Null(Pops.ColoursOf(new Profile { Pattern = "waves" }));
        Assert.Null(Pops.ColoursOf(new Profile()));
    }

    // Before it had a colour of its own, "Custom colour" was the bubble's, which goes with the accent colour unless one is picked.
    [Theory]
    [InlineData(true, 0x123456u, null, 0x123456u)]
    [InlineData(true, 0x123456u, 0x654321u, 0x654321u)]
    [InlineData(false, 0x123456u, null, null)]
    [InlineData(false, 0x123456u, 0x654321u, 0x654321u)]
    public void ACustomColourIsKeptApartFromTheBubbles(bool custom, uint bubble, uint? picked, uint? expected) =>
        Assert.Equal(expected, new Profile { PatternInBubbleColour = custom, Bubble = bubble, PatternColour = picked }.Normalized().PatternColour);

    [Theory]
    [InlineData(Profile.DefaultColor)]
    [InlineData(0xB7A4F5u)]
    [InlineData(0x808080u)]
    [InlineData(0xFFFFFFu)]
    public void WithoutABubbleColourACustomOneLooksAsItDid(uint accent) =>
        Assert.Equal(BubbleColours.For(null, accent), BubbleColours.For(new Profile { PatternInBubbleColour = true, Color = accent }.Normalized().PatternColour, accent));

    // Its colours are what makes it that flag.
    [Fact]
    public void AFlagHasItsOwnColoursInAnyBubble()
    {
        var flag = Pops.Background("trans")!;
        Assert.Equal(flag.Bubble, Pops.ColoursOf(new Profile { Pattern = "trans", Bubble = 0x123456, PatternInBubbleColour = true }));
        var tones = new PopTones(flag, flag.Bubble, true);
        Assert.Equal([0x5BCEFA, 0xF5A9B8, 0xFFFFFF, 0xF5A9B8, 0x5BCEFA], Enumerable.Range((int)Tone.E0, 5).Select(tone => tones.Of((Tone)tone)));
    }

    // At any size a bubble can have, also after days, and with writing all over it.
    [Theory]
    [MemberData(nameof(Backgrounds))]
    public void ABackgroundCanBeDrawnAnywhere(string id)
    {
        var (background, canvas) = (Pops.Background(id)!, new PopCanvas());
        foreach (var (width, height) in ((int, int)[])[(PopBackground.Width, 73), (PopBackground.Width, 44), (PopBackground.Width, 180), (113, 50), (20, 20)])
        {
            foreach (var step in (int[])[0, 1, 41, 199, 5_000_000])
            {
                canvas.Clear(width, height, [new PopText(-5, -5, width + 5, height + 5)]);
                background.Draw(canvas, step);
                Assert.Equal(width * height, canvas.Pixels.Length);
                Assert.True(width == 20 || canvas.Pixels.ContainsAnyExcept(Tone.None), $"nothing at {width}x{height}, step {step}");
                foreach (var pixel in canvas.Pixels) Assert.True(pixel == Tone.None || (pixel & Tone.Soft) > 0);
            }
        }
    }

    [Fact]
    public void ABackgroundIsTheSameForEveryoneAndMoves()
    {
        Assert.All(All, background =>
        {
            Assert.Equal(Draw(background, 40), Draw(background, 40));
            Assert.Contains(Enumerable.Range(41, 80), step => !Draw(background, step).AsSpan().SequenceEqual(Draw(background, 40)));
        });

        static Tone[] Draw(PopBackground background, int step)
        {
            var canvas = new PopCanvas();
            canvas.Clear(PopBackground.Width, 73, []);
            background.Draw(canvas, step);
            return canvas.Pixels.ToArray();
        }
    }

    // The canvas keeps the light for one place only.
    [Fact]
    public void TheLightOnAFlagFollowsTheWriting()
    {
        var (flag, canvas) = (All.First(background => background.IsFlag), new PopCanvas());
        var name = Draw(new PopText(35, 8, 80, 19));
        Assert.NotEqual(name, Draw(new PopText(35, 8, 120, 19)));
        Assert.Equal(name, Draw(new PopText(35, 8, 80, 19)));

        Tone[] Draw(PopText text)
        {
            canvas.Clear(PopBackground.Width, 73, [text]);
            flag.Draw(canvas, 40);
            return canvas.Pixels.ToArray();
        }
    }

    // On the background's own colours, and in shades of any bubble's.
    [Fact]
    public void NameAndStatusCanBeReadOnEveryBackground()
    {
        uint[] picked = [0x674B41, 0xC5D38C, 0xEB7FB2, 0x6B48AE, 0x1F1C26, 0xF4F2F7, 0x808080, 0xFFFFFF, 0x000000, 0xFF0000];
        string?[] states = [SocialStates.Online, SocialStates.Away, SocialStates.Party, SocialStates.Roleplaying, SocialStates.Camera, null];
        foreach (var background in All)
        {
            foreach (var (bubble, own) in picked.Select(colour => (BubbleColours.For(colour, 0), false)).Where(_ => !background.IsFlag).Append((background.Bubble, true)))
            {
                var tones = new PopTones(background, bubble, own);
                Assert.All((uint[])[tones.Lightest, tones.Darkest, bubble.Fill, .. Enumerable.Range(1, (int)Tone.H6).Select(tone => tones.Of((Tone)tone | Tone.Soft))], behind =>
                {
                    Assert.True(Palette.Contrast(bubble.Ink, behind) >= Palette.MinContrast, $"name on {background.Name}, {bubble.Fill:X6}");
                    foreach (var state in states)
                        Assert.True(Palette.Contrast(Ink.On(StatusColour.Of(state), tones.Lightest, tones.Darkest), behind) >= Palette.MinContrast, $"{state} on {background.Name}, {bubble.Fill:X6}");
                });
            }
        }
    }

    [Fact]
    public void AFrameTakesNoMemory()
    {
        var profile = new Profile { Pattern = "sakura" };
        Frame(0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 1; i < 1000; i++) Frame(i);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());

        void Frame(int i)
        {
            if (Pops.ColoursOf(profile) is null || Pops.Pattern("scales") is not { } pattern) throw new InvalidOperationException();
            pattern.At(i, 0);
        }
    }

    [Theory]
    [MemberData(nameof(Patterns))]
    public void APatternIsOnlyReadWhereItIsDrawn(string id)
    {
        var pattern = Pops.Pattern(id)!;
        Assert.Equal(pattern.RowWidth * pattern.Rows * PopPattern.Height * 16 * 4, pattern.Draw().Length);
        for (var step = 0; step < 2000; step++)
        {
            for (var i = 0; i < pattern.Layers; i++)
            {
                var layer = pattern.At(step, i);
                Assert.InRange(layer.Row, 0, pattern.Rows - 1);
                Assert.InRange(layer.From, 0, pattern.RowWidth - PopPattern.Width);
            }
        }
    }

    // Two steps after each other, also where it begins again, differ in little: nothing jumps.
    [Theory]
    [MemberData(nameof(Patterns))]
    public void APatternMovesWithoutAJump(string id)
    {
        var pattern = Pops.Pattern(id)!;
        var (pixels, before) = (pattern.Draw(), (byte[]?)null);
        for (var step = 0; step < 400; step++)
        {
            var now = new byte[pattern.Layers * PopPattern.Width * PopPattern.Height];
            for (var i = 0; i < now.Length; i++)
            {
                var (layer, x, y) = (pattern.At(step, i / (PopPattern.Width * PopPattern.Height)), i % PopPattern.Width, i / PopPattern.Width % PopPattern.Height);
                now[i] = pixels[((layer.Row * PopPattern.Height + y) * 4 * pattern.RowWidth * 4 + (layer.From + x) * 4) * 4 + 3];
            }
            if (before is not null) Assert.InRange(now.Zip(before).Count(pair => pair.First != pair.Second), 0, now.Length / 4);
            before = now;
        }
    }
}
