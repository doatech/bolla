using Bolla.Core;

namespace Bolla.Tests;

public class IdentTests
{
    [Fact]
    public void MatchesKnownVectors()
    {
        // Independently computed with Python's hashlib; if these change, old and new clients stop seeing each other.
        Assert.Equal("d4fdb7ea965953e894bb7a7a2c0841d3", Ident.ForCharacter("Alice Example", 73));
    }
}

public class ProfileTests
{
    [Fact]
    public void NormalizedEnforcesServerLimits()
    {
        var p = new Profile
        {
            Name = "  " + new string('n', 40) + "  ",
            Status = "line\tbreak\u0007",
            Bio = " first\r\nsecond\rthird\n ",
            Tags = ["  ok ", "", "   ", "\u0001", new string('t', 30), "3", "4", "5", "6", "7", "8", "9"],
            Color = 0xFF123456,
            Icon = 5_000_000,
        }.Normalized();

        Assert.Equal(new string('n', Profile.MaxName), p.Name);
        Assert.Equal("linebreak", p.Status);
        Assert.Equal("first\nsecondthird", p.Bio);
        Assert.Equal(Profile.MaxTags, p.Tags.Count);
        Assert.Equal("ok", p.Tags[0]);
        Assert.Equal(Profile.MaxTag, p.Tags[1].Length);
        Assert.Equal(0x123456u, p.Color);
        Assert.Equal(999_999u, p.Icon);

        var full = new Profile { Status = new string('s', 600), Bio = new string('b', 600) }.Normalized();
        Assert.Equal((Profile.MaxStatus, Profile.MaxBio), (full.Status.Length, full.Bio.Length));
    }

    [Fact]
    public void NormalizedKeepsOnlyWhatTheServerAccepts()
    {
        var p = new Profile
        {
            Background = 0xFF112233,
            BackgroundEnd = 0xFF445566,
            Avatar = "https://evil.example/a.png",
            Banner = "https://i.postimg.cc/AbCdEf11/picture.png",
            Fc = new FreeCompany(" Scions ", "XYZ"),
            Links = [new("instagram", "ok"), new("Bad Kind", "x"), new("x", "../up"), null!, .. Enumerable.Repeat(new Link("x", "many"), 9)],
            FriendsOnly = ["links", "bio", "bio", "name", null!],
            Audience = "nobody",
        }.Normalized();

        Assert.Equal((0x112233u, 0x445566u), (p.Background, p.BackgroundEnd));
        Assert.Null(p.Panel);
        Assert.Equal("", p.Avatar);
        Assert.Equal("https://i.postimg.cc/AbCdEf11/picture.png", p.Banner);
        Assert.Equal(new FreeCompany("Scions"), p.Fc);
        Assert.Equal(Profile.MaxLinks, p.Links.Count);
        Assert.Equal([new Link("instagram", "ok"), new Link("x", "many")], p.Links.Distinct());
        Assert.Equal(["bio", "links"], p.FriendsOnly);
        Assert.Equal(Profile.Everyone, p.Audience);
        Assert.Null(new Profile { Fc = new FreeCompany("  ") }.Normalized().Fc);
    }

    [Fact]
    public void OnlyLinksThatCanBeShownAreKept()
    {
        var web = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        var sent = System.Text.Json.JsonSerializer.Deserialize<Profile>("{\"links\":[{\"kind\":\"x\"},{\"kind\":\"Bad Kind\"},{\"kind\":\"twitch\",\"handle\":\"luna\",\"noButton\":true}]}", web)!;

        Assert.Equal([new Link("twitch", "luna") { NoButton = true }], sent.Normalized().Links);
        // What is as usual is not sent, so that publishing an older profile again changes nothing.
        Assert.Equal("{\"kind\":\"x\",\"handle\":\"a\"}", System.Text.Json.JsonSerializer.Serialize(new Link("x", "a"), web));
        Assert.Equal("{\"kind\":\"x\",\"handle\":\"a\",\"friendsOnly\":true}", System.Text.Json.JsonSerializer.Serialize(new Link("x", "a") { FriendsOnly = true }, web));
    }

    [Fact]
    public void AnAddressFromSomeoneElseIsCheckedAgain()
    {
        var web = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        var sent = System.Text.Json.JsonSerializer.Deserialize<Profile>("""
            {"links":[{"kind":"other"},{"kind":"other","handle":"https://example.com/","name":" My\u0007 page "},{"kind":"other","handle":"https://example.com/"},
            {"kind":"other","handle":"http://example.com/","name":"a"},{"kind":"other","handle":"file:///c:/x.exe","name":"a"},{"kind":"twitch","handle":"https://example.com/","name":"a"}]}
            """, web)!;

        var link = Assert.Single(sent.Normalized().Links);
        Assert.Equal(new Link("other", "https://example.com/") { Name = "My page" }, link);
        Assert.Equal("{\"kind\":\"other\",\"handle\":\"https://example.com/\",\"name\":\"My page\"}", System.Text.Json.JsonSerializer.Serialize(link, web));
    }

    // The server decides what they really get, see visibility.test.ts.
    [Fact]
    public void APreviewHasWhatFriendsAndOthersGet()
    {
        var mine = new Profile
        {
            Name = "Ann", Status = "status", Bio = "bio", Tags = ["tag"], Fc = new("Scions"), Links = [new("x", "a"), new("kofi", "b") { FriendsOnly = true }],
        };
        Assert.Equal(2, mine.SeenBy(friend: true)!.Links.Count);
        Assert.Equal(("status", "bio", 1, "x"), (mine.SeenBy(false)!.Status, mine.SeenBy(false)!.Bio, mine.SeenBy(false)!.Tags.Count, Assert.Single(mine.SeenBy(false)!.Links).Kind));

        mine.FriendsOnly = ["status", "bio", "tags", "fc", "links"];
        Assert.Equal(("status", "bio", 1, 2), (mine.SeenBy(true)!.Status, mine.SeenBy(true)!.Bio, mine.SeenBy(true)!.Tags.Count, mine.SeenBy(true)!.Links.Count));
        var others = mine.SeenBy(false)!;
        Assert.Equal(("Ann", "", "", null), (others.Name, others.Status, others.Bio, others.Fc));
        Assert.Empty(others.Tags);
        Assert.Empty(others.Links);

        mine.Audience = Profile.Friends;
        Assert.NotNull(mine.SeenBy(true));
        Assert.Null(mine.SeenBy(false));
    }

    [Fact]
    public void AConnectionIsHiddenFromSingleFriends()
    {
        var (ann, ben) = (Ident.ForCharacter("Ann Moon", 66), Ident.ForCharacter("Ben Moon", 66));
        var link = new Link("x", "a") { FriendsOnly = true };
        var hidden = link.Hide(ann, true).Hide(ben, true).Hide(ann, true);
        Assert.Equal([ben, ann], hidden.HiddenFrom!);
        Assert.True(hidden.FriendsOnly && hidden.IsHiddenFrom(ann));
        Assert.False(link.IsHiddenFrom(ann));
        Assert.Equal(link, hidden.Hide(ann, false).Hide(ben, false).Normalized());

        // What is saved, read again and sent: the list survives, without what the server would refuse.
        var saved = new Profile { Links = [hidden with { HiddenFrom = [ann, "ANN", null!, ann, .. Enumerable.Range(0, 40).Select(n => n.ToString("x32"))] }] }.Normalized();
        Assert.Equal(Link.MaxHiddenFrom, saved.Links[0].HiddenFrom!.Count);
        Assert.Equal(ann, saved.Links[0].HiddenFrom![0]);
        Assert.Equal(saved.Links[0].HiddenFrom, saved.Normalized().Links[0].HiddenFrom);
        var web = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        Assert.Equal($"{{\"kind\":\"x\",\"handle\":\"a\",\"friendsOnly\":true,\"hiddenFrom\":[\"{ben}\",\"{ann}\"]}}", System.Text.Json.JsonSerializer.Serialize(hidden, web));
    }

    [Fact]
    public void NormalizedDropsByteOrderMarksThatJavaScriptWouldTrim()
    {
        var p = new Profile { Name = "\uFEFFAlly\uFEFF", Tags = ["\uFEFF", "ok"] }.Normalized();
        Assert.Equal("Ally", p.Name);
        Assert.Equal(["ok"], p.Tags);
    }

    [Fact]
    public void NormalizedNeverSplitsSurrogatePairs()
    {
        var p = new Profile { Name = new string('a', Profile.MaxName - 1) + "😀" }.Normalized();
        Assert.Equal(new string('a', Profile.MaxName - 1), p.Name);
    }

    [Fact]
    public void NormalizedReturnsNewInstance()
    {
        var original = new Profile { Name = " x " };
        var normalized = original.Normalized();
        Assert.NotSame(original, normalized);
        Assert.Equal(" x ", original.Name);
    }
}

public class IdentPrefixTests
{
    [Theory]
    [InlineData("0000", 0)]
    [InlineData("00ff", 0xff)]
    [InlineData("d4c3", 0xd4c3)]
    [InlineData("ffff", 0xffff)]
    public void IsTheFirstFourCharacters(string start, int expected) =>
        Assert.Equal(expected, Ident.Prefix(start.PadRight(32, '7')));
}

public class ProfileCacheTests
{
    private const string A = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", B = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", C = "cccccccccccccccccccccccccccccccc";

    [Fact]
    public void DownloadsUntilListedRevIsStored()
    {
        var cache = new ProfileCache();
        Assert.Empty(cache.ToDownload());

        cache.SetMembers([(A, 1)]);
        Assert.Equal([A], cache.ToDownload());

        cache.Store(A, 1, new Profile { Name = "one" });
        Assert.Empty(cache.ToDownload());

        cache.SetMembers([(A, 2)]);
        Assert.Equal([A], cache.ToDownload());
        Assert.Equal("one", cache.Get(A)?.Name); // stale profile still shown until the new one arrives
    }

    [Fact]
    public void RevThatWentBackIsDownloadedAgain()
    {
        // Revs are only compared for equality: a server whose data was reset may count from the start again.
        var cache = new ProfileCache();
        cache.SetMembers([(A, 5)]);
        cache.Store(A, 5, new Profile { Name = "old" });
        cache.SetMembers([(A, 1)]);
        Assert.Equal([A], cache.ToDownload());
    }

    [Fact]
    public void KeepsProfilesOfLeaversButShowsOnlyMembers()
    {
        var cache = new ProfileCache();
        cache.SetMembers([(A, 1), (B, 1)]);
        cache.Store(A, 1, new Profile { Name = "a" });
        cache.Store(B, 1, new Profile { Name = "b" });

        cache.SetMembers([(B, 1)]);
        Assert.False(cache.IsMember(A));
        Assert.Null(cache.Get(A));

        cache.SetMembers([(A, 1)]); // back at the same rev: shown again without a download
        Assert.Equal("a", cache.Get(A)?.Name);
        Assert.Empty(cache.ToDownload());
    }

    [Fact]
    public void StoresOnlyMembers()
    {
        var cache = new ProfileCache();
        cache.SetMembers([(A, 1)]);
        cache.Store(B, 1, new Profile());
        cache.SetMembers([(A, 1), (B, 1)]);
        Assert.Null(cache.Get(B));
    }

    [Fact]
    public void BoundEvictsOldestNonMemberFirst()
    {
        var cache = new ProfileCache(capacity: 2);
        cache.SetMembers([(A, 1), (B, 1)]);
        cache.Store(B, 1, new Profile { Name = "b" });
        cache.Store(A, 1, new Profile { Name = "a" });

        cache.SetMembers([(B, 1), (C, 1)]); // A left: it goes, although B is older
        cache.Store(C, 1, new Profile { Name = "c" });
        cache.SetMembers([(A, 1), (B, 1), (C, 1)]);
        Assert.Equal([A], cache.ToDownload());
        Assert.Equal("b", cache.Get(B)?.Name);

        // All members now: the oldest one goes.
        cache.Store(A, 1, new Profile { Name = "a" });
        Assert.Null(cache.Get(B));
        Assert.Equal("c", cache.Get(C)?.Name);
        Assert.Equal("a", cache.Get(A)?.Name);
    }

    [Fact]
    public void ClearForgetsEverything()
    {
        var cache = new ProfileCache();
        cache.SetMembers([(A, 1)]);
        cache.Store(A, 1, new Profile());
        cache.Clear();
        cache.SetMembers([(A, 1)]);
        Assert.Null(cache.Get(A));
    }

    [Fact]
    public void FriendsAreKeptAndShownWithoutBeingMembers()
    {
        var cache = new ProfileCache();
        cache.SetFriends([(A, 5)]);
        Assert.Equal([A], cache.ToDownload());

        // Edited since the friend list was fetched: not downloaded again and again for the old rev.
        cache.Store(A, 9, new Profile { Name = "a" });
        Assert.Empty(cache.ToDownload());
        Assert.Equal("a", cache.Get(A)?.Name);

        cache.UpdateFriendRevs([(A, 10), (B, 1)]);
        Assert.Equal([A], cache.ToDownload());
    }

    [Fact]
    public void BecomingOrCeasingToBeAFriendAsksForTheProfileAgain()
    {
        var cache = new ProfileCache();
        cache.SetMembers([(A, 1)]);
        cache.Store(A, 1, new Profile { Name = "public" });

        cache.SetFriends([(A, 1)]);
        Assert.Equal([A], cache.ToDownload());
        Assert.Equal("public", cache.Get(A)?.Name); // until the fuller one is there
        cache.Store(A, 1, new Profile { Name = "for friends" });
        cache.SetFriends([(A, 1)]);
        Assert.Empty(cache.ToDownload());

        cache.SetFriends([]);
        Assert.Null(cache.Get(A)); // gone at once
        Assert.Equal([A], cache.ToDownload());
    }

    [Fact]
    public void BlockedPlayersAreNeitherShownNorDownloaded()
    {
        var cache = new ProfileCache();
        cache.SetMembers([(A, 1), (B, 1)]);
        cache.SetFriends([(C, 1)]);
        cache.Store(A, 1, new Profile());
        cache.SetBlocked([A, B, C]);
        Assert.Null(cache.Get(A));
        Assert.Empty(cache.ToDownload());
        cache.SetBlocked([]);
        Assert.NotNull(cache.Get(A));
    }
}

public class CharacterNameTests
{
    [Theory]
    [InlineData("Y'shtola Rhul", true)]
    [InlineData("J. O'Neil-Smith", true)]
    [InlineData("", false)]
    [InlineData("Alice", false)]
    [InlineData("Alice Example Three", false)]
    [InlineData(" Alice", false)]
    [InlineData("Alice; Example", false)]
    [InlineData("Alice\nExample", false)]
    [InlineData("Alice Example\n", false)]
    [InlineData("Alice %Example", false)]
    [InlineData("Alice <se.1>", false)]
    [InlineData("Alice Ex@mple", false)]
    [InlineData("/say Alice", false)]
    [InlineData("Alice Exampleeeeeeeeeeeeeeeeeeeee", false)]
    [InlineData("Abcdefghijklmno Abcdefghijklmnop", false)] // 32 bytes: one more than the game keeps
    [InlineData("Ábel Kovács", false)]
    public void OnlyRealNamesPass(string name, bool valid) => Assert.Equal(valid, CharacterName.IsValid(name));
}

public class CrestTests
{
    [Fact]
    public void ToHexIsBigEndianAndEmptyForNone()
    {
        Assert.Equal("", Crest.ToHex(0));
        Assert.Equal("", Crest.ToHex(ulong.MaxValue));
        Assert.Equal("00000000000000ab", Crest.ToHex(0xAB));
    }

    [Fact]
    public void ReadsEveryLayer()
    {
        Assert.Null(Crest.Read(""));
        Assert.Null(Crest.Read("not hexadecimal!"));
        // emblem 7 in colour 3, pattern 57, shield 63, colours 10 and 11
        Assert.Equal(new Crest(90257, 90463, 92507, 0x6F3A80, 0x9469A5), Crest.Read(Crest.ToHex(11UL << 36 | 10UL << 32 | 3UL << 22 | 63UL << 14 | 57UL << 8 | 7)));
        // a colour, but no emblem and no shield
        Assert.Equal(new Crest(90200, 0, 0, 0xF8F8F8, 0xF8F8F8), Crest.Read("0000000000c00000"));
    }

    [Fact]
    public void DrawsTheEmblemOnThePatternInTheShield()
    {
        var crest = new Crest(1, 1, 1, Dark: 0x102030, Light: 0x405060);
        var pattern = Layer((x, _) => x < 64 ? [0, 0, 0, 255] : [255, 255, 255, 255]);
        var shield = Layer((_, y) => y < 32 ? [255, 255, 255, 0] : y < 64 ? [0, 0, 0, 255] : [255, 255, 255, 255]);
        var emblem = Layer((x, y) => x >= 96 && y >= 96 ? [1, 2, 3, 255] : [9, 9, 9, 0]);
        var image = crest.Draw(pattern, shield, emblem, 4);

        Assert.Equal([0, 0, 0, 0], Pixel(0, 0)); // outside
        Assert.Equal([0, 0, 0, 255], Pixel(0, 1)); // rim
        Assert.Equal([0x30, 0x20, 0x10, 255], Pixel(1, 2));
        Assert.Equal([0x60, 0x50, 0x40, 255], Pixel(2, 2));
        Assert.Equal([1, 2, 3, 255], Pixel(3, 3));
        // See-through pixels take nothing from the colour of the others. Pictures of another size fit too.
        var half = crest.Draw(pattern, Layer((_, y) => y % 32 < 16 ? [0, 0, 0, 0] : [255, 255, 255, 255], 64), null, 2);
        Assert.Equal([0x30, 0x20, 0x10, 128], half[..4]);

        byte[] Pixel(int x, int y) => image[((y * 4 + x) * 4)..((y * 4 + x) * 4 + 4)];
    }

    private static CrestLayer Layer(Func<int, int, byte[]> pixel, int size = 128) =>
        new([.. Enumerable.Range(0, size * size).SelectMany(i => pixel(i % size, i / size))], size, size);
}
