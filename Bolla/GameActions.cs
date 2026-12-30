using System;
using System.Linq;
using System.Text;
using Bolla.Core;
using Bolla.Ui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Client.UI.Shell;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;

namespace Bolla;

// Things done in the game for a player, only ever from a click, and what the game knows about one. An action returns null when done, or what to tell the player.
// Names may come from the server, so they are checked before the game sees them. The calls themselves run on the next
// framework tick: we are asked from inside a draw, where the game does not expect them.
public static unsafe class GameActions
{
    private const string NotReady = "You can't do that right now.";

    // Switches the chat to a tell to them; nothing is sent.
    public static string? SendTell(string name, uint world)
    {
        if (Target(name, world, out var worldName) is { } problem) return problem;
        Run(() => Command($"/tell {name}@{worldName}"));
        return null;
    }

    public static string? Invite(string name, uint world)
    {
        if (Target(name, world, out _) is { } problem) return problem;
        if (WhyNoInvite(name, world) is { } reason) return $"{reason}.";
        var here = Plugin.PlayerState.CurrentWorld.RowId;
        var nearby = Nearby(name, world) is not null;
        var gameFriend = GameFriend(name, world);
        // By name the game only finds players on the world we are on; anyone else needs the id from the in-game friend list.
        // Someone next to us is here whatever the list says: it can be out of date.
        if (!nearby && gameFriend is { } friend && friend.CurrentWorld != 0 && friend.CurrentWorld != here)
        {
            Run(() =>
            {
                var proxy = InfoProxyPartyInvite.Instance();
                if (proxy != null) proxy->InviteToPartyContentId(friend.ContentId, 0);
            });
            return null;
        }
        if (gameFriend is null && !nearby && world != here)
            return "You're too far away for this, so walk up to them first. If you're also friends in the game itself, you can open your in-game friend list once and try again instead.";
        Run(() =>
        {
            var proxy = InfoProxyPartyInvite.Instance();
            if (proxy != null) proxy->InviteToParty(gameFriend?.ContentId ?? 0, name, (ushort)world);
        });
        return null;
    }

    // Why the game would refuse an invite, null when it may work. Asked for every invite button on screen in every frame, so it only
    // compares what the game holds in memory: at most eight members, and no text is copied.
    public static string? WhyNoInvite(string name, uint world)
    {
        string? problem = null;
        try
        {
            if (!partyFailed) problem = PartyProblem(name, world);
        }
        catch (Exception e)
        {
            // What a game patch or an update of the client structs removed throws; the button then works as if there were no party.
            partyFailed = true;
            Plugin.Log.Error(e, "Could not read the party");
        }
        return problem == InParty || !GameState.InDuty ? problem : "No invite during duty";
    }

    private const string InParty = "Already in your party";
    private const int PartySize = 8;
    private static bool partyFailed;

    // A cross-world party is kept apart from a normal one, which stays empty meanwhile. In a duty both can be filled.
    private static string? PartyProblem(string name, uint world)
    {
        int count = 0, crossCount = InfoProxyCrossRealm.IsCrossRealmParty() ? Math.Min((int)InfoProxyCrossRealm.GetPartyMemberCount(), PartySize) : 0;
        var othersLead = crossCount > 0 && !InfoProxyCrossRealm.IsLocalPlayerPartyLeader();
        for (var i = 0; i < crossCount; i++)
        {
            var member = InfoProxyCrossRealm.GetGroupMember((uint)i);
            if (member != null && (ushort)member->HomeWorld == world && IsNamed(member->Name, name)) return InParty;
        }

        var groups = GroupManager.Instance();
        if (groups != null)
        {
            ref var party = ref groups->MainGroup;
            count = Math.Min((int)party.MemberCount, PartySize);
            for (var i = 0; i < count; i++)
            {
                ref var member = ref party.PartyMembers[i];
                if (member.HomeWorld == world && IsNamed(member.Name, name)) return InParty;
            }
            if (crossCount == 0 && party.PartyLeaderIndex < count)
                othersLead = party.PartyMembers[(int)party.PartyLeaderIndex].ContentId is not 0 and var leader && leader != Plugin.PlayerState.ContentId;
        }

        return Math.Max(count, crossCount) >= PartySize ? "Your party is full" : othersLead ? "Only the party leader can invite" : null;
    }

    // The game's text ends at the first zero. Names that pass CharacterName are plain letters.
    private static bool IsNamed(ReadOnlySpan<byte> member, string name) =>
        member.Length > name.Length && member[name.Length] == 0 && Ascii.Equals(member[..name.Length], name);

    // Closes the teleport window if it is open for them, otherwise opens it.
    public static string? VisitHouse(string name, uint world)
    {
        if (Target(name, world, out var worldName) is { } problem) return problem;
        // One that is open can be closed from anywhere.
        if (lastHouse == (name, world) && IsHouseOpen())
        {
            Run(() =>
            {
                var window = OpenWindow(HouseWindow);
                if (window != null) window->Close(true);
                lastHouse = default;
            });
            return null;
        }
        if (GameFriend(name, world) is not { } friend)
            return "This only works for people you're friends with in the game itself. If you are, open your in-game friend list once and try again.";
        if (Plugin.PlayerState.CurrentWorld.RowId != world) return $"You need to travel to {worldName} first to visit their house.";
        Run(() =>
        {
            var agent = AgentFriendlist.Instance();
            if (agent == null) return;
            agent->OpenFriendEstateTeleportation(friend.ContentId);
            lastHouse = (name, world);
        });
        return null;
    }

    // Whose house was asked for here last. We can't read that from the window itself.
    private static (string Name, uint World) lastHouse;
    private const string HouseWindow = "TeleportHousingFriend", PlateWindow = "CharaCard";

    private static bool IsHouseOpen()
    {
        try
        {
            return OpenWindow(HouseWindow) != null;
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not see if the teleport window is open");
            return false;
        }
    }

    // Closes the plate if it is open. Otherwise the game asks its server for it, and says so itself when there is none or its owner keeps it private.
    public static string? ViewPlate(string name, uint world)
    {
        if (Target(name, world, out _) is { } problem) return problem;
        if (Plugin.ClientState.IsPvP) return NotReady;
        // What the player changed would be lost, no matter whose plate this is about.
        if (IsEditingPlate(IsMe(name, world))) return "You're still editing your own Adventurer Plate, so finish that first and try again.";
        var friendId = GameFriend(name, world)?.ContentId ?? 0;
        // One that is open can be closed from anywhere.
        if (IsPlateOpen(name, world, friendId))
        {
            // As the window's own close button does.
            Run(() =>
            {
                var window = OpenWindow(PlateWindow);
                if (window != null) window->Close(true);
                lastPlate = default;
            });
            return null;
        }
        if (friendId == 0 && Nearby(name, world) is null)
            return "You're too far away for this, so walk up to them first. If you're also friends in the game itself, you can open your in-game friend list once and try again instead.";
        Run(() =>
        {
            var agent = AgentCharaCard.Instance();
            if (agent == null) return;
            if (friendId != 0) agent->OpenCharaCard(friendId);
            else if (Nearby(name, world) is { } player) agent->OpenCharaCard((GameObject*)player.Address);
            else return;
            lastPlate = (name, world);
        });
        return null;
    }

    // Whose plate was asked for here last.
    private static (string Name, uint World) lastPlate;

    private static AtkUnitBase* OpenWindow(string name)
    {
        var window = (AtkUnitBase*)Plugin.GameGui.GetAddonByName(name).Address;
        return window != null && window->IsVisible ? window : null;
    }

    // The game would only close such a plate to open it again. A player can also open one in the game, so what it says about the plate
    // decides. What was opened here last does when that can't be told.
    private static bool IsPlateOpen(string name, uint world, ulong friendId)
    {
        try
        {
            if (OpenWindow(PlateWindow) == null) return false;
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not see if a plate is open");
            return false;
        }
        try
        {
            if (ReadsPlateOf(name, friendId != 0 ? friendId : ContentIdOf(Nearby(name, world))) is { } same) return same;
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not see whose plate is open");
        }
        return lastPlate == (name, world);
    }

    // These are on their own, because a field that an update of the client structs removed keeps the whole method from running.
    // Null when it can't be told.
    private static bool? ReadsPlateOf(string name, ulong contentId)
    {
        var agent = AgentCharaCard.Instance();
        if (agent == null || agent->Data == null) return null;
        var (id, written) = (agent->Data->ContentId, agent->Data->Name.ToString());
        if (id != 0 && id == contentId) return true;
        if (id == 0) return written == name ? true : null;
        // Someone else's says so twice.
        if (CharacterName.IsValid(written) && written != name) return false;
        return contentId == 0 && written == name ? true : null;
    }

    private static bool IsMe(string name, uint world) =>
        Plugin.ObjectTable.LocalPlayer is { } me && me.HomeWorld.RowId == world && me.Name.TextValue == name;

    private static ulong ContentIdOf(IPlayerCharacter? player) => player is null ? 0 : ((Character*)player.Address)->ContentId;

    // The small menu that leads to the editors has nothing to lose. The number may stay after a window is gone.
    // Unknown: what to say when it can't be told.
    private static bool IsEditingPlate(bool unknown)
    {
        try
        {
            return ReadsEditor();
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not see if a plate is being edited");
            return unknown;
        }
    }

    private static bool ReadsEditor()
    {
        var agent = AgentCharaCard.Instance();
        if (agent == null || agent->Data == null || agent->Data->EditAddonId is not (var id and > 0 and <= ushort.MaxValue)) return false;
        var editor = RaptureAtkUnitManager.Instance()->GetAddonById((ushort)id);
        return editor != null && editor->IsVisible && editor->NameString != "CharaCardEditMenu";
    }

    // state: as in SocialStates.Commands. Only ever on the player's click.
    public static void SetStatus(string state) => Run(() =>
    {
        foreach (var command in SocialStates.Commands(state, Statuses()).ToList()) Command(command);
    });

    private static ulong Statuses()
    {
        var shown = Plugin.ObjectTable.LocalPlayer is { } me ? NearbyPlayers.Shown(me) : 0;
        try
        {
            return shown | NearbyPlayers.OwnStatusFlags();
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not read the own statuses");
            return shown;
        }
    }

    // The game's own commands: they ask for confirmation, and refuse by themselves when it isn't allowed.
    public static void LogOut() => Run(() => Command("/logout"));
    public static void ExitGame() => Run(() => Command("/shutdown"));

    // Only ever a fixed command, or one with a name that passed Target.
    private static void Command(string text)
    {
        var shell = RaptureShellModule.Instance();
        var ui = UIModule.Instance();
        if (shell == null || ui == null) return;
        var command = Utf8String.FromString(text);
        if (command == null) return;
        shell->ExecuteCommandInner(command, ui);
        command->Dtor(true);
    }

    // Not on a loading screen, where there is no character but the windows can still be clicked.
    private static bool IsReady() =>
        Plugin.ClientState.IsLoggedIn && Plugin.PlayerState.IsLoaded && Plugin.ObjectTable.LocalPlayer is not null
        && !GameState.ChangingArea;

    private static void Run(System.Action action) => _ = Plugin.Framework.RunOnTick(() =>
    {
        // A zone change or logout may have come between the click and this tick.
        if (!IsReady()) return;
        try
        {
            action();
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "A game action failed");
        }
    });

    private static string? Target(string name, uint world, out string worldName)
    {
        worldName = "";
        if (!IsReady()) return NotReady;
        if (!CharacterName.IsValid(name)) return "The game won't accept this player's name.";
        if (world is 0 or > ushort.MaxValue || !Plugin.Data.GetExcelSheet<World>().TryGetRow(world, out var row)) return "Bolla doesn't know this player's home world.";
        worldName = row.Name.ExtractText();
        return worldName.Length > 0 ? null : "Bolla doesn't know this player's home world.";
    }

    private static IPlayerCharacter? Nearby(string name, uint world) =>
        Plugin.ObjectTable.PlayerObjects.OfType<IPlayerCharacter>().FirstOrDefault(pc => pc.HomeWorld.RowId == world && pc.Name.TextValue == name);

    private readonly record struct ListedFriend(ulong ContentId, uint CurrentWorld);

    private static ListedFriend? GameFriend(string name, uint world)
    {
        try
        {
            return FindGameFriend(name, world);
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "Could not read the in-game friend list");
            return null;
        }
    }

    private static ListedFriend? FindGameFriend(string name, uint world)
    {
        var list = InfoProxyFriendList.Instance();
        if (list == null) return null;
        var count = Math.Min(list->InfoProxyCommonList.EntryCount, 200u);
        for (var i = 0u; i < count; i++)
        {
            var entry = list->InfoProxyCommonList.GetEntry(i);
            // 32 marks a request that is not accepted yet.
            if (entry == null || entry->ContentId == 0 || (entry->ExtraFlags & 32) != 0) continue;
            if (entry->HomeWorld == world && entry->NameString == name) return new ListedFriend(entry->ContentId, entry->CurrentWorld);
        }
        return null;
    }
}
