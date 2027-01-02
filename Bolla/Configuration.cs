using System;
using System.Collections.Generic;
using System.Buffers.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Configuration;
using Newtonsoft.Json;

namespace Bolla;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    // 2: Bolla's server moved to another address. 3: from when the card had a height of its own. 4: turning sharing off no longer deletes.
    private const int CurrentVersion = 4;
    public int Version { get; set; } = CurrentVersion;

    public bool ShowOverlay { get; set; } = true;
    public float BubbleDistance { get; set; } = 12f;
    public int MaxPills { get; set; } = 20;
    // Only about combat now: in duties they always hide. The name stays, for what is saved under it.
    public bool HideInDutyAndCombat { get; set; } = true;
    // How much higher than usual the bubbles are, and with them the card one opens into.
    public float PillOffset { get; set; } = 0f;
    // Of the bubbles on this screen and of the card one opens into, in percent.
    public int BubbleSize { get; set; } = 100;
    public int CardSize { get; set; } = 100;
    internal const int SmallestSize = 70, LargestSize = 200;
    // Of what is behind picture and text of both, in percent.
    public int BubbleOpacity { get; set; } = (int)Math.Round(BubbleColours.Opacity * 100f);
    internal float Opacity => BubbleOpacity / 100f;
    public bool ShowOwnPill { get; set; } = true;
    // What the bubbles on this screen show besides the picture: only that, or the name too, and the status of whoever shares it there. The card always has everything.
    public bool BubblePictureOnly { get; set; } = false;
    // Whether my status shows in my bubble, here and on the screens of others. Goes to the server with the profile.
    public bool ShareBubbleStatus { get; set; } = true;
    // The card opens with a click, and the profile with the next one. Otherwise the card opens as soon as the mouse is on the bubble.
    // That was the default up to 0.2.98, and is still what a file from before there was a choice means.
    public bool PreviewOnClick { get; set; } = true;

    [OnDeserializing]
    private void BeforeReadingAFile(StreamingContext context) => PreviewOnClick = false;

    // Everything in Settings, Bubbles, for its reset button.
    private (bool, bool, bool, bool, bool, int, int, int, float, int, float) Bubbles
    {
        get => (ShowOverlay, HideInDutyAndCombat, ShowOwnPill, BubblePictureOnly, PreviewOnClick, BubbleSize, CardSize, BubbleOpacity, BubbleDistance, MaxPills, PillOffset);
        set => (ShowOverlay, HideInDutyAndCombat, ShowOwnPill, BubblePictureOnly, PreviewOnClick, BubbleSize, CardSize, BubbleOpacity, BubbleDistance, MaxPills, PillOffset) = value;
    }
    private static readonly Configuration Defaults = new();
    internal bool HasDefaultBubbles => Bubbles == Defaults.Bubbles;

    internal void ResetBubbles()
    {
        Bubbles = Defaults.Bubbles;
        Save();
    }

    public string ServerUrl { get; set; } = BollaServer.Url;
    public string Secret { get; set; } = "";
    // The characters the server has something of, and those of them whose profile it has taken down, so that only friends, requests and blocks are left.
    // Replaced, never mutated in place: the relay thread reads them.
    public List<string> PublishedIdents { get; set; } = [];
    public List<string> NotShownIdents { get; set; } = [];

    // The last one the player closed.
    public ServerMessage? ClosedMessage { get; set; }

    public bool ShowPictures { get; set; } = true;
    public bool ShareJob { get; set; } = true;
    public bool ShareFc { get; set; } = true;
    public Askers Askers { get; set; } = Askers.Everyone;
    // Offline to everyone, and without a bubble.
    public bool Invisible { get; set; } = false;
    // From before 0.2.51: offline to friends only. Read to hide whoever had it on.
    public bool HideOnline { get; set; } = false;

    // Kept on this PC only; keyed by ident. Notes never leave it. Known gives names to players we asked, blocked or hid.
    public Dictionary<string, string> Notes { get; set; } = [];
    public HashSet<string> Hidden { get; set; } = [];
    public Dictionary<string, KnownPlayer> Known { get; set; } = [];

    // By ident. Replaced when one is added, never mutated in place: the relay thread reads it.
    public Dictionary<string, OwnCharacter> Characters { get; set; } = [];

    // The character logged in, as far as the windows are concerned: also in PvP, where the relay has no session.
    // While nobody is, an empty one that is not kept.
    internal OwnCharacter Me { get; private set; } = new();
    internal string? MyIdent { get; private set; }
    internal string MyName { get; private set; } = "";
    // Goes up with every change, for lists that are only made again when something changed.
    internal int Revision { get; private set; }

    // ident is null after a logout. True when this character has to be asked for its consent now: by itself that happens only once, but at every
    // login for one that agreed to older terms, because Bolla has stopped working for it.
    internal bool Enter(string? ident, string name)
    {
        (MyIdent, MyName) = (ident, name);
        Revision++;
        if (ident is null)
        {
            Me = new();
            return false;
        }
        if (!Characters.TryGetValue(ident, out var me)) Characters = new(Characters) { [ident] = me = new() };
        Me = me;
        if (me.AskedTerms >= OwnCharacter.CurrentTerms) return !me.Agreed && me.AgreedTerms > 0;
        me.AskedTerms = OwnCharacter.CurrentTerms;
        Save();
        return !me.Agreed;
    }

    // Whether the server has something of this character, and whether that includes its profile. Both lag behind the switch until the server has answered.
    internal bool IsStored => MyIdent is { } me && PublishedIdents.Contains(me);
    internal bool IsShown => IsStored && !NotShownIdents.Contains(MyIdent!);

    internal enum Seen { Shared, UntilContinue, Still, NobodyButKept, Nobody, NotFromHereButKept, NotFromHere }

    // Who can see the profile now. Turned off, that takes until the server has answered; isLate: long enough for the player to hear of it.
    // isConnected: the server takes this character as ours, or has nothing of it. Otherwise another PC may share it, and we don't know.
    internal Seen SeenBy(bool isLate, bool isConnected) =>
        Me.ShareProfile ? Seen.Shared
        : IsShown && !Me.DeletionDue && !Me.Agreed ? Seen.UntilContinue // nothing is sent before that
        : IsShown && isLate ? Seen.Still
        : IsStored && !Me.DeletionDue ? isConnected ? Seen.NobodyButKept : Seen.NotFromHereButKept
        : isConnected ? Seen.Nobody : Seen.NotFromHere;

    // As the server last said. False when a deletion that was still due is done with this.
    internal bool SetStored(string ident, bool isStored)
    {
        var isDeleted = !isStored && Characters.GetValueOrDefault(ident) is { DeletionDue: true };
        if (!isDeleted && PublishedIdents.Contains(ident) == isStored && (isStored || !NotShownIdents.Contains(ident))) return true;
        PublishedIdents = [.. PublishedIdents.Where(other => other != ident), .. isStored ? [ident] : Array.Empty<string>()];
        if (!isStored) NotShownIdents = [.. NotShownIdents.Where(other => other != ident)];
        if (isDeleted) Characters[ident].DeletionDue = false;
        Save();
        return !isDeleted;
    }

    internal void SetNotShown(string ident, bool isNotShown)
    {
        if (NotShownIdents.Contains(ident) == isNotShown) return;
        NotShownIdents = [.. NotShownIdents.Where(other => other != ident), .. isNotShown ? [ident] : Array.Empty<string>()];
        Save();
    }

    // With any character of this PC: they don't have to wait for the button again.
    internal bool HasReadTerms => Characters.Values.Any(character => character.Agreed);

    // Called from the relay's thread-pool threads: only reads, and Characters/Profile/PublishedIdents are replaced, never mutated.
    internal RelaySettings RelaySettings(string? ident)
    {
        var characters = Characters;
        var me = ident is null ? null : characters.GetValueOrDefault(ident);
        if (me is not { Agreed: true }) me = new OwnCharacter();
        // For another character it has to wait until this one connects. One that has not answered yet keeps what it has.
        var withdrawn = me.Agreed ? characters.Where(character => character.Value is { Agreed: true, ShareProfile: false } && (me.Online || character.Key == ident))
            .Select(character => character.Key).ToList() : [];
        // The player has asked for it, so it doesn't take their consent to the terms.
        var deleted = characters.Where(character => character.Value is { DeletionDue: true, ShareProfile: false } && (me.Online || character.Key == ident))
            .Select(character => character.Key).ToList();
        return new(ServerUrl, me.Online, me.ShareProfile, Secret, me.Profile, PublishedIdents, withdrawn,
            Invisible, ShareJob, ShareFc, me.Blocked, ShareBubbleStatus, NotShownIdents, deleted, Askers);
    }

    private Task saving = Task.CompletedTask;
    private string? lastSaved;
    private long? saveAt;
    private long saveBy;
    internal Func<long> Clock { get; set; } = () => Environment.TickCount64;

    // Refresh the windows now, but take just one copy after a burst of edits. Continuous changes must not postpone it forever.
    public void Save()
    {
        Revision++;
        var now = Clock();
        if (saveAt is null) saveBy = now + 2000;
        saveAt = Math.Min(now + 500, saveBy);
    }

    internal Task SaveIfDueAsync()
    {
        if (saveAt is { } due && Clock() >= due && saving.IsCompleted) StartSaving();
        return saving;
    }

    // Only the game thread takes a copy. Comparing it and waiting for Dalamud to write it happen off that thread, one at a time.
    private void StartSaving()
    {
        saveAt = null;
        var copy = (Configuration)MemberwiseClone();
        (copy.Notes, copy.Hidden, copy.Known) = (new(Notes), [.. Hidden], new(Known));
        copy.Characters = Characters.ToDictionary(character => character.Key, character => character.Value.Copy());
        saving = Task.Run(() =>
        {
            try
            {
                var json = JsonConvert.SerializeObject(copy);
                if (json == lastSaved) return;
                Plugin.PluginInterface.SavePluginConfig(copy);
                lastSaved = json;
            }
            catch (Exception e)
            {
                Plugin.Log.Error(e, "Could not save the settings");
            }
        });
    }

    internal void FinishSaving()
    {
        saving.Wait();
        // An open note, for example, has already changed the settings but won't call Save until it closes.
        StartSaving();
        saving.Wait();
    }

    // The file can be edited by hand, and a null in it would break every window.
    internal void Repair()
    {
        Secret ??= "";
        BubbleSize = Math.Clamp(BubbleSize, SmallestSize, LargestSize);
        CardSize = Math.Clamp(CardSize, SmallestSize, LargestSize);
        BubbleOpacity = Math.Clamp(BubbleOpacity, 0, 100);
        if (!Enum.IsDefined(Askers)) Askers = Askers.Everyone;
        ServerUrl = BollaServer.Offered(ServerUrl);
        (Invisible, HideOnline) = (Invisible || HideOnline, false);
        PublishedIdents = [.. (PublishedIdents ?? []).Where(ident => ident is not null)];
        NotShownIdents = [.. (NotShownIdents ?? []).Where(ident => ident is not null)];
        (Hidden ??= []).RemoveWhere(ident => ident is null);
        Notes = (Notes ?? []).Where(note => note.Value is not null).ToDictionary();
        Known = (Known ?? []).Where(player => player.Value?.Name is not null).ToDictionary();
        Characters = (Characters ?? []).Where(character => character.Value is not null).ToDictionary();
        // They turned sharing off when that still deleted everything, and the server hasn't done it yet.
        if (Version < 4)
        {
            foreach (var (ident, character) in Characters) character.DeletionDue = !character.ShareProfile && PublishedIdents.Contains(ident);
        }
        Version = CurrentVersion;
        foreach (var character in Characters.Values)
        {
            character.Profile = (character.Profile ?? new()).Normalized();
            character.Presets = Preset.Repaired(character.Presets);
            var taken = new HashSet<string>();
            character.Circles = [.. (character.Circles ?? []).Where(circle => circle is not null).Select(circle => circle.Repaired(taken))];
            (character.Circle ??= []).RemoveWhere(ident => ident is null || taken.Contains(ident));
            character.Blocked = [.. (character.Blocked ?? []).Where(ident => ident is not null)];
            character.FreeCompany = Core.Profile.Normalized(character.FreeCompany);
            character.FriendsOn = (character.FriendsOn ?? []).Where(server => server.Value is not null).ToDictionary();
        }
    }

    internal static Configuration Load()
    {
        var config = Read(out var damaged);
        // Compare with what was loaded, before repairs. A backup still needs to replace the damaged file.
        if (!damaged && config.Secret is { Length: > 0 }) config.lastSaved = JsonConvert.SerializeObject(config);
        config.Repair();
        if (config.Secret.Length == 0)
        {
            // The server accepts [A-Za-z0-9_-]{32,128}; 32 bytes in unpadded base64url is 43 characters.
            config.Secret = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
            config.StartSaving();
        }
        else if (damaged) config.StartSaving();
        return config;
    }

    // damaged: the file was there, but the settings or the secret in it were not.
    private static Configuration Read(out bool damaged)
    {
        damaged = false;
        Configuration? incomplete = null;
        Exception? unreadable = null;
        try
        {
            incomplete = Plugin.PluginInterface.GetPluginConfig() as Configuration;
            if (incomplete is { Secret.Length: > 0 }) return incomplete;
        }
        // Dalamud calls its reader by reflection. A file that another program has open is not damaged, and what it holds is not known.
        catch (Exception e) when ((e is TargetInvocationException ? e.InnerException : e) is not (IOException or UnauthorizedAccessException))
        {
            unreadable = e;
        }
        // Without a file this is the first start, or the player reset the plugin. Then the backup, which Dalamud keeps, must stay out of it.
        var file = Plugin.PluginInterface.ConfigFile;
        if (!file.Exists) return incomplete ?? new();

        damaged = true;
        var backup = ReadBackup(file.FullName);
        // Never overwritten with a new identity: the secret may still be in there.
        if (backup is null && unreadable is not null) throw new InvalidDataException($"{file.Name} can't be read, and there is no backup of it", unreadable);
        Plugin.Log.Warning(backup is null ? "The settings have no key and there is no backup: making a new one" : "The settings are damaged: using Dalamud's backup");
        KeepDamaged(file);
        return backup ?? incomplete ?? new();
    }

    private static Configuration? ReadBackup(string path)
    {
        try
        {
            var text = Plugin.Files.ReadAllTextAsync(path, forceBackup: true).GetAwaiter().GetResult();
            return JsonConvert.DeserializeObject<Configuration>(text) is { Secret.Length: > 0 } config ? config : null;
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not read the backup of the settings");
            return null;
        }
    }

    // In the plugin's own folder, which "Reset plugin data" deletes as well.
    private static void KeepDamaged(FileInfo file)
    {
        try
        {
            file.CopyTo(Path.Combine(Plugin.PluginInterface.ConfigDirectory.FullName, "damaged-settings.json"), overwrite: true);
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not keep a copy of the damaged settings");
        }
    }
}

// What each of the player's own characters has for itself. Another one may belong to someone else who plays on this PC.
[Serializable]
public sealed class OwnCharacter
{
    // Nothing is sent or shown before the player has agreed (18 or over, terms). Raise CurrentTerms to ask everyone again.
    public const int CurrentTerms = 6;
    public int AskedTerms { get; set; } = 0;
    public int AgreedTerms { get; set; } = 0;
    public bool Agreed => AgreedTerms >= CurrentTerms;

    public bool Online { get; set; } = false;
    public bool ShareProfile { get; set; } = false;
    // The player wants everything deleted that the server has of this character, and it hasn't said yet that it is. Only without sharing.
    public bool DeletionDue { get; set; } = false;

    internal void DeleteData()
    {
        (ShareProfile, DeletionDue) = (false, true);
        Circle.Clear();
        foreach (var circle in Circles) circle.Clear();
        FriendsOn.Clear();
        // Instead of agreeing to newer terms: as someone who has never used Bolla, who isn't asked at every login.
        if (!Agreed) (AgreedTerms, Online) = (0, false);
    }

    // Replaced, never mutated in place: the relay thread reads it.
    public Core.Profile Profile { get; set; } = new();
    // Whether the list of connections is closed on the player's own page. Others never know.
    public bool LinksClosed { get; set; } = false;
    // Looks to put on again, kept on this PC only. Loaded: which of them the profile wears, so that a change of its look goes there too; -1 for none.
    public List<Preset> Presets { get; set; } = [];
    public int LoadedPreset { get; set; } = -1;
    // My Circles, kept on this PC only: the Circles in the player's order, and the friends who are there without being in one of them.
    public List<FriendCircle> Circles { get; set; } = [];
    public HashSet<string> Circle { get; set; } = [];

    public bool InCircles(string ident) => Circle.Contains(ident) || CircleOf(ident) is not null;

    public FriendCircle? CircleOf(string ident)
    {
        foreach (var circle in Circles)
        {
            if (circle.Friends.Contains(ident)) return circle;
        }
        return null;
    }

    // What a friend can be put into, always in this order: the Free Company, the other Circles, and null for without one.
    // The Free Company is there from the start, but only becomes a Circle with the first friend.
    public FriendCircle?[] CircleChoices()
    {
        var company = Circles.Find(circle => circle.Icon == FriendCircle.Crest);
        if (company is null && FreeCompany is not null) company = new() { Name = "Free Company", Icon = FriendCircle.Crest };
        FriendCircle?[] others = [.. Circles.Where(circle => circle != company), null];
        return company is null ? others : [company, .. others];
    }

    // Out of the one they were in. Null for without a Circle.
    public void PutInCircle(string ident, FriendCircle? circle)
    {
        if (circle is not null && !Circles.Contains(circle)) Circles.Insert(0, circle);
        LeaveCircles(ident);
        if (circle is null) Circle.Add(ident);
        else circle.Add(ident);
    }

    public bool LeaveCircles(string ident)
    {
        var left = Circle.Remove(ident);
        foreach (var circle in Circles) left |= circle.Remove(ident);
        return left;
    }

    // Its friends stay friends, but are no longer in My Circles.
    public void DeleteCircle(FriendCircle circle) => Circles.Remove(circle);

    // By server address, as each last had them, to notice who is no friend any more. Another server has other friends, and that ends no friendship.
    // The sets are replaced, never mutated in place.
    public Dictionary<string, HashSet<string>> FriendsOn { get; set; } = [];

    // Whoever ended the friendship: they are out of My Circles, and come back as a new friend. False when nothing is new.
    internal bool SetFriends(Uri server, IReadOnlySet<string> friends)
    {
        var before = FriendsOn.GetValueOrDefault(server.AbsoluteUri);
        if (before is not null && friends.SetEquals(before)) return false;
        // The first list since friends are kept here: whoever left before that is still in a Circle.
        if (before is null && server == new Uri(BollaServer.Url)) before = [.. Circle, .. Circles.SelectMany(circle => circle.Friends)];
        FriendsOn[server.AbsoluteUri] = [.. friends];
        // All of several at once: the server lost its data or forgot us. Whoever becomes a friend again then is back where they were.
        if (before is null || (friends.Count == 0 && before.Count > 1)) return true;
        foreach (var ident in before)
        {
            if (!FriendsOn.Values.Any(all => all.Contains(ident))) LeaveCircles(ident);
        }
        return true;
    }

    // By ident, as the server last had them, to block them again when it lost them. Replaced, never mutated in place: the relay thread reads it.
    public List<string> Blocked { get; set; } = [];
    // As the game last told it, for as long as it doesn't after a start.
    public Core.FreeCompany? FreeCompany { get; set; }

    internal OwnCharacter Copy()
    {
        var copy = (OwnCharacter)MemberwiseClone();
        copy.Presets = [.. Presets];
        copy.Circle = [.. Circle];
        copy.Circles = [.. Circles.Select(circle => circle.Copy())];
        copy.FriendsOn = new(FriendsOn);
        return copy;
    }
}

[Serializable]
public sealed class KnownPlayer
{
    public string Name { get; set; } = "";
    public uint World { get; set; }
}
