using System.Net;
using System.Text;
using System.Text.Json;
using Bolla.Core;

namespace Bolla.Tests;

// Sharing needs the character registered with the player's Discord account.
public sealed class RegisterTests : IDisposable
{
    private static readonly Session Me = new(Ident.ForCharacter("Alice Example", 73));

    // Of one character, as the real server does it (see server/tests/discord.test.ts).
    private sealed class Server : HttpMessageHandler
    {
        public readonly List<string> Calls = [];
        public string? Owner, Account, Stored;
        public bool Returned;
        // Instead of the next answer to a registration, which is done all the same.
        public Func<HttpResponseMessage>? Instead;
        // A registration that doesn't even get to be done.
        public Func<HttpResponseMessage>? Refusal;
        // Instead of storing a profile after one was returned, once.
        public Func<HttpResponseMessage>? InsteadOfSeen;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct)).RootElement;
            Assert.Equal(Me.Ident, body.GetProperty("ident").GetString());
            var call = $"{request.Method} {request.RequestUri!.AbsolutePath["/v7/".Length..]}";
            Calls.Add(call);
            var owner = request.Headers.Authorization!.Parameter;
            switch (call)
            {
                case "PUT profiles":
                    if (owner != Owner) return Answer(HttpStatusCode.Forbidden, """{"error":"connect Discord to share","reason":"discord"}""");
                    if (Returned && !body.TryGetProperty("seen", out _)) return Answer(HttpStatusCode.OK, $$$"""{"returned":{"name":"{{{Stored}}}","fc":{"name":"Scions"},"noBubbleStatus":true}}""");
                    if (Returned && InsteadOfSeen is { } lost)
                    {
                        InsteadOfSeen = null;
                        return lost();
                    }
                    (Stored, Returned) = (body.GetProperty("name").GetString(), false);
                    return Answer(HttpStatusCode.OK, """{"rev":1}""");
                case "POST register":
                    if (Refusal is { } refusal) return refusal();
                    var account = body.GetProperty("access").GetString();
                    if (Owner is not null && account != Account) return Answer(HttpStatusCode.Forbidden, """{"error":"it belongs to another install","reason":"taken"}""");
                    Returned = Owner == owner ? Returned : Stored is not null;
                    (Owner, Account) = (owner, account);
                    if (Instead is { } instead)
                    {
                        Instead = null;
                        return instead();
                    }
                    return new(HttpStatusCode.NoContent);
                case "POST presence":
                    if (Owner is not null && owner != Owner) return Answer(HttpStatusCode.Forbidden, """{"error":"it belongs to another install","reason":"taken"}""");
                    return Answer(HttpStatusCode.OK, """{"members":[],"ttl":30}""");
                default: throw new InvalidOperationException(call);
            }
        }

        public static HttpResponseMessage Answer(HttpStatusCode code, string json) => new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    private readonly Server server = new();
    private readonly List<string> published = [];
    private readonly List<Profile> returned = [];
    private DateTime now = new(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);
    private Func<string?> account = () => "luna";
    private Profile profile = new() { Name = "Ally" };
    private bool share = true;
    private RelayClient client;

    public RegisterTests() => client = Start();

    // As the plugin does with the game. What it has published and written so far is in its settings.
    private RelayClient Start() => new(server, () => Me, _ => new RelaySettings("https://relay.test", true, share, new string('a', 43), profile, [.. published], share ? [] : [Me.Ident]), new ProfileCache(), _ => { },
        (ident, on, _) => { published.Remove(ident); if (on) published.Add(ident); })
    {
        Clock = () => now,
        DiscordAccess = () => Task.FromResult(account()),
        Returned = (ident, theirs) =>
        {
            Assert.Equal(Me.Ident, ident);
            returned.Add(theirs);
            profile = theirs;
            return Task.CompletedTask;
        },
    };

    public void Dispose() => client.Dispose();

    private async Task<string> Poll()
    {
        server.Calls.Clear();
        await client.SyncOnceAsync(default);
        return string.Join(", ", server.Calls);
    }

    [Fact]
    public async Task RegistersOnceAndByItself()
    {
        Assert.Equal("PUT profiles, POST register, PUT profiles, POST presence", await Poll());
        Assert.False(client.Connection.Refused);
        Assert.Equal(("Ally", Me.Ident), (server.Stored, Assert.Single(published)));
        Assert.Equal("POST presence", await Poll());
        profile = new() { Name = "New" };
        Assert.Equal("PUT profiles, POST presence", await Poll());
        Assert.Empty(returned);
    }

    [Fact]
    public async Task WaitsForDiscordAndGoesOnOnceItIsConnected()
    {
        account = () => null;
        await Poll();
        Assert.True(client.Connection is { State: LinkState.Connected, Refused: true, NeedsDiscord: true, Taken: false });
        Assert.Equal("You need to connect Discord before you can share your profile.", client.Connection.Detail);
        Assert.Empty(published);
        Assert.Equal("POST presence", await Poll());

        account = () => "luna";
        client.RetryRefused();
        await Poll();
        Assert.True(client.Connection is { Refused: false, NeedsDiscord: false });
        Assert.Equal("Ally", server.Stored);
    }

    [Fact]
    public async Task ANewPcGetsTheProfileBack()
    {
        (server.Owner, server.Account, server.Stored, profile) = ("the PC before", "luna", "From before", new());
        await Poll();
        var back = Assert.Single(returned);
        Assert.Equal(("From before", null, false), (back.Name, back.Fc, back.NoBubbleStatus));
        Assert.Equal("From before", server.Stored);
        Assert.False(client.Connection.Refused);
    }

    [Fact]
    public async Task WhatWasWrittenOnTheNewPcStays()
    {
        (server.Owner, server.Account, server.Stored) = ("the PC before", "luna", "From before");
        await Poll();
        Assert.Empty(returned);
        Assert.Equal("Ally", server.Stored);
    }

    [Fact]
    public async Task APcThatHadItBeforeGetsWhatTheOtherOneMadeOfIt()
    {
        await Poll();
        (server.Owner, server.Stored) = ("another PC", "Changed there");
        profile = new() { Name = "Ally", Status = "hi" }; // something to send
        await Poll();
        Assert.Equal(("Changed there", "Changed there"), (Assert.Single(returned).Name, server.Stored));
    }

    [Fact]
    public async Task AnAnswerThatGotLostCostsNoProfile()
    {
        (server.Owner, server.Account, server.Stored, profile) = ("the PC before", "luna", "From before", new());
        server.Instead = () => throw new HttpRequestException("lost");
        await Assert.ThrowsAsync<HttpRequestException>(Poll);
        Assert.Equal("PUT profiles, PUT profiles, POST presence", await Poll());
        Assert.Equal(("From before", "From before"), (Assert.Single(returned).Name, server.Stored));
    }

    [Fact]
    public async Task NorDoesItWhenTheGameIsStartedAgain()
    {
        (server.Owner, server.Account, server.Stored, profile) = ("the PC before", "luna", "From before", new());
        server.Instead = () => throw new HttpRequestException("lost");
        await Assert.ThrowsAsync<HttpRequestException>(Poll);
        client.Dispose();
        client = Start();
        await Poll();
        Assert.Equal(("From before", "From before"), (Assert.Single(returned).Name, server.Stored));
    }

    [Fact]
    public async Task NorDoesARefusalAfterwards()
    {
        (server.Owner, server.Account, server.Stored, profile) = ("the PC before", "luna", "From before", new());
        server.Instead = () => throw new HttpRequestException("lost");
        await Assert.ThrowsAsync<HttpRequestException>(Poll);
        server.Refusal = () => Server.Answer(HttpStatusCode.Forbidden, """{"error":"too many characters"}""");
        server.Owner = "the PC before"; // it never arrived
        await Poll();
        Assert.Contains("too many characters", client.Connection.Detail);
        server.Refusal = null;
        now += TimeSpan.FromMinutes(11);
        await Poll();
        Assert.Equal(("From before", "From before"), (Assert.Single(returned).Name, server.Stored));
    }

    [Fact]
    public async Task WhatWasWrittenOnTheNewPcStaysAlsoWhenTheAnswerGotLost()
    {
        (server.Owner, server.Account, server.Stored) = ("the PC before", "luna", "From before");
        server.Instead = () => throw new HttpRequestException("lost");
        await Assert.ThrowsAsync<HttpRequestException>(Poll);
        await Poll();
        Assert.Empty(returned);
        Assert.Equal("Ally", server.Stored);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WhatIsSavedWhileDiscordIsAskedCounts(bool hadIt)
    {
        if (hadIt) await Poll();
        (server.Owner, server.Account, server.Stored, profile) = ("another PC", "luna", "Changed there", hadIt ? new() { Name = "Old" } : new());
        account = () =>
        {
            profile = new() { Name = "Just saved" };
            return "luna";
        };
        await Poll();
        Assert.Empty(returned);
        Assert.Equal("Just saved", server.Stored);
    }

    [Fact]
    public async Task AnEmptyProfileFromElsewhereReplacesNothing()
    {
        await Poll();
        (server.Owner, server.Stored) = ("another PC", "");
        profile = new() { Name = "Ally", Status = "hi" };
        await Poll();
        Assert.Empty(returned);
        Assert.Equal("Ally", server.Stored);
    }

    [Fact]
    public async Task WhatIsWrittenAfterItCameBackStays()
    {
        await Poll();
        (server.Owner, server.Stored) = ("another PC", "Changed there");
        profile = new() { Name = "Ally", Status = "hi" };
        server.InsteadOfSeen = () => throw new HttpRequestException("lost");
        await Assert.ThrowsAsync<HttpRequestException>(Poll);
        profile = new() { Name = "Newer" };
        await Poll();
        Assert.Equal(("Changed there", "Newer"), (Assert.Single(returned).Name, server.Stored));
    }

    [Fact]
    public async Task NothingIsPublishedWhenSharingWasTurnedOffWhileRegistering()
    {
        server.Instead = () =>
        {
            share = false;
            return new(HttpStatusCode.NoContent);
        };
        await Poll();
        Assert.Equal("PUT profiles, POST register", string.Join(", ", server.Calls));
        Assert.Null(server.Stored);
    }

    [Fact]
    public async Task AProfileCanBeCleared()
    {
        await Poll();
        profile = new();
        await Poll();
        Assert.Equal((0, ""), (returned.Count, server.Stored));
    }

    [Fact]
    public async Task NothingIsRegisteredOnceThePlayerStoppedSharing()
    {
        account = () =>
        {
            share = false;
            return "luna";
        };
        await Poll();
        Assert.Null(server.Owner);
    }

    [Fact]
    public async Task ACharacterOfAnotherAccountStaysTheirs()
    {
        (server.Owner, server.Account, server.Stored) = ("someone else", "nova", "Theirs");
        await Poll();
        Assert.True(client.Connection is { State: LinkState.Connected, Refused: true, Taken: true, NeedsDiscord: false });
        Assert.Equal("Theirs", server.Stored);
        Assert.Equal("POST presence", await Poll());

        account = () => null;
        client.RetryRefused();
        await Poll();
        Assert.True(client.Connection is { Taken: true, NeedsDiscord: true });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DiscordBeingAwayKeepsNobodyFromSeeingOthers(bool forTheServer)
    {
        const string why = "Discord can't be reached";
        // On a new PC, where the server says as well that someone has the character.
        (server.Owner, server.Account, server.Stored) = ("the PC before", "luna", "From before");
        if (forTheServer) server.Refusal = () => Server.Answer(HttpStatusCode.ServiceUnavailable, $$"""{"error":"{{why}}","reason":"discordDown"}""");
        else account = () => throw new DiscordException(why);
        await Poll();
        Assert.True(client.Connection is { State: LinkState.Connected, Refused: true, Taken: false, NeedsDiscord: false });
        Assert.Contains(why, client.Connection.Detail);
        Assert.Equal("POST presence", await Poll());

        (account, server.Refusal) = (() => "luna", null);
        now += TimeSpan.FromMinutes(3);
        await Poll();
        Assert.False(client.Connection.Refused);
    }
}
