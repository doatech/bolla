using System.Net;
using System.Text;
using System.Text.Json;
using Bolla.Core;

namespace Bolla.Tests;

public class SocialTests
{
    // Worlds 0 and 65536 do not exist, whatever the hash says.
    private static readonly Person Nowhere = Player("Eve Example", 0), Beyond = Player("Eve Example", 65536);
    private static readonly Person Alice = Player("Alice Example"), Bob = Player("Bob Example"), Carol = Player("Carol Example"), Dave = Player("Dave Example");
    // Fits the protocol, but the game has no such world.
    private const uint UnknownWorld = 9999;
    private const string Secret = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFG";

    private static Person Player(string name, uint world = 73) => new(Ident.ForCharacter(name, world), name, world);

    // Answers as the contract says, for whichever ident asks. The lists are raw entries, so that tests can put anything in them.
    private sealed class FakeServer : HttpMessageHandler
    {
        public readonly List<string> Calls = [];
        public string? LastBody;
        public string[] SentBlocked = []; // with the last profile
        public string[] NotSharing = [];
        public long Social = 1;
        public List<object?> Friends = [], Incoming = [], Outgoing = [], Blocked = [], OnlineFriends = [], Members = [], ExtraProfiles = [];
        public Func<string, HttpResponseMessage?>? Refuse;
        public Func<string, Task>? BeforeReply;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            var json = JsonDocument.Parse(body ?? "{}").RootElement;
            // With whom it is for, and whom it is about.
            var call = $"{request.Method} {request.RequestUri!.AbsolutePath} {json.GetProperty("ident")}{(json.TryGetProperty("other", out var other) ? $" {other}" : "")}".Replace(Alice.Ident, "me");
            lock (Calls) Calls.Add(call);
            LastBody = body;
            if (Refuse?.Invoke(call) is { } refused) return refused;

            if (call == "PUT /v7/profiles me") SentBlocked = json.TryGetProperty("blocked", out var sent) ? sent.Deserialize<string[]>()! : [];
            object? reply = null;
            if (call.StartsWith("POST /v7/unshare")) reply = new { stored = true };
            else if (call.StartsWith("DELETE /v7/profiles")) reply = new { deleted = true };
            else if (call.StartsWith("POST /v7/presence")) reply = new { members = Members, ttl = 30, social = Social, friends = OnlineFriends };
            else if (call.StartsWith("POST /v7/social")) reply = new { social = Social, friends = Friends, incoming = Incoming, outgoing = Outgoing, blocked = Blocked };
            else if (call.StartsWith("POST /v7/profiles"))
            {
                // What is shown depends on who asks, and that has to be proven.
                var viewer = json.GetProperty("ident").GetString()!;
                Assert.Equal($"Bearer {RelayClient.Token(Secret, new Uri("https://relay.test"), viewer)}", request.Headers.Authorization?.ToString());
                var friends = Friends.OfType<Entry>().Select(f => f.ident).ToHashSet();
                reply = new
                {
                    profiles = json.GetProperty("idents").EnumerateArray().Select(e => e.GetString()!)
                        .Select(i => (object?)new { ident = i, rev = RevOf(i), profile = new { name = "N", bio = friends.Contains(i) ? "for friends" : "" }, notShared = NotSharing.Contains(i) ? true : (bool?)null }).Concat(ExtraProfiles),
                };
            }
            else if (call.StartsWith("PUT ")) reply = new { state = "pending" };

            var text = reply is null ? null : JsonSerializer.Serialize(reply); // before the wait: what the server knew when it was asked
            if (BeforeReply is not null) await BeforeReply(call);
            return text is null ? new HttpResponseMessage(HttpStatusCode.NoContent)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(text, Encoding.UTF8, "application/json") };
        }

        private long RevOf(string ident) => Friends.OfType<Entry>().FirstOrDefault(friend => friend.ident == ident)?.rev ?? 7;

        public int Count(string call)
        {
            lock (Calls) return Calls.Count(c => c == call);
        }
    }

    private sealed record Entry(string ident, string name, uint world, long rev);
    private static Entry Of(Person p, long rev = 7) => new(p.Ident, p.Name, p.World, rev);
    private static object On(Person p, uint job = 24, string state = "busy", long rev = 7) => new { ident = p.Ident, rev, job, state };
    private static object Member(Person p, long rev = 7) => new { ident = p.Ident, rev };

    private sealed class Setup : IDisposable
    {
        public readonly FakeServer Server = new();
        public Session? Session = new(Alice.Ident, Alice.Name, Alice.World);
        public RelaySettings Settings = new("https://relay.test", true, true, Secret, new Profile { Name = "Ally" }, [], []);
        public readonly RelayClient Client;
        public readonly List<Person> Requests = [];
        public readonly List<int> Raised = [];
        public readonly List<string> Kept = []; // each list of blocked players the plugin was given to keep
        public readonly List<string> Fetched = []; // each whole friend list
        private static string NameOf(string ident) => new[] { Bob, Carol, Dave }.FirstOrDefault(p => p.Ident == ident)?.Name.Split(' ')[0] ?? ident;

        public Setup()
        {
            Client = new RelayClient(Server, () => Session, _ => Settings, new ProfileCache(), _ => { }, (_, _, _) => { })
            {
                Worlds = new HashSet<uint> { 73, 74 },
                BlockedChanged = (ident, blocked) => Kept.Add($"{(ident == Alice.Ident ? "me" : ident)}: {string.Join(" ", blocked.Select(NameOf).Order())}"),
                FriendsFetched = (ident, server, friends) => Fetched.Add($"{(ident == Alice.Ident ? "me" : ident)} on {server.Host}: {string.Join(" ", friends.Select(NameOf).Order())}"),
            };
            Client.RequestReceived += people => { Requests.AddRange(people); Raised.Add(people.Count); };
            Client.SetNearbyPrefixes(new HashSet<ushort> { Ident.Prefix(Bob.Ident), Ident.Prefix(Carol.Ident) });
        }

        public Task Sync() => Client.SyncOnceAsync(CancellationToken.None);
        public void Dispose() => Client.Dispose();
    }

    [Fact]
    public async Task FriendsAreFetchedWhenTheNumberChangesAndMergedWithWhoIsOnline()
    {
        using var t = new Setup();
        t.Server.Friends = [Of(Bob), Of(Carol)];
        t.Server.Outgoing = [Dave.Ident];
        t.Server.OnlineFriends = [On(Bob)];
        Assert.False(t.Client.Social.Loaded);

        await t.Sync();
        var first = t.Client.Social;
        Assert.True(first.Loaded);
        Assert.Equal([new Friend(Bob.Ident, Bob.Name, 73, true, 24, "busy"), new Friend(Carol.Ident, Carol.Name, 73, false, 0, "online")], first.Friends);
        Assert.Equal([Dave.Ident], first.Outgoing);
        // Also when offline and nowhere near, with what is only for friends.
        Assert.Equal("for friends", t.Client.Lookup(Carol.Ident)?.Bio);

        await t.Sync();
        Assert.Same(first, t.Client.Social);
        Assert.Equal(1, t.Server.Count("POST /v7/social me"));
        Assert.Equal(1, t.Server.Count("POST /v7/profiles me"));

        t.Server.OnlineFriends = [On(Carol, job: 9999, state: "\n/shout")];
        await t.Sync();
        Assert.Equal([false, true], t.Client.Social.Friends.Select(f => f.Online));
        Assert.Equal((0u, "online"), (t.Client.Social.Friends[1].Job, t.Client.Social.Friends[1].State));
        Assert.Equal(1, t.Server.Count("POST /v7/social me"));

        (t.Server.Social, t.Server.Friends) = (2, [Of(Carol)]);
        await t.Sync();
        Assert.Equal([Carol.Ident], t.Client.Social.Friends.Select(f => f.Ident));
        Assert.Null(t.Client.Lookup(Bob.Ident));
    }

    [Fact]
    public async Task ProfileIsFetchedAgainWhenAFriendshipBeginsOrEnds()
    {
        using var t = new Setup();
        t.Server.Members = [Member(Bob)];
        await t.Sync();
        Assert.Equal("", t.Client.Lookup(Bob.Ident)?.Bio);

        (t.Server.Social, t.Server.Friends) = (2, [Of(Bob)]);
        await t.Sync();
        Assert.Equal("for friends", t.Client.Lookup(Bob.Ident)?.Bio);

        (t.Server.Social, t.Server.Friends) = (3, []);
        await t.Sync();
        Assert.Equal("", t.Client.Lookup(Bob.Ident)?.Bio);
    }

    [Fact]
    public async Task OnlyAWholeFriendListIsPassedOn()
    {
        using var t = new Setup();
        t.Server.Friends = [Of(Bob), Of(Carol)];
        await t.Sync();
        await t.Sync();
        Assert.Equal(["me on relay.test: Bob Carol"], t.Fetched);

        (t.Server.Social, t.Server.Friends) = (2, [Of(Bob), 42]); // unreadable in part
        await t.Sync();
        (t.Server.Social, t.Server.Refuse) = (3, call => call.StartsWith("POST /v7/social") ? new(HttpStatusCode.BadGateway) : null);
        await t.Sync();
        t.Session = null; // logged out
        await t.Sync();
        Assert.Single(t.Fetched);

        (t.Session, t.Server.Refuse, t.Server.Friends) = (new Session(Alice.Ident, Alice.Name, Alice.World), null, []);
        await t.Sync();
        Assert.Equal("me on relay.test: ", t.Fetched[^1]);
    }

    [Fact]
    public async Task EntriesThatAreNotWhatTheyClaimAreDropped()
    {
        var command = Player("Bob <se.1>");
        using var t = new Setup();
        t.Server.Friends =
        [
            Of(Bob), Of(Bob), // twice
            Of(Carol with { Name = "Dave Example" }), Of(Carol with { World = 74 }), // the hash is another's
            Of(command), Of(Nowhere), Of(Beyond), Of(Alice), // no real name; ourselves
            42, null, new { ident = Dave.Ident }, new { ident = Dave.Ident, name = Dave.Name, world = -1 },
        ];
        t.Server.Incoming = [Of(command), Of(Carol)];
        t.Server.Outgoing = ["nonsense", 5, Dave.Ident];
        t.Server.Blocked = [.. Enumerable.Range(0, 2000).Select(i => i.ToString("x32"))];
        t.Server.OnlineFriends = ["x", null, On(Bob)];

        await t.Sync();
        var social = t.Client.Social;
        Assert.Equal([Bob.Ident], social.Friends.Select(f => f.Ident));
        Assert.Equal([Carol], social.Incoming);
        Assert.Equal([Carol], t.Requests);
        Assert.Equal([Dave.Ident], social.Outgoing);
        Assert.Equal(500, social.Blocked.Count);
    }

    [Fact]
    public async Task ARequestFromAWorldTheGameDoesNotHaveIsDropped()
    {
        var friend = Player("Bob Example", UnknownWorld);
        using var t = new Setup();
        t.Server.Friends = [Of(friend)];
        t.Server.Incoming = [Of(Player("Carol Example", UnknownWorld)), Of(Dave)];
        var told = "";
        t.Server.BeforeReply = call =>
        {
            if (call.StartsWith("POST /v7/social")) told = t.Server.LastBody;
            return Task.CompletedTask;
        };

        await t.Sync();
        Assert.EndsWith(""","worlds":[73,74]}""", told);
        Assert.Equal([Dave], t.Client.Social.Incoming);
        Assert.Equal([Dave], t.Requests);
        // Or a friend accepted earlier could not be removed any more.
        Assert.Equal([friend.Ident], t.Client.Social.Friends.Select(f => f.Ident));
    }

    [Fact]
    public async Task RequestsAreAnnouncedTogetherAndOncePerCharacter()
    {
        using var t = new Setup();
        t.Server.Incoming = [Of(Bob), Of(Carol)];
        await t.Sync();
        Assert.Equal([2], t.Raised);
        (t.Server.Social, t.Server.Incoming) = (2, [Of(Bob), Of(Carol), Of(Dave)]);
        await t.Sync();
        (t.Server.Social, t.Server.Incoming) = (3, []);
        await t.Sync();
        (t.Server.Social, t.Server.Incoming) = (4, [Of(Bob)]);
        await t.Sync();

        // As in PvP, or for a logout.
        var me = t.Session;
        t.Session = null;
        await t.Sync();
        t.Session = me;
        await t.Sync();
        Assert.Equal([Bob, Carol, Dave], t.Requests);
        Assert.Equal([2, 1], t.Raised);

        t.Session = new Session(Dave.Ident, Dave.Name, Dave.World);
        await t.Sync();
        Assert.Equal([2, 1, 1], t.Raised);
    }

    [Fact]
    public async Task FriendListIsFetchedEveryTenMinutesEvenIfTheNumberStays()
    {
        using var t = new Setup();
        var now = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        t.Client.Clock = () => now;
        t.Server.Friends = [Of(Bob)];
        await t.Sync();
        t.Server.Friends = [Of(Bob, rev: 8)]; // edited while invisible
        now += TimeSpan.FromMinutes(9);
        await t.Sync();
        Assert.Equal(1, t.Server.Count("POST /v7/social me"));
        now += TimeSpan.FromMinutes(1);
        await t.Sync();
        Assert.Equal(2, t.Server.Count("POST /v7/social me"));
        Assert.Equal(2, t.Server.Count("POST /v7/profiles me"));
    }

    [Fact]
    public async Task FailingFriendListStopsNothingElse()
    {
        using var t = new Setup();
        t.Server.Members = [Member(Bob)];
        t.Server.Refuse = call => call.StartsWith("POST /v7/social") ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : null;
        await t.Sync(); // no exception, so no backing off either
        Assert.NotNull(t.Client.Lookup(Bob.Ident));
        Assert.Equal(LinkState.Connected, t.Client.Connection.State);
        Assert.Contains("couldn't load your friend list", t.Client.Connection.Detail);

        t.Server.Refuse = null;
        await t.Sync();
        Assert.True(t.Client.Social.Loaded);
        Assert.DoesNotContain("couldn't", t.Client.Connection.Detail);
    }

    [Fact]
    public async Task AFriendListThatFailsTogetherWithTheDownloadIsNotLeftUnobserved()
    {
        // The event is for the whole process, so only this test's own error counts.
        const string error = "friend list of the unobserved test";
        var seen = 0;
        void Count(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            if (e.Exception.ToString().Contains(error)) Interlocked.Increment(ref seen);
        }
        TaskScheduler.UnobservedTaskException += Count;
        try
        {
            await FailBoth(error);
            // It is raised when the task is collected.
            for (var i = 0; i < 5; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= Count;
        }
        Assert.Equal(0, seen);
    }

    // On its own, so that nothing holds the task any more once it returns.
    private static async Task FailBoth(string error)
    {
        using var t = new Setup();
        t.Server.Members = [Member(Bob)];
        t.Server.Refuse = call => call.StartsWith("POST /v7/social") ? new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent($$"""{"error":"{{error}}"}""") }
            : call.StartsWith("POST /v7/profiles") ? new HttpResponseMessage(HttpStatusCode.BadGateway) : null;
        var failure = await Assert.ThrowsAnyAsync<Exception>(t.Sync);
        Assert.Contains("POST v7/profiles", failure.Message);
        Assert.Equal(1, t.Server.Count("POST /v7/social me"));
    }

    [Theory]
    [InlineData("character")]
    [InlineData("logout")]
    [InlineData("server")]
    [InlineData("sharing")]
    public async Task SnapshotIsResetWhenItNoLongerApplies(string change)
    {
        using var t = new Setup();
        t.Server.Friends = [Of(Bob)];
        t.Server.Blocked = [Carol.Ident];
        await t.Sync();
        Assert.True(t.Client.Social.Loaded);

        t.Server.Refuse = call => call.StartsWith("POST /v7/social") ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : null; // only the reset shows
        if (change == "character")
        {
            t.Session = new Session(Dave.Ident, Dave.Name, Dave.World);
            Assert.Same(SocialSnapshot.Empty, t.Client.Social); // before any poll
        }
        if (change == "logout") t.Session = null;
        if (change == "server") t.Settings = t.Settings with { ServerUrl = "https://other.test" };
        if (change == "sharing") t.Settings = t.Settings with { Share = false };
        await t.Sync();
        Assert.False(t.Client.Social.Loaded);
        Assert.Empty(t.Client.Social.Friends);
        Assert.Empty(t.Client.Social.Blocked);
        Assert.Null(t.Client.Lookup(Bob.Ident));
    }

    [Fact]
    public async Task ActionsSendWhatTheContractSaysAndAskForAPoll()
    {
        using var t = new Setup();
        await t.Sync();
        t.Server.Calls.Clear();

        Assert.Null(await t.Client.AddFriendAsync(Bob.Ident));
        var around = new[] { Bob, Carol }.Select(person => person.Ident[..4]).Order();
        Assert.Equal($$"""{"ident":"{{Alice.Ident}}","other":"{{Bob.Ident}}","name":"Alice Example","world":73,"prefixes":["{{string.Join("\",\"", around)}}"]}""", t.Server.LastBody);
        Assert.Null(await t.Client.RemoveFriendAsync(Bob.Ident));
        Assert.DoesNotContain("name", t.Server.LastBody);
        Assert.Null(await t.Client.BlockAsync(Bob.Ident));
        Assert.Null(await t.Client.UnblockAsync(Bob.Ident));
        Assert.Equal(
            [$"PUT /v7/friends me {Bob.Ident}", $"DELETE /v7/friends me {Bob.Ident}", $"PUT /v7/blocks me {Bob.Ident}", $"DELETE /v7/blocks me {Bob.Ident}"],
            t.Server.Calls);
    }

    [Fact]
    public void TellsHowWeStandWithAPlayer()
    {
        var social = SocialSnapshot.Empty with
        {
            Friends = [new Friend("a", "", 0, false, 0, "")], Incoming = [new Person("b", "", 0)], Outgoing = new HashSet<string> { "c" },
        };
        Assert.Equal([Relation.Friend, Relation.AsksUs, Relation.Asked, Relation.None], new[] { "a", "b", "c", "d" }.Select(social.RelationTo));
    }

    [Fact]
    public async Task ActionsExplainWhyTheyCannotBeDone()
    {
        using var t = new Setup();
        Assert.StartsWith("Bolla isn't connected yet", await t.Client.AddFriendAsync(Bob.Ident));
        t.Settings = t.Settings with { Share = false };
        Assert.Equal("Share your profile first", await t.Client.BlockAsync(Bob.Ident));
        t.Settings = t.Settings with { Share = true };
        await t.Sync();
        t.Server.Calls.Clear();
        Assert.Equal("This is your own character", await t.Client.AddFriendAsync(Alice.Ident));
        Assert.Equal("This player can't be found", await t.Client.AddFriendAsync("../../profiles/x"));
        Assert.Empty(t.Server.Calls);

        t.Server.Refuse = _ => new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("""{"error":"not found"}""") };
        Assert.StartsWith("Try updating Bolla", await t.Client.AddFriendAsync(Bob.Ident));
        t.Server.Refuse = _ => new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent($$"""{"error":"{{new string('x', 5000)}}"}""") };
        Assert.InRange((await t.Client.AddFriendAsync(Bob.Ident))!.Length, 100, 201);
        t.Server.Refuse = _ => throw new HttpRequestException("socket details");
        Assert.Equal("Bolla can't connect to our server right now, so what you just tried might not have worked.", await t.Client.BlockAsync(Bob.Ident));
        Assert.Empty(t.Client.Social.Blocked);
    }

    [Fact]
    public async Task BlockHidesAtOnceEvenIfAnOlderListArrivesAfterIt()
    {
        using var t = new Setup();
        t.Server.Members = [Member(Bob)];
        t.Server.Friends = [Of(Bob)];
        await t.Sync();
        Assert.NotNull(t.Client.Lookup(Bob.Ident));

        // The friend list is on its way, still without the block, while the player blocks.
        t.Server.Social = 2;
        t.Server.BeforeReply = async call =>
        {
            if (!call.StartsWith("POST /v7/social")) return;
            t.Server.BeforeReply = null;
            Assert.Null(await t.Client.BlockAsync(Bob.Ident));
            Assert.Null(t.Client.Lookup(Bob.Ident));
        };
        await t.Sync();
        Assert.Null(t.Client.Lookup(Bob.Ident));
        Assert.Equal([Bob.Ident], t.Client.Social.Blocked);
        Assert.Empty(t.Client.Social.Friends);

        // The next poll fetches again, although the number is the one of the discarded list.
        (t.Server.Friends, t.Server.Members, t.Server.Blocked) = ([], [], [Bob.Ident]);
        await t.Sync();
        Assert.Equal(3, t.Server.Count("POST /v7/social me"));
        Assert.Equal([Bob.Ident], t.Client.Social.Blocked);
    }

    // The numbers are rows of the game's OnlineStatus sheet: 12 busy, 17 AFK, 18 camera mode, 22 role-playing, 27 mentor, 36 to 39 party, 47 online.
    [Theory]
    [InlineData("online", false)]
    [InlineData("online", false, 47, 27)]
    [InlineData("busy", true, 12, 17, 22, 37, 47)]
    [InlineData("away", true, 17, 22, 27, 36)]
    [InlineData("away", false, 18, 17)]
    [InlineData("camera", true, 18, 22, 37)]
    [InlineData("rp", true, 22, 37)]
    [InlineData("party", true, 47, 27)]
    [InlineData("party", false, 33)]
    [InlineData("party", false, 37, 27, 47)]
    [InlineData("party", false, 39)]
    [InlineData("online", false, 32, 40)]
    public void TheGamesStatusesBecomeOne(string shown, bool inParty, params int[] rows) =>
        Assert.Equal(shown, SocialStates.FromGame(rows.Aggregate(0UL, (all, row) => all | 1UL << row), inParty));

    [Theory]
    [InlineData("away", "/away on", 47)]
    [InlineData("busy", "/busy on", 17)]
    [InlineData("rp", "/roleplaying on", 22, 37)]
    [InlineData("online", "/busy off", 12, 37)]
    [InlineData("online", "/away off /roleplaying off", 17, 22)]
    [InlineData("online", "", 47, 27, 18)] // A mentor stays one.
    public void AStatusIsSetWithTheGamesCommands(string state, string commands, params int[] rows) =>
        Assert.Equal(commands, string.Join(' ', SocialStates.Commands(state, rows.Aggregate(0UL, (all, row) => all | 1UL << row))));

    [Theory]
    [InlineData("away", "away")]
    [InlineData("busy", "busy")]
    [InlineData("party", "party")]
    [InlineData("rp", "rp")]
    [InlineData("camera", "camera")]
    [InlineData("from a newer version", "online")]
    [InlineData(null, "online")]
    public void UnknownStatesCountAsOnline(string? sent, string shown)
    {
        Assert.Equal(shown, SocialStates.Known(sent));
        if (sent is not null && SocialStates.Picks.Contains(sent)) Assert.Equal(sent, shown);
    }

    [Fact]
    public async Task WhomWeBlockedIsKeptOnThisPcAndSentWithTheProfile()
    {
        using var t = new Setup();
        t.Settings = t.Settings with { Blocked = [Dave.Ident, "junk", Alice.Ident] };
        t.Server.Blocked = [Bob.Ident];
        await t.Sync();
        Assert.Equal([Dave.Ident], t.Server.SentBlocked);
        await t.Sync();
        // The server's own list counts, and is the one to send from here on.
        Assert.Equal(["me: Bob"], t.Kept);

        Assert.Null(await t.Client.BlockAsync(Carol.Ident));
        Assert.Null(await t.Client.UnblockAsync(Bob.Ident));
        Assert.Equal(["me: Bob", "me: Bob Carol", "me: Carol"], t.Kept);
        (t.Server.Blocked, t.Server.Social) = ([Carol.Ident], 2);
        await t.Sync();
        Assert.Equal(1, t.Server.Count("PUT /v7/profiles me")); // a block alone is no reason to send the profile again

        // The server has lost everything. Until it has our profile and the blocks again, what we keep must not shrink to what it has.
        t.Server.Refuse = call => call.StartsWith("POST /v7/presence") ? new HttpResponseMessage(HttpStatusCode.Conflict) : null;
        await Assert.ThrowsAnyAsync<Exception>(t.Sync);
        t.Server.Refuse = null;
        await t.Sync();
        Assert.Equal(2, t.Server.Count("PUT /v7/profiles me"));
        Assert.Equal([Carol.Ident], t.Server.SentBlocked);
        Assert.Equal("me: Carol", t.Kept[^1]);
    }

    [Fact]
    public async Task WithoutSharingFriendsAndBlocksAreStillThereAndCanChange()
    {
        using var t = new Setup();
        (t.Server.Friends, t.Server.Blocked) = ([Of(Bob)], [Carol.Ident]);
        await t.Sync();
        t.Settings = t.Settings with { Share = false, PublishedIdents = [Alice.Ident], Withdrawn = [Alice.Ident], Blocked = [Carol.Ident] };
        await t.Sync();

        Assert.Equal([Bob.Ident], t.Client.Social.Friends.Select(friend => friend.Ident));
        Assert.Equal([Carol.Ident], t.Client.Social.Blocked);
        Assert.DoesNotContain("me: ", t.Kept);
        Assert.Null(await t.Client.AddFriendAsync(Dave.Ident));
        Assert.Null(await t.Client.UnblockAsync(Carol.Ident));
    }

    [Fact]
    public async Task AFriendWhoStopsSharingIsNotShownWithTheProfileFromBefore()
    {
        using var t = new Setup();
        t.Server.Friends = [Of(Bob)];
        await t.Sync();
        Assert.NotNull(t.Client.Lookup(Bob.Ident));
        Assert.False(t.Client.IsNotSharing(Bob.Ident));

        (t.Server.Social, t.Server.Friends, t.Server.NotSharing) = (2, [Of(Bob, rev: 8)], [Bob.Ident]);
        await t.Sync();
        Assert.Null(t.Client.Lookup(Bob.Ident));
        Assert.True(t.Client.IsNotSharing(Bob.Ident));
        Assert.Equal([Bob.Ident], t.Client.Social.Friends.Select(friend => friend.Ident));

        // Asked for once.
        var asked = t.Server.Count("POST /v7/profiles me");
        await t.Sync();
        Assert.Equal(asked, t.Server.Count("POST /v7/profiles me"));

        (t.Server.Social, t.Server.Friends, t.Server.NotSharing) = (3, [Of(Bob, rev: 9)], []);
        await t.Sync();
        Assert.NotNull(t.Client.Lookup(Bob.Ident));
        Assert.False(t.Client.IsNotSharing(Bob.Ident));
    }

    [Fact]
    public async Task DeletingEverythingForgetsWhomWeBlocked()
    {
        using var t = new Setup();
        t.Server.Blocked = [Bob.Ident];
        await t.Sync();
        // One more block is still on its way when the profile goes, as the player was told, with all of them.
        var (sent, answer) = (new TaskCompletionSource(), new TaskCompletionSource());
        Task<string?>? block = null;
        t.Server.BeforeReply = async call =>
        {
            if (call == $"PUT /v7/blocks me {Carol.Ident}")
            {
                sent.SetResult();
                await answer.Task;
            }
            if (call == $"DELETE /v7/profiles {Dave.Ident}")
            {
                answer.SetResult();
                await block!;
            }
        };
        block = t.Client.BlockAsync(Carol.Ident);
        await sent.Task;
        t.Settings = t.Settings with { Share = false, PublishedIdents = [Alice.Ident, Dave.Ident], Withdrawn = [Alice.Ident, Dave.Ident], Deleted = [Alice.Ident, Dave.Ident], Blocked = [Bob.Ident] };
        await t.Sync();
        Assert.Equal("me: ", t.Kept.Last(kept => kept.StartsWith("me:")));

        t.Settings = t.Settings with { Share = true, Withdrawn = [], Deleted = [] };
        await t.Sync();
        Assert.Equal([], t.Server.SentBlocked);
    }

    // What it measures is that of the whole process, so no other test may run at the same time.
    [CollectionDefinition(nameof(Alone), DisableParallelization = true)]
    [Collection(nameof(Alone))]
    public class Alone
    {
        [Fact]
        public async Task JunkInRepliesIsReadOnlyUpToTheLimits()
        {
            // Each list on its own just fits the reply cap. Unread, they cost next to nothing; read, half a million exceptions each.
            List<object?> junk = [.. Enumerable.Repeat((object?)0, 400_000)];
            using var t = new Setup();
            t.Server.Friends = junk;
            t.Server.Members = [Member(Bob), .. junk];
            t.Server.ExtraProfiles = junk;
            var before = GC.GetTotalAllocatedBytes();
            await t.Sync();
            Assert.True(t.Client.Social.Loaded);
            Assert.NotNull(t.Client.Lookup(Bob.Ident));
            Assert.InRange(GC.GetTotalAllocatedBytes() - before, 0, 300L << 20);
        }
    }
}
