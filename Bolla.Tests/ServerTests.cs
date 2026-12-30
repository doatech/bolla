using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Bolla.Core;
using static Bolla.Tests.ServerTests;

namespace Bolla.Tests;

// The server of this repository, with an empty database of its own.
public class LocalServer : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("bolla-tests").FullName;
    private readonly Process process;

    public string Url { get; }

    public LocalServer() : this(ServerFile())
    {
    }

    protected LocalServer(params string[] node)
    {
        using (var free = new TcpListener(IPAddress.Loopback, 0))
        {
            free.Start();
            Url = $"http://127.0.0.1:{((IPEndPoint)free.LocalEndpoint).Port}";
        }
        var start = new ProcessStartInfo("node", node) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var name in start.Environment.Keys.Where(name => name is "KEY_PATH" or "MAX_PROFILES" or "PROFILE_TTL_DAYS" or "PUBLIC_URL" or "PLUGIN_DIR").ToList())
            start.Environment.Remove(name);
        start.Environment["HOST"] = "127.0.0.1";
        start.Environment["PORT"] = new Uri(Url).Port.ToString();
        start.Environment["DB_PATH"] = Path.Combine(folder, "test.db");
        start.Environment["NEW_PROFILES_PER_DAY"] = "1000";
        start.Environment["REQUIRE_DISCORD"] = "0";

        var said = new List<string>();
        var listening = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Hear(string? line)
        {
            if (line is null) return;
            lock (said) said.Add(line);
            if (line.Contains("listening on")) listening.TrySetResult(true);
        }
        process = Process.Start(start)!;
        process.EnableRaisingEvents = true;
        process.Exited += (_, _) => listening.TrySetResult(false);
        process.OutputDataReceived += (_, e) => Hear(e.Data);
        process.ErrorDataReceived += (_, e) => Hear(e.Data);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        if (listening.Task.Wait(TimeSpan.FromSeconds(30)) && listening.Task.Result) return;
        Dispose();
        lock (said) throw new InvalidOperationException($"The server did not start:\n{string.Join('\n', said)}");
    }

    protected static string ServerFile([CallerFilePath] string here = "") => Path.Combine(Path.GetDirectoryName(here)!, "..", "server", "server.ts");

    public void Dispose()
    {
        if (!process.HasExited) process.Kill();
        process.WaitForExit();
        process.Dispose();
        Directory.Delete(folder, recursive: true);
        GC.SuppressFinalize(this);
    }
}

// The same with the need to register, and a stand-in for Discord that takes the access for the account's ID.
public sealed class LocalServerWithDiscord() : LocalServer("--input-type=module", "-e", """
    import { createServer as listen } from 'node:http';
    import { pathToFileURL } from 'node:url';
    const { createServer } = await import(pathToFileURL(process.argv[2]).href);
    const discord = listen((request, response) => {
      const account = request.headers.authorization.slice('Bearer '.length);
      response.end(JSON.stringify({ application: { id: '1586015724369871130' }, user: { id: account } }));
    });
    discord.listen(0, '127.0.0.1', () => {
      const discordUrl = `http://127.0.0.1:${discord.address().port}`;
      createServer({ discordUrl }).listen(process.env.PORT, '127.0.0.1', () => console.log('listening on'));
    });
    """, "test", ServerFile());

public class RegisterServerTests(LocalServerWithDiscord server) : IClassFixture<LocalServerWithDiscord>
{
    private const string Luna = "100000000000000001", Nova = "100000000000000002";
    private static readonly Session Ann = Character("Ann Moves"), Bob = Character("Bob Stays");

    private static Session Character(string name) => new(Ident.ForCharacter(name, 73), name, 73);

    // One PC of a player.
    private RelayClient Client(Session me, char secret, string? account, Func<Profile> profile, Action<Profile>? returned = null, ProfileCache? cache = null)
    {
        var published = new List<string>();
        return new RelayClient(new SocketsHttpHandler(), () => me, _ => new RelaySettings(server.Url, true, true, new string(secret, 43), profile(), [.. published], []), cache ?? new(), _ => { },
            (ident, on, _) => { published.Remove(ident); if (on) published.Add(ident); })
        {
            DiscordAccess = () => Task.FromResult(account),
            Returned = (_, theirs) =>
            {
                returned!(theirs);
                return Task.CompletedTask;
            },
        };
    }

    [Fact]
    public async Task ANewPcWithTheSameAccountGetsEverythingBack()
    {
        var written = new Profile { Name = "Ann", Bio = "for friends", Status = "hi", FriendsOnly = ["bio"], Links = [new Link("x", "ann") { FriendsOnly = true }] };
        using var old = Client(Ann, 'a', Luna, () => written);
        using var bob = Client(Bob, 'b', Nova, () => new() { Name = "Bob" });
        await old.SyncOnceAsync(default);
        await bob.SyncOnceAsync(default);
        Assert.False(old.Connection.Refused, old.Connection.Detail);
        Assert.Null(await old.AddFriendAsync(Bob.Ident));
        Assert.Null(await bob.AddFriendAsync(Ann.Ident));

        using var stranger = Client(Ann, 'd', Nova, () => new());
        await stranger.SyncOnceAsync(default);
        Assert.True(stranger.Connection is { Refused: true, Taken: true, NeedsDiscord: false });
        using var without = Client(Ann, 'e', null, () => new());
        await without.SyncOnceAsync(default);
        Assert.True(without.Connection is { Taken: true, NeedsDiscord: true });

        var (mine, cache) = (new Profile(), new ProfileCache());
        using var moved = Client(Ann, 'c', Luna, () => mine, theirs => mine = theirs, cache);
        await moved.SyncOnceAsync(default);
        Assert.False(moved.Connection.Refused, moved.Connection.Detail);
        Assert.Equal(JsonSerializer.Serialize(written.Normalized()), JsonSerializer.Serialize(mine));
        Assert.Equal([Bob.Ident], moved.Social.Friends.Select(friend => friend.Ident));
        Assert.Equal(JsonSerializer.Serialize(mine), JsonSerializer.Serialize(cache.Get(Ann.Ident)));
        await Assert.ThrowsAnyAsync<Exception>(() => old.SyncOnceAsync(default));
    }

    [Fact]
    public async Task TurningSharingOffOnOnePcLeavesWhatTheOtherHasSaved()
    {
        var me = Character("Ann Twice");
        var (here, there) = (new Profile { Name = "Ann", Bio = "written here" }, new Profile());
        using var first = Client(me, 'a', Luna, () => here, theirs => here = theirs);
        await first.SyncOnceAsync(default);

        var share = true;
        using var second = new RelayClient(new SocketsHttpHandler(), () => me,
            _ => new RelaySettings(server.Url, true, share, new string('b', 43), there, [me.Ident], share ? [] : [me.Ident]), new(), _ => { }, (_, _, _) => { })
        {
            DiscordAccess = () => Task.FromResult<string?>(Luna),
            Returned = (_, theirs) => Task.FromResult(there = theirs),
        };
        await second.SyncOnceAsync(default);
        Assert.Equal("written here", there.Bio);
        share = false;
        await second.SyncOnceAsync(default);

        await Assert.ThrowsAnyAsync<Exception>(() => first.SyncOnceAsync(default)); // it was the other's
        await first.SyncOnceAsync(default);
        Assert.Equal(LinkState.Connected, first.Connection.State);
        Assert.Equal("written here", here.Bio);
    }
}

// The plugin's own network code against the real server, for what the two have to agree on. The other tests use stand-ins, which can't tell
// when one side changes. Every test has characters of its own.
public class ServerTests(LocalServer server) : IClassFixture<LocalServer>
{
    private const string Discord = "https://cdn.discordapp.com/avatars/123456789012345678/a_0123456789abcdef0123456789abcdef.png";

    internal sealed class Player : IDisposable
    {
        public readonly ProfileCache Cache = new();
        public readonly RelayClient Client;
        public readonly List<string> Published = [], NotShown = [], Deleted = [];
        public Session Me;
        public RelaySettings Settings;

        // Stands between the plugin and the server.
        public readonly Line Line = new();

        public Player(LocalServer server, string name, char secret = 'a')
        {
            Me = new Session(Core.Ident.ForCharacter(name, 73), name, 73);
            Settings = new RelaySettings(server.Url, true, true, new string(secret, 43), new Profile { Name = "Nick" }, Published, []);
            Client = new RelayClient(Line, () => Me, _ => Settings with { PublishedIdents = [.. Published], NotShown = [.. NotShown] }, Cache, _ => { },
                (ident, on, wasDeleted) => { Published.Remove(ident); if (on) Published.Add(ident); else NotShown.Remove(ident); if (wasDeleted) Deleted.Add(ident); })
            {
                NotShownChanged = (ident, on) => { NotShown.Remove(ident); if (on) NotShown.Add(ident); },
            };
        }

        public string Ident => Me.Ident;
        public void Share(bool on) => Settings = Settings with { Share = on, Withdrawn = on ? [] : [Ident] };
        public void DeleteData() => Settings = Settings with { Share = false, Withdrawn = [Ident], Deleted = [Ident] };
        public void Meets(params Player[] others) => Client.SetNearbyPrefixes(others.Select(other => Core.Ident.Prefix(other.Ident)).ToHashSet());
        public Task Poll() => Client.SyncOnceAsync(CancellationToken.None);
        public void Dispose() => Client.Dispose();
    }

    internal sealed class Line() : DelegatingHandler(new SocketsHttpHandler())
    {
        public string? LoseReplyTo, HoldBack;
        private Func<Task>? held;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var call = $"{request.Method} {request.RequestUri!.AbsolutePath}";
            if (call == HoldBack)
            {
                var late = new HttpRequestMessage(request.Method, request.RequestUri) { Content = new ByteArrayContent(await request.Content!.ReadAsByteArrayAsync(ct)) };
                late.Headers.Authorization = request.Headers.Authorization;
                held = async () => (await base.SendAsync(late, CancellationToken.None)).EnsureSuccessStatusCode();
                throw new HttpRequestException("timed out");
            }
            var response = await base.SendAsync(request, ct);
            return call == LoseReplyTo ? throw new HttpRequestException("lost") : response;
        }

        public Task LetThrough() => held!();
    }

    // Twice: the first one to ask is only seen once the other one has said who is around.
    internal static async Task PollAll(params Player[] players)
    {
        for (var round = 0; round < 2; round++)
        {
            foreach (var player in players) await player.Poll();
        }
    }

    internal static async Task<(Player, Player)> Friends(LocalServer server, string name, string other)
    {
        var (a, b) = (new Player(server, name), new Player(server, other));
        await PollAll(a, b);
        Assert.Null(await a.Client.AddFriendAsync(b.Ident));
        Assert.Null(await b.Client.AddFriendAsync(a.Ident));
        await PollAll(a, b);
        return (a, b);
    }

    [Fact]
    public async Task AProfileAtEveryLimitIsTakenAndComesBackTheSame()
    {
        using var ann = new Player(server, "Ann Full");
        string Text(int length) => string.Concat(Enumerable.Repeat("😀", length / 2));
        var hidden = Enumerable.Range(0, Link.MaxHiddenFrom).Select(i => Ident.ForCharacter("Someone Else", (uint)i)).Order(StringComparer.Ordinal).ToList();
        var profile = new Profile
        {
            Name = Text(Profile.MaxName), Status = Text(Profile.MaxStatus), Bio = Text(Profile.MaxBio), Tags = [.. Enumerable.Repeat(Text(Profile.MaxTag), Profile.MaxTags)],
            Color = 0xFFFFFF, Icon = uint.MaxValue, Background = 1, BackgroundEnd = 2, Panel = 3, Text = 4, Bubble = 5, Glow = 8, NameColor = 6, Avatar = Discord, Banner = "https://i.postimg.cc/abcdefgh/picture.png", AvatarFrame = new(300, 0, 1000), BannerFrame = new(150, 20, 500),
            Pattern = new('z', 16), PatternInBubbleColour = true, PatternColour = 7, ShortBubble = true, CropBottom = true,
            // & is sent as an escape, as six characters.
            Links = [.. Enumerable.Repeat(new Link(Link.Other, "https://example.com/".PadRight(WebAddress.MaxLength, '&')) { Name = Text(Profile.MaxLinkName), FriendsOnly = true, NoButton = true, HiddenFrom = hidden }, Profile.MaxLinks)],
            FriendsOnly = [.. Profile.Restrictable], Audience = Profile.Friends,
        }.Normalized();
        ann.Settings = ann.Settings with { Profile = profile, ShareBubbleStatus = false, Blocked = [.. Enumerable.Range(0, 500).Select(i => Ident.ForCharacter("Someone Blocked", (uint)i))] };
        profile.NoBubbleStatus = true;
        profile.Fc = new FreeCompany(Text(Profile.MaxName), "0123456789abcdef");
        ann.Me = ann.Me with { Fc = profile.Fc };

        await ann.Poll();

        Assert.False(ann.Client.Connection.Refused, ann.Client.Connection.Detail);
        Assert.Equal(JsonSerializer.Serialize(profile), JsonSerializer.Serialize(ann.Cache.Get(ann.Ident)));
    }

    [Fact]
    public async Task EverySiteIsTakenAndComesBackTheSame()
    {
        using var ann = new Player(server, "Ann Linked");
        foreach (var sites in LinkSite.All.Chunk(Profile.MaxLinks))
        {
            var links = sites.Select(site => new Link(site.Kind, site.Kind == Link.Other ? "https://xn--bcher-kva.example/a(b)?c=[d]&e=%20;'!$*+,=:@~#/?" : "ally") { Name = site.TakesName ? "Ally's page" : null }).ToList();
            ann.Settings = ann.Settings with { Profile = new Profile { Links = links } };
            await ann.Poll();
            Assert.False(ann.Client.Connection.Refused, ann.Client.Connection.Detail);
            Assert.Equal(links, ann.Cache.Get(ann.Ident)!.Links);
        }
    }

    [Fact]
    public async Task WhoeverSharesNoStatusInTheBubbleTellsTheOthers()
    {
        using var ann = new Player(server, "Ann Quiet");
        using var bob = new Player(server, "Bob Quiet");
        ann.Settings = ann.Settings with { Profile = new Profile { Status = "hi" } };
        ann.Meets(bob);
        bob.Meets(ann);
        await PollAll(ann, bob);
        Assert.True(bob.Client.LookupNearby(ann.Ident) is { Status: "hi", NoBubbleStatus: false });

        ann.Settings = ann.Settings with { ShareBubbleStatus = false };
        await PollAll(ann, bob);
        Assert.True(bob.Client.LookupNearby(ann.Ident) is { Status: "hi", NoBubbleStatus: true });
    }

    [Fact]
    public async Task AnEmptyProfileIsTakenAndComesBackTheSame()
    {
        using var ann = new Player(server, "Ann Empty");
        ann.Settings = ann.Settings with { Profile = new Profile() };

        await ann.Poll();

        Assert.False(ann.Client.Connection.Refused, ann.Client.Connection.Detail);
        Assert.Equal(JsonSerializer.Serialize(new Profile()), JsonSerializer.Serialize(ann.Cache.Get(ann.Ident)));
    }

    [Fact]
    public async Task FriendsSeeEveryStateAndTheJob()
    {
        var (ann, bob) = await Friends(server, "Ann State", "Bob State");
        using (ann)
        using (bob)
        {
            foreach (var state in new[] { SocialStates.Away, SocialStates.Busy, SocialStates.Party, SocialStates.Roleplaying, SocialStates.Camera, SocialStates.Online })
            {
                bob.Me = bob.Me with { State = state, Job = 42 };
                await PollAll(bob, ann);
                Assert.Equal((true, state, 42u), (ann.Client.Social.FriendOf(bob.Ident)!.Online, ann.Client.Social.FriendOf(bob.Ident)!.State, ann.Client.Social.FriendOf(bob.Ident)!.Job));
            }
            bob.Settings = bob.Settings with { Invisible = true };
            await PollAll(bob, ann);
            Assert.False(ann.Client.Social.FriendOf(bob.Ident)!.Online);
        }
    }

    [Fact]
    public async Task ARequestBecomesAFriendshipAndABlockEndsIt()
    {
        using var ann = new Player(server, "Ann Friend");
        using var bob = new Player(server, "Bob Friend");
        await PollAll(ann, bob);

        Assert.Null(await ann.Client.AddFriendAsync(bob.Ident));
        await PollAll(ann, bob);
        Assert.Equal(Relation.Asked, ann.Client.Social.RelationTo(bob.Ident));
        Assert.Equal([new Person(ann.Ident, "Ann Friend", 73)], bob.Client.Social.Incoming);

        Assert.Null(await bob.Client.AddFriendAsync(ann.Ident));
        await PollAll(ann, bob);
        Assert.Equal((bob.Ident, "Bob Friend", 73u), Assert.Single(ann.Client.Social.Friends.Select(friend => (friend.Ident, friend.Name, friend.World))));
        Assert.NotNull(ann.Client.Lookup(bob.Ident)); // from anywhere, while they are friends

        Assert.Null(await bob.Client.BlockAsync(ann.Ident));
        await PollAll(ann, bob);
        Assert.Equal((Relation.None, Relation.None), (ann.Client.Social.RelationTo(bob.Ident), bob.Client.Social.RelationTo(ann.Ident)));
        Assert.Equal([ann.Ident], bob.Client.Social.Blocked);
        Assert.Null(ann.Client.Lookup(bob.Ident));

        Assert.Null(await bob.Client.UnblockAsync(ann.Ident));
        await bob.Poll();
        Assert.Empty(bob.Client.Social.Blocked);
    }

    [Fact]
    public async Task OnlyRequestsFromThoseThePlayerChoseShow()
    {
        using var ann = new Player(server, "Ann Choosy");
        using var near = new Player(server, "Bob Beside");
        using var far = new Player(server, "Cid Faraway");
        ann.Settings = ann.Settings with { Askers = Askers.Near };
        ann.Meets(near);
        near.Meets(ann);
        near.Settings = near.Settings with { Invisible = true }; // that doesn't make a difference
        await PollAll(ann, near, far);
        var heard = new List<string>();
        ann.Client.RequestReceived += people => heard.AddRange(people.Select(person => person.Name));

        Assert.Null(await near.Client.AddFriendAsync(ann.Ident));
        Assert.Null(await far.Client.AddFriendAsync(ann.Ident));
        await PollAll(ann, near, far);
        Assert.Equal(["Bob Beside"], ann.Client.Social.Incoming.Select(person => person.Name));
        Assert.Equal(["Bob Beside"], heard);
        Assert.Equal(Relation.Asked, far.Client.Social.RelationTo(ann.Ident));

        // It also counts without sharing.
        ann.Settings = ann.Settings with { Askers = Askers.Nobody };
        ann.Share(false);
        await PollAll(ann, far);
        Assert.True(ann.Client.Social.Loaded);
        Assert.Empty(ann.Client.Social.Incoming);
        Assert.Equal(Relation.Asked, far.Client.Social.RelationTo(ann.Ident));

        ann.Settings = ann.Settings with { Askers = Askers.Everyone };
        await ann.Poll();
        Assert.Equal(["Bob Beside", "Cid Faraway"], ann.Client.Social.Incoming.Select(person => person.Name).Order());
        Assert.Equal(["Bob Beside", "Cid Faraway"], heard);
    }

    [Fact]
    public async Task ABlockComesBackWithAProfileTheServerLost()
    {
        using var ann = new Player(server, "Ann Lost");
        using var bob = new Player(server, "Bob Lost");
        (ann.Settings, bob.Settings) = (ann.Settings with { Blocked = [bob.Ident] }, bob.Settings with { Blocked = [] });
        ann.Meets(bob);
        bob.Meets(ann);
        await PollAll(ann, bob);
        Assert.Equal([bob.Ident], ann.Client.Social.Blocked);

        // As the server does with one it has not seen for a long time.
        using (var elsewhere = new Player(server, "Ann Lost"))
        {
            elsewhere.Published.Add(elsewhere.Ident);
            elsewhere.DeleteData();
            await elsewhere.Poll();
        }
        await Assert.ThrowsAnyAsync<Exception>(ann.Poll);
        await PollAll(ann, bob);
        Assert.Equal([bob.Ident], ann.Client.Social.Blocked);
        Assert.Null(bob.Client.LookupNearby(ann.Ident));

        // Afterwards the server's list counts, not the one sent along.
        Assert.Null(await ann.Client.UnblockAsync(bob.Ident));
        ann.Settings = ann.Settings with { Profile = new Profile { Name = "New" } };
        await PollAll(ann, bob);
        Assert.Empty(ann.Client.Social.Blocked);
        Assert.NotNull(bob.Client.LookupNearby(ann.Ident));
    }

    [Fact]
    public async Task PlayersAroundEachOtherSeeWhatIsForThem()
    {
        using var ann = new Player(server, "Ann Near");
        using var bob = new Player(server, "Bob Near");
        bob.Share(false);
        ann.Settings = ann.Settings with
        {
            Profile = new Profile { Bio = "secret", Links = [new Link("twitch", "ann") { FriendsOnly = true }, new Link("x", "ann")], FriendsOnly = ["bio"] },
        };
        ann.Meets(bob);
        await PollAll(ann, bob);
        Assert.Null(bob.Client.LookupNearby(ann.Ident)); // Ann is not around Bob

        bob.Meets(ann);
        await PollAll(ann, bob);
        var seen = bob.Client.LookupNearby(ann.Ident);
        Assert.NotNull(seen);
        Assert.Equal("", seen.Bio);
        Assert.Equal([new Link("x", "ann")], seen.Links);
        Assert.Equal(LinkState.Connected, bob.Client.Connection.State);

        ann.Settings = ann.Settings with { Invisible = true };
        await PollAll(ann, bob);
        Assert.Null(bob.Client.LookupNearby(ann.Ident));
    }

    [Fact]
    public async Task ACrowdLargerThanTheServerTakesIsNoProblem()
    {
        using var ann = new Player(server, "Ann Crowd");
        ann.Client.SetNearbyPrefixes(Enumerable.Range(0, 400).Select(i => (ushort)i).ToHashSet());

        await ann.Poll();

        Assert.Equal(LinkState.Connected, ann.Client.Connection.State);
    }

    [Fact]
    public async Task ACharacterOfAnotherInstallStaysTheirs()
    {
        using var owner = new Player(server, "Ann Taken");
        using var other = new Player(server, "Ann Taken", 'b');
        await owner.Poll();

        await other.Poll();
        Assert.Equal((LinkState.Connected, true, true), (other.Client.Connection.State, other.Client.Connection.Refused, other.Client.Connection.Taken));

        // Someone who had it before: giving it up works, and takes nothing from the owner.
        using var former = new Player(server, "Ann Taken", 'c');
        former.Published.Add(former.Ident);
        former.Share(false);
        await former.Poll();
        Assert.Empty(former.Published);
        Assert.Equal((LinkState.Connected, true), (former.Client.Connection.State, former.Client.Connection.Refused));
        owner.Cache.Clear();
        await owner.Poll();
        Assert.NotNull(owner.Cache.Get(owner.Ident));
    }
}

// With a server of its own, because each allows only so many requests in a minute.
public class StopSharingServerTests(LocalServer server) : IClassFixture<LocalServer>
{
    [Fact]
    public async Task WithoutSharingOnlyTheProfileIsGoneAndItComesBack()
    {
        var (ann, bob) = await Friends(server, "Ann Hides", "Bob Waits");
        using var cat = new Player(server, "Cat Blocked");
        using (ann)
        using (bob)
        {
            ann.Meets(bob, cat);
            bob.Meets(ann);
            cat.Meets(ann);
            await PollAll(ann, bob, cat);
            Assert.Null(await ann.Client.BlockAsync(cat.Ident));
            ann.Share(false);
            await PollAll(ann, bob, cat);

            Assert.Equal([ann.Ident], ann.Published);
            Assert.Equal([ann.Ident], ann.NotShown);
            Assert.Null(bob.Client.Lookup(ann.Ident));
            Assert.True(bob.Client.IsNotSharing(ann.Ident));
            Assert.False(Assert.Single(bob.Client.Social.Friends).Online);
            Assert.Null(cat.Client.Lookup(ann.Ident));
            // Ann still sees friends and players around, and keeps the blocks.
            Assert.True(Assert.Single(ann.Client.Social.Friends).Online);
            Assert.NotNull(ann.Client.LookupNearby(bob.Ident));
            Assert.Equal([cat.Ident], ann.Client.Social.Blocked);

            ann.Share(true);
            await PollAll(ann, bob, cat);
            Assert.Empty(ann.NotShown);
            Assert.NotNull(bob.Client.Lookup(ann.Ident));
            Assert.False(bob.Client.IsNotSharing(ann.Ident));
            Assert.True(Assert.Single(bob.Client.Social.Friends).Online);
            Assert.Null(cat.Client.Lookup(ann.Ident));
            Assert.Equal([cat.Ident], ann.Client.Social.Blocked);

            // From not sharing, everything can still be deleted.
            ann.Share(false);
            await PollAll(ann, bob);
            ann.DeleteData();
            await PollAll(ann, bob);
            Assert.Empty(ann.Published);
            Assert.Empty(ann.NotShown);
            Assert.Empty(bob.Client.Social.Friends);
        }
    }

    [Fact]
    public async Task SharingAgainWorksWhenTheReplyToStoppingWasLost()
    {
        var (ann, bob) = await Friends(server, "Ann Loses", "Bob Loses");
        using (ann)
        using (bob)
        {
            ann.Share(false);
            ann.Line.LoseReplyTo = "POST /v7/unshare";
            await Assert.ThrowsAnyAsync<Exception>(ann.Poll);
            ann.Line.LoseReplyTo = null;
            ann.Share(true);
            await PollAll(ann, bob);
            Assert.NotNull(bob.Client.Lookup(ann.Ident));
        }
    }

    [Fact]
    public async Task WhatArrivesLateIsPutRight()
    {
        var (ann, bob) = await Friends(server, "Ann Slow", "Bob Slow");
        using (ann)
        using (bob)
        {
            // The profile, after sharing was turned off.
            ann.Settings = ann.Settings with { Profile = new Profile { Name = "New" } };
            ann.Line.HoldBack = "PUT /v7/profiles";
            await Assert.ThrowsAnyAsync<Exception>(ann.Poll);
            ann.Line.HoldBack = null;
            ann.Share(false);
            await ann.Poll();
            await ann.Line.LetThrough();
            await PollAll(ann, bob);
            Assert.Null(bob.Client.Lookup(ann.Ident));
            Assert.Equal([ann.Ident], ann.NotShown);

            // Turning it off, after it was turned on again.
            ann.Share(true);
            await PollAll(ann, bob);
            ann.Share(false);
            ann.Line.HoldBack = "POST /v7/unshare";
            await Assert.ThrowsAnyAsync<Exception>(ann.Poll);
            ann.Line.HoldBack = null;
            ann.Share(true);
            await ann.Poll();
            await ann.Line.LetThrough();
            await PollAll(ann, bob);
            Assert.NotNull(bob.Client.Lookup(ann.Ident));
            Assert.Empty(ann.NotShown);
        }
    }

    [Fact]
    public async Task DeletingLeavesNothingOnTheServer()
    {
        var (ann, bob) = await Friends(server, "Ann Leaves", "Bob Stays");
        using (ann)
        using (bob)
        {
            Assert.NotNull(bob.Client.Lookup(ann.Ident));
            ann.DeleteData();
            await PollAll(ann, bob);
            Assert.Empty(ann.Published);
            Assert.Equal([ann.Ident], ann.Deleted);
            Assert.Null(bob.Client.Lookup(ann.Ident));
            Assert.Empty(bob.Client.Social.Friends);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeletingFromThePcBeforeDoesNotSayThatTheDataIsGone(bool isConnected)
    {
        using var now = new Player(server, $"Ann Moved {isConnected}");
        using var before = new Player(server, $"Ann Moved {isConnected}", 'b');
        await now.Poll();
        before.Published.Add(before.Ident);
        before.DeleteData();
        before.Settings = before.Settings with { Online = isConnected };
        await before.Poll();

        Assert.Empty(before.Published); // done with, there is nothing to try again
        Assert.Empty(before.Deleted);
        now.Cache.Clear();
        await now.Poll();
        Assert.NotNull(now.Cache.Get(now.Ident));
    }

    [Fact]
    public async Task ADeletionWhoseAnswerIsLostIsAskedForAgain()
    {
        using var ann = new Player(server, "Ann Unheard");
        await ann.Poll();
        ann.DeleteData();
        ann.Line.LoseReplyTo = "DELETE /v7/profiles";
        await Assert.ThrowsAnyAsync<Exception>(ann.Poll);
        Assert.Equal([ann.Ident], ann.Published);

        ann.Line.LoseReplyTo = null;
        await ann.Poll();
        Assert.Empty(ann.Published);
        Assert.Empty(ann.Deleted); // the server can't tell any more, so the player doesn't hear that it was this one
    }
}
