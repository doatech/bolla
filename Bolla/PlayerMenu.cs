using System;
using Bolla.Core;
using Bolla.Ui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.Gui.ContextMenu;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace Bolla;

// Bolla's entry in the game's own right-click menu of a player.
internal sealed unsafe class PlayerMenu : IDisposable
{
    // A row of the game's UIColor sheet: light purple.
    private const ushort BadgeColor = 555;

    private readonly RelayClient relay;
    private readonly PlayerActions actions;
    private readonly Func<Session?> session;
    // An open menu keeps its entries when the plugin is unloaded.
    private bool disposed;

    public PlayerMenu(RelayClient relay, PlayerActions actions, Func<Session?> session)
    {
        (this.relay, this.actions, this.session) = (relay, actions, session);
        Plugin.ContextMenu.OnMenuOpened += OnMenuOpened;
    }

    public void Dispose()
    {
        disposed = true;
        Plugin.ContextMenu.OnMenuOpened -= OnMenuOpened;
    }

    // The game may leave the last player's name in menus that are about something else: an item, a minion, a window's title bar.
    private static bool IsOfPlayer(IMenuOpenedArgs args, MenuTargetDefault target)
    {
        var units = RaptureAtkUnitManager.Instance();
        if (units == null || args.EventInterfaces.Contains((nint)(&units->WindowContextMenuHandler))) return false;
        if (ListsPlayers(args.AddonName)) return true;
        // No window: clicked in the world. HUD parts like the target bar start with an underscore.
        return args.AddonName is null or ['_', ..] && target.TargetObject is IPlayerCharacter player
            && player.HomeWorld.RowId == target.TargetHomeWorld.RowId && player.Name.TextValue == target.TargetName;
    }

    private static bool ListsPlayers(string? addon) => addon is "ChatLog" or "_PartyList" or "PartyMemberList" or "FriendList" or "FreeCompany"
        or "LinkShell" or "CrossWorldLinkshell" or "SocialList" or "ContactList" or "ContentMemberList" or "BeginnerChatList" or "LookingForGroup";

    private void OnMenuOpened(IMenuOpenedArgs args)
    {
        // Not while the player has hidden everything from plugins (/xlui).
        if (!Plugin.PluginInterface.UiBuilder.ShouldModifyUi || args.Target is not MenuTargetDefault target || !IsOfPlayer(args, target)) return;
        // Not loaded: not sharing or not connected, so there is nobody to ask.
        if (relay.Social is not { Loaded: true } social || session() is not { } me) return;
        var (name, world) = (target.TargetName, target.TargetHomeWorld.RowId);
        if (!CharacterName.IsValid(name) || GameArt.World(world).Length == 0) return;

        var person = new Person(Ident.ForCharacter(name, world), name, world);
        var relation = social.RelationTo(person.Ident);
        if (person.Ident == me.Ident || relation == Relation.Friend || social.Blocked.Contains(person.Ident)) return;
        var shown = ScreenshotMode.Name(name, "this player");
        var (label, done) = relation switch
        {
            Relation.Asked => ("Cancel Bolla Friend Request", ""),
            Relation.AsksUs => ("Accept Bolla Friend Request", $"You and {shown} are friends now."),
            _ => ("Send Bolla Friend Request", "Friend request sent."),
        };
        args.AddMenuItem(new MenuItem
        {
            Name = label,
            PrefixChar = 'B',
            PrefixColor = BadgeColor,
            IsEnabled = !actions.IsBusy(person.Ident),
            OnClicked = _ =>
            {
                if (disposed) return;
                if (relation == Relation.Asked) actions.RemoveFriend(person, "Request cancelled.");
                else actions.AddFriend(person, done);
            },
        });
    }
}
