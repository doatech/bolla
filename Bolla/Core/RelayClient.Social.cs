using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Bolla.Core;

public sealed partial class RelayClient
{
    // The server's own limits; it is not trusted to keep them.
    private const int MaxFriends = 300, MaxIncoming = 100, MaxBlocked = 500, MaxSeenRequests = 1000, MaxJob = 255;

    private sealed record SocialState(Uri Server, string Ident, SocialSnapshot Snapshot);

    // Held to replace socialState together with what the cache knows of it: the sync and a block both do. Never held during a request.
    private readonly object socialGate = new();
    private volatile SocialState? socialState; // null while the server has nothing of ours
    private int blockEdits; // blocks and unblocks done here
    // Ident -> what we last reported via BlockedChanged. As with reported, it wins over the settings snapshot.
    private readonly Dictionary<string, IReadOnlySet<string>> reportedBlocked = [];

    // Offline and invisible friends' edits do not change the server's number, so the list is fetched now and then without that.
    private static readonly TimeSpan SocialInterval = TimeSpan.FromMinutes(10);

    // Only touched by the sync.
    private long? lastSocial; // the server's number for what we last fetched
    private DateTime nextSocial;
    private string? seenFor;
    private readonly HashSet<string> seenRequests = []; // of seenFor, to raise each only once

    // Replaced as a whole, and only when something changed; read by the game thread every frame.
    // Checked against the session, because after a character switch the next poll may be a while off.
    public SocialSnapshot Social => socialState is { } state && state.Ident == session()?.Ident ? state.Snapshot : SocialSnapshot.Empty;

    // The requests that were not there at the last look, together. Raised on a thread-pool thread.
    public event Action<IReadOnlyList<Person>>? RequestReceived;

    // Whom one of our characters has blocked now, to be kept on this PC. Raised on a thread-pool thread, only when it may have changed.
    public Action<string, IReadOnlySet<string>>? BlockedChanged { get; init; }

    // Whom one of our characters has as friends on this server, each time their list was fetched whole. Raised on a thread-pool thread.
    public Action<string, Uri, IReadOnlySet<string>>? FriendsFetched { get; init; }

    // Each returns null when done, or what to tell the player. Any thread; the snapshot follows with the next poll, which they trigger.
    // Also accepts. The only call that sends the character's name. The server does not tell whether the other one uses Bolla, or takes requests from us:
    // it gets to know who is around us because that can depend on it.
    public Task<string?> AddFriendAsync(string ident)
    {
        // It makes no difference for an answer.
        var near = Social.RelationTo(ident) == Relation.AsksUs ? [] : Written((Around?.Invoke() ?? LastNearby()).Take(MaxPrefixes));
        return ActAsync(HttpMethod.Put, "friends", ident, near);

        IReadOnlySet<ushort> LastNearby()
        {
            lock (gate) return nearby;
        }
    }

    // Unfriend, decline, cancel.
    public Task<string?> RemoveFriendAsync(string ident) => ActAsync(HttpMethod.Delete, "friends", ident);

    public Task<string?> BlockAsync(string ident) => ActAsync(HttpMethod.Put, "blocks", ident, done: s => s with
    {
        Friends = s.Friends.Where(f => f.Ident != ident).ToList(),
        Incoming = s.Incoming.Where(p => p.Ident != ident).ToList(),
        Outgoing = s.Outgoing.Where(i => i != ident).ToHashSet(),
        Blocked = s.Blocked.Append(ident).ToHashSet(),
    });

    public Task<string?> UnblockAsync(string ident) =>
        ActAsync(HttpMethod.Delete, "blocks", ident, done: s => s with { Blocked = s.Blocked.Where(i => i != ident).ToHashSet() });

    // On the thread pool from the start, so nothing of it continues on a caller's game thread.
    private Task<string?> ActAsync(HttpMethod method, string list, string other, List<string>? near = null,
        Func<SocialSnapshot, SocialSnapshot>? done = null) => Task.Run(async () =>
    {
        if (session() is not { } me) return "Log in first";
        var s = settings(me.Ident);
        if (!s.Share && !s.PublishedIdents.Contains(me.Ident)) return "Share your profile first";
        if (!s.Online) return "Turn on Connect first";
        if (ServerUri(s.ServerUrl, out var problem) is not { } server) return problem;
        if (!Ident.IsValid(other)) return "This player can't be found";
        if (other == me.Ident) return "This is your own character";
        // Loaded: the server has answered as one that knows friends, and knows us.
        if (socialState is not { Snapshot.Loaded: true } state || state.Server != server || state.Ident != me.Ident)
            return "Bolla isn't connected yet, so wait a moment and try again.";

        try
        {
            var withName = near is not null;
            using (await SendAsync(method, server, $"v7/{list}", JsonSerializer.Serialize(new { me.Ident, other, name = withName ? me.Name : null, world = withName ? me.World : (uint?)null, prefixes = near }, Json), Token(s.Secret, server, me.Ident), stop.Token)) { }
            if (done is not null) EditSocial(server, me.Ident, done);
            return null;
        }
        catch (RelayException e)
        {
            return e.StatusCode == HttpStatusCode.Conflict ? "Bolla isn't connected yet, so wait a moment and try again."
                : e.OtherVersion ? e.Message
                : !string.IsNullOrWhiteSpace(e.ServerError) ? e.ServerError
                : e.StatusCode == HttpStatusCode.TooManyRequests ? "You've done this too often in a short time, so wait a minute and try again."
                : $"The server refused this ({(int)e.StatusCode})";
        }
        catch (Exception e)
        {
            if (!IsExpected(e)) log($"A friend action failed: {e}");
            return "Bolla can't connect to our server right now, so what you just tried might not have worked.";
        }
        finally
        {
            // After a failure too: the server may have done it and only the reply got lost.
            Poke();
        }
    });

    private void EditSocial(Uri server, string ident, Func<SocialSnapshot, SocialSnapshot> edit)
    {
        lock (socialGate)
        {
            blockEdits++;
            if (socialState is not { } state || state.Server != server || state.Ident != ident) return;
            var next = edit(state.Snapshot);
            socialState = state with { Snapshot = next };
            cache.SetBlocked(next.Blocked);
            RememberBlocked(ident, next.Blocked);
        }
    }

    private void RememberBlocked(string ident, IReadOnlySet<string> blocked)
    {
        lock (socialGate)
        {
            if (reportedBlocked.TryGetValue(ident, out var last) && last.SetEquals(blocked)) return;
            reportedBlocked[ident] = blocked;
            BlockedChanged?.Invoke(ident, blocked);
        }
    }

    private List<string> KeptBlocked(string ident, RelaySettings s)
    {
        IEnumerable<string> kept;
        lock (socialGate) kept = reportedBlocked.GetValueOrDefault(ident) ?? (IEnumerable<string>?)s.Blocked ?? [];
        return kept.Where(other => Ident.IsValid(other) && other != ident).Distinct().Take(MaxBlocked).ToList();
    }

    private void SetViewer((Uri Server, string Ident)? viewer)
    {
        var old = socialState;
        if (viewer is not { } now)
        {
            ResetSocial();
            return;
        }
        if (old is not null && old.Server == now.Server && old.Ident == now.Ident) return;
        // What friends showed the last character is not for this one.
        if (old is not null) cache.Clear();
        ResetSocial();
        lock (socialGate) socialState = new SocialState(now.Server, now.Ident, SocialSnapshot.Empty);
    }

    private void ResetSocial()
    {
        lastSocial = null;
        lock (socialGate)
        {
            if (socialState is null) return; // on every poll of someone who only looks on
            leftOut.Clear();
            socialState = null;
            cache.SetFriends([]);
            cache.SetBlocked([]);
        }
    }

    private async Task UpdateSocialAsync(Uri server, string ident, string bearer, PresenceResponse presence, CancellationToken ct)
    {
        var online = new Dictionary<string, FriendPresence>();
        foreach (var friend in Entries<FriendPresence>(presence.Friends, MaxFriends))
        {
            if (Ident.IsValid(friend.Ident)) online[friend.Ident!] = friend;
        }

        if (presence.Social is { } number && (number != lastSocial || Clock() >= nextSocial))
        {
            int edits;
            lock (socialGate) edits = blockEdits;
            // The server knows no worlds, so anyone can ask as a well-known name of a world that does not exist. Told which there are, it leaves those out,
            // or they would take the places of real ones.
            using var response = await SendAsync(HttpMethod.Post, server, "v7/social", JsonSerializer.Serialize(new { ident, worlds = Worlds }, Json), bearer, ct);
            var reply = await response.Content.ReadFromJsonAsync<SocialResponse>(Json, ct)
                ?? throw new InvalidDataException("empty friends reply");

            var friends = People(reply.Friends, MaxFriends, ident);
            // Friends stay listed whatever their world, to be removed.
            var incoming = People(reply.Incoming, MaxIncoming, ident).Select(p => p.Person).Where(p => Worlds?.Contains(p.World) != false).ToList();
            var fetched = new SocialSnapshot(true, friends.Select(f => WithPresence(f.Person, online)).ToList(), incoming,
                Idents(reply.Outgoing, MaxFriends), Idents(reply.Blocked, MaxBlocked));
            lock (socialGate)
            {
                // Someone was blocked or unblocked meanwhile, and this list may be from before that: the next poll, already on its way, fetches again.
                if (edits != blockEdits) return;
                socialState = new SocialState(server, ident, fetched);
                cache.SetFriends(friends.Select(f => (f.Person.Ident, f.Rev)));
                cache.SetBlocked(fetched.Blocked);
                RememberBlocked(ident, fetched.Blocked);
            }
            lastSocial = reply.Social;
            nextSocial = Clock() + SocialInterval;
            leftOut.Clear(); // a new friend may show us more
            // Someone missing from it is no friend any more, so a list that was cut or partly unreadable doesn't count.
            if (reply.Friends.ValueKind == JsonValueKind.Array && reply.Friends.GetArrayLength() == friends.Count)
                FriendsFetched?.Invoke(ident, server, friends.Select(f => f.Person.Ident).ToHashSet());
            RaiseNew(ident, incoming);
        }
        else
        {
            lock (socialGate)
            {
                if (socialState is { } state)
                {
                    var friends = state.Snapshot.Friends.Select(f => WithPresence(new Person(f.Ident, f.Name, f.World), online)).ToList();
                    if (!friends.SequenceEqual(state.Snapshot.Friends)) socialState = state with { Snapshot = state.Snapshot with { Friends = friends } };
                }
            }
        }
        cache.UpdateFriendRevs(online.Values.Select(f => (f.Ident!, f.Rev)));
    }

    private void RaiseNew(string ident, List<Person> incoming)
    {
        if (seenFor != ident) seenRequests.Clear();
        seenFor = ident;
        var unseen = incoming.Where(person => seenRequests.Count < MaxSeenRequests && seenRequests.Add(person.Ident)).ToList();
        if (unseen.Count > 0) RequestReceived?.Invoke(unseen);
    }

    // Names end up in chat commands and notifications, so only a real character's name that belongs to the ident gets through.
    private static List<(Person Person, long Rev)> People(JsonElement entries, int max, string self) =>
        Entries<PersonResponse>(entries, max)
            .Where(p => p is { Name: not null, World: >= 1 and <= 65535 } && p.Ident != self
                && CharacterName.IsValid(p.Name) && Ident.ForCharacter(p.Name, p.World) == p.Ident)
            .DistinctBy(p => p.Ident)
            .Select(p => (new Person(p.Ident!, p.Name!, p.World), p.Rev))
            .ToList();

    private static HashSet<string> Idents(JsonElement entries, int max) => Entries<string>(entries, max).Where(Ident.IsValid).ToHashSet();

    private static Friend WithPresence(Person person, Dictionary<string, FriendPresence> online) =>
        online.TryGetValue(person.Ident, out var p)
            ? new Friend(person.Ident, person.Name, person.World, true, p.Job <= MaxJob ? p.Job : 0, SocialStates.Known(p.State))
            : new Friend(person.Ident, person.Name, person.World, false, 0, SocialStates.Online);

    private sealed record FriendPresence(string? Ident, long Rev, uint Job, string? State);
    private sealed record PersonResponse(string? Ident, string? Name, uint World, long Rev);
    private sealed record SocialResponse(long Social, JsonElement Friends, JsonElement Incoming, JsonElement Outgoing, JsonElement Blocked);
}
