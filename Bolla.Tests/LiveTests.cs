using System.Net;
using System.Text;
using Bolla.Core;

namespace Bolla.Tests;

// The connection over which the server says "look again".
public class LiveTests(LocalServer server) : IClassFixture<LocalServer>
{
    private const string Url = "https://relay.test";
    private static readonly Session Me = new(Ident.ForCharacter("Alice Example", 73));

    // A response body that gives out what is put in, until it is ended.
    private sealed class Line : Stream
    {
        private readonly System.Threading.Channels.Channel<byte[]> parts = System.Threading.Channels.Channel.CreateUnbounded<byte[]>();
        public volatile bool Closed;
        public void Say(string text) => parts.Writer.TryWrite(Encoding.UTF8.GetBytes(text));
        public void End() => parts.Writer.TryComplete();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            if (!await parts.Reader.WaitToReadAsync(ct) || !parts.Reader.TryRead(out var part)) return 0;
            part.CopyTo(buffer);
            return part.Length;
        }

        protected override void Dispose(bool disposing)
        {
            Closed = true;
            base.Dispose(disposing);
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public readonly List<Line> Lines = [];
        public volatile int Polls;
        public volatile int Asked;
        public HttpStatusCode Answer = HttpStatusCode.OK;
        public volatile bool PollsFail, PollsHang;
        public string? Auth;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path == "/v7/live")
            {
                Assert.Equal((HttpMethod.Post, $$"""{"ident":"{{Me.Ident}}"}"""), (request.Method, request.Content!.ReadAsStringAsync(ct).Result));
                Auth = request.Headers.Authorization?.ToString();
                Interlocked.Increment(ref Asked);
                if (Answer != HttpStatusCode.OK) return Task.FromResult(new HttpResponseMessage(Answer));
                var line = new Line();
                lock (Lines) Lines.Add(line);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(line) });
            }
            if (path == "/v7/presence")
            {
                if (PollsHang) return new TaskCompletionSource<HttpResponseMessage>().Task.WaitAsync(ct);
                if (PollsFail) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway));
                Interlocked.Increment(ref Polls);
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""{"members":[],"ttl":30,"rev":1}""", Encoding.UTF8, "application/json") });
        }
    }

    private static RelaySettings Settings(bool online = true, bool share = true, bool invisible = false) =>
        new(Url, online, share, new string('s', 43), new Profile { Name = "Ally" }, [], [], invisible);

    private static RelayClient Client(FakeServer server, Func<RelaySettings> settings, Func<Session?>? session = null) =>
        new(server, session ?? (() => Me), _ => settings(), new ProfileCache(), _ => { }, (_, _, _) => { }) { Jitter = () => 0 };

    private static async Task Until(Func<bool> condition, string what, int seconds = 8)
    {
        for (var i = 0; i < seconds * 50 && !condition(); i++) await Task.Delay(20);
        Assert.True(condition(), what);
    }

    // Started, connected, and done with the poll that follows on connecting.
    private static async Task<Line> Open(RelayClient client, FakeServer fake)
    {
        client.Start();
        await Until(() => client.LiveOpen && fake.Polls == 2, "no live connection");
        return fake.Lines[^1];
    }

    [Fact]
    public async Task ANudgeMakesItPollAndAPingDoesNot()
    {
        var fake = new FakeServer();
        using var client = Client(fake, () => Settings());
        var line = await Open(client, fake);
        Assert.StartsWith("Bearer ", fake.Auth);

        line.Say(": open\n\n");
        line.Say(":\n\n");
        await Task.Delay(300);
        Assert.Equal(2, fake.Polls);

        await Task.Delay(2000); // the gap after the one on connecting
        line.Say("da");
        line.Say("ta:\n\n");
        await Until(() => fake.Polls == 3, "not polled", 1);
    }

    [Fact]
    public async Task AServerThatNudgesAllTheTimeIsNotFollowed()
    {
        var fake = new FakeServer();
        using var client = Client(fake, () => Settings());
        var line = await Open(client, fake);
        for (var i = 0; i < 300; i++)
        {
            line.Say(new string('x', 100) + "\ndata:\n\ndata:\n\n");
            await Task.Delay(10);
        }
        Assert.InRange(fake.Polls, 3, 5);
    }

    [Fact]
    public async Task AFloodIsCutOff()
    {
        var fake = new FakeServer();
        using var client = Client(fake, () => Settings());
        var line = await Open(client, fake);
        for (var i = 0; i < 1000; i++) line.Say(new string('x', 200));
        await Until(() => line.Closed && !client.LiveOpen, "still reading");
    }

    [Fact]
    public async Task ItEndsAtOnceEvenWhileAPollHangs()
    {
        var fake = new FakeServer();
        var session = (Session?)Me;
        using var client = Client(fake, () => Settings(), () => Volatile.Read(ref session));
        var line = await Open(client, fake);
        fake.PollsHang = true;
        client.Poke();
        await Task.Delay(300);
        Volatile.Write(ref session, null);
        client.Poke();
        await Until(() => line.Closed, "still open", 1);
    }

    [Fact]
    public async Task ItEndsWhenThePlayerDisconnectsLeavesOrStopsSharing()
    {
        foreach (var after in new Func<(RelaySettings, Session?)>[] { () => (Settings(online: false), Me), () => (Settings(share: false), Me), () => (Settings(), null) })
        {
            var fake = new FakeServer();
            var (settings, session) = (Settings(), (Session?)Me);
            using var client = Client(fake, () => settings, () => session);
            var line = await Open(client, fake);
            Assert.False(line.Closed);
            (settings, session) = after();
            client.Poke();
            await Until(() => line.Closed && !client.LiveOpen, "still open");
            await Task.Delay(1500);
            Assert.Equal(1, fake.Asked);
        }
    }

    [Fact]
    public async Task WhoeverOnlyLooksOnHasNone()
    {
        var fake = new FakeServer();
        using var client = Client(fake, () => Settings(share: false));
        client.Start();
        await Until(() => fake.Polls == 1, "not polled");
        await Task.Delay(300);
        Assert.Equal(0, fake.Asked);
    }

    [Fact]
    public async Task ItComesBackAfterItBroke()
    {
        var fake = new FakeServer();
        using var client = Client(fake, () => Settings());
        var line = await Open(client, fake);
        line.End();
        await Until(() => !client.LiveOpen, "still open");
        await Until(() => client.LiveOpen && fake.Asked == 2, "not back");
        await Until(() => fake.Polls == 3, "it did not look for what it missed", 4);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)] // an older server
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task WithoutItEverythingElseGoesOn(HttpStatusCode answer)
    {
        var fake = new FakeServer { Answer = answer };
        using var client = Client(fake, () => Settings());
        client.Start();
        await Until(() => fake.Asked == 1, "not tried");
        await Task.Delay(500);
        Assert.Equal((1, LinkState.Connected), (fake.Asked, client.Connection.State));
        client.Poke();
        await Until(() => fake.Polls == 2, "not polled", 1);
    }

    [Fact]
    public async Task ItEndsWhilePollsFail()
    {
        var fake = new FakeServer();
        using var client = Client(fake, () => Settings());
        var line = await Open(client, fake);
        fake.PollsFail = true;
        client.Poke();
        await Until(() => line.Closed, "still open");
    }

    [Fact]
    public async Task TheSecondLookIsOnlyLeftOutWhileTheServerSaysWhen()
    {
        foreach (var (invisible, live) in new[] { (false, true), (true, true), (false, false) })
        {
            var fake = new FakeServer { Answer = live ? HttpStatusCode.OK : HttpStatusCode.NotFound };
            using var client = Client(fake, () => Settings(invisible: invisible));
            client.Start();
            await Until(() => live ? client.LiveOpen && fake.Polls == 2 : fake.Asked == 1, "not started");
            await Task.Delay(100);
            client.SetNearbyPrefixes(new HashSet<ushort> { 1 });
            var before = client.Clock();
            await client.SyncOnceAsync(CancellationToken.None);
            var wait = (client.NextPollDue - before).TotalSeconds;
            if (live && !invisible) Assert.InRange(wait, 9, 11);
            else Assert.InRange(wait, 3, 5);
        }
    }

    // Against the real server.
    private sealed class Player : IDisposable
    {
        public readonly ProfileCache Cache = new();
        public readonly RelayClient Client;
        public readonly Session Me;
        public RelaySettings Settings;
        private volatile List<string> published = [];

        public Player(LocalServer server, string name)
        {
            Me = new Session(Ident.ForCharacter(name, 73), name, 73);
            Settings = new RelaySettings(server.Url, true, true, new string('a', 43), new Profile { Name = "Nick" }, published, []);
            Client = new RelayClient(new SocketsHttpHandler(), () => Me, _ => Settings with { PublishedIdents = published }, Cache, _ => { },
                (ident, on, _) => published = on ? [ident] : []);
            Client.Start();
        }

        public void Meets(Player other) => Client.SetNearbyPrefixes(new HashSet<ushort> { Ident.Prefix(other.Me.Ident) });
        public string? Sees(Player other) => Client.LookupNearby(other.Me.Ident)?.Name;
        public void Dispose() => Client.Dispose();
    }

    [Fact]
    public async Task NewsFromTheRealServerDoesNotWaitForThePoll()
    {
        using var ann = new Player(server, "Ann Live");
        using var bob = new Player(server, "Bob Live");
        await Until(() => ann.Client.LiveOpen && bob.Client.LiveOpen, "no live connection");
        await Task.Delay(3500); // past the gaps after connecting

        ann.Meets(bob); // first: she is told as soon as he has said so as well
        await Task.Delay(300);
        Assert.Null(ann.Sees(bob));
        bob.Meets(ann);
        await Until(() => ann.Sees(bob) == "Nick" && bob.Sees(ann) == "Nick", "they do not see each other", 2);

        bob.Settings = bob.Settings with { Profile = new Profile { Name = "Bobby" } };
        bob.Client.Poke();
        await Until(() => ann.Sees(bob) == "Bobby", "the edit did not arrive", 5);

        Assert.Null(await ann.Client.AddFriendAsync(bob.Me.Ident));
        await Until(() => bob.Client.Social.Incoming.Count == 1, "the request did not arrive", 5);

        bob.Settings = bob.Settings with { Online = false };
        bob.Client.Poke();
        await Until(() => ann.Sees(bob) is null, "still there", 5);
    }
}
