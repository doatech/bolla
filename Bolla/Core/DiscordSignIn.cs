using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Bolla.Core;

// Name as a Discord connection takes it, Avatar and Banner as links that PictureLink takes. Each is null when the account has none.
public sealed record DiscordAccount(string? Name, string? Avatar, string? Banner);

// Its Message can be shown.
public sealed class DiscordException(string message, Exception? inner = null) : Exception(message, inner)
{
    // Discord doesn't know the connection any more: the player removed it there, or it was used up.
    public bool IsOver { get; init; }
}

// Talks to Discord for the player: signs in through their browser, reads name, picture and banner, and signs out. The way back in
// ("refresh token") is for DiscordConnection to keep, and never leaves this PC but to Discord. The access is forgotten right after it was used, and nothing of either is logged.
public sealed partial class DiscordSignIn(Func<HttpMessageHandler> newHandler, Action<string> openBrowser, Action<string> log)
{
    // Of the Discord application "Bolla". No secret: every player sees it in the address of the page they approve on.
    private const string ClientId = "1586015724369871130";
    private const int MaxRequestLine = 4096, MaxConnections = 16, MaxReplyBytes = 64 * 1024;
    private const string Unreachable = "Bolla can't reach Discord right now, so try again later.", Refused = "Discord turned that down, so try again.";

    [GeneratedRegex(@"\A[0-9]{15,20}\z")] private static partial Regex Id();

    internal string Site { get; init; } = "https://discord.com";
    // The application's settings on Discord list these addresses, port included. The second is for when another program has the first.
    internal IReadOnlyList<int> Ports { get; init; } = [38387, 38388];
    internal TimeSpan Patience { get; init; } = TimeSpan.FromMinutes(5);
    internal TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(15);

    // Null when the player said no on Discord. arrived: called once the browser is done.
    public async Task<(DiscordAccount Account, string Refresh)?> SignInAsync(Action arrived, CancellationToken ct)
    {
        using var listener = Listen();
        var back = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/callback";
        // The code that comes back is of no use to anyone without the verifier, and state tells that it is the answer to this question.
        var (verifier, state) = (Random(), Random());
        var challenge = Base64Url.EncodeToString(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        openBrowser($"{Site}/oauth2/authorize?response_type=code&client_id={ClientId}&scope=identify&state={state}"
            + $"&code_challenge={challenge}&code_challenge_method=S256&redirect_uri={Uri.EscapeDataString(back)}");
        if (await WaitForCodeAsync(listener, state, ct) is not { } code) return null;
        listener.Stop();
        arrived();

        using var http = NewClient();
        string? token = null;
        var stays = false;
        try
        {
            // Not given up halfway: Discord may have let us in already, and without the token we couldn't sign out.
            var access = await AccessAsync(http, CancellationToken.None, ("grant_type", "authorization_code"), ("code", code), ("redirect_uri", back), ("code_verifier", verifier));
            token = access.Token;
            ct.ThrowIfCancellationRequested();
            var account = await ReadAsync(http, access, ct);
            var refresh = access.Refresh ?? throw new DiscordException(Refused);
            stays = true;
            return (account, refresh);
        }
        finally
        {
            if (token is not null && !stays) await SignOutAsync(http, token);
        }
    }

    // Discord gives out a new way back in each time, and the old one may be of no use from then on: renewed gets it before anything else can go wrong.
    public async Task<DiscordAccount> ReadAgainAsync(string refresh, Action<string> renewed)
    {
        using var http = NewClient();
        return await ReadAsync(http, await RenewAsync(http, refresh, renewed), CancellationToken.None);
    }

    // The access alone, for Bolla's server to ask Discord whose it is.
    public async Task<string> AccessAsync(string refresh, Action<string> renewed)
    {
        using var http = NewClient();
        return (await RenewAsync(http, refresh, renewed)).Token!;
    }

    private async Task<Access> RenewAsync(HttpClient http, string refresh, Action<string> renewed)
    {
        var access = await AccessAsync(http, CancellationToken.None, ("grant_type", "refresh_token"), ("refresh_token", refresh));
        renewed(access.Refresh ?? refresh);
        return access;
    }

    // Whether Discord confirmed it. Ends everything that came from the same sign-in.
    public async Task<bool> SignOutAsync(string refresh)
    {
        using var http = NewClient();
        return await SignOutAsync(http, refresh);
    }

    private async Task<Access> AccessAsync(HttpClient http, CancellationToken ct, params (string Name, string Value)[] fields)
    {
        var access = await AskAsync<Access>(http, new(HttpMethod.Post, $"{Site}/api/v10/oauth2/token") { Content = Form([("client_id", ClientId), .. fields]) }, ct);
        return access.Token is null ? throw new DiscordException(Refused) : access;
    }

    private async Task<DiscordAccount> ReadAsync(HttpClient http, Access access, CancellationToken ct)
    {
        var me = await AskAsync<User>(http, new(HttpMethod.Get, $"{Site}/api/v10/users/@me") { Headers = { Authorization = new("Bearer", access.Token) } }, ct);
        return new(LinkSite.All[0].Parse(me.Username ?? "")?.Handle, Picture("avatars", me.Id, me.Avatar), Picture("banners", me.Id, me.Banner));
    }

    private static string Random() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    private static string? Picture(string kind, string? id, string? hash) =>
        id is not null && Id().IsMatch(id) && $"https://cdn.discordapp.com/{kind}/{id}/{hash}.png" is var link && PictureLink.IsCanonical(link) ? link : null;

    private TcpListener Listen()
    {
        foreach (var port in Ports)
        {
            // Only for this PC. Exclusive, or on Windows another program could listen at the same port and get the answer.
            var listener = new TcpListener(IPAddress.Loopback, port) { ExclusiveAddressUse = true };
            try
            {
                listener.Start();
                return listener;
            }
            catch (SocketException)
            {
                listener.Dispose();
            }
        }
        throw new DiscordException("Another program is getting in the way of connecting to Discord, so restart your PC and try again.");
    }

    // Null when Discord sent the player back without one, because they said no.
    private async Task<string?> WaitForCodeAsync(TcpListener listener, string state, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Patience);
        Task<TcpClient>? next = null;
        try
        {
            // Side by side: browsers also open connections that they don't use, and one that stays silent must not hold up the answer.
            var open = new List<Task<Dictionary<string, string>?>>();
            while (true)
            {
                if (open.Count < MaxConnections) next ??= listener.AcceptTcpClientAsync(limit.Token).AsTask();
                var done = await Task.WhenAny(next is null ? open : [.. open, next]);
                if (done == next)
                {
                    next = null;
                    if (await AcceptedAsync((Task<TcpClient>)done, limit.Token) is { } client) open.Add(AnswerAsync(client, state, limit.Token));
                    continue;
                }
                var answer = (Task<Dictionary<string, string>?>)done;
                open.Remove(answer);
                if (await answer is not { } query) continue;
                if (query.GetValueOrDefault("code") is { Length: > 0 } code) return code;
                if (query.GetValueOrDefault("error") is null or "access_denied") return null;
                throw new DiscordException(Refused);
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new DiscordException("Discord didn't send anything back, so it isn't connected. Try again.");
        }
        finally
        {
            await limit.CancelAsync();
            // One may have come in just now.
            if (next is not null)
            {
                try
                {
                    (await next).Dispose();
                }
                catch (Exception e) when (e is OperationCanceledException or SocketException)
                {
                }
            }
        }
    }

    // Null when it was gone again before we took it.
    private static async Task<TcpClient?> AcceptedAsync(Task<TcpClient> accept, CancellationToken ct)
    {
        try
        {
            return await accept;
        }
        catch (SocketException)
        {
            await Task.Delay(100, ct);
            return null;
        }
    }

    // What came with the address when this is Discord's answer to us, else null.
    private static async Task<Dictionary<string, string>?> AnswerAsync(TcpClient client, string state, CancellationToken ct)
    {
        using var _ = client;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(1));
        try
        {
            await using var stream = client.GetStream();
            var query = await ReadLineAsync(stream, limit.Token) is { } line ? Query(line) : null;
            var isOurs = query?.GetValueOrDefault("state") == state;
            var body = Encoding.UTF8.GetBytes($"<!doctype html><meta charset=utf-8><title>Bolla</title><body style=\"font:18px sans-serif;margin:4em;text-align:center\">{(isOurs
                ? "Go back to the game to see if it worked. You can close this tab now." : "Nothing to see here.")}");
            var head = $"HTTP/1.1 {(isOurs ? "200 OK" : "404 Not Found")}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n";
            try
            {
                await stream.WriteAsync((byte[])[.. Encoding.ASCII.GetBytes(head), .. body], limit.Token);
            }
            catch (Exception e) when (isOurs && e is IOException or OperationCanceledException && !ct.IsCancellationRequested)
            {
                // The browser is gone, but we have what we need.
            }
            return isOurs ? query : null;
        }
        catch (Exception e) when (e is IOException or InvalidOperationException || e is OperationCanceledException && !ct.IsCancellationRequested)
        {
            return null;
        }
    }

    private static async Task<string?> ReadLineAsync(NetworkStream stream, CancellationToken ct)
    {
        var buffer = new byte[MaxRequestLine];
        for (var count = 0; count < buffer.Length;)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(count), ct);
            if (read == 0) return null;
            count += read;
            if (buffer.AsSpan(0, count).IndexOf("\r\n"u8) is >= 0 and var end) return Encoding.ASCII.GetString(buffer, 0, end);
        }
        return null;
    }

    // Null for anything but "GET /callback?…".
    private static Dictionary<string, string>? Query(string line)
    {
        const string start = "GET /callback?";
        if (!line.StartsWith(start, StringComparison.Ordinal)) return null;
        var query = new Dictionary<string, string>();
        foreach (var part in line[start.Length..].Split(' ')[0].Split('&'))
        {
            if (part.Split('=', 2) is [var name, var value]) query[name] = Uri.UnescapeDataString(value);
        }
        return query;
    }

    private HttpClient NewClient()
    {
        var handler = newHandler();
        if (handler is SocketsHttpHandler sockets) (sockets.AllowAutoRedirect, sockets.UseCookies) = (false, false);
        // Discord turns away programs that don't say what they are.
        return new(handler) { Timeout = Timeout, MaxResponseContentBufferSize = MaxReplyBytes, DefaultRequestHeaders = { { "User-Agent", "Bolla (https://bolla.dev)" } } };
    }

    private static FormUrlEncodedContent Form(params (string Name, string Value)[] fields) => new(Array.ConvertAll(fields, field => KeyValuePair.Create(field.Name, field.Value)));

    private async Task<T> AskAsync<T>(HttpClient http, HttpRequestMessage request, CancellationToken ct) where T : class
    {
        using (request)
        {
            try
            {
                using var response = await http.SendAsync(request, ct);
                if (response.IsSuccessStatusCode) return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new DiscordException(Refused);
                log($"Discord answered {(int)response.StatusCode} to {request.RequestUri!.AbsolutePath}");
                var isOver = response.StatusCode == HttpStatusCode.BadRequest && (await response.Content.ReadFromJsonAsync<Refusal>(ct))?.Error == "invalid_grant";
                throw new DiscordException((int)response.StatusCode is >= 500 or 429 ? Unreachable : Refused) { IsOver = isOver };
            }
            catch (Exception e) when (e is HttpRequestException or IOException or System.Text.Json.JsonException or OperationCanceledException && !ct.IsCancellationRequested)
            {
                log($"No usable answer from Discord to {request.RequestUri!.AbsolutePath}: {e.GetType().Name}");
                throw new DiscordException(Unreachable, e);
            }
        }
    }

    // Never throws.
    private async Task<bool> SignOutAsync(HttpClient http, string token)
    {
        try
        {
            using var response = await http.PostAsync($"{Site}/api/v10/oauth2/token/revoke", Form(("client_id", ClientId), ("token", token)));
            if (response.IsSuccessStatusCode) return true;
            log($"Could not sign out of Discord: {(int)response.StatusCode}");
        }
        catch (Exception e)
        {
            log($"Could not sign out of Discord: {e.GetType().Name}");
        }
        return false;
    }

    private sealed record Access([property: JsonPropertyName("access_token")] string? Token, [property: JsonPropertyName("refresh_token")] string? Refresh);
    private sealed record Refusal(string? Error);
    private sealed record User(string? Id, string? Username, string? Avatar, string? Banner);
}
