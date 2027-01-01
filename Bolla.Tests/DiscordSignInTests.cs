using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Bolla.Core;

namespace Bolla.Tests;

public sealed class DiscordSignInTests : IDisposable
{
    private const string Token = "the-access-token", Refresh = "the-refresh-token", Id = "123456789012345678", Hash = "0123456789abcdef0123456789abcdef";

    // Discord, as far as the sign-in asks it. Checks what the real one checks.
    private sealed class Discord : HttpMessageHandler
    {
        public Dictionary<string, string> Asked = [];
        public string User = $$"""{"id":"{{Id}}","username":".luna","avatar":"a_{{Hash}}","banner":"{{Hash}}","locale":"en"}""";
        public HttpStatusCode Access = HttpStatusCode.OK, Me = HttpStatusCode.OK, Revoke = HttpStatusCode.OK;
        public readonly List<string> Calls = [];
        public Action? LettingIn;
        // What it takes to be let in again now.
        public string? Valid;
        private int renewed;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/token")) LettingIn?.Invoke();
            ct.ThrowIfCancellationRequested();
            Assert.Equal("discord.com", request.RequestUri.Host);
            Assert.NotEmpty(request.Headers.UserAgent);
            var path = request.RequestUri.AbsolutePath;
            var form = request.Content is null ? [] : Fields(await request.Content.ReadAsStringAsync(ct));
            lock (Calls) Calls.Add(path);
            switch (path)
            {
                case "/api/v10/oauth2/token" when form["grant_type"] == "refresh_token":
                    Assert.False(form.ContainsKey("client_secret"));
                    // Each one works once.
                    if (form["refresh_token"] != Valid) return Json(HttpStatusCode.BadRequest, """{"error":"invalid_grant","error_description":"no"}""");
                    if (Access != HttpStatusCode.OK) return Json(Access, "{}");
                    Valid = $"{Refresh}-{++renewed}";
                    return Json(HttpStatusCode.OK, $$"""{"access_token":"{{Token}}","refresh_token":"{{Valid}}"}""");
                case "/api/v10/oauth2/token":
                    Assert.False(form.ContainsKey("client_secret"));
                    Assert.Equal(("the-code", Asked["redirect_uri"], Asked["client_id"]), (form["code"], form["redirect_uri"], form["client_id"]));
                    Assert.Equal(Asked["code_challenge"], Convert.ToBase64String(SHA256.HashData(Encoding.ASCII.GetBytes(form["code_verifier"]))).TrimEnd('=').Replace('+', '-').Replace('/', '_'));
                    return Json(Access, $$"""{"access_token":"{{Token}}","token_type":"Bearer","refresh_token":"{{Valid = Refresh}}"}""");
                case "/api/v10/users/@me":
                    Assert.Equal($"Bearer {Token}", request.Headers.Authorization!.ToString());
                    return Json(Me, User);
                case "/api/v10/oauth2/token/revoke":
                    Assert.Contains(form["token"], new[] { Token, Valid });
                    if (Revoke == HttpStatusCode.OK) Valid = null;
                    return Json(Revoke, "{}");
                default: throw new InvalidOperationException(path);
            }
        }

        private static HttpResponseMessage Json(HttpStatusCode code, string json) => new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
    }

    private static Dictionary<string, string> Fields(string query) =>
        query.TrimStart('?').Split('&').Select(part => part.Split('=', 2)).ToDictionary(part => Uri.UnescapeDataString(part[0]), part => Uri.UnescapeDataString(part[1]));

    private readonly Discord discord = new();
    private readonly List<string> log = [];

    // browser: what it asks our port for, given its address and the state.
    private DiscordSignIn SignIn(Func<string, string, Task> browser, params int[] ports) => new(() => discord, address =>
    {
        discord.Asked = Fields(new Uri(address).Query);
        Assert.StartsWith("https://discord.com/oauth2/authorize?", address);
        Assert.Equal(("code", "identify", "S256"), (discord.Asked["response_type"], discord.Asked["scope"], discord.Asked["code_challenge_method"]));
        _ = browser(discord.Asked["redirect_uri"], discord.Asked["state"]);
    }, log.Add) { Ports = ports is [] ? [0] : ports, Patience = TimeSpan.FromSeconds(30) };

    private static async Task<string> Get(string address)
    {
        using var http = new HttpClient(new SocketsHttpHandler { UseProxy = false });
        using var response = await http.GetAsync(address);
        return $"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}";
    }

    private readonly string folder = Directory.CreateTempSubdirectory().FullName;
    // The lock says nothing and stays.
    private string[] Left() => [.. Directory.GetFiles(folder).Where(path => !path.EndsWith(".lock"))];
    private string KeptFile => Path.Combine(folder, "discord.bin");
    public void Dispose() => Directory.Delete(folder, true);

    // Stands in for Windows: not readable as it is, and refuses what it didn't make.
    private static byte[] Encrypt(byte[] data) => [7, .. data.Select(b => (byte)(b ^ 0x5A))];
    private static byte[] Decrypt(byte[] data) => data is [7, .. var rest] ? [.. rest.Select(b => (byte)(b ^ 0x5A))] : throw new CryptographicException();
    private DiscordConnection Connection(Func<string, string, Task>? browser = null) => new(SignIn(browser ?? Approve), KeptFile, Encrypt, Decrypt, log.Add);

    private static Task Approve(string back, string state) => Get($"{back}?code=the-code&state={state}");

    private static async Task<string> Problem(Task<DiscordAccount?> run) => (await Assert.ThrowsAsync<DiscordException>(() => run)).Message;

    [Fact]
    public async Task ReadsTheAccount()
    {
        var waits = true;
        var (account, refresh) = (await SignIn(Approve).SignInAsync(() => waits = false, default))!.Value;
        Assert.Equal((Refresh, false), (refresh, waits));
        Assert.Equal(new DiscordAccount(".luna", $"https://cdn.discordapp.com/avatars/{Id}/a_{Hash}.png", $"https://cdn.discordapp.com/banners/{Id}/{Hash}.png"), account);
        Assert.Equal(["/api/v10/oauth2/token", "/api/v10/users/@me"], discord.Calls);
        Assert.Empty(log);
        // Only for as long as it takes.
        await Assert.ThrowsAsync<HttpRequestException>(() => Get(discord.Asked["redirect_uri"]));
    }

    [Theory]
    [InlineData("""{"id":"123456789012345678","username":"luna","avatar":null}""", "luna")]
    [InlineData("""{"id":"123456789012345678/../x","username":"not a name","avatar":"0123456789abcdef0123456789abcdef","banner":"../../evil"}""", null)]
    [InlineData("""{}""", null)]
    public async Task LeavesOutWhatIsMissingOrStrange(string user, string? name)
    {
        discord.User = user;
        Assert.Equal(new DiscordAccount(name, null, null), await SignIn(Approve).RunAsync());
    }

    [Fact]
    public async Task WaitsForTheRightAnswer()
    {
        var answers = new List<string>();
        var account = await SignIn(async (back, state) =>
        {
            // A connection a browser opens ahead and doesn't use.
            using var idle = new TcpClient();
            await idle.ConnectAsync(IPAddress.Loopback, new Uri(back).Port);
            answers.Add(await Get(back.Replace("callback", "favicon.ico")));
            answers.Add(await Get($"{back}?code=of-someone-else&state=guessed"));
            answers.Add(await Get($"{back}?code=of-someone-else"));
            // Too long to be read to the end, so the connection may break.
            await Record.ExceptionAsync(() => Get($"{back}?{new string('x', 9000)}"));
            await Approve(back, state);
        }).RunAsync();
        Assert.NotNull(account);
        Assert.Equal(3, answers.Count);
        Assert.All(answers, answer => Assert.StartsWith("404", answer));
    }

    [Fact]
    public async Task SilentConnectionsDoNotHoldItUp()
    {
        var idle = new List<TcpClient>();
        var signIn = new DiscordSignIn(() => discord, address =>
        {
            discord.Asked = Fields(new Uri(address).Query);
            var back = discord.Asked["redirect_uri"];
            for (var i = 0; i < 40; i++)
            {
                idle.Add(new TcpClient());
                idle[^1].Connect(IPAddress.Loopback, new Uri(back).Port);
            }
            _ = Approve(back, discord.Asked["state"]);
        }, log.Add) { Ports = [0], Patience = TimeSpan.FromSeconds(20) };
        // One after the other they would take 40 seconds.
        Assert.NotNull(await signIn.RunAsync());
        idle.ForEach(client => client.Dispose());
    }

    [Fact]
    public async Task SignsOutWhenThePlayerLeavesWhileItLetsUsIn()
    {
        using var stop = new CancellationTokenSource();
        discord.LettingIn = stop.Cancel;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SignIn(Approve).RunAsync(stop.Token));
        Assert.Equal(["/api/v10/oauth2/token", "/api/v10/oauth2/token/revoke"], discord.Calls);
    }

    [Fact]
    public async Task NoIsNoProblem()
    {
        Assert.Null(await SignIn((back, state) => Get($"{back}?error=access_denied&state={state}")).RunAsync());
        Assert.Empty(discord.Calls);
    }

    [Fact]
    public async Task SaysWhatWentWrong()
    {
        Assert.Contains("turned that down", await Problem(SignIn((back, state) => Get($"{back}?error=invalid_scope&state={state}")).RunAsync()));
        discord.Access = HttpStatusCode.Unauthorized;
        Assert.Contains("turned that down", await Problem(SignIn(Approve).RunAsync()));
        discord.Access = HttpStatusCode.BadGateway;
        Assert.Contains("can't reach Discord", await Problem(SignIn(Approve).RunAsync()));
        Assert.DoesNotContain("/api/v10/oauth2/token/revoke", discord.Calls);
        // From here on there is an access to give up.
        (discord.Access, discord.Me) = (HttpStatusCode.OK, HttpStatusCode.TooManyRequests);
        Assert.Contains("can't reach Discord", await Problem(SignIn(Approve).RunAsync()));
        (discord.Me, discord.User) = (HttpStatusCode.OK, "<html>");
        Assert.Contains("can't reach Discord", await Problem(SignIn(Approve).RunAsync()));
        Assert.Equal(2, discord.Calls.Count(call => call.EndsWith("/revoke")));
        // Each of them can be found in the log.
        Assert.Equal(4, log.Count);
        Assert.DoesNotContain(log, line => line.Contains(Token) || line.Contains("the-code"));
    }

    [Fact]
    public async Task StaysConnectedAndReadsAgain()
    {
        var connection = Connection();
        await connection.LoadAsync();
        Assert.Null(connection.Name);
        Assert.NotNull(await connection.ConnectAsync());
        Assert.Equal((".luna", false), (connection.Name, connection.IsWaiting));
        Assert.DoesNotContain(Refresh, Encoding.Latin1.GetString(File.ReadAllBytes(KeptFile)));

        // After a restart, without the browser. Each time with the newest way back in.
        connection = Connection((_, _) => throw new InvalidOperationException("no browser"));
        await connection.LoadAsync();
        Assert.Equal(".luna", connection.Name);
        discord.User = $$"""{"id":"{{Id}}","username":"nova","banner":"{{Hash}}"}""";
        for (var i = 0; i < 3; i++) Assert.Equal(new DiscordAccount("nova", null, $"https://cdn.discordapp.com/banners/{Id}/{Hash}.png"), await connection.ReadAgainAsync());
        Assert.Equal("nova", connection.Name);
        // Another game on the same PC.
        Assert.NotNull(await Connection().ReadAgainAsync());
        await Task.WhenAll(connection.ReadAgainAsync(), connection.ReadAgainAsync());
        Assert.Empty(log);
        Assert.Equal([KeptFile], Left());
    }

    [Fact]
    public async Task GivesOutTheAccessToRegisterWith()
    {
        var connection = Connection();
        var told = 0;
        connection.Changed += () => told++;
        Assert.Null(await connection.AccessAsync());
        await connection.ConnectAsync();
        Assert.Equal(1, told);
        discord.Calls.Clear();
        Assert.Equal(Token, await connection.AccessAsync());
        Assert.Equal((".luna", 1), (connection.Name, told));
        Assert.Equal(["/api/v10/oauth2/token"], discord.Calls);
        // In another game on the same PC it is connected without the browser.
        var other = Connection((_, _) => throw new InvalidOperationException("no browser"));
        other.Changed += () => told++;
        Assert.NotNull(await other.ConnectAsync());
        Assert.Equal(2, told);

        discord.Access = HttpStatusCode.BadGateway;
        await Assert.ThrowsAsync<DiscordException>(connection.AccessAsync);
        (discord.Access, discord.Valid) = (HttpStatusCode.OK, "removed by the player");
        Assert.Null(await connection.AccessAsync());
        Assert.Null(connection.Name);
        Assert.DoesNotContain(log, line => line.Contains(Refresh) || line.Contains(Token));
    }

    [Fact]
    public async Task TwoButtonsAreOneSignIn()
    {
        var pages = 0;
        var approves = false;
        var connection = Connection((back, state) =>
        {
            pages++;
            return approves ? Approve(back, state) : Task.CompletedTask;
        });
        var first = connection.ConnectAsync();
        Assert.Same(first, connection.ConnectAsync());
        while (!connection.IsWaiting || pages == 0) await Task.Delay(10);
        connection.Cancel();
        approves = true;
        Assert.NotNull(await connection.ConnectAsync());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        Assert.Equal((2, false), (pages, connection.IsWaiting));
    }

    [Fact]
    public async Task DisconnectingLeavesNothingBehind()
    {
        var connection = Connection();
        await connection.ConnectAsync();
        Assert.True(await connection.DisconnectAsync());
        Assert.Equal((null, null), (connection.Name, discord.Valid));
        Assert.Empty(Left());
        Assert.Contains("Connect it again", (await Assert.ThrowsAsync<DiscordException>(connection.ReadAgainAsync)).Message);

        // Without Discord it is gone here all the same, and the player gets to know.
        await connection.ConnectAsync();
        discord.Revoke = HttpStatusCode.BadGateway;
        Assert.False(await connection.DisconnectAsync());
        Assert.Null(connection.Name);
        Assert.Empty(Left());

        // Nobody is there any more to be told: it still shows after the next start.
        await connection.ConnectAsync();
        connection.Unload();
        Assert.False(await connection.DisconnectAsync());
        connection = Connection();
        await connection.LoadAsync();
        Assert.Equal(".luna", connection.Name);
    }

    [Fact]
    public async Task KeepsTheConnectionUnlessDiscordEndedIt()
    {
        var connection = Connection();
        await connection.ConnectAsync();
        foreach (var bad in new[] { HttpStatusCode.BadGateway, HttpStatusCode.TooManyRequests, HttpStatusCode.Unauthorized })
        {
            discord.Access = bad;
            await Assert.ThrowsAsync<DiscordException>(connection.ReadAgainAsync);
            Assert.Equal(".luna", connection.Name);
        }
        discord.Access = HttpStatusCode.OK;
        // The new way back in is kept, although nothing could be read with it.
        discord.Me = HttpStatusCode.BadGateway;
        await Assert.ThrowsAsync<DiscordException>(connection.ReadAgainAsync);
        discord.Me = HttpStatusCode.OK;
        Assert.NotNull(await connection.ReadAgainAsync());

        discord.Valid = "removed by the player";
        Assert.Contains("Connect it again", (await Assert.ThrowsAsync<DiscordException>(connection.ReadAgainAsync)).Message);
        Assert.Null(connection.Name);
        Assert.Empty(Left());
        Assert.DoesNotContain(log, line => line.Contains(Refresh) || line.Contains(Token) || line.Contains("luna"));
    }

    [Fact]
    public async Task TwoGamesOnOnePcShareTheConnection()
    {
        var (one, two) = (Connection(), Connection((_, _) => throw new InvalidOperationException("no browser")));
        await two.LoadAsync();
        await one.ConnectAsync();
        // It doesn't know yet, and the player clicks "Connect Discord" there.
        Assert.Null(two.Name);
        Assert.NotNull(await two.ConnectAsync());
        Assert.Equal((".luna", false), (two.Name, two.IsWaiting));
        for (var i = 0; i < 5; i++) await Task.WhenAll(one.ReadAgainAsync(), two.ReadAgainAsync());

        // Something else has the file open for a moment. On Linux only the lock file stands for that.
        using (var busy = new FileStream(KeptFile + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var reads = one.ReadAgainAsync();
            await Task.Delay(300);
            Assert.False(reads.IsCompleted);
            // Cancelled before it is its turn: the browser stays closed.
            var connects = two.ConnectAsync();
            Assert.False(two.IsWaiting);
            two.Cancel();
            busy.Close();
            Assert.NotNull(await reads);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connects);
        }

        Assert.True(await two.DisconnectAsync());
        Assert.Contains("Connect it again", (await Assert.ThrowsAsync<DiscordException>(one.ReadAgainAsync)).Message);
        Assert.Null(one.Name);
        // Nothing to end any more.
        Assert.True(await one.DisconnectAsync());
        Assert.Empty(log);
    }

    [Fact]
    public async Task SignsOutWhenItCannotBeKept()
    {
        var connection = new DiscordConnection(SignIn(Approve), KeptFile, _ => throw new CryptographicException(), Decrypt, log.Add);
        Assert.Contains("can't save", (await Assert.ThrowsAsync<DiscordException>(() => connection.ConnectAsync())).Message);
        Assert.Equal((null, null), (connection.Name, discord.Valid));

        // From another PC, or damaged.
        File.WriteAllBytes(KeptFile, [1, 2, 3]);
        connection = Connection();
        await connection.LoadAsync();
        Assert.Null(connection.Name);
        Assert.NotNull(await connection.ConnectAsync());
        Assert.Equal(".luna", connection.Name);

        // Discord can't be told then, and the player has to know.
        File.WriteAllBytes(KeptFile, [1, 2, 3]);
        Assert.False(await connection.DisconnectAsync());
        Assert.Empty(Left());
    }

    [Fact]
    public async Task SayingNoLeavesItDisconnected()
    {
        var connection = Connection((back, state) => Get($"{back}?error=access_denied&state={state}"));
        Assert.Null(await connection.ConnectAsync());
        Assert.Equal((null, false), (connection.Name, connection.IsWaiting));
        Assert.Empty(Left());
    }

    [Fact]
    public async Task TakesTheSecondPortWhenTheFirstIsTaken()
    {
        using var other = new TcpListener(IPAddress.Loopback, 0);
        other.Start();
        var taken = ((IPEndPoint)other.LocalEndpoint).Port;
        Assert.NotNull(await SignIn(Approve, taken, 0).RunAsync());
        Assert.DoesNotContain($":{taken}/", discord.Asked["redirect_uri"]);
        Assert.Contains("Another program", await Problem(SignIn(Approve, taken, taken).RunAsync()));
    }

    [Fact]
    public async Task StopsWaiting()
    {
        var signIn = new DiscordSignIn(() => discord, _ => { }, log.Add) { Ports = [0], Patience = TimeSpan.FromMilliseconds(50) };
        Assert.Contains("send anything back", await Problem(signIn.RunAsync()));
        using var stop = new CancellationTokenSource();
        var run = SignIn((_, _) => stop.CancelAsync()).RunAsync(stop.Token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        Assert.Empty(discord.Calls);
    }
}

file static class Without
{
    // The account alone.
    public static async Task<DiscordAccount?> RunAsync(this DiscordSignIn signIn, CancellationToken ct = default) => (await signIn.SignInAsync(() => { }, ct))?.Account;
}
