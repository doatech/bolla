using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace Bolla.Core;

// The connection a sharing player keeps open, so that news need not wait for the next poll. The server only ever says "look again" over it,
// and a normal poll follows. Without it, or while it is down, everything works as before, only later.
public sealed partial class RelayClient
{
    // The server says something every 20 seconds.
    private static readonly TimeSpan SilentFor = TimeSpan.FromSeconds(50);
    // The server is not trusted: it leaves 3 seconds between two, and more often than this it is not listened to.
    private static readonly TimeSpan NudgeGap = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaxLiveBackoff = TimeSpan.FromMinutes(10);
    // Far more than the server ever says in a minute. A flood is not even read.
    private const int MaxLiveBytes = 1 << 16;
    // A connection that lasted this long was a good one.
    private static readonly TimeSpan LiveSettled = TimeSpan.FromMinutes(1);

    private sealed record LiveTarget(Uri Server, string Ident, string Bearer);

    // All under gate.
    private LiveTarget? liveTarget;
    private CancellationTokenSource liveChanged = new(); // cancelled when liveTarget is replaced
    private bool nudged;
    private DateTime lastNudged = DateTime.MinValue; // the last poll done because of one

    private volatile bool liveOpen;

    // For tests.
    internal bool LiveOpen => liveOpen;
    internal Func<double> Jitter { get; set; } = Random.Shared.NextDouble;

    // Null: none, and one that is open is closed.
    private void SetLive(LiveTarget? target)
    {
        CancellationTokenSource old;
        lock (gate)
        {
            if (target == liveTarget) return;
            liveTarget = target;
            old = liveChanged;
            liveChanged = new CancellationTokenSource();
        }
        _ = old.CancelAsync(); // this can be the game thread, which must not close connections
    }

    private bool IsWanted(LiveTarget target) => session()?.Ident == target.Ident
        && settings(target.Ident) is { Online: true, Share: true } s && ServerUri(s.ServerUrl, out _) == target.Server;

    // At once, because the poll that would notice may still be waiting for the server.
    private void CloseUnwantedLive()
    {
        LiveTarget? target;
        lock (gate) target = liveTarget;
        if (target is not null && !IsWanted(target)) SetLive(null);
    }

    private void Nudge()
    {
        lock (gate)
        {
            if (nudged) return; // one wake-up is enough, however many come
            nudged = true;
            wake.TrySetResult();
        }
    }

    private async Task KeepLiveAsync(CancellationToken ct)
    {
        var failures = 0;
        while (!ct.IsCancellationRequested)
        {
            LiveTarget? target;
            CancellationToken replaced;
            lock (gate) (target, replaced) = (liveTarget, liveChanged.Token);
            using var either = CancellationTokenSource.CreateLinkedTokenSource(ct, replaced);

            var wait = Timeout.InfiniteTimeSpan;
            if (target is not null)
            {
                var opened = Clock();
                var unsupported = false;
                try
                {
                    await ListenAsync(target, either.Token);
                }
                catch (RelayException e)
                {
                    unsupported = e.StatusCode == HttpStatusCode.NotFound; // a server from before there was this
                }
                catch (Exception)
                {
                    // Whether the server can be reached is for the polls to say.
                }
                finally
                {
                    liveOpen = false;
                }
                failures = Clock() - opened >= LiveSettled ? 1 : Math.Min(failures + 1, 10);
                // A restart of the server cuts everyone off at the same moment, and they must not all come back at the same one.
                wait = unsupported ? MaxLiveBackoff : TimeSpan.FromSeconds(Math.Min(MaxLiveBackoff.TotalSeconds, (1 << failures) * (0.5 + 2 * Jitter())));
            }
            await Delay(wait, either.Token);
            if (replaced.IsCancellationRequested) failures = 0;
        }
    }

    // Until the connection ends, one way or another.
    private async Task ListenAsync(LiveTarget target, CancellationToken ct)
    {
        if (!IsWanted(target)) return;

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(target.Server, "v7/live"));
        request.Content = Body(JustIdent(target.Ident));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", target.Bearer);
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode != HttpStatusCode.OK) throw new RelayException(response.StatusCode, null, "no live connection");

        using var silence = CancellationTokenSource.CreateLinkedTokenSource(ct);
        silence.CancelAfter(SilentFor);
        await using var stream = await response.Content.ReadAsStreamAsync(silence.Token);
        liveOpen = true;
        // For what happened since the last poll, and after a restart of the server to be online there again.
        Nudge();
        var buffer = new byte[256];
        var lineStart = true;
        var (minute, heard) = (Clock(), 0);
        while (await stream.ReadAsync(buffer, silence.Token) is > 0 and var read)
        {
            silence.CancelAfter(SilentFor);
            if (Clock() - minute >= TimeSpan.FromMinutes(1)) (minute, heard) = (Clock(), 0);
            if ((heard += read) > MaxLiveBytes) return;
            // Lines of server-sent events: "data:" is a nudge, one that starts with ":" is only there to be heard. Nothing is kept, however much comes.
            foreach (var b in buffer.AsSpan(0, read))
            {
                if (lineStart && b == 'd') Nudge();
                lineStart = b == '\n';
            }
        }
    }
}
