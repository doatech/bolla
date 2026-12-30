using System;
using System.Collections.Generic;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// State is one of SocialStates, null when they are offline, "" when we can't know. Profile is null when it isn't known, or not yet.
public sealed record ProfileTarget(string Ident, string CharacterName, uint World, uint Job, string? State, Profile? Profile)
{
    internal static ProfileTarget Of(Friend friend, RelayClient relay) =>
        new(friend.Ident, friend.Name, friend.World, friend.Job, friend.Online ? friend.State : null, relay.Lookup(friend.Ident));

    internal static ProfileTarget Of(Person person, RelayClient relay) =>
        new(person.Ident, person.Name, person.World, 0, "", relay.Lookup(person.Ident));
}

// Someone else's profile, in the main window in place of the player's own.
internal sealed class OtherProfile(RelayClient relay, Pictures pictures, PlayerActions actions, Func<IReadOnlyList<Pill>> nearby)
{
    public const float ActionSize = 36f;
    // Longer than someone at the edge of those with a bubble is without one, so that the status doesn't flicker.
    private const long KeepStateMs = 3000;
    private const string Covered = "Another player's profile", Suffix = "'s profile";

    private readonly ProfileView view = new(pictures);
    private Person person = new("", "", 0);
    private SocialSnapshot? social;
    private long seen;
    private Relation relation;
    private float cardBottom;
    private bool toTop;
    // Whether the server has shown us the profile.
    private bool known;
    private readonly WrappedText unknown = new() { Text = "If this player shares a profile, you can only see it when you're near them or friends with them." }, notSharing = new() { Text = "This player isn't sharing their profile right now." };

    public string Ident => person.Ident;
    public Palette Palette => view.Palette;

    // own: the player's colours, which stay while the profile, and so its colours, aren't known.
    public void Show(ProfileTarget target, Theme own)
    {
        toTop = person.Ident != target.Ident;
        person = new Person(target.Ident, target.CharacterName, target.World);
        (view.Job, view.State, social, seen, relation) = (target.Job, target.State, null, Environment.TickCount64, Relation.None);
        var profile = target.Profile;
        known = profile is not null;
        if (profile is null) own.ApplyTo(profile = new Profile());
        Set(profile);
    }

    private void Set(Profile profile)
    {
        view.Fc = profile.Fc;
        view.Set(profile, person.Name, person.World);
    }

    // Before anything is drawn. Changes to the profile show up at once; when its owner is out of reach the last known one stays.
    public void Refresh()
    {
        if (relay.Lookup(person.Ident) is { } latest)
        {
            if (!ReferenceEquals(latest, view.Profile))
            {
                known = true;
                Set(latest);
            }
        }
        else if (known && relay.IsNotSharing(person.Ident))
        {
            // Unlike with someone out of reach, nothing of it stays but the window's colours.
            known = false;
            var empty = new Profile();
            Theme.Of(view.Profile).ApplyTo(empty);
            Set(empty);
        }
        var now = relay.Social;
        if (!ReferenceEquals(now, social))
        {
            social = now;
            var wasFriend = relation == Relation.Friend;
            relation = now.RelationTo(person.Ident);
            if (now.FriendOf(person.Ident) is { } friend)
            {
                view.State = friend.Online ? friend.State : null;
                if (friend.Job != 0) view.Job = friend.Job;
            }
            // Only friends are told, so what we heard last may no longer be so.
            else if (wasFriend) view.State = "";
        }
        if (relation != Relation.Friend) RefreshFromGame();
    }

    // Of anyone else we know what the game shows on them, for as long as they have a bubble.
    private void RefreshFromGame()
    {
        var (pills, now) = (nearby(), Environment.TickCount64);
        for (var i = 0; i < pills.Count; i++)
        {
            if (pills[i].Ident != person.Ident) continue;
            (view.State, view.Job, seen) = (pills[i].State, pills[i].Job, now);
            return;
        }
        if (now - seen > KeepStateMs) view.State = "";
    }

    // Whose profile it is, and the way back. True when that was clicked.
    public bool DrawTitle(in Canvas c, float x, float y, float h, float w)
    {
        var back = c.IconButton("##back", x, y + (h - 34f) / 2f, 34f, Fonts.Icon20, Icons.Back, c.P.HeadQuiet, "Back");
        x += 44f;
        if (ScreenshotMode.Covers(view.Name, person.Name))
        {
            c.Text(Fonts.Heading, x, y, h, c.P.HeadText, Covered);
            return back;
        }
        var face = Fonts.For(view.Name, Fonts.Heading, Fonts.Strong);
        var room = w - 44f - c.Width(face, Suffix);
        c.TextFit(face, x, y, h, c.P.HeadText, view.Name, room);
        c.Text(face, x + MathF.Min(room, c.Width(face, view.Name)), y, h, c.P.HeadText, Suffix);
        return back;
    }

    // From y = 0, below the title. Returns the height it needs.
    public float Draw(in Canvas c, float width)
    {
        if (toTop) ImGui.SetScrollY(0f);
        toTop = false;
        var narrow = OwnProfile.IsNarrow(width);
        var (pad, bleed) = (OwnProfile.Margin(narrow), OwnProfile.Bleed(narrow));
        var column = width - 2f * pad;
        var y = view.DrawBanner(c, pad, 0f, column, OwnProfile.BannerHeight(column));
        y = view.DrawHead(c, pad, y, column, 0f, out _) + 10f;

        if (narrow)
        {
            // No room for both next to each other.
            if (view.Fc is not null)
            {
                view.DrawFreeCompany(c, pad, y, column);
                y += 42f;
            }
            DrawActions(c, pad, y, 5f);
        }
        else
        {
            var actionsWidth = (CanCircle ? 9 : 8) * (ActionSize + 6f) - 6f;
            DrawActions(c, pad + column - actionsWidth, y, 6f);
            view.DrawFreeCompany(c, pad, y, column - actionsWidth - 12f);
        }
        y += ActionSize;
        // A friend's is on its way. While we are not connected, being near them doesn't help.
        if (!known && social is { Loaded: true } && (relation != Relation.Friend || relay.IsNotSharing(person.Ident)))
            return y + 20f + (relation == Relation.Friend ? notSharing : unknown).Draw(c, Fonts.Body, pad, y + 20f, column, 23f, c.P.HeadQuiet) + 24f;
        if (!view.HasAbout && !view.HasLinks) return y + 24f;

        y += 12f;
        // Has to be there before what stands on it, so its height is the last frame's.
        if (c.P.HasCard) c.Rect(pad - bleed, y, column + 2f * bleed, cardBottom - y, c.P.Card, 14f);
        else c.Line(pad, y, column);
        if (view.HasAbout) y = view.DrawAbout(c, pad, y, column) + 16f;
        if (view.HasLinks)
        {
            if (view.HasAbout) c.Line(pad, y, column);
            y = view.DrawLinks(c, pad, y, column) + 14f;
        }
        cardBottom = y;
        return y + 12f;
    }

    // My Circles only have friends.
    private bool CanCircle => social is { Loaded: true } && relation == Relation.Friend;

    private void DrawActions(in Canvas c, float x, float y, float gap)
    {
        var p = c.P;
        var can = social is { Loaded: true };

        bool Button(in Canvas canvas, string id, char icon, string tip, bool danger = false, bool enabled = true, bool marked = false)
        {
            var clicked = canvas.IconButton(id, x, y, ActionSize, Fonts.Icon20, icon, marked ? p.TagText : p.Body, tip,
                marked ? p.TagFill : p.Button, p.ButtonHover, 10f, danger, enabled);
            x += ActionSize + gap;
            return clicked;
        }

        var (icon, tip) = !can ? (Icons.UserPlus, actions.WhyNoFriends()) : relation switch
        {
            Relation.Friend => (Icons.UserCheck, "Friends"),
            Relation.Asked => (Icons.Clock, "Cancel request"),
            Relation.AsksUs => (Icons.UserPlus, "Accept friend request. " + PrivacyText.WhoAsks),
            _ => (Icons.UserPlus, "Add friend"),
        };
        if (Button(c, "##friend", icon, tip, enabled: can && !actions.IsBusy(person.Ident), marked: can && relation == Relation.AsksUs)) Befriend();
        if (CanCircle)
        {
            var inside = actions.InCircles(person.Ident);
            if (Button(c, "##circle", inside ? Icons.HeartMinus : Icons.HeartPlus, inside ? "Remove from My Circles" : "Add to My Circles")) actions.ToggleCircles(person);
        }
        if (Button(c, "##tell", Icons.Chat, "Send a tell")) actions.Tell(person);
        var noInvite = PlayerActions.WhyNoInvite(person);
        if (Button(c, "##invite", Icons.Users, noInvite ?? "Invite to party", enabled: noInvite is null)) actions.Invite(person);
        if (Button(c, "##visit", Icons.House, "Visit house")) actions.VisitHouse(person);
        if (Button(c, "##plate", Icons.Plate, "Adventurer Plate")) actions.ViewPlate(person);
        if (Button(c, "##note", Icons.Note, actions.NoteTip(person.Ident), marked: actions.HasNote(person.Ident))) actions.OpenNote(person);
        if (Button(c, "##block", Icons.Block, can ? "Block" : actions.WhyNoFriends(), danger: true, enabled: can)) actions.AskBlock(person);
        if (Button(c, "##more", Icons.More, "More")) actions.OpenMore(person);
    }

    private void Befriend()
    {
        if (relation == Relation.Friend) actions.AskUnfriend(person);
        else if (relation == Relation.Asked) actions.RemoveFriend(person);
        else actions.AddFriend(person);
    }
}
