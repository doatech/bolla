using System.Collections.Generic;

namespace Bolla.Core;

// Written by the relay loop, read by the game thread on each nearby-player scan (about 4 times a second); one lock keeps both views consistent.
// Kept for members (who is around and online) and friends (always), except blocked players.
// Profiles outlive their place on the member list, because the prefixes asked for change as people walk past and they may come back unchanged.
public sealed class ProfileCache(int capacity = 2500)
{
    private readonly object gate = new();
    private Dictionary<string, long> members = [];
    private Dictionary<string, long> friends = [];
    private HashSet<string> blocked = [];
    // A null profile marks a rev that could not be read or isn't shared, so it is not asked for again until the rev changes. A null rev is always asked for again.
    private readonly Dictionary<string, (long? Rev, Profile? Profile, long Stamp, bool IsNotShared)> stored = [];
    private long stamp;

    public void SetMembers(IEnumerable<(string Ident, long Rev)> newMembers)
    {
        var next = new Dictionary<string, long>();
        foreach (var (ident, rev) in newMembers) next[ident] = rev;
        lock (gate) members = next;
    }

    // The server shows friends more than others under the same rev, so a profile fetched before the friendship began or ended is no longer right.
    public void SetFriends(IEnumerable<(string Ident, long Rev)> newFriends)
    {
        var next = new Dictionary<string, long>();
        foreach (var (ident, rev) in newFriends) next[ident] = rev;
        lock (gate)
        {
            foreach (var ident in friends.Keys)
            {
                if (!next.ContainsKey(ident)) stored.Remove(ident);
            }
            foreach (var ident in next.Keys)
            {
                // Still shown until the fuller one arrives.
                if (!friends.ContainsKey(ident) && stored.TryGetValue(ident, out var entry)) stored[ident] = entry with { Rev = null };
            }
            friends = next;
        }
    }

    // Newer revs of friends who are online; others in the list are ignored.
    public void UpdateFriendRevs(IEnumerable<(string Ident, long Rev)> revs)
    {
        lock (gate)
        {
            foreach (var (ident, rev) in revs)
            {
                if (friends.ContainsKey(ident)) friends[ident] = rev;
            }
        }
    }

    public void SetBlocked(IEnumerable<string> idents)
    {
        var next = new HashSet<string>(idents);
        lock (gate) blocked = next;
    }

    public bool IsMember(string ident)
    {
        lock (gate) return members.ContainsKey(ident);
    }

    // For a bubble: not for a friend who is offline or invisible.
    public Profile? GetMember(string ident)
    {
        lock (gate) return members.ContainsKey(ident) && !blocked.Contains(ident) && stored.TryGetValue(ident, out var entry) ? entry.Profile : null;
    }

    // Only current members and friends: a sharer who stops drops off the list, and with it their pill.
    public Profile? Get(string ident)
    {
        lock (gate) return IsWanted(ident) && stored.TryGetValue(ident, out var entry) ? entry.Profile : null;
    }

    // Of a friend. False as well while nothing is known yet.
    public bool IsNotShared(string ident)
    {
        lock (gate) return IsWanted(ident) && stored.TryGetValue(ident, out var entry) && entry.IsNotShared;
    }

    private bool IsWanted(string ident) => !blocked.Contains(ident) && (members.ContainsKey(ident) || friends.ContainsKey(ident));

    // Any other rev, not only a newer one: revs mean nothing across a server whose data was reset.
    public List<string> ToDownload()
    {
        var list = new List<string>();
        lock (gate)
        {
            foreach (var (ident, rev) in members) Check(ident, rev);
            foreach (var (ident, rev) in friends)
            {
                if (!members.ContainsKey(ident)) Check(ident, rev);
            }
        }
        return list;

        void Check(string ident, long rev)
        {
            if (!blocked.Contains(ident) && (!stored.TryGetValue(ident, out var entry) || entry.Rev != rev)) list.Add(ident);
        }
    }

    public void Store(string ident, long rev, Profile? profile, bool isNotShared = false)
    {
        lock (gate)
        {
            if (!IsWanted(ident)) return;
            // An offline friend's rev is only listed when the friend list is fetched; without this an edit since then would be downloaded on every poll.
            if (friends.ContainsKey(ident)) friends[ident] = rev;
            if (!stored.ContainsKey(ident) && stored.Count >= capacity) Evict();
            stored[ident] = (rev, profile, ++stamp, isNotShared);
        }
    }

    // Oldest unwanted first; a member or friend only if every stored profile belongs to one.
    private void Evict()
    {
        string? victim = null;
        var victimIsWanted = true;
        var victimStamp = long.MaxValue;
        foreach (var (ident, entry) in stored)
        {
            var isWanted = IsWanted(ident);
            if (isWanted && !victimIsWanted) continue;
            if (isWanted == victimIsWanted && entry.Stamp >= victimStamp) continue;
            (victim, victimIsWanted, victimStamp) = (ident, isWanted, entry.Stamp);
        }
        if (victim is not null) stored.Remove(victim);
    }

    public void Clear()
    {
        lock (gate)
        {
            members = [];
            friends = [];
            blocked = [];
            stored.Clear();
        }
    }
}
