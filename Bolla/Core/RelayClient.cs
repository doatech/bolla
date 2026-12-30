using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Bolla.Core;

// Of one of our characters, or of none while nobody is logged in.
// PublishedIdents: persisted idents the server has something of; the relay reports changes via publishedChanged.
// NotShown: those of them whose profile the server has taken down, so that it only has friends, requests and blocks. Reported via NotShownChanged.
// Withdrawn: our characters that do not share. Whichever of them is logged in, the server must not keep their profiles.
// Deleted: those the player wants everything deleted of.
// Blocked: whom this character blocked, as last reported via BlockedChanged. It goes out with the profile, because the server forgets both together.
public sealed record RelaySettings(string ServerUrl, bool Online, bool Share, string Secret, Profile Profile, IReadOnlyCollection<string> PublishedIdents,
    IReadOnlyCollection<string> Withdrawn, bool Invisible = false, bool ShareJob = true, bool ShareFc = true,
    IReadOnlyCollection<string>? Blocked = null, bool ShareBubbleStatus = true, IReadOnlyCollection<string>? NotShown = null, IReadOnlyCollection<string>? Deleted = null,
    Askers Askers = Askers.Everyone);

// Talks to server/server.ts. Everything runs on thread-pool threads; the game thread only calls Poke/SetNearbyPrefixes/Lookup and reads Connection/Social.
public sealed partial class RelayClient : IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    // A newcomer whose prefix was not asked for gets a pill this much later at most, without letting a busy crowd trigger a poll every scan.
    private static readonly TimeSpan EarlyPollGap = TimeSpan.FromSeconds(3);
    // The server shows us someone only once they have reported us as well, which takes them up to EarlyPollGap. So after asking for
    // someone new we ask once more a bit later than that.
    private static readonly TimeSpan SecondLook = TimeSpan.FromSeconds(4);
    // The server is not trusted: its replies and lists are capped here whatever it sends.
    private const int MaxReplyBytes = 1 << 20, MaxMembers = 2000, MaxPrefixes = 256, BatchSize = 100, MaxErrorChars = 200;
    private static readonly TimeSpan MinBackoff = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(60);
    // A full server or a used-up daily creation limit clears up on its own, so a refused profile is tried again after a while.
    private static readonly TimeSpan RefusedFor = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan RetryLeftOut = TimeSpan.FromMinutes(2), RetryDiscord = TimeSpan.FromMinutes(2);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // The default escapes all non-ASCII as \uXXXX (6 bytes per character), which would push a full CJK profile towards the server's body cap.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly HttpClient http;
    private readonly Func<Session?> session;
    // Asked with the ident of the session at hand, so one character's profile can never go out as another's.
    private readonly Func<string?, RelaySettings> settings;
    private readonly ProfileCache cache;
    private readonly Action<string> log;
    private readonly Action<string, bool, bool> publishedChanged; // ident, isPublished, wasDeleted: the server had something of ours and has deleted it
    private readonly CancellationTokenSource stop = new();

    private readonly object gate = new();
    private TaskCompletionSource wake = NewWake();
    private bool poked;
    private IReadOnlySet<ushort> nearby = new HashSet<ushort>();     // latest from the game thread
    private IReadOnlySet<ushort> sentNearby = new HashSet<ushort>(); // nearby as of the last poll
    private bool early;            // nearby has a prefix the last poll did not ask for
    private DateTime lastPoll = DateTime.MinValue, nextPoll = DateTime.MinValue;
    private DateTime secondLook = DateTime.MinValue; // for whoever came last
    private volatile bool listed; // the server holds whom we have around us, and so knows when to nudge us about them

    // Only touched by the sync itself, which never runs concurrently with itself.
    private readonly Dictionary<string, string> published = [];  // ident -> last body the server accepted
    private readonly Dictionary<string, (string Body, Refusal Refusal, DateTime Until)> rejected = []; // ident -> body the server refused, not re-sent for a while
    private volatile bool retryRefused;
    // Our characters the server has no profile of yet, or not the latest: whether it had one from this PC before.
    private readonly Dictionary<string, bool> had = [];
    private readonly Dictionary<string, DateTime> leftOut = []; // ident whose profile the server did not give us -> when to ask again
    private volatile string? cachedFor; // our character the cache was filled for
    private Uri? lastServer;
    private DateTime? failingSince; // the first failure since a whole poll got through
    // Said once in the log, not with every poll.
    private bool friendsFailed;
    // What we last reported via publishedChanged; wins over the settings snapshot, which may lag behind by a poll.
    private readonly Dictionary<string, bool> reported = [];
    private readonly Dictionary<string, bool> reportedNotShown = [];
    private (Uri Server, string Ident)? announced;

    // A restart of the server or one lost request heals within this.
    internal static readonly TimeSpan DownAfter = TimeSpan.FromMinutes(1);

    private volatile Connection connection = Connection.Connecting;

    public RelayClient(HttpMessageHandler handler, Func<Session?> session, Func<string?, RelaySettings> settings, ProfileCache cache, Action<string> log,
        Action<string, bool, bool> publishedChanged)
    {
        if (handler is SocketsHttpHandler sockets)
        {
            // The server must not be able to send our requests elsewhere, or to recognise us by more than the token.
            sockets.AllowAutoRedirect = false;
            sockets.UseCookies = false; // on by default
        }
        // Replies are buffered (SendAsync's default), so this refuses a bigger one instead of reading it.
        http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = MaxReplyBytes };
        this.session = session;
        this.settings = settings;
        this.cache = cache;
        this.log = log;
        this.publishedChanged = publishedChanged;
    }

    // The home worlds the game has, null for any. Read on thread-pool threads.
    public IReadOnlySet<uint>? Worlds { get; init; }

    // The prefixes of the players loaded around us right now, also while nearby is kept empty. Asked on the thread of whoever adds a friend, which is the game's.
    public Func<IReadOnlySet<ushort>>? Around { get; init; }

    // Raised on a thread-pool thread, like publishedChanged.
    public Action<string, bool>? NotShownChanged { get; init; }

    // The access to the player's Discord account that registers a character. Null when there is none, and a DiscordException when Discord can't be asked.
    // Called on thread-pool threads, like the next.
    public Func<Task<string?>> DiscordAccess { get; init; } = () => Task.FromResult<string?>(null);
    // A character came to this PC, with the profile it had on another. Done once the settings have it.
    public Func<string, Profile, Task> Returned { get; init; } = (_, _) => Task.CompletedTask;

    public Connection Connection => connection;

    // As the server last said it, null without one or while not connected.
    public ServerMessage? Message => message;
    private volatile ServerMessage? message;

    // Until the next attempt while failing.
    public int SecondsToRetry => (int)Math.Ceiling(Math.Max(0, (connection.RetryAt - Clock()).TotalSeconds));

    // Monotonic, not DateTime.UtcNow: a wall clock set back (e.g. Windows fixing the time after boot) would stall polling for as long.
    private static readonly DateTime ClockStart = DateTime.UtcNow;
    private static readonly long ClockStartTicks = Stopwatch.GetTimestamp();
    internal Func<DateTime> Clock { get; set; } = () => ClockStart + Stopwatch.GetElapsedTime(ClockStartTicks);

    public void Start()
    {
        _ = Task.Run(() => RunAsync(stop.Token));
        _ = Task.Run(() => KeepLiveAsync(stop.Token));
    }

    public void Poke()
    {
        CloseUnwantedLive();
        lock (gate)
        {
            poked = true;
            wake.TrySetResult();
        }
    }

    // Something is different now that a profile may have been refused for.
    public void RetryRefused()
    {
        retryRefused = true;
        Poke();
    }

    // The prefixes of the players loaded around us, empty while no pills can be shown, neither here nor ours elsewhere. Call it only when the set changes, with one that
    // is not modified afterwards.
    public void SetNearbyPrefixes(IReadOnlySet<ushort> prefixes)
    {
        lock (gate)
        {
            nearby = prefixes;
            early = !prefixes.IsSubsetOf(sentNearby);
            if (early) wake.TrySetResult();
        }
    }

    // What friends showed the last character is not for this one, and the next poll may be a while off.
    public Profile? Lookup(string ident) => cachedFor == session()?.Ident ? cache.Get(ident) : null;

    // As Lookup, but only for someone the server says is online near us.
    public Profile? LookupNearby(string ident) => cachedFor == session()?.Ident ? cache.GetMember(ident) : null;

    // A friend who has turned sharing off.
    public bool IsNotSharing(string ident) => cachedFor == session()?.Ident && cache.IsNotShared(ident);

    internal DateTime NextPollDue
    {
        get { lock (gate) return Due(); }
    }

    private DateTime Due()
    {
        var due = early && lastPoll + EarlyPollGap < nextPoll ? lastPoll + EarlyPollGap : nextPoll;
        return nudged && lastNudged + NudgeGap < due ? lastNudged + NudgeGap : due;
    }

    public void Dispose()
    {
        stop.Cancel();
        http.Dispose();
    }

    private async Task RunAsync(CancellationToken ct)
    {
        var failures = 0;
        while (!ct.IsCancellationRequested)
        {
            Task woken;
            bool poll;
            lock (gate)
            {
                poll = poked || Clock() >= Due();
                poked = false;
                if (wake.Task.IsCompleted) wake = NewWake();
                woken = wake.Task;
            }

            if (poll)
            {
                try
                {
                    await SyncOnceAsync(ct);
                    if (failures > 0) log($"Relay reachable again after {failures} failed attempt(s).");
                    failures = 0;
                    failingSince = null;
                }
                catch (Exception) when (ct.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception e)
                {
                    failures++;
                    var backoff = TimeSpan.FromTicks(Math.Min(MaxBackoff.Ticks, MinBackoff.Ticks << Math.Min(failures - 1, 4)));
                    var now = Clock();
                    failingSince ??= now;
                    connection = Failing(e) with { Down = now - failingSince >= DownAfter, RetryAt = now + backoff };
                    if (failures == 1) log($"Relay request failed: {connection.Title}: {ForLog(e)}");
                    SetLive(null); // the next poll that gets through opens it again
                    // Not cancelled by Poke or new prefixes on purpose: a struggling server should not get hammered.
                    if (!await Delay(backoff, ct)) return;
                    lock (gate) nextPoll = Clock();
                    continue;
                }
            }

            TimeSpan wait;
            lock (gate) wait = Due() - Clock();
            if (wait > TimeSpan.Zero && !await Delay(Task.WhenAny(woken, Task.Delay(wait, ct)), ct)) return;
        }
    }

    // One poll: presence, friends if they changed, then downloads. The loop runs it, and tests call it directly.
    internal Task SyncOnceAsync(CancellationToken ct)
    {
        IReadOnlySet<ushort> near;
        lock (gate)
        {
            lastPoll = Clock();
            // With a live connection the server tells us when they have.
            if (!nearby.IsSubsetOf(sentNearby) && !(liveOpen && listed)) secondLook = lastPoll + SecondLook;
            if (nudged) lastNudged = lastPoll;
            nudged = false;
            // Still due when something else asked for a poll in between.
            nextPoll = secondLook > lastPoll ? secondLook : lastPoll + PollInterval;
            near = sentNearby = nearby;
            early = false;
        }
        return SyncAsync(near, ct);
    }

    private async Task SyncAsync(IReadOnlySet<ushort> near, CancellationToken ct)
    {
        var me = session();
        if (me?.Ident != cachedFor)
        {
            SetLive(null);
            cache.Clear();
            leftOut.Clear();
            cachedFor = me?.Ident;
        }
        try
        {
            await SyncAsync(me, near, ct);
        }
        catch (OutdatedException)
        {
            // Someone else logged in, or the settings changed. Either asked for another poll, which is already due.
        }
    }

    // Before each request: whoever logged in meanwhile may not even have agreed to connect.
    private void EnsureStill(Session me)
    {
        if (session()?.Ident != me.Ident) throw new OutdatedException();
    }

    private async Task SyncAsync(Session? me, IReadOnlySet<ushort> near, CancellationToken ct)
    {
        var s = settings(me?.Ident);
        var server = ServerUri(s.ServerUrl, out var problem);

        if (!s.Online || me is null || server is null)
        {
            SetLive(null);
            if (announced is { } gone)
            {
                announced = null;
                // With another character logged in it is too late to say so; the server drops presence after 30 s anyway.
                if (me is null || me.Ident == gone.Ident) try
                {
                    using var _ = await SendAsync(HttpMethod.Delete, gone.Server, "v7/presence", JustIdent(gone.Ident), Token(s.Secret, gone.Server, gone.Ident), ct);
                }
                catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    // Best effort, for the same reason.
                }
            }
            cache.Clear();
            ResetSocial();
            message = null;
            // Whoever stops sharing or deletes their data wants it gone, connected or not.
            if (server is not null && me is not null) await UnshareAsync(server, me, s, ct);
            connection = Connection.Off(me is null ? "Bolla only connects while you're logged in, and it won't connect in PvP." : s.Online && problem is not null ? problem : "");
            return;
        }
        if (server != lastServer) failingSince = null;
        if (server != lastServer || connection.State == LinkState.Off) connection = Connection.Connecting;

        try
        {
            var (bearer, prefixes, reply, connected) = await PollAsync(server, me, s, near, ct);
            // After failures only a whole poll counts, or a server that is half broken would look fine for a moment each time.
            if (connection.State != LinkState.Failing) connection = connected;
            EnsureStill(me);
            var social = bearer is null ? Task.CompletedTask : UpdateSocialAsync(server, me.Ident, bearer, reply, ct);
            await Task.WhenAny(social); // a friend list that fails keeps nobody else's profile from arriving
            _ = social.Exception; // or Dalamud logs it as unobserved when the download fails as well
            await DownloadAsync(server, me, s, prefixes, ct);
            try
            {
                await social;
                friendsFailed = false;
            }
            catch (Exception e) when (e is not RelayException { StatusCode: HttpStatusCode.Conflict or HttpStatusCode.Forbidden } && !ct.IsCancellationRequested)
            {
                // No backing off for this alone: we would drop off the online list between polls.
                connected = connected with { Detail = $"{connected.Detail} Bolla couldn't load your friend list.".TrimStart() };
                if (!friendsFailed) log($"The friends couldn't be loaded: {ForLog(e)}");
                friendsFailed = true;
            }
            connection = connected;
        }
        catch (RelayException e) when (e.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.Forbidden)
        {
            // 409: the server no longer has our profile (e.g. its data was reset), or our ident now belongs to another install.
            // 403: it does, noticed by the download.
            // Either way the next poll sends the PUT again, which republishes or, if refused, falls back to viewing anonymously.
            // Without sharing there is no PUT: then nothing of ours is there any more, unless it was a firewall that refused.
            published.Remove(me.Ident);
            if (!s.Share && IsNotShown(s, me.Ident) && (e.StatusCode is HttpStatusCode.Conflict || e.Reason == Taken)) Report(me.Ident, false);
            lastSocial = null;
            throw;
        }
    }

    // Bearer is the token when the server knows us as a sharer, null when we only look on. Prefixes are those of the players around us, as sent.
    private async Task<(string? Bearer, List<string> Prefixes, PresenceResponse Reply, Connection Connected)> PollAsync(Uri server, Session me, RelaySettings s, IReadOnlySet<ushort> near, CancellationToken ct)
    {
        if (server != lastServer)
        {
            // Another server knows nothing of what we sent the old one, and its revs say nothing about the old one's profiles.
            published.Clear();
            rejected.Clear();
            had.Clear();
            leftOut.Clear();
            cache.Clear();
            ResetSocial();
            lastServer = server;
        }

        await UnshareAsync(server, me, s, ct);

        // More than the game can load around us, but the server refuses a longer list.
        var prefixes = near.Take(MaxPrefixes).ToHashSet();
        var refusal = s.Share ? await PublishAsync(server, me, s, ct) : null;
        // Without sharing, the server may still have friends and blocks of ours.
        var bearer = s.Share ? refusal is null ? Token(s.Secret, server, me.Ident) : null : IsNotShown(s, me.Ident) ? Token(s.Secret, server, me.Ident) : null;

        SetViewer(bearer is null ? null : (server, me.Ident));
        var asked = Written(prefixes);
        // Without sharing we say who we are too: the server shows nobody to someone they have not reported around them.
        var state = SocialStates.Known(me.State);
        // Also without sharing. The server takes it for everyone when it isn't there.
        var requests = s.Askers switch { Askers.Near => "near", Askers.Nobody => "nobody", _ => null };
        object Presence() => bearer is null ? new { ident = me.Ident, prefixes = asked, watching = true } : !s.Share ? new { ident = me.Ident, prefixes = asked, requests, invisible = true } : new
        {
            ident = me.Ident,
            prefixes = asked,
            requests,
            invisible = s.Invisible,
            job = s.ShareJob && me.Job is > 0 and <= MaxJob ? me.Job : (uint?)null,
            state,
        };
        PresenceResponse reply;
        TimeSpan ping;
        while (true)
        {
            EnsureStill(me);
            var sent = Stopwatch.GetTimestamp();
            try
            {
                using var response = await SendAsync(HttpMethod.Post, server, "v7/presence", JsonSerializer.Serialize(Presence(), Json), Token(s.Secret, server, me.Ident), ct);
                ping = Stopwatch.GetElapsedTime(sent);
                reply = await response.Content.ReadFromJsonAsync<PresenceResponse>(Json, ct)
                    ?? throw new InvalidDataException("empty presence reply");
                break;
            }
            catch (RelayException e) when (bearer is null && e is { StatusCode: HttpStatusCode.Forbidden, ServerError: not null })
            {
                // Another install owns this character's profile, so we see nobody. That is an answer, not a failure to retry.
                ping = Stopwatch.GetElapsedTime(sent);
                reply = new PresenceResponse(default, null, default);
                refusal = refusal is null ? new(e.ServerError, Taken: e.Reason == Taken) : refusal with { Taken = refusal.Taken || refusal.NeedsDiscord && e.Reason == Taken };
                break;
            }
            catch (RelayException e) when (bearer is not null && e.StatusCode == HttpStatusCode.BadRequest && state != SocialStates.Online)
            {
                // A server older than this state refuses all of it, and we would be offline for as long as it lasts.
                state = SocialStates.Online;
            }
        }

        message = ServerMessage.From(reply.Message);
        // A request that timed out can still have arrived, even after a later one.
        if (bearer is not null && s.Share && reply.Shared == false) published.Remove(me.Ident); // sent again with the next poll
        if (bearer is not null && !s.Share && reply.Shared == true)
        {
            ReportNotShown(me.Ident, false);
            await UnshareAsync(server, me, s, ct);
        }

        var shares = s.Share && bearer is not null;
        if (shares) announced = (server, me.Ident);
        listed = shares && !s.Invisible;
        SetLive(shares ? new LiveTarget(server, me.Ident, bearer!) : null);
        var members = Entries<Member>(reply.Members, MaxMembers)
            .Where(m => Ident.IsValid(m.Ident) && (m.Ident == me.Ident || prefixes.Contains(Ident.Prefix(m.Ident))))
            .Select(m => (m.Ident, m.Rev))
            .ToList();
        cache.SetMembers(members);
        var connected = new Connection(LinkState.Connected, "Connected",
            refusal switch
            {
                null => "",
                { NeedsDiscord: true, Taken: false } => "You need to connect Discord before you can share your profile.",
                { NeedsDiscord: true } => "Our server already has a profile for this character, so if it's yours, connect the Discord account you made it with.",
                { Taken: true } when s.Share => "This character is linked to a different Discord account.",
                { Taken: true } => "Our server already has a profile for this character. If it's yours, turn on sharing and connect the Discord account you made it with to get it back.",
                _ => $"Your profile isn't shared: {refusal.Why}",
            },
            Refused: refusal is not null, Taken: refusal is { Taken: true }, NeedsDiscord: refusal is { NeedsDiscord: true }, PingMs: (int)Math.Ceiling(ping.TotalMilliseconds));
        return (bearer, asked, reply, connected);
    }

    private static List<string> Written(IEnumerable<ushort> prefixes) => prefixes.Order().Select(p => p.ToString("x4", CultureInfo.InvariantCulture)).ToList();

    // Why the server doesn't have the profile, null when it does.
    private async Task<Refusal?> PublishAsync(Uri server, Session me, RelaySettings s, CancellationToken ct)
    {
        if (retryRefused)
        {
            retryRefused = false;
            rejected.Clear();
        }
        // The name goes out as written, possibly empty: viewers fall back to the character name they see in game.
        var body = ProfileJson(s, me);
        var wasPublished = PublishedIdents(s).Contains(me.Ident);
        if (rejected.TryGetValue(me.Ident, out var before) && before.Body == body && Clock() < before.Until) return before.Refusal;
        if (published.TryGetValue(me.Ident, out var last) && last == body)
        {
            if (!wasPublished) Report(me.Ident, true);
            return null;
        }

        EnsureStill(me);
        had.TryAdd(me.Ident, wasPublished);
        // Recorded before the PUT: if the reply is lost the server may still have stored it, and "sharing off" must take it down.
        if (!wasPublished) Report(me.Ident, true);
        if (IsNotShown(s, me.Ident)) ReportNotShown(me.Ident, false);
        // Nor do we know then which of the two it has: going back to the one before has to send that again.
        published.Remove(me.Ident);
        var mine = s.Profile;
        Refusal refusal;
        var again = RefusedFor;
        try
        {
            Profile? theirs;
            try
            {
                theirs = await PutAsync();
            }
            catch (RelayException e) when (e is { StatusCode: HttpStatusCode.Forbidden, Reason: Unregistered or Taken })
            {
                // It has to be registered first, for this PC.
                if (await DiscordAccess() is not { } access) return Refuse(new("", Taken: e.Reason == Taken, NeedsDiscord: true));
                Renew();
                using (await SendAsync(HttpMethod.Post, server, "v7/register", JsonSerializer.Serialize(new { me.Ident, access }, Json), Token(s.Secret, server, me.Ident), ct)) { }
                Renew();
                theirs = await PutAsync();
            }
            if (theirs is not null)
            {
                await KeepAsync(theirs);
                await PutAsync(seen: true);
            }
            published[me.Ident] = body;
            rejected.Remove(me.Ident);
            had.Remove(me.Ident);
            return null;
        }
        catch (RelayException e) when (e.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden
            or HttpStatusCode.RequestEntityTooLarge or HttpStatusCode.InsufficientStorage)
        {
            refusal = new(string.IsNullOrWhiteSpace(e.ServerError) ? "no reason given" : e.ServerError, Taken: e.Reason == Taken);
        }
        catch (RelayException e) when (e.Reason == DiscordDown)
        {
            (refusal, again) = (new(e.ServerError ?? ""), RetryDiscord);
        }
        catch (DiscordException e)
        {
            (refusal, again) = (new(e.Message), RetryDiscord);
        }
        return Refuse(refusal);

        // Asking Discord and registering take a while, in which the player may have saved, or stopped sharing.
        void Renew()
        {
            EnsureStill(me);
            var now = settings(me.Ident);
            if (!now.Online || !now.Share || now.ServerUrl != s.ServerUrl) throw new OutdatedException();
            (s, body) = (now, ProfileJson(now, me));
        }

        // Returns the profile from another PC that the character came with. Ours is only stored with the word that we have seen that.
        async Task<Profile?> PutAsync(bool seen = false)
        {
            var json = ProfileJson(s, me, me.Ident, KeptBlocked(me.Ident, s), seen);
            using var response = await SendAsync(HttpMethod.Put, server, "v7/profiles", json, Token(s.Secret, server, me.Ident), ct);
            return (await response.Content.ReadFromJsonAsync<PutResponse>(Json, ct))?.Returned?.Normalized();
        }

        // What was written on this PC is the player's latest word, unless this PC had the character before: then it was changed on another since.
        async Task KeepAsync(Profile theirs)
        {
            Renew();
            // These two are filled in when publishing.
            (theirs.Fc, theirs.NoBubbleStatus) = (null, false);
            if (IsUntouched(theirs) || !IsUntouched(s.Profile) && !(had[me.Ident] && s.Profile == mine)) return;
            await Returned(me.Ident, theirs);
            had[me.Ident] = false; // what is written from now on is newer, also when the rest has to be tried again
            Renew();
        }

        Refusal Refuse(Refusal why)
        {
            rejected[me.Ident] = (body, why, Clock() + again);
            // One recorded before may still be stored, here or on the server used before; "sharing off" finds out.
            if (!had[me.Ident]) Report(me.Ident, false);
            return why;
        }
    }

    private static bool IsUntouched(Profile profile) => JsonSerializer.Serialize(profile.Normalized(), Json) == JsonSerializer.Serialize(new Profile().Normalized(), Json);

    private static string JustIdent(string ident) => JsonSerializer.Serialize(new { ident }, Json);

    private async Task UnshareAsync(Uri server, Session me, RelaySettings s, CancellationToken ct)
    {
        // Only idents we know we published: the server need not hear of the others.
        foreach (var ident in PublishedIdents(s))
        {
            var isDeleted = s.Deleted?.Contains(ident) == true;
            if (!isDeleted && (!s.Withdrawn.Contains(ident) || IsNotShown(s, ident))) continue;
            EnsureStill(me);
            published.Remove(ident); // the server may have done it although the reply is lost
            var (isStored, wasDeleted) = (false, false);
            try
            {
                // Both also succeed when another install owns the ident by now, and do nothing. That one may be the same player's other PC (see PrivacyText),
                // so the player must not hear that their data is gone then.
                using var response = await SendAsync(isDeleted ? HttpMethod.Delete : HttpMethod.Post, server, isDeleted ? "v7/profiles" : "v7/unshare", JustIdent(ident), Token(s.Secret, server, ident), ct);
                if (isDeleted) wasDeleted = (await response.Content.ReadFromJsonAsync<DeleteResponse>(Json, ct))?.Deleted ?? throw new InvalidDataException("empty delete reply");
                else isStored = (await response.Content.ReadFromJsonAsync<UnshareResponse>(Json, ct))?.Stored ?? throw new InvalidDataException("empty unshare reply");
            }
            catch (Exception) when (ident != me.Ident && !ct.IsCancellationRequested)
            {
                // Tried again with the next poll. It must not keep this character from connecting.
                continue;
            }
            had.Remove(ident);
            if (announced?.Ident == ident) announced = null;
            if (isStored)
            {
                ReportNotShown(ident, true);
                continue;
            }
            if (ident == me.Ident) ResetSocial(); // before that, or a block still on its way brings the list back
            if (isDeleted) RememberBlocked(ident, new HashSet<string>()); // they went with the profile, as the player was told
            Report(ident, false, wasDeleted);
        }
    }

    // Crest and everything after icon is sent only when set. Blocked: only for the server, which uses it when the profile is new to it.
    private static string ProfileJson(RelaySettings s, Session me, string? ident = null, IReadOnlyList<string>? blocked = null, bool seen = false)
    {
        var p = s.Profile.Normalized();
        var fc = Profile.Normalized(s.ShareFc ? me.Fc : null);
        return JsonSerializer.Serialize(new
        {
            Ident = ident,
            p.Name, p.Status, p.Bio, p.Tags, p.Color, p.Icon, p.Background, p.BackgroundEnd, p.Panel, p.Text, p.Bubble, p.Glow, p.NameColor,
            NoBubbleStatus = s.ShareBubbleStatus ? (bool?)null : true,
            Avatar = Set(p.Avatar), Banner = Set(p.Banner), p.AvatarFrame, p.BannerFrame,
            Pattern = Set(p.Pattern), PatternInBubbleColour = p.PatternInBubbleColour ? true : (bool?)null, p.PatternColour, ShortBubble = p.ShortBubble ? true : (bool?)null, CropBottom = p.CropBottom ? true : (bool?)null,
            Fc = fc is null ? null : new { fc.Name, Crest = Set(fc.Crest) },
            Links = p.Links.Count > 0 ? p.Links : null,
            FriendsOnly = p.FriendsOnly.Count > 0 ? p.FriendsOnly : null,
            Audience = p.Audience == Profile.Everyone ? null : p.Audience,
            Blocked = blocked is { Count: > 0 } ? blocked : null,
            Seen = seen ? true : (bool?)null,
        }, Json);

        static string? Set(string value) => value.Length > 0 ? value : null;
    }

    private HashSet<string> PublishedIdents(RelaySettings s)
    {
        var idents = new HashSet<string>(s.PublishedIdents);
        foreach (var (ident, isPublished) in reported)
        {
            if (isPublished) idents.Add(ident);
            else idents.Remove(ident);
        }
        return idents;
    }

    private void Report(string ident, bool isPublished, bool wasDeleted = false)
    {
        if (!isPublished) reportedNotShown[ident] = false; // whoever keeps the list drops it there as well
        reported[ident] = isPublished;
        publishedChanged(ident, isPublished, wasDeleted);
    }

    private bool IsNotShown(RelaySettings s, string ident) => reportedNotShown.TryGetValue(ident, out var notShown) ? notShown : s.NotShown?.Contains(ident) == true;

    private void ReportNotShown(string ident, bool notShown)
    {
        reportedNotShown[ident] = notShown;
        NotShownChanged?.Invoke(ident, notShown);
    }

    // Every listed member, not only those in range: the server knows no more from this than from the prefixes, and the profile is there in time.
    // One that a reply leaves out has just left, or is not for us to see; it is asked for again after a while.
    // The server gives out only profiles of friends and of players who have us around them, so it wants to know who we are and whom we have.
    private async Task DownloadAsync(Uri server, Session me, RelaySettings s, List<string> prefixes, CancellationToken ct)
    {
        var now = Clock();
        foreach (var (ident, until) in leftOut)
        {
            if (until <= now) leftOut.Remove(ident);
        }
        var missing = cache.ToDownload().Where(i => !leftOut.ContainsKey(i)).ToList();
        for (var i = 0; i < missing.Count; i += BatchSize)
        {
            // This can take a while; whoever has gone offline or changed character since must not be spoken for any more.
            var current = settings(me.Ident);
            if (!current.Online || current.Share != s.Share || current.ServerUrl != s.ServerUrl || session()?.Ident != me.Ident) return;
            var asked = missing.GetRange(i, Math.Min(BatchSize, missing.Count - i));
            using var response = await SendAsync(HttpMethod.Post, server, "v7/profiles", JsonSerializer.Serialize(new { ident = me.Ident, idents = asked, prefixes }, Json), Token(s.Secret, server, me.Ident), ct);
            var reply = await response.Content.ReadFromJsonAsync<BatchResponse>(Json, ct)
                ?? throw new InvalidDataException("empty profiles reply");

            var unanswered = asked.ToHashSet();
            foreach (var p in Entries<ProfileResponse>(reply.Profiles, asked.Count))
            {
                if (p.Ident is not { } owner || p.Profile.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null || !unanswered.Remove(owner)) continue;
                // A friend who doesn't share now. What we have of them from before must not show any more.
                if (p.NotShared == true)
                {
                    cache.Store(owner, p.Rev, null, isNotShared: true);
                    continue;
                }

                Profile? profile = null;
                try
                {
                    profile = p.Profile.Deserialize<Profile>(Json)?.Normalized();
                }
                catch (Exception e) when (e is JsonException or InvalidOperationException)
                {
                    log($"Skipped an unreadable profile at rev {p.Rev}: {Cap(e.Message)}");
                }
                cache.Store(owner, p.Rev, profile);
            }
            foreach (var ident in unanswered) leftOut[ident] = now + RetryLeftOut;
        }
    }

    // Lists are read entry by entry, so one we cannot read costs only itself, not the reply and every poll after it;
    // and only up to max, because a megabyte of junk would otherwise be half a million objects and exceptions.
    private static IEnumerable<T> Entries<T>(JsonElement list, int max) where T : class
    {
        if (list.ValueKind != JsonValueKind.Array) yield break;
        foreach (var entry in list.EnumerateArray().Take(max))
        {
            T? value;
            try
            {
                value = entry.Deserialize<T>(Json);
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException)
            {
                continue;
            }
            if (value is not null) yield return value;
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, Uri server, string path, string? json, string? bearer, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, new Uri(server, path));
        if (json is not null) request.Content = Body(json);
        if (bearer is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);

        var response = await http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode) return response;

        using (response)
        {
            string? error = null;
            string? reason = null;
            try
            {
                var reply = await response.Content.ReadFromJsonAsync<ErrorResponse>(Json, ct);
                (error, reason) = (reply?.Error, reply?.Reason);
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                // Not JSON, or not readable as such (a redirect's HTML page, a bad charset): the status code says enough.
            }
            error = error is null ? null : Cap(error);
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new RelayException(response.StatusCode, error, "Try updating Bolla in the plugin installer.", otherVersion: true);
            throw new RelayException(response.StatusCode, error, $"{method} {path}: {(int)response.StatusCode} {error ?? Cap(response.ReasonPhrase ?? "rejected")}", reason: reason);
        }
    }

    private static StringContent Body(string json) => new(json, Encoding.UTF8, "application/json");

    // Plain http would expose the token to anyone on the way, so it is only allowed where nothing is on the way.
    internal static Uri? ServerUri(string url, out string? problem)
    {
        problem = "Invalid server URL";
        if (!Uri.TryCreate(url.Trim().TrimEnd('/') + "/", UriKind.Absolute, out var uri)) return null;
        if (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
        {
            problem = null;
            return uri;
        }
        if (uri.Scheme == Uri.UriSchemeHttp) problem = "Invalid server URL: http:// is only allowed for a server on this PC; use https://";
        return null;
    }

    // Must stay byte-for-byte stable: the server stores only a hash of it, so a change locks every sharer out of their profile.
    // Per server, so a server never learns the secret and cannot replay a token against another one; per character, so the
    // stored hashes do not tell which characters belong to one player.
    internal static string Token(string secret, Uri server, string ident) => Base64Url.EncodeToString(
        HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"bolla-token:{Origin(server)}/{ident}")));

    // What the server stores of our token for this character. With it the server's owner can give the character back to us when someone else
    // took it. It is no secret: the token can't be worked out from it. Null while not logged in or without a valid server.
    public string? ClaimCode()
    {
        if (session() is not { } me || settings(me.Ident) is not { } s || ServerUri(s.ServerUrl, out _) is not { } server) return null;
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Token(s.Secret, server, me.Ident))));
    }

    // scheme://host:port, lowercase, with the port always written out and IPv6 hosts in brackets; the path does not count.
    private static string Origin(Uri server)
    {
        var host = server.HostNameType == UriHostNameType.IPv6 ? server.Host : server.IdnHost;
        return BollaServer.TokenOrigin($"{server.Scheme}://{host}:{server.Port}".ToLowerInvariant());
    }

    // The server's words end up in the settings, drawn every frame, and in the log.
    private static string Cap(string text) =>
        text.Length <= MaxErrorChars ? text : text[..(char.IsHighSurrogate(text[MaxErrorChars - 1]) ? MaxErrorChars - 1 : MaxErrorChars)] + "…";


    private static Connection Failing(Exception e) => new(LinkState.Failing, e switch
    {
        RelayException { OtherVersion: true } => Connection.OtherVersion,
        RelayException { StatusCode: HttpStatusCode.TooManyRequests } => Connection.TooMany,
        // What the proxy in front of the server answers while the server is down.
        RelayException { StatusCode: HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout } => Connection.Unreachable,
        HttpRequestException or TaskCanceledException => Connection.Unreachable,
        _ => Connection.ServerProblem,
    }, Describe(e));

    private static string ForLog(Exception e) => !IsExpected(e) ? e.ToString() : Describe(e) is { Length: > 0 } why ? why : "timed out";

    private static string Describe(Exception e) => e switch
    {
        RelayException => e.Message,
        TaskCanceledException => "", // it took too long: nothing the title doesn't say
        // Its own message can be no more than "One or more errors occurred" or "see inner exception".
        HttpRequestException => e.GetBaseException().Message,
        _ => e.Message,
    };

    // What a server or a network does at times. Anything else may be a mistake of ours, and is only of use in the log with all its details.
    private static bool IsExpected(Exception e) => e is RelayException or HttpRequestException or OperationCanceledException;

    private static async Task<bool> Delay(TimeSpan delay, CancellationToken ct) => await Delay(Task.Delay(delay, ct), ct);

    private static async Task<bool> Delay(Task task, CancellationToken ct)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
        }
        return !ct.IsCancellationRequested;
    }

    private static TaskCompletionSource NewWake() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private sealed class OutdatedException : Exception;

    private sealed class RelayException(HttpStatusCode statusCode, string? serverError, string message, bool otherVersion = false, string? reason = null) : Exception(message)
    {
        public string? Reason { get; } = reason;
        public bool OtherVersion { get; } = otherVersion;
        public HttpStatusCode StatusCode { get; } = statusCode;
        public string? ServerError { get; } = serverError;
    }

    // The reasons the server gives: another install has the character, it isn't registered for this one, or Discord couldn't be asked.
    private const string Taken = "taken", Unregistered = "discord", DiscordDown = "discordDown";

    // Why others don't get the profile. NeedsDiscord: connecting Discord may help.
    private sealed record Refusal(string Why, bool Taken = false, bool NeedsDiscord = false);

    private sealed record PutResponse(Profile? Returned);
    // Whether the server still has something of the character.
    private sealed record UnshareResponse(bool? Stored);
    private sealed record DeleteResponse(bool? Deleted);

    // Revs come from a server-wide counter: compared for equality only, never assumed to start at 1 or step by 1.
    private sealed record Member(string Ident, long Rev);
    private sealed record PresenceResponse(JsonElement Members, long? Social, JsonElement Friends, bool? Shared = null, JsonElement Message = default);
    private sealed record ProfileResponse(string? Ident, long Rev, JsonElement Profile, bool? NotShared = null);
    private sealed record BatchResponse(JsonElement Profiles);
    private sealed record ErrorResponse(string? Error, string? Reason);
}
