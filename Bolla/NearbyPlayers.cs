using System;
using System.Collections.Generic;
using System.Numerics;
using Bolla.Core;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.UI.Info;

namespace Bolla;

public sealed record Pill(int ObjectIndex, uint EntityId, Profile Profile, string DisplayName, string CharacterName, float Distance,
    string Ident, uint World, uint Job, string State)
{
    // As they tell their friends, when we are one. Null for anyone else, and while they look offline.
    public string? FriendState { get; init; }
}

// Runs on Framework.Update a few times a second; the overlay only reads Pills.
public sealed class NearbyPlayers
{
    private const long ScanIntervalMs = 250, QuietScanIntervalMs = 1000, CompanyDelayMs = 10_000;

    private readonly Configuration config;
    private readonly RelayClient relay;
    // Whether the new one still has to be asked for its consent.
    private readonly Action<bool> characterChanged;

    private readonly KnownIdents idents = new();
    private readonly List<(IPlayerCharacter Player, string Name, string Ident, Profile Profile, float Distance)> candidates = [];
    private uint lastTerritory;
    private (string Name, uint HomeWorld) sessionKey;
    private string sessionIdent = "";
    // Of sessionKey, with the id the game had for it.
    private (ulong Id, FreeCompany Company)? freeCompany;
    private long companyReadableAt;
    private bool companyFailed;
    private bool stateFailed;
    // Our profile as the server holds it, and as others see it on a bubble.
    private (Profile? Full, Profile Seen) ownPill = (null, new());
    private readonly HashSet<ushort> prefixes = [];
    private HashSet<ushort> sentPrefixes = [];
    private long nextScan;
    private string lastPick = SocialStates.Online;
    // Whether bubbles may be on screen at all right now.
    private bool showing;
    private readonly QuietTime quiet = new();

    // Read by the relay on thread-pool threads.
    private volatile Session? session;

    public NearbyPlayers(Configuration config, RelayClient relay, Action<bool> characterChanged)
    {
        this.characterChanged = characterChanged;
        this.config = config;
        this.relay = relay;
    }

    public Session? Session => session;

    public IReadOnlyList<Pill> Pills { get; private set; } = [];

    // Whether others have a bubble here. None says nothing about who uses Bolla: some don't want to be seen.
    public BubblesNear BubblesNear { get; private set; }

    // For someone who is no longer among the Pills: whether they only went away, rather than being hidden on purpose.
    public bool MayShow(string ident) =>
        showing && ident != sessionIdent && !config.Hidden.Contains(ident) && !relay.Social.Blocked.Contains(ident) && relay.LookupNearby(ident) is not null;

    public void Update(IFramework framework)
    {
        var now = Environment.TickCount64;
        if (now < nextScan) return;
        nextScan = now + ScanIntervalMs;

        var me = Myself(out var myName);
        UpdateCharacter(me, myName);
        if (Plugin.ClientState.IsPvP) me = null;
        UpdateSession(me);

        var online = config.Me is { Agreed: true, Online: true };
        showing = online && config.ShowOverlay && !GameState.HidesBubbles(config);
        // Others see our bubble only while we report them around us, so that goes on while we show no bubbles ourselves.
        var shown = online && config.Me.ShareProfile && !config.Invisible;
        if (me is null || !(showing || shown))
        {
            Pills = [];
            showing = false;
            BubblesNear = quiet.Update(false, false, now);
            prefixes.Clear();
            SendPrefixes();
            return;
        }

        if (!showing) nextScan = now + QuietScanIntervalMs;

        var territory = Plugin.ClientState.TerritoryType;
        if (territory != lastTerritory)
        {
            idents.Clear();
            lastTerritory = territory;
        }

        candidates.Clear();
        prefixes.Clear();
        var blocked = relay.Social.Blocked;
        // A bit further than bubbles are shown, because one that is there stays until BubbleMotion.LeaveMargin past that.
        var maxDistance = config.BubbleDistance + 3f;
        var maxSq = maxDistance * maxDistance;
        // Every loaded player counts towards the prefixes, not only those in pill range, so a pill is ready by the time someone walks into range.
        foreach (var obj in Plugin.ObjectTable.PlayerObjects)
        {
            if (obj is not IPlayerCharacter pc || pc.Address == me.Address) continue;
            if (Identify(pc) is not { } known) continue;
            var (name, ident) = known;
            prefixes.Add(known.Prefix);
            if (!showing) continue;

            var distSq = Vector3.DistanceSquared(pc.Position, me.Position);
            if (distSq > maxSq) continue;
            if (config.Hidden.Contains(ident) || blocked.Contains(ident) || relay.LookupNearby(ident) is not { } profile) continue;
            candidates.Add((pc, name, ident, profile, MathF.Sqrt(distSq)));
        }

        SendPrefixes();
        if (!showing)
        {
            Pills = [];
            BubblesNear = quiet.Update(false, false, now);
            return;
        }

        candidates.Sort((a, b) => a.Distance.CompareTo(b.Distance));
        BubblesNear = quiet.Update(relay.Connection.State == LinkState.Connected, candidates.Count > 0 && candidates[0].Distance <= config.BubbleDistance + BubbleMotion.LeaveMargin, now);
        // A saved config may hold a bad value from before the sliders clamped.
        var maxPills = Math.Max(0, config.MaxPills);
        var pills = new List<Pill>(Math.Min(candidates.Count, maxPills) + 1);
        if (config.ShowOwnPill && OwnPill(me) is { } own) pills.Add(own);

        for (var i = 0; i < candidates.Count && i < maxPills; i++)
        {
            var (pc, name, ident, profile, distance) = candidates[i];
            pills.Add(ToPill(pc, ident, profile, name, distance, StateOf(pc), relay.Social.FriendOf(ident) is { Online: true } friend ? friend.State : null));
        }
        candidates.Clear();
        Pills = pills;
    }

    // Whatever is shown: for a friend request, on the click.
    public HashSet<ushort> Around()
    {
        var around = new HashSet<ushort>();
        if (session is null) return around;
        var me = Plugin.ObjectTable.LocalPlayer?.Address;
        foreach (var obj in Plugin.ObjectTable.PlayerObjects)
        {
            if (obj is IPlayerCharacter pc && pc.Address != me && Identify(pc) is { } known) around.Add(known.Prefix);
        }
        return around;
    }

    // Null while the game has no name for them yet.
    private unsafe KnownIdents.Known? Identify(IPlayerCharacter pc)
    {
        var raw = ((GameObject*)pc.Address)->GetName().AsSpan();
        if (raw.IsEmpty) return null;
        var (id, world) = (pc.EntityId, pc.HomeWorld.RowId);
        return idents.Find(id, raw, world) ?? (pc.Name.TextValue is { Length: > 0 } name ? idents.Add(id, raw, world, name) : null);
    }

    // Allocates only when the players around us changed: the relay keeps the set it is given.
    private void SendPrefixes()
    {
        if (prefixes.SetEquals(sentPrefixes)) return;
        sentPrefixes = [.. prefixes];
        relay.SetNearbyPrefixes(sentPrefixes);
    }

    // Null while loading, and in story duties where the player is someone else for a while.
    // Name is handed on because Dalamud parses it anew on every read.
    private static IPlayerCharacter? Myself(out string name)
    {
        name = "";
        if (!Plugin.ClientState.IsLoggedIn || Plugin.ObjectTable.LocalPlayer is not { } me || me.HomeWorld.RowId == 0) return null;
        name = me.Name.TextValue;
        return name.Length > 0 && name == Plugin.PlayerState.CharacterName ? me : null;
    }

    // Before the session, because the relay asks for the settings of the character it finds there.
    private void UpdateCharacter(IPlayerCharacter? me, string name)
    {
        if (me is not null)
        {
            var key = (Name: name, me.HomeWorld.RowId);
            if (key != sessionKey)
            {
                (sessionKey, sessionIdent) = (key, Ident.ForCharacter(key.Name, key.RowId));
                // The game may still hold the last character's company for a moment, and publishing that would link the two.
                freeCompany = null;
                companyReadableAt = Environment.TickCount64 + CompanyDelayMs;
            }
            if (config.MyIdent != sessionIdent) characterChanged(config.Enter(sessionIdent, key.Name));
        }
        else if (!Plugin.ClientState.IsLoggedIn && config.MyIdent is not null)
        {
            characterChanged(config.Enter(null, ""));
        }
    }

    private void UpdateSession(IPlayerCharacter? me)
    {
        if (me is null)
        {
            // The player object is also gone during every zone change; leaving and rejoining there would
            // throw away the downloaded profiles, so only a real logout or PvP ends the session.
            if (!Plugin.ClientState.IsLoggedIn || Plugin.ClientState.IsPvP) SetSession(null);
            return;
        }

        UpdateFreeCompany(me);
        var state = MyState(me);
        SetSession(new Session(sessionIdent, sessionKey.Name, sessionKey.HomeWorld, me.ClassJob.RowId, state, config.Me.FreeCompany));
        var pick = SocialStates.Picks.Contains(state) ? state : SocialStates.Online;
        if (pick == lastPick) return;
        lastPick = pick;
        relay.Poke();
    }

    // Job, party and Free Company go out with the next regular poll; only another character or a status the player set is worth an extra one.
    private void SetSession(Session? next)
    {
        if (next == session) return;
        var other = next?.Ident != session?.Ident;
        session = next;
        if (other) relay.Poke();
    }

    // The tag may be missing away from the home world or in a duty, and the details arrive some time after login: what we had stands until then.
    private void UpdateFreeCompany(IPlayerCharacter me)
    {
        if (companyFailed || Environment.TickCount64 < companyReadableAt || me.CurrentWorld.RowId != me.HomeWorld.RowId || GameState.InDutyOrCombat) return;
        if (me.CompanyTag.TextValue.Length == 0)
        {
            freeCompany = null;
            KeepFreeCompany(null);
            return;
        }
        try
        {
            if (ReadFreeCompany(me.HomeWorld.RowId) is not { } read) return;
            // Another company without leaving this one first would be one we are only looking at.
            if (freeCompany is { } known && known.Id != read.Id) return;
            freeCompany = read;
            KeepFreeCompany(read.Company);
        }
        catch (Exception e)
        {
            // What a game patch or an update of the client structs removed throws (see Overlay.NamePlatePosition); the rest works without it.
            // What reads them is in a method of its own, because a field that is gone keeps the whole method that uses it from running, and a
            // try in there with it.
            companyFailed = true;
            Plugin.Log.Error(e, "Could not read the Free Company");
        }
    }

    private static unsafe (ulong Id, FreeCompany Company)? ReadFreeCompany(uint homeWorld)
    {
        var company = InfoProxyFreeCompany.Instance();
        if (company == null || company->Id == 0 || company->HomeWorldId != homeWorld || company->NameString is not { Length: > 0 } name) return null;
        return (company->Id, new FreeCompany(name, Crest.ToHex(company->Crest.Data)));
    }

    // Without it the profile would be published without its company after every start, and again with it a moment later.
    private void KeepFreeCompany(FreeCompany? company)
    {
        if (config.Me.FreeCompany == company) return;
        config.Me.FreeCompany = company;
        config.Save();
    }

    // Of anyone else the game tells only the one status it shows on them.
    private static string StateOf(IPlayerCharacter pc) => SocialStates.FromGame(Shown(pc));

    internal static ulong Shown(IPlayerCharacter pc) => pc.OnlineStatus.RowId is < 64 and var row ? 1UL << (int)row : 0;

    // Of ourselves it knows all that apply, and the party, which is not always the one it shows.
    private string MyState(IPlayerCharacter me)
    {
        if (stateFailed) return StateOf(me);
        try
        {
            return SocialStates.FromGame(Shown(me) | OwnStatusFlags(), InParty());
        }
        catch (Exception e)
        {
            // As in UpdateFreeCompany.
            stateFailed = true;
            Plugin.Log.Error(e, "Could not read the status and the party");
            return StateOf(me);
        }
    }

    internal static unsafe ulong OwnStatusFlags()
    {
        var info = InfoModule.Instance();
        return info == null ? 0 : info->OnlineStatusFlags;
    }

    // A cross-world party is kept apart from a normal one, which stays empty meanwhile.
    private static unsafe bool InParty()
    {
        var groups = GroupManager.Instance();
        return groups != null && groups->MainGroup.MemberCount > 1
            || InfoProxyCrossRealm.IsCrossRealmParty() && InfoProxyCrossRealm.GetPartyMemberCount() > 1;
    }

    // Only what the server holds, without what it keeps from others, so your own pill is exactly what others see.
    private Pill? OwnPill(IPlayerCharacter me)
    {
        if (!config.Me.ShareProfile || session is not { } s || relay.LookupNearby(s.Ident) is not { } profile) return null;
        if (!ReferenceEquals(ownPill.Full, profile))
        {
            var seen = profile;
            var (status, company) = (profile.FriendsOnly.Contains("status"), profile.FriendsOnly.Contains("fc"));
            if (status || company) seen = profile.Normalized();
            if (status) seen.Status = "";
            if (company) seen.Fc = null;
            ownPill = (profile, seen);
        }
        return ToPill(me, s.Ident, ownPill.Seen, s.Name, 0f, s.State, s.State);
    }

    private static Pill ToPill(IPlayerCharacter pc, string ident, Profile profile, string characterName, float distance, string state, string? friendState) =>
        new(pc.ObjectIndex, pc.EntityId, profile, profile.Name.Length > 0 ? profile.Name : characterName, characterName, distance,
            ident, pc.HomeWorld.RowId, pc.ClassJob.RowId, state) { FriendState = friendState };
}
