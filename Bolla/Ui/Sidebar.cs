using System;
using System.Collections.Generic;
using System.Linq;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The left column of the main window, or a page of its own in a small one: requests and friends. Only the column has room for the player's Circles and for log out.
internal sealed class Sidebar(Configuration config, RelayClient relay, Action<ProfileTarget> show, PlayerActions actions)
{
    public const float Width = 262f;
    // My: the top of "My profile", level with the page next to it.
    private const float X = 13f, My = 53f, FriendRow = 40f, RequestRow = 46f, SearchRow = 42f;

    private SocialSnapshot? social;
    // found: those of the friends whose name has the search in it, all without one.
    private Friend[] friends = [], found = [];
    private string count = "", search = "";
    private bool open = true, toTop;
    // A Circle, with how many are online in it, or below an open one a friend in it.
    private readonly record struct CircleRow(FriendCircle Circle, string Count, Friend? Friend);
    private readonly List<CircleRow> circles = [];
    private (SocialSnapshot? Social, int Revision) circlesOf;
    // On "My profile", which can be next to it, they open and close on their own.
    private readonly HashSet<FriendCircle> openCircles = [];
    private bool circlesOpen = true;
    private float column;
    // Whose profile is open next to the list.
    private string? shown;

    public int Requests => relay.Social.Incoming.Count;

    // Returns true when "My profile" was clicked.
    public bool Draw(in Canvas c, float height, bool profileShown, string? otherShown, Action openSharing)
    {
        shown = otherShown;
        column = Width - 25f;
        var p = c.P;
        DrawBack(c, height);

        var clicked = c.Hit("##my", X, My, column, 48f, out var hovered);
        if (profileShown || hovered) c.Rect(X, My, column, 48f, profileShown ? p.Selected : p.Hover, 11f);
        c.Icon(Fonts.Icon21, Icons.User, 27f, My + 13.5f, p.Text);
        c.Text(Fonts.Strong, 60f, My, 48f, p.Text, "My profile");

        var bottom = height - 104f;
        DrawPeople(c, My + 48f, bottom, openSharing, withCircles: true);
        c.Line(17f, bottom, column - 8f, Palette.Mix(p.Sidebar, p.Text, 0.1));
        // Without a question of our own: the game asks.
        if (NavRow(c, "##logout", X, bottom + 9f, column, Icons.SignOut, "Log out")) GameActions.LogOut();
        if (NavRow(c, "##exit", X, bottom + 49f, column, Icons.Power, "Exit game")) GameActions.ExitGame();
        return clicked;
    }

    // covered: how much of its bottom something lies on.
    public void DrawPage(in Canvas c, float y, float width, float bottom, Action openSharing, float covered = 0f)
    {
        (column, shown) = (width - 2f * X, null);
        DrawPeople(c, y - 4f, bottom, openSharing, covered: covered);
    }

    // "Log out" and "Exit game" behind one button, for the title row of a small window. The game asks before it does either.
    public static void ExitButton(in Canvas c, float x, float y)
    {
        const float width = 180f;
        if (c.IconButton("##leave", x, y, 34f, Fonts.Icon20, Icons.Power, c.P.Quiet, "Log out or exit")) ImGui.OpenPopup("##leaving");
        if (!Popup.Begin("##leaving", c.P, width, 92f, ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), out var box)) return;
        if (box.MenuRow("##logout", 6f, 6f, width - 12f, Icons.SignOut, "Log out"))
        {
            GameActions.LogOut();
            ImGui.CloseCurrentPopup();
        }
        if (box.MenuRow("##exit", 6f, 46f, width - 12f, Icons.Power, "Exit game"))
        {
            GameActions.ExitGame();
            ImGui.CloseCurrentPopup();
        }
        Popup.End();
    }

    private void DrawPeople(in Canvas c, float y, float bottom, Action openSharing, bool withCircles = false, float covered = 0f)
    {
        if (!ReferenceEquals(relay.Social, social)) Refresh(relay.Social);
        withCircles &= social!.Loaded && config.Me.Circles.Count > 0;
        // Leaves room for the friend list's heading, the search and one friend.
        y = DrawRequests(c, y, bottom - 12f - 14f - 44f - SearchRow - FriendRow - (withCircles ? 44f : 0f));
        if (withCircles) y = DrawCircles(c, y + 14f, bottom - 12f);
        DrawFriends(c, y + 14f, bottom - 12f, openSharing, covered);
    }

    public static void DrawBack(in Canvas c, float height)
    {
        c.Rect(1f, 1f, Width - 1f, height - 2f, c.P.Sidebar, 13f, ImDrawFlags.RoundCornersLeft);
        c.Rect(Width - 0f, 1f, 1f, height - 2f, c.P.Line);
    }

    private void Refresh(SocialSnapshot now)
    {
        social = now;
        friends = now.Friends.OrderByDescending(f => f.Online).ThenBy(f => f.Name, StringComparer.Ordinal).ToArray();
        var online = friends.Count(f => f.Online);
        count = $"{online}/{friends.Length}";
        Search();
    }

    private void Search()
    {
        var name = search.Trim();
        found = name.Length == 0 ? friends : [.. friends.Where(friend => friend.Name.Contains(name, StringComparison.OrdinalIgnoreCase))];
    }

    private static bool NavRow(in Canvas c, string id, float x, float y, float w, char icon, string label)
    {
        var clicked = c.Hit(id, x, y, w, 40f, out var hovered);
        if (hovered) c.Rect(x, y, w, 40f, c.P.Hover, 9f);
        c.Icon(Fonts.Icon20, icon, x + 14f, y + 10f, c.P.Text);
        c.Text(Fonts.Body, x + 46f, y, 40f, c.P.Text, label);
        return clicked;
    }

    private float DrawRequests(in Canvas c, float y, float bottom)
    {
        if (social is not { Incoming: { Count: > 0 } incoming }) return y;
        warning.Text = PrivacyText.WhoAsks;
        var top = y + 56f + warning.Height(c, Fonts.Small, column - 28f, 18f);
        // In a low window the requests matter more; the button to accept has it as well.
        var warn = bottom - top >= RequestRow;
        if (!warn) top = y + 50f;
        var height = MathF.Min(MathF.Min(incoming.Count, 3.5f) * RequestRow, bottom - top);
        if (height < RequestRow) return y;
        c.Text(Fonts.Strong, 27f, y + 14f, 36f, c.P.Text, "Friend requests");
        if (warn) warning.Draw(c, Fonts.Small, 27f, y + 48f, column - 28f, 18f, c.P.Quiet);
        var list = c.BeginScroll("##requests", X, top, column + 6f, height);
        for (var i = 0; i < incoming.Count; i++)
        {
            ImGui.PushID(i);
            DrawRequest(list, incoming[i], i * RequestRow);
            ImGui.PopID();
        }
        Canvas.EndScroll(list, incoming.Count * RequestRow);
        return top + height;
    }

    private void DrawRequest(in Canvas c, Person person, float y)
    {
        var width = column - 6f;
        var (min, max) = (c.At(0f, y), c.At(width, y + RequestRow));
        var open = person.Ident == shown;
        if (open || (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, max))) c.Rect(0f, y, width, RequestRow, open ? c.P.Selected : c.P.Hover, 9f);
        if (c.Hit("##who", 0f, y, width - 78f, RequestRow, out _))
            show(ProfileTarget.Of(person, relay));
        if (ScreenshotMode.On)
        {
            c.Cover(14f, y + 3f, 22f, 96f, 11f, c.P.Text);
            c.Cover(14f, y + 23f, 18f, 48f, 9f, c.P.Quiet);
        }
        else
        {
            c.TextFit(Fonts.Body, 14f, y + 3f, 22f, c.P.Text, person.Name, width - 94f);
            c.TextFit(Fonts.Small, 14f, y + 23f, 18f, open ? c.P.Text : c.P.Quiet, GameArt.World(person.World), width - 94f);
        }
        var ready = !actions.IsBusy(person.Ident);
        var hover = Palette.Mix(c.P.Selected, c.P.Text, 0.055);
        if (c.IconButton("##accept", width - 74f, y + 6f, 34f, Fonts.Icon20, Icons.Check, c.P.TagText, "Accept", c.P.TagFill, hover, enabled: ready)) actions.AddFriend(person);
        if (c.IconButton("##decline", width - 36f, y + 6f, 34f, Fonts.Icon20, Icons.X, c.P.Quiet, "Decline", hoverFill: hover, danger: true, enabled: ready)) actions.RemoveFriend(person);
    }

    private void ArrangeCircles()
    {
        circlesOf = (social, config.Revision);
        circles.Clear();
        foreach (var circle in config.Me.Circles)
        {
            var inside = circle.Arranged(social!.Friends);
            circles.Add(new(circle, $"{inside.Count(friend => friend.Online)}/{inside.Count}", null));
            if (openCircles.Contains(circle)) circles.AddRange(inside.Select(friend => new CircleRow(circle, "", friend)));
        }
    }

    // At most half of the room, unless the friends below need less than the other half. Returns the bottom.
    private float DrawCircles(in Canvas c, float y, float bottom)
    {
        if (circlesOf != (social, config.Revision)) ArrangeCircles();
        if (Heading(c, "##circles", y, "Circles", "", circlesOpen)) circlesOpen = !circlesOpen;
        // The next heading keeps its distance from the line above it, which this one doesn't need.
        var end = y + 44f - 14f;
        if (!circlesOpen) return end;
        y += 44f;
        var room = bottom - y - 14f - 44f;
        if (open) room = MathF.Min(MathF.Max(room / 2f, room - SearchRow - friends.Length * FriendRow), room - SearchRow - FriendRow);
        var height = MathF.Min(room, circles.Count * FriendRow);
        if (height < FriendRow) return end;

        FriendCircle? clicked = null;
        var list = c.BeginScroll("##circlelist", X, y, column + 6f, height);
        var first = Math.Max(0, (int)(ImGui.GetScrollY() / c.S / FriendRow));
        var last = Math.Min(circles.Count, first + (int)(height / FriendRow) + 2);
        for (var i = first; i < last; i++)
        {
            ImGui.PushID(i);
            var (circle, inside, friend) = circles[i];
            var rowY = i * FriendRow;
            if (friend is not null) DrawFriendRow(list, friend, 12f, rowY);
            else
            {
                var width = column - 6f;
                if (list.Hit("##circle", 0f, rowY, width, FriendRow, out var hovered)) clicked = circle;
                if (hovered) list.Rect(0f, rowY, width, FriendRow, c.P.Hover, 9f);
                Widgets.CircleIcon(list, 9f, rowY + 6f, circle.Icon, config.Me.FreeCompany?.Crest);
                var numbers = c.Width(Fonts.Small, inside);
                list.TextFit(Fonts.For(circle.Name, Fonts.Medium, Fonts.Body), 46f, rowY, FriendRow, c.P.Text, circle.Name, width - 46f - 38f - numbers);
                list.Text(Fonts.Small, width - 30f - numbers, rowY, FriendRow, c.P.Quiet, inside);
                list.Icon(Fonts.Icon17, openCircles.Contains(circle) ? Icons.CaretDown : Icons.CaretRight, width - 23f, rowY + 11.5f, c.P.Quiet);
            }
            ImGui.PopID();
        }
        Canvas.EndScroll(list, circles.Count * FriendRow);
        if (clicked is not null)
        {
            if (!openCircles.Remove(clicked)) openCircles.Add(clicked);
            ArrangeCircles();
        }
        return y + height;
    }

    // Returns true when it was clicked, which opens or closes what is below it.
    private bool Heading(in Canvas c, string id, float y, string title, string beside, bool isOpen)
    {
        var clicked = c.Hit(id, X, y, column, 40f, out var hovered);
        if (hovered) c.Rect(X, y, column, 40f, c.P.Hover, 9f);
        c.Text(Fonts.Strong, 27f, y, 40f, c.P.Text, title);
        c.Text(Fonts.Small, 35f + c.Width(Fonts.Strong, title), y, 41f, c.P.Quiet, beside);
        c.Icon(Fonts.Icon17, isOpen ? Icons.CaretDown : Icons.CaretRight, X + column - 29f, y + 11.5f, c.P.Quiet);
        return clicked;
    }

    private void DrawFriendRow(in Canvas list, Friend friend, float indent, float y)
    {
        var width = column - 6f;
        if (list.Hit("##friend", 0f, y, width, FriendRow, out var hovered)) show(ProfileTarget.Of(friend, relay));
        var selected = friend.Ident == shown;
        if (selected || hovered) list.Rect(0f, y, width, FriendRow, selected ? list.P.Selected : list.P.Hover, 9f);
        DrawFriend(list, friend, 14f + indent, y, FriendRow, Fonts.Body, width - 72f - indent, selected);
        if (hovered) list.Tip(Canvas.StateName(friend.Online ? friend.State : null));
    }

    private void DrawFriends(in Canvas c, float y, float bottom, Action openSharing, float covered)
    {
        if (social is not { Loaded: true })
        {
            DrawNoFriends(c, y, openSharing);
            return;
        }
        if (friends.Length == 0)
        {
            DrawHint(c, y, "Your friend list is empty\n\nRight-click another player to add them. If they don't use Bolla yet, they'll see your request when they install it and share a profile.");
            return;
        }

        if (Heading(c, "##friends", y, "Friends", count, open)) open = !open;
        y += 44f;
        if (!open || bottom - y < SearchRow + FriendRow) return;

        DrawSearch(c, y);
        y += SearchRow;
        if (found.Length == 0)
        {
            DrawHint(c, y, "Nobody found");
            return;
        }

        if (toTop) ImGuiP.SetNextWindowScroll(System.Numerics.Vector2.Zero);
        var list = c.BeginScroll("##list", X, y, column + 6f, bottom - y);
        toTop = false;
        // Only the rows in view: the list can hold hundreds.
        var first = Math.Max(0, (int)(ImGui.GetScrollY() / c.S / FriendRow));
        var last = Math.Min(found.Length, first + (int)((bottom - y) / FriendRow) + 2);
        for (var i = first; i < last; i++)
        {
            ImGui.PushID(i);
            DrawFriendRow(list, found[i], 0f, i * FriendRow);
            ImGui.PopID();
        }
        Canvas.EndScroll(list, found.Length * FriendRow + covered);
    }

    private void DrawSearch(in Canvas c, float y)
    {
        var filled = search.Length > 0;
        var changed = c.Input("##search", X, y, column - 6f - (filled ? 38f : 0f), 34f, ref search, "Search", covered: ScreenshotMode.On);
        if (filled && c.IconButton("##clear", X + column - 40f, y, 34f, Fonts.Icon17, Icons.X, c.P.Quiet, "Clear")) (search, changed) = ("", true);
        if (!changed) return;
        toTop = true;
        Search();
    }

    public const float CoveredName = 96f;

    // Presence, job and name, as in the friend list and in My Circles.
    public static void DrawFriend(in Canvas c, Friend friend, float x, float y, float h, Face face, float nameWidth, bool selected = false)
    {
        c.Presence(friend.Online ? friend.State : null, x, y + (h - 18f) / 2f);
        if (GameArt.Job(friend.Job) is { } job)
        {
            var min = c.At(x + 23f, y + (h - 19f) / 2f);
            c.Dl.AddImage(job.Handle, min, min + new System.Numerics.Vector2(19f, 19f) * c.S);
        }
        // On the selected row's colour only Text is sure to be readable.
        var ink = friend.Online || selected ? c.P.Text : c.P.Quiet;
        if (ScreenshotMode.On) c.Cover(x + 48f, y, h, CoveredName, 11f, ink);
        else c.TextFit(face, x + 48f, y, h, ink, friend.Name, nameWidth);
    }

    private void DrawNoFriends(in Canvas c, float y, Action openSharing)
    {
        // Friends stay while sharing is off.
        var share = config.Me.ShareProfile || config.IsStored;
        if (share && config.Me.Online)
        {
            DrawHint(c, y, actions.WhyNoFriends());
            return;
        }
        if (!share) DrawHint(c, y, "Share first to add friends.");
        if (c.TextButton("##share", 27f, y + (share ? 8f : 40f), share ? "Connect" : "Share my profile")) openSharing();
    }

    private readonly WrappedText hint = new(), warning = new();

    private void DrawHint(in Canvas c, float y, string text)
    {
        hint.Text = text;
        hint.Draw(c, Fonts.Body, 27f, y + 8f, column - 28f, 21f, c.P.Quiet);
    }
}
