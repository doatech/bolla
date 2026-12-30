using System.Net;
using System.Text;
using Bolla.Core;

namespace Bolla.Tests;

public class RelayClientTests
{
    private const string Url = "https://relay.test";
    private static readonly Session Me = new(Ident.ForCharacter("Alice Example", 73));
    private static readonly string Other = Ident.ForCharacter("Bob Example", 73);
    private static readonly string Alt = Ident.ForCharacter("Alt Example", 74);
    private const string Secret = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFG";
    private static readonly string Token = RelayClient.Token(Secret, new Uri(Url), Me.Ident);
    private static readonly HashSet<ushort> NearOther = Near(Other);

    private sealed record Call(HttpMethod Method, string Path, string? Auth, string? Body)
    {
        public string Ident => System.Text.Json.JsonDocument.Parse(Body!).RootElement.GetProperty("ident").GetString()!;
        public string What => $"{Method} {Path}";
    }

    private static string What(HttpRequestMessage request) => $"{request.Method} {request.RequestUri!.AbsolutePath}";

    private sealed class FakeServer : HttpMessageHandler
    {
        private readonly List<Call> calls = [];
        public List<Call> Calls { get { lock (calls) return [.. calls]; } }
        public string Members { get; set; } = "[]";
        // More for the presence reply, with a comma before it.
        public string Message { get; set; } = "";
        // Profile JSON for an asked ident, or null to leave it out of the reply.
        public Func<string, string?>? Profile { get; set; }
        public string ExtraProfiles { get; set; } = "";
        // Taking a profile down as well.
        public bool FailDeletes { get; set; }
        public HttpStatusCode? RejectPut { get; set; }
        public string RejectError { get; set; } = "nope";
        // Answers a request before anything else does, when it returns a response.
        public Func<HttpRequestMessage, HttpResponseMessage?>? Override { get; set; }
        // When set, PUT, DELETE and unshare of a profile check ownership as the real server does (see ServerTests): ident -> Authorization header of its owner.
        public Dictionary<string, string>? Owners { get; set; }

        public void ClearCalls()
        {
            lock (calls) calls.Clear();
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            var path = request.RequestUri!.AbsolutePath;
            lock (calls) calls.Add(new Call(request.Method, path, request.Headers.Authorization?.ToString(), body));

            if (Override?.Invoke(request) is { } overridden) return overridden;
            if (path == "/v7/unshare" && !FailDeletes)
                return Json($$"""{"stored":{{(Owners is null || Owners.TryGetValue(Calls[^1].Ident, out var holder) && holder == request.Headers.Authorization?.ToString() ? "true" : "false")}}}""");
            if (Owners is not null && path == "/v7/profiles"
                && (request.Method == HttpMethod.Put || request.Method == HttpMethod.Delete && !FailDeletes))
            {
                var ident = Calls[^1].Ident;
                var auth = request.Headers.Authorization?.ToString();
                var foreign = Owners.TryGetValue(ident, out var owner) && owner != auth;
                // Nothing happens, and it only tells that there is nothing of the caller's.
                if (foreign && request.Method == HttpMethod.Delete) return Json("""{"deleted":false}""");
                if (foreign)
                    return new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent("""{"error":"owned by another install","reason":"taken"}""", Encoding.UTF8, "application/json") };
                if (request.Method == HttpMethod.Delete) Owners.Remove(ident);
                else if (RejectPut is null) Owners[ident] = auth!;
            }
            if (request.Method == HttpMethod.Post && path == "/v7/presence") return Json($$"""{"members":{{Members}},"ttl":30{{Message}}}""");
            if (request.Method == HttpMethod.Post && path == "/v7/profiles")
            {
                var asked = System.Text.Json.JsonDocument.Parse(body!).RootElement.GetProperty("idents").EnumerateArray().Select(e => e.GetString()!);
                var found = asked.Select(ident => Profile?.Invoke(ident)).Where(p => p is not null).Append(ExtraProfiles).Where(p => p!.Length > 0);
                return Json($$"""{"profiles":[{{string.Join(",", found)}}]}""");
            }
            if (request.Method == HttpMethod.Put && RejectPut is { } code)
                return new HttpResponseMessage(code) { Content = new StringContent($$"""{"error":"{{RejectError}}"}""", Encoding.UTF8, "application/json") };
            if (request.Method == HttpMethod.Put) return Json("""{"rev":4711}""");
            if (FailDeletes && (request.Method == HttpMethod.Delete || path == "/v7/unshare")) return new HttpResponseMessage(HttpStatusCode.InternalServerError);
            if (request.Method != HttpMethod.Delete) return new HttpResponseMessage(HttpStatusCode.NotFound);
            return path == "/v7/profiles" ? Json("""{"deleted":true}""") : new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        private static HttpResponseMessage Json(string json) =>
            new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    private static RelaySettings Settings(bool online = true, bool share = true, string name = "Ally", params string[] published) =>
        new(Url, online, share, Secret, new Profile { Name = name, Status = "hi" }, published, share ? [] : [Me.Ident, .. published]);

    // The callback list is what the plugin would persist; tests pass a fixed snapshot to mimic its lag.
    private static RelayClient Client(FakeServer server, Func<RelaySettings> settings, ProfileCache? cache = null, List<(string, bool)>? reports = null, List<(string, bool)>? notShown = null) =>
        new(server, () => Me, _ => settings(), cache ?? new ProfileCache(), _ => { }, (ident, on, _) => reports?.Add((ident, on))) { NotShownChanged = (ident, on) => notShown?.Add((ident, on)) };

    private static HashSet<ushort> Near(params string[] idents) => [.. idents.Select(Ident.Prefix)];

    private static string Prefix(string ident) => ident[..4];

    private static string Presence(string ident, string[] prefixes, string rest) =>
        $$"""{"ident":"{{ident}}","prefixes":[{{string.Join(",", prefixes.Order(StringComparer.Ordinal).Select(p => $"\"{p}\""))}}],{{rest}}}""";

    // What someone who does not share sends.
    private static string Watching(params string[] prefixes) => Presence(Me.Ident, prefixes, "\"watching\":true");

    // What someone sends who stopped sharing, but still has friends or blocks on the server.
    private static string Hiding(params string[] prefixes) => Presence(Me.Ident, prefixes, "\"invisible\":true");

    private static string PresenceAs(string ident, params string[] prefixes) =>
        Presence(ident, prefixes, """
            "invisible":false,"state":"online"
            """);

    private static string Members(IEnumerable<(string Ident, long Rev)> members) =>
        "[" + string.Join(",", members.Select(m => $$$"""{"ident":"{{{m.Ident}}}","rev":{{{m.Rev}}}}""")) + "]";

    private static string ProfileJson(string ident, long rev, string name) =>
        $$$"""{"ident":"{{{ident}}}","rev":{{{rev}}},"profile":{"name":"{{{name}}}","status":"","bio":"","tags":["x"],"color":255,"icon":62101}}""";

    // Method, path, and which token the call carried: "me" or "alt" for that ident's, or "none".
    private static string Show(Call c)
    {
        var token = c.Auth switch
        {
            null => "none",
            var a when a == $"Bearer {Token}" => "me",
            var a when a == $"Bearer {RelayClient.Token(Secret, new Uri(Url), Alt)}" => "alt",
            var a => a,
        };
        return $"{c.What} {c.Ident.Replace(Me.Ident, "me").Replace(Alt, "alt")} {token}";
    }

    private static void AssertSecretNeverSent(FakeServer server) =>
        Assert.DoesNotContain(server.Calls, c => c.Auth?.Contains(Secret) == true || c.Body?.Contains(Secret) == true);

    [Fact]
    public void TokenMatchesIndependentlyComputedVectors()
    {
        // Computed with Node's crypto.createHmac and with openssl dgst -hmac. The server stores only a hash of the token,
        // so if these change every sharer loses their profile.
        Assert.Equal("d4fdb7ea965953e894bb7a7a2c0841d3", Me.Ident);
        const string live = "YBU-3ZKHAQ9OiksIVGx6HCEtbe2noKPZ2gBcpTEVkDQ", local = "OIhDHXhTYUmCYwAPE_WXhT96uKwhICaXQa8KYKU-yaY";
        Assert.Equal(live, RelayClient.Token(Secret, new Uri("https://bolla.frieren.pro:443"), Me.Ident));
        Assert.Equal(local, RelayClient.Token(Secret, new Uri("http://[::1]:8787"), Me.Ident));

        // As the server hashes it.
        using var client = Client(new FakeServer(), () => Settings() with { ServerUrl = BollaServer.Url });
        Assert.Equal("ce099a41ff95d4e4a1d91452709a6e82ea9bf4e4ccbb9b4cfe603335266d498a", client.ClaimCode());

        // Another character of the same install.
        var alt = Ident.ForCharacter("Alt Example", 74);
        Assert.Equal("ee4963813d92b06854b2d142cad75c60", alt);
        Assert.Equal("SSbqL3xq-5Piiv0hUtKlaib4Y1OQ1JnB9WvZWHYdkTI", RelayClient.Token(Secret, new Uri("https://bolla.frieren.pro"), alt));

        // Same origin, written differently.
        Assert.Equal(live, RelayClient.Token(Secret, new Uri("https://bolla.frieren.pro"), Me.Ident));
        Assert.Equal(live, RelayClient.Token(Secret, RelayClient.ServerUri("  HTTPS://Bolla.Frieren.PRO/some/path/  ", out _)!, Me.Ident));
        Assert.Equal(local, RelayClient.Token(Secret, new Uri("http://[0:0:0:0:0:0:0:1]:8787/"), Me.Ident));

        Assert.NotEqual(live, RelayClient.Token(Secret, new Uri("https://bolla.frieren.pro"), Other));
        Assert.Matches("^[A-Za-z0-9_-]{43}$", live);

        // The same server under its new name; any other server still gets a token of its own.
        Assert.Equal(live, RelayClient.Token(Secret, new Uri(BollaServer.Url), Me.Ident));
        Assert.NotEqual(live, RelayClient.Token(Secret, new Uri("https://bolla.dev:8443"), Me.Ident));
        Assert.NotEqual(live, RelayClient.Token(Secret, new Uri("https://www.bolla.dev"), Me.Ident));
    }

    [Fact]
    public void EveryServerOnOfferWorksAndStaysChosen()
    {
        Assert.Equal(BollaServer.Url, BollaServer.All[0].Url);
        Assert.All(BollaServer.All, server =>
        {
            Assert.NotNull(RelayClient.ServerUri(server.Url, out _));
            Assert.Equal(server.Url, BollaServer.Offered(server.Url));
        });
#if !DEBUG
        Assert.All(BollaServer.All, server => Assert.StartsWith("https://", server.Url));
#endif
    }

    [Fact]
    public async Task ProfileFromTheOldAddressIsStillOursAtTheNewOne()
    {
        var server = new FakeServer { Owners = [] };
        var settings = Settings() with { ServerUrl = "https://bolla.frieren.pro" };
        using (var before = Client(server, () => settings)) await before.SyncOnceAsync(CancellationToken.None);
        var owner = Assert.Single(server.Owners).Value;

        settings = Settings(name: "Changed", published: Me.Ident) with { ServerUrl = BollaServer.Url };
        using var after = Client(server, () => settings);
        await after.SyncOnceAsync(CancellationToken.None);
        Assert.Equal((LinkState.Connected, ""), (after.Connection.State, after.Connection.Detail));
        Assert.Equal(owner, Assert.Single(server.Owners).Value);

        settings = Settings(share: false, published: Me.Ident) with { ServerUrl = BollaServer.Url };
        await after.SyncOnceAsync(CancellationToken.None);
        Assert.Equal("POST /v7/unshare", server.Calls[^2].What);
        Assert.Contains("\"invisible\":true", server.Calls[^1].Body); // the server knew it as ours

        settings = settings with { Deleted = [Me.Ident] };
        await after.SyncOnceAsync(CancellationToken.None);
        Assert.Empty(server.Owners);
    }

    [Theory]
    [InlineData("https://bolla.frieren.pro", true)]
    [InlineData("https://192.168.1.2:8787/", true)]
    [InlineData("http://127.0.0.1:8787", true)]
    [InlineData("http://127.4.5.6", true)]
    [InlineData("http://localhost:8787", true)]
    [InlineData("http://[::1]:8787", true)]
    [InlineData("http://bolla.frieren.pro", false)]
    [InlineData("http://192.168.1.2:8787", false)]
    [InlineData("http://[::2]:8787", false)]
    [InlineData("ftp://bolla.frieren.pro", false)]
    [InlineData("not a url", false)]
    public void HttpOnlyForThisPc(string url, bool allowed)
    {
        Assert.Equal(allowed, RelayClient.ServerUri(url, out var problem) is not null);
        Assert.Equal(allowed, problem is null);
    }

    [Fact]
    public async Task PlainHttpToAnotherMachineSendsNothingAndSaysWhy()
    {
        var server = new FakeServer();
        using var client = Client(server, () => Settings() with { ServerUrl = "http://bolla.frieren.pro" });
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Empty(server.Calls);
        Assert.Contains("http:// is only allowed for a server on this PC", client.Connection.Detail);
    }

    [Fact]
    public async Task ShowsTheMessageOfTheServerUntilItHasNoneOrWeDisconnect()
    {
        var server = new FakeServer { Message = """
            ,"message":{"type":"warning","title":" Hello\n","body":"To\u0007 everyone."}
            """ };
        var settings = Settings(share: false);
        using var client = Client(server, () => settings);
        Assert.Null(client.Message);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(new ServerMessage(MessageType.Warning, "Hello", "To  everyone."), client.Message);

        settings = Settings(online: false, share: false);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Null(client.Message);

        settings = Settings(share: false);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.NotNull(client.Message);
        server.Message = "";
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Null(client.Message);

        // Whatever it may look like one day, the rest of the reply still counts.
        foreach (var other in new[] { "\"Hello\"", "[]", "{}", "{\"title\":5}", "{\"title\":\"a\\ud83d\"}" })
        {
            server.Message = $",\"message\":{other}";
            await client.SyncOnceAsync(CancellationToken.None);
            Assert.Equal((LinkState.Connected, null), (client.Connection.State, client.Message));
        }
    }

    [Theory]
    [InlineData(null, "text")]
    [InlineData(" \n", "text")]
    public void AMessageWithoutATitleIsNone(string? title, string? body) => Assert.Null(ServerMessage.From("info", title, body));

    [Fact]
    public void AMessageIsCutToWhatTheBannerHasRoomFor()
    {
        var message = ServerMessage.From("info", new string('a', 5000), new string('b', ServerMessage.MaxBody - 1) + "\U0001F600")!;
        Assert.Equal(ServerMessage.MaxTitle, message.Title.Length);
        Assert.Equal(new string('b', ServerMessage.MaxBody - 1), message.Body);
        Assert.Equal("", ServerMessage.From("info", "Hello", null)!.Body);
    }

    [Theory]
    [InlineData("info", MessageType.Info)]
    [InlineData("warning", MessageType.Warning)]
    [InlineData("problem", MessageType.Problem)]
    [InlineData("one we don't know yet", MessageType.Info)]
    [InlineData(null, MessageType.Info)]
    public void AMessageHasAType(string? type, MessageType expected) => Assert.Equal(expected, ServerMessage.From(type, "Hello", "")!.Type);

    [Fact]
    public void AClosedMessageIsTheSameAfterARestart()
    {
        var message = ServerMessage.From("problem", "Hello", "To everyone.");
        Assert.Equal(message, Newtonsoft.Json.JsonConvert.DeserializeObject<ServerMessage>(Newtonsoft.Json.JsonConvert.SerializeObject(message)));
    }

    [Fact]
    public async Task SharingPublishesThenAnnouncesAndSkipsUnchangedProfile()
    {
        var server = new FakeServer();
        var settings = Settings();
        using var client = Client(server, () => settings);
        client.SetNearbyPrefixes(NearOther);

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Collection(server.Calls,
            put =>
            {
                Assert.Equal(HttpMethod.Put, put.Method);
                Assert.Equal(("/v7/profiles", Me.Ident), (put.Path, put.Ident));
                Assert.Equal($"Bearer {Token}", put.Auth);
                Assert.Contains("\"name\":\"Ally\"", put.Body);
            },
            post =>
            {
                Assert.Equal(HttpMethod.Post, post.Method);
                Assert.Equal("/v7/presence", post.Path);
                Assert.Equal($"Bearer {Token}", post.Auth);
                Assert.Equal(PresenceAs(Me.Ident, Prefix(Other)), post.Body);
            });

        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal([HttpMethod.Post], server.Calls.Select(c => c.Method));

        settings = Settings(name: "Ally 2");
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal([HttpMethod.Put, HttpMethod.Post], server.Calls.Select(c => c.Method));
        Assert.Equal((LinkState.Connected, ""), (client.Connection.State, client.Connection.Detail));
        AssertSecretNeverSent(server);
    }

    [Fact]
    public async Task EmptyNameIsSentEmptyNeverAsCharacterName()
    {
        var server = new FakeServer();
        using var client = Client(server, () => Settings(name: "  "));
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Contains("\"name\":\"\"", server.Calls[0].Body);
        Assert.DoesNotContain(server.Calls, c => c.Body?.Contains("Alice") == true);
    }

    [Fact]
    public async Task GoingBackAfterALostReplySendsTheProfileAgain()
    {
        var link = new Link("x", "secret");
        var hidden = new Profile { Links = [link.Hide(Me.Ident, true)] };
        var profile = hidden;
        var server = new FakeServer();
        using var client = Client(server, () => Settings() with { Profile = profile });
        await client.SyncOnceAsync(CancellationToken.None);
        // The server may have stored this one all the same.
        profile = new Profile { Links = [link] };
        server.Override = request => request.Method == HttpMethod.Put ? throw new HttpRequestException("reply lost") : null;
        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));
        (server.Override, profile) = (null, hidden);
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Contains("hiddenFrom", server.Calls.Single(call => call.Method == HttpMethod.Put).Body);
    }

    [Fact]
    public async Task UnsetFieldsAreNotSent()
    {
        var server = new FakeServer();
        using var client = Client(server, () => Settings());
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal($$"""{"ident":"{{Me.Ident}}","name":"Ally","status":"hi","bio":"","tags":[],"color":5718430,"icon":0}""", server.Calls[0].Body);
    }

    [Fact]
    public async Task FreeCompanyComesFromTheGameAndOnlyWhenShared()
    {
        var server = new FakeServer();
        var settings = Settings() with { Profile = new Profile { Fc = new FreeCompany("Typed By Hand") } };
        using var client = new RelayClient(server, () => Me with { Fc = new FreeCompany("Scions") }, _ => settings, new ProfileCache(), _ => { }, (_, _, _) => { });

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Contains("\"fc\":{\"name\":\"Scions\"}", server.Calls[0].Body); // no crest: left out, "" would be refused

        settings = settings with { ShareFc = false };
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(HttpMethod.Put, server.Calls[0].Method);
        Assert.DoesNotContain("fc", server.Calls[0].Body);
    }

    [Fact]
    public async Task PresenceCarriesInvisibleJobAndState()
    {
        var server = new FakeServer();
        var me = Me with { Job = 24, State = SocialStates.Busy };
        var settings = Settings() with { Invisible = true };
        using var client = new RelayClient(server, () => me, _ => settings, new ProfileCache(), _ => { }, (_, _, _) => { });

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["PUT", "POST"], server.Calls.Select(c => c.Method.Method)); // invisible still publishes
        Assert.EndsWith(""","invisible":true,"job":24,"state":"busy"}""", server.Calls[1].Body);

        settings = settings with { ShareJob = false };
        me = me with { State = "nonsense" };
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.EndsWith(""","invisible":true,"state":"online"}""", server.Calls[^1].Body);

        me = me with { State = SocialStates.Party };
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.EndsWith(""","state":"party"}""", server.Calls[^1].Body);
    }

    // Everyone would see us offline for as long as the camera is open.
    [Fact]
    public async Task AServerThatDoesNotKnowTheStateGetsOnline()
    {
        var server = new FakeServer
        {
            Override = request => What(request) == "POST /v7/presence" && request.Content!.ReadAsStringAsync().Result.Contains("camera")
                ? new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent("""{"error":"state"}""", Encoding.UTF8, "application/json") } : null,
        };
        var me = Me with { State = SocialStates.Camera };
        using var client = new RelayClient(server, () => me, _ => Settings(), new ProfileCache(), _ => { }, (_, _, _) => { });

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["PUT", "POST", "POST"], server.Calls.Select(c => c.Method.Method));
        Assert.EndsWith(""","state":"camera"}""", server.Calls[1].Body);
        Assert.EndsWith(""","state":"online"}""", server.Calls[2].Body);
        Assert.Equal(LinkState.Connected, client.Connection.State);
    }

    [Fact]
    public async Task AnyOtherRefusalIsNotTriedAgainForever()
    {
        var server = new FakeServer
        {
            Override = request => What(request) == "POST /v7/presence" ? new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent("{}") } : null,
        };
        using var client = new RelayClient(server, () => Me with { State = SocialStates.Busy }, _ => Settings(), new ProfileCache(), _ => { }, (_, _, _) => { });

        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));
        Assert.Equal(["PUT", "POST", "POST"], server.Calls.Select(c => c.Method.Method));
    }

    [Fact]
    public async Task ProfileOwnedByAnotherInstallFallsBackToViewing()
    {
        var server = new FakeServer
        {
            RejectPut = HttpStatusCode.Forbidden,
            RejectError = "this character's profile belongs to another install of the plugin",
            Members = $$"""[{"ident":"{{Other}}","rev":1}]""",
        };
        var cache = new ProfileCache();
        var reports = new List<(string, bool)>();
        using var client = Client(server, () => Settings(), cache, reports);
        client.SetNearbyPrefixes(NearOther);

        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal(["PUT", "POST", "POST", "POST"], server.Calls.Select(c => c.Method.Method)); // rejected body not re-sent
        Assert.All(server.Calls.Where(c => c.What == "POST /v7/presence"), post => Assert.Equal($"Bearer {Token}", post.Auth));
        Assert.Equal(Watching(Prefix(Other)), server.Calls[1].Body);
        Assert.Equal([(Me.Ident, true), (Me.Ident, false)], reports); // recorded before the PUT, withdrawn after the 403
        Assert.True(cache.IsMember(Other));
        Assert.Contains("isn't shared: this character's profile belongs to another install of the plugin", client.Connection.Detail);
    }

    // Refuses the first presence call with the given status, then answers normally.
    private static Func<HttpRequestMessage, HttpResponseMessage?> RefuseFirstPresence(HttpStatusCode code)
    {
        var refused = false;
        return request =>
        {
            if (refused || What(request) != "POST /v7/presence") return null;
            refused = true;
            return new HttpResponseMessage(code) { Content = new StringContent("""{"error":"nope"}""", Encoding.UTF8, "application/json") };
        };
    }

    [Fact]
    public async Task IdentTakenOverWhileRunningFallsBackToViewing()
    {
        var server = new FakeServer { Override = RefuseFirstPresence(HttpStatusCode.Forbidden) };
        var reports = new List<(string, bool)>();
        var now = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        using var client = Client(server, () => Settings(), reports: reports);
        client.Clock = () => now;
        client.SetNearbyPrefixes(NearOther);

        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));
        server.Owners = new() { [Me.Ident] = "Bearer another-install" };
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal(["PUT /v7/profiles me me", "POST /v7/presence me me"], server.Calls.Select(Show));
        Assert.Equal(Watching(Prefix(Other)), server.Calls[1].Body);
        Assert.True(client.Connection is { Refused: true, Taken: true });

        Assert.Equal([(Me.Ident, true)], reports); // was ours once: "sharing off" finds out

        now += TimeSpan.FromMinutes(1);
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["POST", "POST"], server.Calls.Select(c => c.Method.Method)); // refused body held back, not re-sent every poll
        Assert.All(server.Calls, post => Assert.Equal($"Bearer {Token}", post.Auth));
        Assert.True(client.Connection is { Refused: true, Taken: true });
        Assert.Equal([(Me.Ident, true)], reports);
    }

    [Fact]
    public async Task RefusedProfileRecordedEarlierFallsBackToViewingAndIsGivenUpWhenUnsharing()
    {
        var server = new FakeServer { Owners = new() { [Me.Ident] = "Bearer another-install" } };
        var reports = new List<(string, bool)>();
        var share = true;
        using var client = Client(server, () => Settings(share: share, published: [Me.Ident]), reports: reports);

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["PUT /v7/profiles me me", "POST /v7/presence me me"], server.Calls.Select(Show));
        Assert.Empty(reports);
        Assert.True(client.Connection.Refused);

        share = false;
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["POST /v7/unshare me me", "POST /v7/presence me me", "POST /v7/presence me me"], server.Calls.Select(Show));
        Assert.Equal([(Me.Ident, false)], reports);
        Assert.Contains("\"watching\":true", server.Calls[^1].Body);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InsufficientStorage)]
    public async Task RefusalByASecondServerDoesNotForgetTheProfileOnTheFirst(HttpStatusCode refusal)
    {
        var server = new FakeServer();
        var (url, share) = (Url, true);
        var published = new HashSet<string>();
        using var client = new RelayClient(server, () => Me, _ => Settings(share: share, published: [.. published]) with { ServerUrl = url }, new ProfileCache(), _ => { },
            (ident, on, _) => { if (on) published.Add(ident); else published.Remove(ident); });

        await client.SyncOnceAsync(CancellationToken.None);
        (url, server.RejectPut) = ("https://other.test", refusal);
        await client.SyncOnceAsync(CancellationToken.None);
        (url, share) = (Url, false);
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["POST /v7/unshare me me", "POST /v7/presence me me"], server.Calls.Select(Show));
        Assert.Equal([Me.Ident], published);
    }

    [Fact]
    public async Task NotFoundSaysTheVersionsDifferAndBacksOff()
    {
        var server = new FakeServer { Override = _ => new HttpResponseMessage(HttpStatusCode.NotFound) };
        using var client = Client(server, () => Settings());
        client.Start();
        await Failing(client);
        Assert.Equal(Connection.OtherVersion, client.Connection.Title);
        Assert.InRange(client.SecondsToRetry, 1, 5);
    }

    [Fact]
    public async Task ARateLimitIsNotCalledAProblemOfTheServer()
    {
        var server = new FakeServer { Override = _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests) };
        using var client = Client(server, () => Settings());
        client.Start();
        await Failing(client);
        Assert.Equal(Connection.TooMany, client.Connection.Title);
        Assert.Equal("Too many requests. Retrying.", new Alerts().Next(client.Connection with { Down = true }, default));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnlyAMistakeOfOursIsLoggedWithItsDetails(bool mistake)
    {
        // As it arrives when none of the server's addresses can be reached.
        var unreachable = new HttpRequestException("One or more errors occurred.", new AggregateException(new IOException("no route")));
        var server = new FakeServer { Override = _ => throw (mistake ? new InvalidOperationException("a mistake") : unreachable) };
        var logged = new List<string>();
        using var client = new RelayClient(server, () => Me, _ => Settings(), new ProfileCache(), logged.Add, (_, _, _) => { });
        client.Start();
        await Failing(client);
        client.Dispose();
        Assert.Equal(mistake ? "a mistake" : "no route", client.Connection.Detail);
        for (var i = 0; i < 100 && logged.Count == 0; i++) await Task.Delay(20);
        Assert.Contains(client.Connection.Detail, Assert.Single(logged));
        Assert.Equal(mistake, logged[0].Contains(nameof(FakeServer))); // where it happened
    }

    private static async Task Failing(RelayClient client)
    {
        for (var i = 0; i < 100 && client.Connection.State != LinkState.Failing; i++) await Task.Delay(20);
        Assert.Equal(LinkState.Failing, client.Connection.State);
    }

    [Fact]
    public async Task AfterFailuresOnlyAWholePollCountsAsConnected()
    {
        var broken = true;
        var server = new FakeServer
        {
            Members = Members([(Other, 1)]),
            Override = request => broken && What(request) == "POST /v7/profiles" ? new HttpResponseMessage(HttpStatusCode.InternalServerError) : null,
        };
        using var client = Client(server, () => Settings());
        client.SetNearbyPrefixes(NearOther);
        client.Start();
        await Failing(client); // from the loop, which is now waiting
        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));
        Assert.Equal(LinkState.Failing, client.Connection.State);
        broken = false;
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(LinkState.Connected, client.Connection.State);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task AnUnreachableServerIsOnlyDownAfterAWhile(HttpStatusCode? answer)
    {
        var server = new FakeServer { Override = _ => answer is { } code ? new HttpResponseMessage(code) : throw new HttpRequestException("no such host") };
        using var client = Client(server, () => Settings());
        long now = DateTime.UnixEpoch.Ticks;
        client.Clock = () => new DateTime(Volatile.Read(ref now));
        client.Start();
        await Failing(client);
        Assert.Equal(Connection.Unreachable, client.Connection.Title);
        Assert.False(client.Connection.Down);

        Volatile.Write(ref now, now + RelayClient.DownAfter.Ticks);
        Assert.False(client.Connection.Down); // only another failure tells
        Assert.Equal(0, client.SecondsToRetry);
        for (var i = 0; i < 1000 && !client.Connection.Down; i++) await Task.Delay(20); // the next attempt is 5 real seconds after the first
        Assert.True(client.Connection.Down);
    }

    [Fact]
    public void RedirectsAndCookiesAreTurnedOff()
    {
        var handler = new SocketsHttpHandler();
        using var client = new RelayClient(handler, () => Me, _ => Settings(), new ProfileCache(), _ => { }, (_, _, _) => { });
        Assert.False(handler.AllowAutoRedirect);
        Assert.False(handler.UseCookies);
    }

    [Theory]
    [InlineData("offline")]
    [InlineData("sharing")]
    [InlineData("server")]
    [InlineData("character")]
    [InlineData("logout")]
    public async Task DownloadsStopWhenTheyNoLongerSpeakForUs(string change)
    {
        var (settings, me) = (Settings(), (Session?)Me);
        var server = new FakeServer { Members = Members(Enumerable.Range(0, 250).Select(i => (Prefix(Other) + i.ToString("x28"), 1L))) };
        server.Override = request =>
        {
            if (What(request) != "POST /v7/profiles") return null;
            if (change == "offline") settings = settings with { Online = false };
            if (change == "sharing") settings = settings with { Share = false };
            if (change == "server") settings = settings with { ServerUrl = "https://other.test" };
            if (change == "character") me = new Session(Alt);
            if (change == "logout") me = null;
            return null;
        };
        using var client = new RelayClient(server, () => me, _ => settings, new ProfileCache(), _ => { }, (_, _, _) => { });
        client.SetNearbyPrefixes(NearOther);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Single(server.Calls, c => c.What == "POST /v7/profiles");
    }

    [Fact]
    public async Task FullServerFallsBackToViewingAndRetriesAfterTenMinutes()
    {
        var server = new FakeServer { RejectPut = (HttpStatusCode)507, RejectError = "this server is full; try again later" };
        var reports = new List<(string, bool)>();
        var now = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        using var client = Client(server, () => Settings(), reports: reports);
        client.Clock = () => now;

        await client.SyncOnceAsync(CancellationToken.None);
        now += TimeSpan.FromMinutes(9);
        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal(["PUT", "POST", "POST"], server.Calls.Select(c => c.Method.Method));
        Assert.All(server.Calls.Skip(1), post => Assert.Equal($"Bearer {Token}", post.Auth));
        Assert.Equal([(Me.Ident, true), (Me.Ident, false)], reports);
        Assert.True(client.Connection is { Refused: true, Taken: false });
        Assert.Contains("this server is full; try again later", client.Connection.Detail);

        now += TimeSpan.FromMinutes(1);
        server.RejectPut = null;
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal(["PUT", "POST"], server.Calls.Select(c => c.Method.Method));
        Assert.Equal($"Bearer {Token}", server.Calls[1].Auth);
        Assert.Equal((LinkState.Connected, ""), (client.Connection.State, client.Connection.Detail));
    }

    [Fact]
    public async Task ChangingServerRepublishesImmediately()
    {
        var server = new FakeServer();
        var url = Url;
        using var client = Client(server, () => Settings() with { ServerUrl = url });

        await client.SyncOnceAsync(CancellationToken.None);
        url = "https://other.test";
        await client.SyncOnceAsync(CancellationToken.None);

        var calls = server.Calls;
        Assert.Equal(["PUT", "POST", "PUT", "POST"], calls.Select(c => c.Method.Method));
        Assert.Equal($"Bearer {RelayClient.Token(Secret, new Uri("https://other.test"), Me.Ident)}", calls[2].Auth); // one token per server
    }

    [Fact]
    public async Task ViewerWhoNeverPublishedSaysWhoTheyAreButPublishesNothing()
    {
        var server = new FakeServer();
        var reports = new List<(string, bool)>();
        using var client = Client(server, () => Settings(share: false), reports: reports);
        Assert.NotEqual(Prefix(Me.Ident), Prefix(Other));

        await client.SyncOnceAsync(CancellationToken.None);
        client.SetNearbyPrefixes(NearOther);
        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal(2, server.Calls.Count);
        foreach (var post in server.Calls)
        {
            Assert.Equal(HttpMethod.Post, post.Method);
            Assert.Equal($"Bearer {Token}", post.Auth);
        }
        Assert.Equal([Watching(), Watching(Prefix(Other))], server.Calls.Select(c => c.Body));
        Assert.Empty(reports);
        Assert.Equal((LinkState.Connected, ""), (client.Connection.State, client.Connection.Detail));
    }

    [Fact]
    public async Task SharingOnReportsIdentOnceDespiteLaggingSnapshot()
    {
        var server = new FakeServer();
        var reports = new List<(string, bool)>();
        using var client = Client(server, () => Settings(), reports: reports); // snapshot never catches up

        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal([(Me.Ident, true)], reports);
    }

    [Fact]
    public async Task SharingOffTakesEveryPublishedProfileDownOnce()
    {
        var server = new FakeServer();
        var reports = new List<(string, bool)>();
        var alt = Alt;
        using var client = Client(server, () => Settings(share: false, published: [Me.Ident, alt]), notShown: reports);

        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None); // snapshot still lists both as shown: must not be asked again

        Assert.Equal(
            ["POST /v7/presence me me", "POST /v7/presence me me", "POST /v7/unshare alt alt", "POST /v7/unshare me me"],
            server.Calls.Select(Show).Order(StringComparer.Ordinal));
        // Each with its own ident's token.
        Assert.All(server.Calls.Where(c => c.Path == "/v7/unshare"),
            c => Assert.Equal($"Bearer {RelayClient.Token(Secret, new Uri(Url), c.Ident)}", c.Auth));
        Assert.NotEqual(RelayClient.Token(Secret, new Uri(Url), Me.Ident), RelayClient.Token(Secret, new Uri(Url), alt));
        Assert.Equal(new HashSet<(string, bool)> { (alt, true), (Me.Ident, true) }, reports.ToHashSet());
        Assert.Equal(2, reports.Count);
    }

    [Fact]
    public async Task EachCharacterHasItsOwnProfileAndSharing()
    {
        var server = new FakeServer();
        var me = Me;
        var mine = Settings(name: "Ally");
        var alts = Settings(name: "Secret alt");
        using var client = new RelayClient(server, () => me, ident => ident == Alt ? alts : mine, new ProfileCache(), _ => { }, (_, _, _) => { });

        await client.SyncOnceAsync(CancellationToken.None);
        me = new Session(Alt);
        await client.SyncOnceAsync(CancellationToken.None);
        var puts = server.Calls.Where(c => c.Method == HttpMethod.Put).ToList();
        Assert.Equal([Me.Ident, Alt], puts.Select(c => c.Ident));
        Assert.Contains("Ally", puts[0].Body);
        Assert.Contains("Secret alt", puts[1].Body);

        // This one stops sharing: only its own profile goes, and it still asks for its friends.
        alts = alts with { Share = false, Withdrawn = [Alt] };
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["POST /v7/unshare alt alt", "POST /v7/presence alt alt"], server.Calls.Select(Show));
        Assert.Contains("\"invisible\":true", server.Calls[1].Body);
        Assert.DoesNotContain("state", server.Calls[1].Body);
    }

    [Fact]
    public async Task ADeletionThatIsStillDueHappensWithAnotherCharacterThatShares()
    {
        var server = new FakeServer();
        var reports = new List<(string, bool)>();
        using var client = Client(server, () => Settings(published: [Me.Ident, Alt]) with { Withdrawn = [Alt], Deleted = [Alt] }, reports: reports);

        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["DELETE /v7/profiles alt alt", "PUT /v7/profiles me me", "POST /v7/presence me me", "POST /v7/presence me me"], server.Calls.Select(Show));
        Assert.Equal([(Alt, false)], reports);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ADeletionThatFailsForAnotherCharacterDoesNotKeepThisOneOffline(bool isDeleted)
    {
        var server = new FakeServer { FailDeletes = true };
        using var client = Client(server, () => Settings(published: [Alt]) with { Withdrawn = [Alt], Deleted = isDeleted ? [Alt] : [] });
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(LinkState.Connected, client.Connection.State);

        server.FailDeletes = false;
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(isDeleted ? "DELETE /v7/profiles alt alt" : "POST /v7/unshare alt alt", Show(server.Calls[0]));
    }

    [Fact]
    public async Task ACharacterThatHasNotAgreedSendsNothingAndSeesNothingOfTheLastOne()
    {
        var server = new FakeServer { Members = Members([(Other, 1)]), Profile = ident => ProfileJson(ident, 1, "For friends") };
        var me = Me;
        var cut = false;
        var none = Settings(online: false, share: false) with { Withdrawn = [] };
        // The character changes while a request is under way.
        server.Override = request =>
        {
            if (cut && request.Method == HttpMethod.Put) me = new Session(Alt);
            return null;
        };
        var name = "Ally";
        using var client = new RelayClient(server, () => me, ident => ident == Alt ? none : Settings(name: name), new ProfileCache(), _ => { }, (_, _, _) => { });
        client.SetNearbyPrefixes(NearOther);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.NotNull(client.Lookup(Other));

        (cut, name) = (true, "Changed");
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Null(client.Lookup(Other)); // before any poll for the new one
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["PUT"], server.Calls.Select(c => c.Method.Method));
        Assert.Null(client.Lookup(Other));
    }

    [Fact]
    public async Task WithoutACharacterItSaysSoAndNotThatConnectIsOff()
    {
        using var client = new RelayClient(new FakeServer(), () => null, _ => Settings(online: false), new ProfileCache(), _ => { }, (_, _, _) => { });
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Contains("only connects while you're logged in, and it won't connect in PvP", client.Connection.Detail);
    }

    [Fact]
    public async Task SharingOffTakesTheProfileDownEvenWhenNotConnectedAndSendsNothingElse()
    {
        var server = new FakeServer();
        var reports = new List<(string, bool)>();
        var notShown = new List<(string, bool)>();
        var (share, isDeleted) = (true, false);
        using var client = Client(server, () => Settings(online: false, share: share, published: [Me.Ident]) with { Deleted = isDeleted ? [Me.Ident] : [] }, reports: reports, notShown: notShown);
        client.SetNearbyPrefixes(NearOther);

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Empty(server.Calls); // still sharing: the profile stays

        share = false;
        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["POST /v7/unshare me me"], server.Calls.Select(Show));
        Assert.Equal([(Me.Ident, true)], notShown);
        Assert.Empty(reports);

        // What is left goes when the player deletes it.
        isDeleted = true;
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["DELETE /v7/profiles me me"], server.Calls.Select(Show));
        Assert.Equal([(Me.Ident, false)], reports);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, true)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    [InlineData(HttpStatusCode.Forbidden, true)]
    [InlineData(HttpStatusCode.Forbidden, false)] // As from a firewall in between: not the server's own.
    public async Task AFailedRequestIsRetriedAndNotReported(HttpStatusCode code, bool isDeleted)
    {
        var fail = true;
        var server = new FakeServer
        {
            Override = request => fail && (request.Method == HttpMethod.Delete || request.RequestUri!.AbsolutePath == "/v7/unshare")
                ? new HttpResponseMessage(code) { Content = new StringContent("<html>blocked</html>", Encoding.UTF8, "text/html") } : null,
        };
        var reports = new List<(string, bool)>();
        using var client = Client(server, () => Settings(share: false, published: [Me.Ident]) with { Deleted = isDeleted ? [Me.Ident] : [] }, reports: isDeleted ? reports : null, notShown: isDeleted ? null : reports);

        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));
        Assert.Empty(reports);

        fail = false;
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal([(Me.Ident, !isDeleted)], reports);
    }

    // Also as long as the server is one from before there was unshare.
    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task AnAnswerThatIsNotTheServersOwnForgetsNothing(HttpStatusCode code)
    {
        var refuse = true;
        var server = new FakeServer { Override = _ => refuse ? new HttpResponseMessage(code) { Content = new StringContent("<html>", Encoding.UTF8, "text/html") } : null };
        var (reports, notShown) = (new List<(string, bool)>(), new List<(string, bool)>());
        var settings = Settings(share: false, published: [Me.Ident]);
        using var client = Client(server, () => settings, reports: reports, notShown: notShown);
        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));
        Assert.Empty(notShown);

        refuse = false;
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal([(Me.Ident, true)], notShown);
        refuse = true; // now for the presence call
        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));
        Assert.Empty(reports);
    }

    // The plugin starts with what it had saved: that the server has only friends and blocks of ours.
    [Fact]
    public async Task WithoutSharingWeAskAsSomeoneNobodySees()
    {
        var server = new FakeServer { Members = Members([(Other, 1)]), Profile = ident => ProfileJson(ident, 1, "Bob") };
        using var client = Client(server, () => Settings(share: false, published: [Me.Ident]) with { NotShown = [Me.Ident] });
        client.SetNearbyPrefixes(NearOther);
        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal(["POST /v7/presence me me", "POST /v7/profiles me me"], server.Calls.Select(Show));
        Assert.Equal(Hiding(Prefix(Other)), server.Calls[0].Body);
        Assert.Equal("Bob", client.Lookup(Other)?.Name);
        Assert.Equal(LinkState.Connected, client.Connection.State);
    }

    [Theory]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task WhoeverTheServerForgotWithoutSharingOnlyLooksOn(HttpStatusCode code)
    {
        var forgot = true;
        var server = new FakeServer
        {
            Override = _ => !forgot ? null : new HttpResponseMessage(code) { Content = new StringContent("""{"error":"no profile","reason":"taken"}""", Encoding.UTF8, "application/json") },
        };
        var reports = new List<(string, bool)>();
        using var client = Client(server, () => Settings(share: false, published: [Me.Ident]) with { NotShown = [Me.Ident] }, reports: reports);

        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));
        Assert.Equal([(Me.Ident, false)], reports);
        forgot = false; // it lets everyone look on
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["POST /v7/presence me me"], server.Calls.Select(Show));
        Assert.Equal(Watching(), server.Calls[0].Body);
    }

    [Fact]
    public async Task TurningSharingOffTakesTheProfileDownAndOnAgainRepublishes()
    {
        var server = new FakeServer();
        var share = true;
        var published = new HashSet<string>();
        using var client = new RelayClient(server, () => Me, _ => Settings(share: share, published: [.. published]), new ProfileCache(), _ => { },
            (ident, on, _) => { if (on) published.Add(ident); else published.Remove(ident); });

        await client.SyncOnceAsync(CancellationToken.None);
        share = false;
        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);
        share = true;
        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal(
            ["PUT /v7/profiles", "POST /v7/presence", "POST /v7/unshare", "POST /v7/presence", "POST /v7/presence", "PUT /v7/profiles", "POST /v7/presence"],
            server.Calls.Select(c => c.What));
        Assert.Equal([Me.Ident], published);
    }

    [Fact]
    public async Task OfflineSendsNothingButLeavesIfItHadAnnounced()
    {
        var server = new FakeServer { Members = $$"""[{"ident":"{{Other}}","rev":1}]""" };
        var cache = new ProfileCache();
        var online = false;
        using var client = Client(server, () => Settings(online: online), cache);
        client.SetNearbyPrefixes(NearOther);

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Empty(server.Calls);
        Assert.Equal(LinkState.Off, client.Connection.State);

        online = true;
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.True(cache.IsMember(Other));

        online = false;
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        await client.SyncOnceAsync(CancellationToken.None);
        var leave = Assert.Single(server.Calls);
        Assert.Equal(HttpMethod.Delete, leave.Method);
        Assert.Equal(("/v7/presence", Me.Ident), (leave.Path, leave.Ident));
        Assert.Equal($"Bearer {Token}", leave.Auth);
        Assert.False(cache.IsMember(Other));
    }

    [Fact]
    public async Task ListedMembersAreDownloadedInBatchesSayingWhoAsksAndWhoIsAround()
    {
        // The same prefix for all of them, so they count as asked for.
        var idents = Enumerable.Range(0, 250).Select(i => Prefix(Me.Ident) + i.ToString("x28")).ToList();
        var revs = idents.ToDictionary(i => i, i => 1000L + 37 * idents.IndexOf(i)); // a server-wide counter: neither from 1 nor in steps of 1
        var server = new FakeServer { Profile = ident => ProfileJson(ident, revs[ident], " Bob ") };
        var cache = new ProfileCache();
        using var client = Client(server, () => Settings(share: false), cache);
        client.SetNearbyPrefixes(Near(Me.Ident));
        List<List<string>> Batches() => server.Calls.Where(c => c.What == "POST /v7/profiles")
            .Select(c => System.Text.Json.JsonDocument.Parse(c.Body!).RootElement.GetProperty("idents").EnumerateArray().Select(e => e.GetString()!).ToList())
            .ToList();

        Assert.Null(client.Lookup(idents[0])); // a pure cache read: asks the server nothing
        Assert.Empty(server.Calls);

        server.Members = Members(revs.Select(r => (r.Key, r.Value)));
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal([100, 100, 50], Batches().Select(b => b.Count));
        Assert.Equal(idents.Order(), Batches().SelectMany(b => b).Order());
        Assert.All(server.Calls.Where(c => c.What == "POST /v7/profiles"), c =>
        {
            Assert.Equal($"Bearer {Token}", c.Auth);
            Assert.StartsWith($"{{\"ident\":\"{Me.Ident}\",", c.Body);
            Assert.EndsWith($",\"prefixes\":[\"{Prefix(Me.Ident)}\"]}}", c.Body);
        });
        var bob = client.Lookup(idents[249]);
        Assert.NotNull(bob);
        Assert.Equal("Bob", bob.Name); // normalized
        Assert.Equal(["x"], bob.Tags);
        Assert.Equal(62101u, bob.Icon);

        // Unchanged revs: nothing to download.
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Empty(Batches());

        // One rev changes: only that one, and a profile the reply adds unasked is ignored.
        revs[idents[7]] = 98_765;
        server.Members = Members(revs.Select(r => (r.Key, r.Value)));
        server.ExtraProfiles = ProfileJson(idents[8], 98_766, "Mallory");
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal([[idents[7]]], Batches());
        Assert.Equal("Bob", client.Lookup(idents[8])?.Name);
        Assert.Empty(cache.ToDownload());
    }

    [Fact]
    public async Task MemberListFromServerIsCheckedAndCapped()
    {
        var mine = Enumerable.Range(0, 2500).Select(i => Prefix(Other) + i.ToString("x28")).ToList();
        var notAsked = Prefix(Me.Ident) + new string('0', 28);
        var server = new FakeServer
        {
            // The cap counts what the server sent, bad entries included.
            Members = Members(mine.Select(i => (i, 1L))
                .Prepend((notAsked, 1L))
                .Prepend((Other.ToUpperInvariant(), 1L))
                .Prepend((Other[..31], 1L))),
        };
        var cache = new ProfileCache();
        using var client = Client(server, () => Settings(share: false), cache);
        client.SetNearbyPrefixes(NearOther);

        await client.SyncOnceAsync(CancellationToken.None);

        Assert.Equal(mine.Take(1997), cache.ToDownload());
        Assert.Equal(20, server.Calls.Count(c => c.What == "POST /v7/profiles"));
    }

    [Fact]
    public async Task UnreadableProfileIsSkippedAndNotAskedForAgainAtTheSameRev()
    {
        var bad = Prefix(Other) + new string('1', 28);
        var good = Prefix(Other) + new string('2', 28);
        var revs = new Dictionary<string, long> { [bad] = 1041, [good] = 1077 };
        // An escaped lone surrogate is valid JSON but cannot become a .NET string.
        var badJson = $$$"""{"ident":"{{{bad}}}","rev":{{{revs[bad]}}},"profile":{"name":"\ud800","status":"","bio":"","tags":[],"color":1,"icon":0}}""";
        var server = new FakeServer
        {
            Members = Members(revs.Select(r => (r.Key, r.Value))),
            Profile = ident => ident == bad ? badJson : ProfileJson(ident, revs[ident], "Good"),
            ExtraProfiles = "42", // not even an object
        };
        var cache = new ProfileCache();
        using var client = Client(server, () => Settings(share: false), cache);
        client.SetNearbyPrefixes(NearOther);
        int BatchCalls() => server.Calls.Count(c => c.What == "POST /v7/profiles");

        await client.SyncOnceAsync(CancellationToken.None); // does not throw
        Assert.Equal(1, BatchCalls());
        Assert.Equal("Good", client.Lookup(good)?.Name);
        Assert.Null(client.Lookup(bad));
        Assert.Empty(cache.ToDownload());
        Assert.Equal((LinkState.Connected, ""), (client.Connection.State, client.Connection.Detail));

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(1, BatchCalls());

        // A new rev is asked for again, and read if it can be.
        revs[bad] = 2290;
        server.Members = Members(revs.Select(r => (r.Key, r.Value)));
        server.Profile = ident => ProfileJson(ident, revs[ident], "Fixed");
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        var batch = Assert.Single(server.Calls, c => c.What == "POST /v7/profiles");
        Assert.Contains(bad, batch.Body);
        Assert.DoesNotContain(good, batch.Body);
        Assert.Equal("Fixed", client.Lookup(bad)?.Name);
    }

    [Fact]
    public async Task ProfileLeftOutOfAReplyIsAskedForAgainOnlyAfterAWhile()
    {
        // As for a friends-only player, whom we may see on the list but not read.
        var server = new FakeServer { Members = $$"""[{"ident":"{{Other}}","rev":1}]""" };
        var now = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        using var client = Client(server, () => Settings(share: false));
        client.Clock = () => now;
        client.SetNearbyPrefixes(NearOther);
        int BatchCalls() => server.Calls.Count(c => c.What == "POST /v7/profiles");

        await client.SyncOnceAsync(CancellationToken.None);
        now += TimeSpan.FromSeconds(10);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(1, BatchCalls());

        now += TimeSpan.FromMinutes(2);
        server.Profile = ident => ProfileJson(ident, 1, "Bob");
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(2, BatchCalls());
        Assert.Equal("Bob", client.Lookup(Other)?.Name);
    }

    [Theory]
    [InlineData("POST /v7/presence")]
    [InlineData("POST /v7/profiles")]
    public async Task ConflictAnywhereMeansPublishingAgain(string call)
    {
        var refuse = true;
        var server = new FakeServer
        {
            Members = $$"""[{"ident":"{{Other}}","rev":1}]""",
            Override = request => refuse && What(request) == call ? new HttpResponseMessage(HttpStatusCode.Conflict) : null,
        };
        using var client = Client(server, () => Settings());
        client.SetNearbyPrefixes(NearOther);
        await Assert.ThrowsAnyAsync<Exception>(() => client.SyncOnceAsync(CancellationToken.None));

        refuse = false;
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(["PUT", "POST"], server.Calls.Take(2).Select(c => c.Method.Method));
        Assert.All(server.Calls, c => Assert.Equal($"Bearer {Token}", c.Auth));
        Assert.Equal((LinkState.Connected, ""), (client.Connection.State, client.Connection.Detail));
    }

    [Fact]
    public async Task ChangingServerForgetsTheOldServersProfiles()
    {
        var server = new FakeServer
        {
            Members = $$"""[{"ident":"{{Other}}","rev":1041}]""",
            Profile = ident => ProfileJson(ident, 1041, "From old server"),
        };
        var url = Url;
        using var client = Client(server, () => Settings(share: false) with { ServerUrl = url });
        client.SetNearbyPrefixes(NearOther);

        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal("From old server", client.Lookup(Other)?.Name);

        // The same rev means nothing on another server.
        url = "https://other.test";
        server.Profile = ident => ProfileJson(ident, 1041, "From new server");
        server.ClearCalls();
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Single(server.Calls, c => c.What == "POST /v7/profiles");
        Assert.Equal("From new server", client.Lookup(Other)?.Name);
    }

    [Fact]
    public async Task LongServerErrorIsCappedInStatusAndExceptions()
    {
        var huge = new string('x', 900_000);
        var server = new FakeServer { RejectPut = HttpStatusCode.Forbidden, RejectError = huge };
        using var client = Client(server, () => Settings());
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.True(client.Connection.Refused);
        Assert.InRange(client.Connection.Detail.Length, 200, 400);

        var failing = new FakeServer { RejectPut = HttpStatusCode.InternalServerError, RejectError = huge };
        using var other = Client(failing, () => Settings());
        var e = await Assert.ThrowsAnyAsync<Exception>(() => other.SyncOnceAsync(CancellationToken.None));
        Assert.InRange(e.Message.Length, 200, 400);
    }

    [Fact]
    public async Task RedirectFailsLikeAnyOtherErrorAndBacksOff()
    {
        var server = new FakeServer
        {
            Override = request =>
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.Found) { Content = new StringContent("<html>moved</html>", Encoding.UTF8, "text/html") };
                redirect.Headers.Location = new Uri("https://elsewhere.test/v7/presence");
                return redirect;
            },
        };
        using var client = Client(server, () => Settings(share: false));

        client.Start();
        await Failing(client);

        Assert.Equal((Connection.ServerProblem, "POST v7/presence: 302 Found"), (client.Connection.Title, client.Connection.Detail));
        await Task.Delay(300);
        Assert.Single(server.Calls); // backing off, not hammering
    }

    [Fact]
    public async Task ReplyOverOneMegabyteIsRefusedNotRead()
    {
        var handler = new EndlessReply();
        using var client = new RelayClient(handler, () => Me, _ => Settings(share: false), new ProfileCache(), _ => { }, (_, _, _) => { });

        await Assert.ThrowsAsync<HttpRequestException>(() => client.SyncOnceAsync(CancellationToken.None));
        Assert.InRange(handler.Body.BytesRead, 1 << 20, 3 << 19); // stops within a read chunk of the cap
    }

    private sealed class EndlessReply : HttpMessageHandler
    {
        public CountingStream Body { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(Body) });
    }

    // Never ends and has no length, so only the client's cap can stop the read.
    private sealed class CountingStream : Stream
    {
        public long BytesRead { get; private set; }
        public override int Read(byte[] buffer, int offset, int count)
        {
            Array.Fill(buffer, (byte)' ', offset, count);
            BytesRead += count;
            return count;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public async Task NewPrefixBringsThePollForwardToThreeSecondsAfterTheLast()
    {
        var server = new FakeServer();
        var now = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        using var client = Client(server, () => Settings(share: false));
        client.Clock = () => now;
        var newcomer = Ident.ForCharacter("Carol Example", 73);
        Assert.NotEqual(Prefix(newcomer), Prefix(Other));

        client.SetNearbyPrefixes(NearOther);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(now.AddSeconds(4), client.NextPollDue); // once more soon: they may not have reported us yet
        now += TimeSpan.FromSeconds(4);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(now.AddSeconds(10), client.NextPollDue);

        client.SetNearbyPrefixes(Near()); // someone left: nothing new to ask for
        Assert.Equal(now.AddSeconds(10), client.NextPollDue);
        client.SetNearbyPrefixes(NearOther); // and came back
        Assert.Equal(now.AddSeconds(10), client.NextPollDue);

        now += TimeSpan.FromSeconds(1);
        client.SetNearbyPrefixes(Near(Other, newcomer));
        Assert.Equal(now.AddSeconds(2), client.NextPollDue); // throttled: 3 s after the last poll, not now

        client.SetNearbyPrefixes(NearOther); // gone again before the poll
        Assert.Equal(now.AddSeconds(9), client.NextPollDue);

        client.SetNearbyPrefixes(Near(Other, newcomer));
        now += TimeSpan.FromSeconds(2);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.Equal(Watching(Prefix(Other), Prefix(newcomer)), server.Calls[^1].Body);
        Assert.Equal(now.AddSeconds(4), client.NextPollDue);
        await client.SyncOnceAsync(CancellationToken.None);

        now += TimeSpan.FromSeconds(8);
        client.SetNearbyPrefixes(Near(Other, newcomer, Me.Ident)); // long enough since the last poll: due at once
        Assert.True(client.NextPollDue <= now);
    }

    [Fact]
    public async Task AsksForNoMorePrefixesThanTheServerAllows()
    {
        var server = new FakeServer();
        using var client = Client(server, () => Settings());
        client.SetNearbyPrefixes(Enumerable.Range(0, 400).Select(i => (ushort)i).ToHashSet());
        await client.SyncOnceAsync(CancellationToken.None);

        var body = server.Calls.Single(c => c.What == "POST /v7/presence").Body!;
        var asked = System.Text.Json.JsonDocument.Parse(body).RootElement.GetProperty("prefixes").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Equal(256, asked.Count);
    }

    [Fact]
    public async Task WatcherWhoseCharacterBelongsToAnotherInstallSeesNobodyButStaysConnected()
    {
        var server = new FakeServer { Members = Members([(Other, 1L)]) };
        var cache = new ProfileCache();
        using var client = Client(server, () => Settings(share: false), cache);
        client.SetNearbyPrefixes(NearOther);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.True(cache.IsMember(Other));

        server.Override = RefuseFirstPresence(HttpStatusCode.Forbidden);
        await client.SyncOnceAsync(CancellationToken.None);
        Assert.False(cache.IsMember(Other));
        Assert.Equal(LinkState.Connected, client.Connection.State);
        Assert.True(client.Connection.Refused);
    }

    [Fact]
    public async Task FriendIsOnlyNearbyWhileTheServerSaysSo()
    {
        var server = new FakeServer { Members = Members([(Other, 1L)]), Profile = ident => ProfileJson(ident, 1, "Bob") };
        var cache = new ProfileCache();
        using var client = Client(server, () => Settings(), cache);
        client.SetNearbyPrefixes(NearOther);
        await client.SyncOnceAsync(CancellationToken.None);
        cache.SetFriends([(Other, 1L)]);
        Assert.Equal("Bob", client.LookupNearby(Other)?.Name);

        server.Members = "[]"; // gone invisible
        cache.SetMembers([]);
        Assert.Null(client.LookupNearby(Other));
        Assert.Equal("Bob", client.Lookup(Other)?.Name);
    }

    [Fact]
    public async Task RunningRelayPollsEarlyForNewPrefix()
    {
        var server = new FakeServer();
        using var client = Client(server, () => Settings(share: false));
        var newcomer = Ident.ForCharacter("Carol Example", 73);
        async Task<DateTime> WaitForPresence(int count)
        {
            for (var i = 0; i < 200; i++)
            {
                if (server.Calls.Count(c => c.What == "POST /v7/presence") >= count) return DateTime.UtcNow;
                await Task.Delay(50);
            }
            throw new TimeoutException($"no presence call #{count}");
        }

        client.Start();
        var first = await WaitForPresence(1);
        client.SetNearbyPrefixes(Near(newcomer));
        var second = await WaitForPresence(2);

        Assert.InRange((second - first).TotalSeconds, 2.5, 6); // not the regular 10 s, not at once
        Assert.Equal(Watching(Prefix(newcomer)), server.Calls.Last(c => c.What == "POST /v7/presence").Body);
    }

    // They see us only once their own plugin has reported us, so the second look must not get lost to a switch that is flipped meanwhile.
    [Fact]
    public async Task AnExtraPollKeepsTheSecondLookAtSomeoneNew()
    {
        var now = new DateTime(2026, 1, 1);
        using var client = new RelayClient(new FakeServer(), () => Me, _ => Settings(), new ProfileCache(), _ => { }, (_, _, _) => { }) { Clock = () => now };
        client.SetNearbyPrefixes(Near(Other));
        await client.SyncOnceAsync(default);
        var due = client.NextPollDue;
        Assert.Equal(now.AddSeconds(4), due);

        now = now.AddSeconds(1);
        await client.SyncOnceAsync(default);
        Assert.Equal(due, client.NextPollDue);

        now = due;
        await client.SyncOnceAsync(default);
        Assert.Equal(now.AddSeconds(10), client.NextPollDue);
    }
}
