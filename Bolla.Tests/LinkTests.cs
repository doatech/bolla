using Bolla.Core;

namespace Bolla.Tests;

public class LinkTests
{
    private const string Id = "123456789012345678";

    private static LinkSite Site(string kind) => LinkSite.All.Single(site => site.Kind == kind);

    [Theory]
    [InlineData("instagram", " @ally.x ", "ally.x")]
    [InlineData("instagram", "https://www.instagram.com/ally.x/?igsh=abc", "ally.x")]
    [InlineData("instagram", "INSTAGRAM.com/ally", "ally")]
    [InlineData("x", "https://twitter.com/ally/status/123", "ally")]
    [InlineData("x", "https://x.com/@ally#top", "ally")]
    [InlineData("twitch", "http://m.twitch.tv/ally", "ally")]
    [InlineData("kofi", "ko-fi.com/ally", "ally")]
    [InlineData("youtube", "https://www.youtube.com/@ally/videos", "ally")]
    [InlineData("bluesky", "https://bsky.app/profile/ally.bsky.social", "ally.bsky.social")]
    [InlineData("bluesky", "@ally", "ally.bsky.social")]
    [InlineData("bluesky", "ally.example.com", "ally.example.com")]
    [InlineData("carrd", "https://ally.carrd.co/#about", "ally")]
    [InlineData("carrd", "ally", "ally")]
    [InlineData("discord", "ally_x", "ally_x")]
    [InlineData("discord", ".ally", ".ally")]
    [InlineData("discord", "@.a.b.", ".a.b.")]
    [InlineData("discord", "https://discord.com/users/" + Id, Id)]
    [InlineData("spotify", "https://open.spotify.com/user/31abcdefghijklmnopqrstuvwxyz?si=0123456789abcdef", "31abcdefghijklmnopqrstuvwxyz")]
    [InlineData("spotify", "open.spotify.com/intl-de/user/ally.x", "ally.x")]
    [InlineData("other", " https://Example.com ", "https://example.com/")]
    [InlineData("other", "my-site.example.co.uk/a/b?c=d&e=%20#top", "https://my-site.example.co.uk/a/b?c=d&e=%20#top")]
    [InlineData("other", "HTTPS://bücher.example/größe x", "https://xn--bcher-kva.example/gr%C3%B6%C3%9Fe%20x")]
    [InlineData("other", "https://example.com:443/../x\\y", "https://example.com/x/y")]
    public void ParsesNamesAndProfileLinks(string kind, string input, string handle) =>
        Assert.Equal(new Link(kind, handle), Site(kind).Parse(input));

    [Theory]
    [InlineData("instagram", "")]
    [InlineData("instagram", "@")]
    [InlineData("instagram", "evil.com/instagram.com/x")]
    [InlineData("instagram", "https://evil.com/x")]
    [InlineData("instagram", "https://evil.com")]
    [InlineData("instagram", "https://instagram.com.evil.com/x")]
    [InlineData("instagram", "https://instagram.com@evil.com/x")]
    [InlineData("instagram", "https://evil.com\\instagram.com/x")]
    [InlineData("instagram", "https://instagram.com")]
    [InlineData("instagram", "https://instagram.com/../x")]
    [InlineData("instagram", "https://instagram.com/%2e%2e")]
    [InlineData("instagram", "https://instagram.com/p/C0dE")]
    [InlineData("instagram", "..")]
    [InlineData("instagram", "/ally")]
    [InlineData("instagram", "ally/x")]
    [InlineData("instagram", "ally?x=1")]
    [InlineData("instagram", "ally\nx")]
    [InlineData("instagram", "аlly")] // Cyrillic a
    [InlineData("instagram", "javascript:alert(1)")]
    [InlineData("youtube", "https://www.youtube.com/watch?v=abc")]
    [InlineData("youtube", "https://www.youtube.com/channel/UCabc")]
    [InlineData("carrd", "https://carrd.co/build")]
    [InlineData("carrd", "https://www.carrd.co")]
    [InlineData("carrd", "https://evil.com/.carrd.co")]
    [InlineData("carrd", "evil.com")]
    [InlineData("instagram", ".ally")]
    [InlineData("discord", ".")]
    [InlineData("discord", "..ally")]
    [InlineData("discord", "./ally")]
    [InlineData("discord", "https://discord.gg/abc")]
    [InlineData("discord", "https://discord.com/users/me")]
    [InlineData("spotify", "Ally")]
    [InlineData("spotify", "31abcdefghijklmnopqrstuvwxyz")]
    [InlineData("spotify", "https://open.spotify.com/track/4cOdK2wGLETKBW3PvgPWqT")]
    [InlineData("spotify", "https://open.spotify.com/intl-de/artist/4cOdK2wGLETKBW3PvgPWqT")]
    [InlineData("spotify", "https://open.spotify.com/playlist/4cOdK2wGLETKBW3PvgPWqT?si=a")]
    [InlineData("spotify", "https://open.spotify.com/user/ally/playlist/4cOdK2wGLETKBW3PvgPWqT")]
    [InlineData("spotify", "https://open.spotify.com/user/")]
    [InlineData("spotify", "https://open.spotify.com.evil.com/user/ally")]
    [InlineData("other", "http://example.com")]
    [InlineData("other", "ftp://example.com")]
    [InlineData("other", "javascript:alert(1)")]
    [InlineData("other", "javascript://example.com/%0aalert(1)")]
    [InlineData("other", "file:///c:/windows/system32/calc.exe")]
    [InlineData("other", "\\\\evil.example\\share")]
    [InlineData("other", "https://google.com@evil.example/")]
    [InlineData("other", "https://user:pass@evil.example/")]
    [InlineData("other", "https://example.com:8443/")]
    [InlineData("other", "https://127.0.0.1/")]
    [InlineData("other", "https://0x7f.1/")]
    [InlineData("other", "https://[::1]/")]
    [InlineData("other", "https://localhost/")]
    [InlineData("other", "my website")]
    [InlineData("other", "https://example.com…")]
    [InlineData("other", "…")]
    [InlineData("other", "ü-.de")]
    [InlineData("other", "https://👩\u200D💻.example/")]
    [InlineData("other", "https://")]
    public void RefusesEverythingElse(string kind, string input) => Assert.Null(Site(kind).Parse(input));

    [Fact]
    public void EveryValidHandleStaysOnItsSite()
    {
        foreach (var site in LinkSite.All.Where(site => site.Kind != Link.Other))
        {
            foreach (var handle in new[] { "a", "evil.com", "a..", "_", "a.-_", new string('z', 64), Id })
            {
                Assert.True(new Link(site.Kind, handle).IsValid);
                if (site.Url(handle) is not { } url) continue;
                var uri = new Uri(url);
                Assert.Equal("https", uri.Scheme);
                Assert.Contains(site.Hosts, host => uri.Host == host || uri.Host.EndsWith("." + host));
            }
        }
        Assert.Null(Site("carrd").Url("evil.com"));
        Assert.Null(Site("discord").Url("ally"));
        Assert.Null(Site("discord").Url(".ally"));
        Assert.Equal("https://discord.com/users/" + Id, Site("discord").Url(Id));
    }

    [Theory]
    [InlineData("x", "a\n")]
    [InlineData("x\n", "a")]
    [InlineData("x", ".a")]
    [InlineData("x", "")]
    [InlineData("x", "a/b")]
    [InlineData("x", "a@b")]
    [InlineData("x", "é")]
    [InlineData("x", null)]
    [InlineData(null, "a")]
    [InlineData("other", "a")]
    [InlineData("x", "https://example.com/")]
    public void InvalidLinks(string? kind, string? handle) => Assert.False(new Link(kind!, handle!) { Name = "Name" }.IsValid);

    // What comes from the server is not made canonical, only checked: the click opens it as it is.
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("https://Example.com/")]
    [InlineData("HTTPS://example.com/")]
    [InlineData(" https://example.com/")]
    [InlineData("https://example.com/\n")]
    [InlineData("https://example.com/a b")]
    [InlineData("https://example.com/\"")]
    [InlineData("https://example.com/<")]
    [InlineData("https://example.com/%zz")]
    [InlineData("https://example.com/\u202Egpj.exe")]
    [InlineData("https://exаmple.com/")] // Cyrillic a
    [InlineData("https://example.com\\@evil.example/")]
    [InlineData("https://example.com?@evil.example/")]
    [InlineData("https://-a.com/")]
    [InlineData("https://a..com/")]
    [InlineData("https://example.com./")]
    [InlineData("https://1.2.3.4/")]
    [InlineData("https://com/")]
    [InlineData("https://example.com/good/../../evil")]
    [InlineData("https://example.com/good/%2e%2E/evil")]
    [InlineData("https://example.com/..")]
    [InlineData("https://example.com/.?a")]
    [InlineData("https://example.com/a/.%2e#b")]
    [InlineData("")]
    [InlineData(null)]
    public void OtherAddressesAreRefused(string? address) => Assert.False(WebAddress.IsCanonical(address));

    [Fact]
    public void AnAddressHasALimitAndAHost()
    {
        const string start = "https://a-b.example.com/";
        Assert.True(WebAddress.IsCanonical(start.PadRight(WebAddress.MaxLength, '-')));
        Assert.False(WebAddress.IsCanonical(start.PadRight(WebAddress.MaxLength + 1, '-')));
        foreach (var fine in new[] { "a//b", "...", ".well-known/..a", "?x=/../", "a?b?c#/../#d" }) Assert.True(WebAddress.IsCanonical(start + fine), fine);
        Assert.Equal("a-b.example.com", WebAddress.Host(start + "x//y"));
    }

    [Fact]
    public void AnOtherNeedsANameAndSpotifyCanHaveOne()
    {
        var other = new Link(Link.Other, "https://example.com/");
        Assert.False(other.IsValid || (other with { Name = " \u0001 " }).IsValid);
        Assert.True((other with { Name = "My page" }).IsValid);
        Assert.Equal("My page", LinkSite.Label(other with { Name = "My page" }));
        Assert.Equal("Ally", LinkSite.Label(new Link(Link.Spotify, "31abc") { Name = "Ally" }));
        Assert.Equal("Spotify", LinkSite.Label(new Link(Link.Spotify, "31abc")));
        // On a site where the handle is the name, another one would only mislead.
        Assert.Equal("ally", LinkSite.Label(new Link("twitch", "ally") { Name = "Somebody else" }));
    }

    [Theory]
    [InlineData("other", "example.com", "My page", null)]
    [InlineData("other", "example.com", "", "Give it a name")]
    [InlineData("other", "", "My page", "https://")]
    [InlineData("other", "https://example.com:8443/", "My page", "without a port or an IP address")]
    [InlineData("other", "https://example.com/ファイナルファンタジーファイナルファンタジー", "My page", "too long")]
    [InlineData("other", "http://example.com", "My page", "https://")]
    [InlineData("spotify", "https://open.spotify.com/user/ally", "", null)]
    [InlineData("spotify", "https://open.spotify.com/track/ally", "", "link to your Spotify profile")]
    [InlineData("spotify", "", "Ally", "link to your Spotify profile")]
    [InlineData("spotify", "https://open.spotify.com/user/ally", "012345678901234567890123456789012", "32 letters")]
    [InlineData("twitch", "a/b", "", "Twitch")]
    public void WhatIsWrongIsExplained(string kind, string input, string name, string? words)
    {
        var problem = Site(kind).Problem(input, name);
        if (words is null) Assert.Null(problem);
        else Assert.Contains(words, problem);
    }

    [Theory]
    [InlineData("https://www.instagram.com/ally/?hl=en", "instagram", "ally")]
    [InlineData("instagram.com/ally", "instagram", "ally")]
    [InlineData("https://ally.carrd.co", "carrd", "ally")]
    [InlineData("https://bsky.app/profile/ally.bsky.social", "bluesky", "ally.bsky.social")]
    [InlineData("https://open.spotify.com/user/31abc", "spotify", "31abc")]
    [InlineData("https://example.com/ally", "other", "https://example.com/ally")]
    [InlineData("https://www.instagram.com/p/xyz/", "instagram", null)]
    [InlineData("https://open.spotify.com/track/31abc", "spotify", null)]
    public void AnAddressTellsWhichSiteItIs(string pasted, string kind, string? handle)
    {
        var found = LinkSite.OfAddress(pasted);
        Assert.Equal((kind, handle), (found?.Site.Kind, found?.Link?.Handle));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ally")]
    [InlineData("ally.bsky.social")]
    [InlineData("https://")]
    [InlineData("http://example.com/")]
    [InlineData("https://127.0.0.1/")]
    public void WhatIsNoAddressIsNoSite(string pasted) => Assert.Null(LinkSite.OfAddress(pasted));

    [Fact]
    public void EditingALinkAgainChangesNothing()
    {
        foreach (var site in LinkSite.All)
        {
            var handle = site.Kind switch { Link.Other => "https://example.com/a?b=%20#c", "bluesky" => "ally.bsky.social", _ => Id };
            Assert.Equal(handle, site.Parse(site.ToEdit(handle))?.Handle);
        }
    }
}

public class PictureLinkTests
{
    private const string Id = "123456789012345678", Hash = "0123456789abcdef0123456789abcdef";
    private const string Avatar = $"https://cdn.discordapp.com/avatars/{Id}/{Hash}.png";

    [Theory]
    [InlineData(Avatar)]
    [InlineData($"https://cdn.discordapp.com/banners/{Id}/a_{Hash}.png")]
    [InlineData($"https://cdn.discordapp.com/guilds/{Id}/users/{Id}/avatars/{Hash}.png")]
    [InlineData("https://i.postimg.cc/AbCdE123/picture.png")]
    public void CanonicalLinksPassAndParseToThemselves(string link)
    {
        Assert.True(PictureLink.IsCanonical(link));
        Assert.Equal(link, PictureLink.Parse(link, out var problem));
        Assert.Null(problem);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(Avatar + "\n")]
    [InlineData(Avatar + "?size=4096")]
    [InlineData($"http://cdn.discordapp.com/avatars/{Id}/{Hash}.png")]
    [InlineData($"https://cdn.discordapp.com.evil.com/avatars/{Id}/{Hash}.png")]
    [InlineData($"https://cdn.discordapp.com/avatars/12345/{Hash}.png")]
    [InlineData($"https://cdn.discordapp.com/avatars/{Id}/{Hash}.gif")]
    [InlineData($"https://cdn.discordapp.com/icons/{Id}/{Hash}.png")]
    [InlineData($"https://cdn.discordapp.com/avatars/١٢٣٤٥٦٧٨٩٠١٢٣٤٥٦٧٨/{Hash}.png")]
    [InlineData("https://i.postimg.cc/AbCdE12/picture.png")]
    [InlineData("https://i.postimg.cc/AbCdE1234/picture.png")]
    [InlineData("https://i.postimg.cc/AbCdE123/Ann-Example.png")]
    [InlineData("https://i.postimg.cc/AbCdE123/picture.png?dl=1")]
    [InlineData("https://ixpostimg.cc/AbCdE123/picture.png")]
    [InlineData("https://i.imgur.com/AbC12.png")]
    public void OthersAreNotCanonical(string? link)
    {
        Assert.False(PictureLink.IsCanonical(link));
        if (link is not null) Assert.Throws<ArgumentException>(() => PictureLink.FetchUrl(link, PictureUse.Portrait));
    }

    [Theory]
    [InlineData($" https://cdn.discordapp.com/avatars/{Id}/{Hash}.webp?size=1024&animated=true ", Avatar)]
    [InlineData($"https://media.discordapp.net/avatars/{Id}/{Hash}", Avatar)]
    [InlineData($"cdn.discordapp.com/avatars/{Id}/{Hash}.png", Avatar)]
    [InlineData("https://i.postimg.cc/AbCdE123/ffxiv-dx11-2026-12-25.png", "https://i.postimg.cc/AbCdE123/picture.png")]
    [InlineData(" I.postimg.cc/AbCdE123/Ann_Example%20(1).jpg?dl=1 ", "https://i.postimg.cc/AbCdE123/picture.png")]
    public void PastedLinksBecomeCanonical(string pasted, string expected)
    {
        Assert.Equal(expected, PictureLink.Parse(pasted, out _));
        Assert.True(PictureLink.IsCanonical(expected));
    }

    [Theory]
    [InlineData("", "can't use this link")]
    [InlineData("https://evil.com/i.postimg.cc/AbCdE123/a.png", "")]
    [InlineData("https://postimg.cc/AbCdE123", "Direct link")]
    [InlineData("https://postimg.cc/gallery/AbCdE12", "Direct link")]
    [InlineData("[url=https://postimg.cc/AbCdE123][img]https://i.postimg.cc/AbCdE123/a.png[/img][/url]", "Direct link")]
    [InlineData("https://i.postimg.cc/AbCdE\u212A23/a.png", "")] // the Kelvin sign equals k when case is ignored
    [InlineData("https://i.imgur.com/AbCdE12.png", "Postimages")]
    [InlineData("https://cdn.discordapp.com/attachments/1/2/a.png?ex=1", "stop working")]
    public void OtherLinksAreExplained(string pasted, string words)
    {
        Assert.Null(PictureLink.Parse(pasted, out var problem));
        Assert.Contains(words, problem);
    }

    [Fact]
    public void FetchesASizeThatFits()
    {
        Assert.Equal(Avatar + "?size=128", PictureLink.FetchUrl(Avatar, PictureUse.Bubble));
        Assert.Equal(Avatar + "?size=256", PictureLink.FetchUrl(Avatar, PictureUse.Portrait));
        Assert.Equal(Avatar + "?size=1024", PictureLink.FetchUrl(Avatar, PictureUse.Banner));
        Assert.Equal("https://i.postimg.cc/AbCdE123/picture.png", PictureLink.FetchUrl("https://i.postimg.cc/AbCdE123/picture.png", PictureUse.Bubble));
    }

    [Theory]
    [InlineData(PictureUse.Bubble, 1, 128)]
    [InlineData(PictureUse.Bubble, 2, 256)]
    [InlineData(PictureUse.Bubble, 3, 512)]
    [InlineData(PictureUse.Portrait, 1, 256)]
    [InlineData(PictureUse.Portrait, 2, 512)]
    [InlineData(PictureUse.Portrait, 3, 512)]
    public void FetchesAFramedPictureLargeEnough(PictureUse use, int zoom, int size)
    {
        Assert.Equal($"{Avatar}?size={size}", PictureLink.FetchUrl(Avatar, use, zoom));
    }
}

public class PaletteTests
{
    [Fact]
    public void TextStaysReadableWhateverIsPicked()
    {
        var random = new Random(4711);
        uint Color() => (uint)random.Next(0x1000000);
        uint? Maybe() => random.Next(4) == 0 ? null : Color();
        for (var i = 0; i < 20_000; i++)
        {
            var profile = new Profile { Color = Color(), Background = Maybe(), BackgroundEnd = Maybe(), Panel = Maybe(), Text = Maybe() };
            AssertReadable(Palette.For(profile), $"{profile.Color:x6} {profile.Background:x6} {profile.BackgroundEnd:x6} {profile.Panel:x6} {profile.Text:x6}");
        }
        AssertReadable(Palette.For(new Profile()), "default");
    }

    private static void AssertReadable(Palette p, string picked)
    {
        // Everything between the two colours of the background: the text can be scrolled to anywhere on it. A little less, for the rounding on the way.
        for (var step = 0; step <= 10; step++)
        {
            var on = Palette.Mix(p.Window, p.WindowEnd, step / 10.0);
            foreach (var text in p.HasCard ? [p.HeadText, p.HeadQuiet] : new[] { p.HeadText, p.HeadQuiet, p.Text, p.Body, p.Quiet })
                Assert.True(Palette.Contrast(text, on) >= Palette.MinContrast - 0.05, $"{text:x6} on {on:x6} in the fade, picked {picked}");
        }
        foreach (var (text, on, what) in new[]
        {
            (p.HeadText, p.Window, "head"), (p.HeadQuiet, p.Window, "head quiet"),
            (p.Text, p.Card, "text"), (p.Body, p.Card, "body"), (p.Quiet, p.Card, "quiet"),
            (p.Text, p.Sidebar, "sidebar"), (p.Body, p.Sidebar, "sidebar body"), (p.Quiet, p.Sidebar, "sidebar quiet"),
            (p.Text, p.Selected, "selected"), (p.Text, p.Hover, "hover"), (p.Text, p.Button, "button"), (p.Text, p.ButtonHover, "button hover"),
            (p.TagText, p.TagFill, "tag"), (p.FieldText, p.Field, "field"),
        })
            Assert.True(Palette.Contrast(text, on) >= Palette.MinContrast, $"{what} {text:x6} on {on:x6}, picked {picked}");
    }

    [Fact]
    public void EverythingOnACardOfTheSettingsStaysReadable()
    {
        var random = new Random(4711);
        uint Color() => (uint)random.Next(0x1000000);
        uint? Maybe() => random.Next(4) == 0 ? null : Color();
        for (var i = 0; i < 20_000; i++)
        {
            var profile = i == 0 ? new Profile() : new Profile { Color = Color(), Background = Maybe(), BackgroundEnd = Maybe(), Panel = Maybe(), Text = Maybe() };
            var p = Palette.For(profile).OnGroup();
            var (fill, ink) = p.Tint(Color());
            foreach (var (text, on, what) in new[]
            {
                (p.Text, p.Card, "text"), (p.Quiet, p.Card, "quiet"), (p.Text, p.Button, "button"), (p.Text, p.ButtonHover, "button hover"), (ink, fill, "icon"),
            })
                Assert.True(Palette.Contrast(text, on) >= Palette.MinContrast, $"{what} {text:x6} on {on:x6}, picked {profile.Color:x6} {profile.Background:x6} {profile.BackgroundEnd:x6} {profile.Panel:x6} {profile.Text:x6}");
        }
    }

    [Fact]
    public void TheLogoIsSoftOnLightAndClearOnDark()
    {
        var random = new Random(4711);
        for (var i = 0; i < 5_000; i++)
        {
            var p = Palette.For(new Profile { Color = (uint)random.Next(0x1000000), Panel = (uint)random.Next(0x1000000) });
            var contrast = Palette.Contrast(p.Logo, p.Sidebar);
            if (p.LogoOnLight) Assert.InRange(contrast, Palette.LogoContrast - 0.1, Palette.LogoContrast + 0.1);
            else Assert.True(contrast >= Palette.MinContrast, $"{p.Logo:x6} on {p.Sidebar:x6}");
        }
        // The design's own colours are written out, so they have to be the ones it would get.
        var soft = Palette.For(new Profile { Color = Profile.DefaultColor ^ 1 }).Logo;
        Assert.True(soft == Palette.Default.Logo, $"{soft:x6}");
        Assert.True(Palette.Default.LogoOnLight);
    }

    [Fact]
    public void AFadeStaysAsPickedUnlessNoTextCouldBeReadOnAllOfIt()
    {
        var p = Palette.For(new Profile { Background = 0x5B2A86, BackgroundEnd = 0x1B1A26 });
        Assert.Equal((0x5B2A86u, 0x1B1A26u, true), (p.Window, p.WindowEnd, p.Fades));
        // Only the end that is in the way moves.
        p = Palette.For(new Profile { Background = 0xF7B6D2, BackgroundEnd = 0x2B1055 });
        Assert.Equal(0x2B1055u, p.WindowEnd);
        Assert.NotEqual(0xF7B6D2u, p.Window);
        // The same colour twice is no fade.
        Assert.Equal(Palette.For(new Profile { Background = 0x5B2A86 }), Palette.For(new Profile { Background = 0x5B2A86, BackgroundEnd = 0x5B2A86 }));
        Assert.False(Palette.Default.Fades);
    }

    [Fact]
    public void SurprisesCanBeReadAndAreShownAsTheyAre()
    {
        foreach (var vibe in Enum.GetValues<Vibe>())
        {
            var surprise = new Surprise(new Random(4711));
            Theme? before = null;
            for (var i = 0; i < 500; i++)
            {
                var theme = surprise.Next(vibe);
                var profile = new Profile();
                theme.ApplyTo(profile);
                Assert.Equal(theme, Theme.Of(profile));
                Assert.NotEqual(before, theme);
                before = theme;
                var p = Palette.For(profile);
                AssertReadable(p, $"{vibe} {theme}");
                Assert.True((p.Window, p.WindowEnd) == (theme.Background, theme.BackgroundEnd), $"{vibe} {theme} had to be changed");
                Assert.True(Palette.Contrast(theme.Color, p.Window) >= 3 && Palette.Contrast(theme.Color, p.WindowEnd) >= 3, $"{vibe} {theme}: the accent is lost on it");
            }
        }
    }

    // Pixels of these colours, each with its share, as solid as told.
    private static Theme[] ThemesOf(byte solid, params (uint Rgb, int Share)[] colours)
    {
        var pixels = colours.SelectMany(colour => Enumerable.Repeat(colour.Rgb, colour.Share)).ToList();
        return PictureThemes.Of(pixels.Count, 1, pixels.Count * 4, pixels.SelectMany(rgb => new[] { (byte)rgb, (byte)(rgb >> 8), (byte)(rgb >> 16), solid }).ToArray());
    }

    [Fact]
    public void ThemesFromAnyPictureCanBeReadAndAreShownAsTheyAre()
    {
        var random = new Random(4711);
        for (var i = 0; i < 1000; i++)
        {
            var colours = Enumerable.Range(0, random.Next(1, 5)).Select(_ => ((uint)random.Next(0x1000000), random.Next(1, 40))).ToArray();
            foreach (var theme in ThemesOf(255, colours))
            {
                var profile = new Profile();
                theme.ApplyTo(profile);
                var (p, what) = (Palette.For(profile), $"{theme} from {string.Join(", ", colours)}");
                AssertReadable(p, what);
                Assert.True((p.Window, p.WindowEnd) == (theme.Background, theme.BackgroundEnd), $"{what} had to be changed");
                Assert.True(Palette.Contrast(theme.Color, p.Window) >= 3 && Palette.Contrast(theme.Color, p.WindowEnd) >= 3, $"{what}: the accent is lost on it");
            }
        }
    }

    [Fact]
    public void ThemesHaveTheHuesOfThePicture()
    {
        static double Hue(uint? rgb) => Oklch.Of(rgb!.Value).Hue;
        // Mostly grey, with blue and some orange.
        var themes = ThemesOf(255, (0x808080, 60), (0x2050D0, 25), (0xE08020, 12));
        Assert.Equal(PictureThemes.Count, themes.Length);
        Assert.Equal(Hue(0x2050D0), Hue(themes[1].Background), 4.0);
        Assert.Equal(Hue(0xE08020), Hue(themes[1].Color), 4.0);
        Assert.Equal(Hue(0xE08020), Hue(themes[3].Background), 4.0);
        // On both sides of where the wheel starts again.
        Assert.InRange(Math.Abs(Hue(ThemesOf(255, (0xD02058, 10), (0xD02030, 10))[1].Background)), 0.0, 25.0);
    }

    [Fact]
    public void APictureWithoutColoursOrPixelsIsFineToo()
    {
        foreach (var theme in ThemesOf(255, (0x202020, 5), (0xF0F0F0, 5))) Assert.InRange(Oklch.Of(theme.Background!.Value).Chroma, 0.0, 0.005);
        Assert.Empty(ThemesOf(0, (0xFF0000, 5)));
    }

    [Fact]
    public void WithoutAVibeTheNextSurpriseHasAnotherOne()
    {
        // Only Neon colours the name, so there are never two of those in a row.
        var surprise = new Surprise(new Random(1));
        var themes = Enumerable.Range(0, 200).Select(_ => surprise.Next()).ToList();
        Assert.Equal(themes.Count, themes.Distinct().Count());
        Assert.DoesNotContain(themes.Zip(themes.Skip(1)), pair => pair.First.NameColor is not null && pair.Second.NameColor is not null);
    }

    [Fact]
    public void NothingPickedIsTheDesignsOwnPaletteAndReadablePicksAreKept()
    {
        Assert.Equal(Palette.Default, Palette.For(new Profile()));
        var p = Palette.For(new Profile { Background = 0x101010, Text = 0xFFEEDD });
        Assert.Equal((0x101010u, 0xFFEEDDu, false), (p.Window, p.HeadText, p.HasCard));
        Assert.Equal(21, Palette.Contrast(0x000000, 0xFFFFFF), 3);
    }
}
