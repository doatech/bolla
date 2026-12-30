using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// "My Circles": the player's own groups of friends. Kept on this PC, nobody else sees them.
internal sealed class Circles(Configuration config, RelayClient relay, Action<ProfileTarget> show, PlayerActions actions)
{
    private const float RowHeight = ProfileView.RowHeight, HeaderHeight = 46f, LabelHeight = 34f, CreateHeight = 44f, Grip = Dragging.Grip;
    // How fast the highlight comes and goes, and how long the light on whoever was dropped takes to fade.
    private const float HighlightTime = 0.08f, GlowTime = 1.1f;

    // Circle null: those without one, or, as the last part while editing, the friends who are not in My Circles (Rest).
    private sealed record Part(FriendCircle? Circle, bool Rest, List<Friend> Friends);

    private SocialSnapshot? social;
    private int revision = -1;
    private List<Part> parts = [];
    private bool editing;

    // What is being dragged: a Friend or a FriendCircle. grabbed: how far below its top the mouse took it.
    private object? dragged;
    private float grabbed;
    // The Circle the dragged friend was taken from, null for none, its order then, and whether they were in My Circles at all.
    private (FriendCircle? Circle, List<string>? Order, bool Inside) origin;
    // By FriendCircle, ident, or one of the names below.
    private readonly Dragging places = new();
    private const string WithoutKey = "without", CreateKey = "create", RestKey = "rest", TopKey = "top", BottomKey = "bottom";
    // The part that gets the dragged friend, by its key in places, and how much of its highlight is there: it fades out once they are let go.
    private object? target;
    private float highlight;
    // Who was just dropped in a new place, by ident, or the closed Circle they are in.
    private (object? Key, double At) dropped;
    // Just made: its name can be typed at once.
    private FriendCircle? named;
    private FriendCircle? deleting;
    private bool asking;
    private Vector2 anchorMin, anchorMax;
    private readonly WrappedText question = new();

    public bool Shown
    {
        get
        {
            Refresh();
            // Without the friend list every Circle would look empty.
            return social!.Loaded && parts.Count > 0;
        }
    }

    public bool CanStart => !Shown && social!.Friends.Count > 0;

    public void Edit() => (editing, social) = (true, null);

    private void Done()
    {
        (editing, social, dragged, named, target) = (false, null, null, null, null);
        places.Clear();
        config.Save();
    }

    private void Refresh()
    {
        var now = relay.Social;
        if (ReferenceEquals(now, social) && revision == config.Revision) return;
        (social, revision) = (now, config.Revision);
        Arrange();
    }

    private void Arrange()
    {
        var me = config.Me;
        parts = [.. me.Circles.Select(circle => new Part(circle, false, circle.Arranged(social!.Friends)))];
        var without = new Part(null, false, Those(friend => me.Circle.Contains(friend.Ident)));
        if (editing || without.Friends.Count > 0) parts.Add(without);
        if (editing) parts.Add(new Part(null, true, Those(friend => !me.InCircles(friend.Ident))));

        List<Friend> Those(Func<Friend, bool> which) =>
            [.. social!.Friends.Where(which).OrderByDescending(friend => friend.Online).ThenBy(friend => friend.Name, StringComparer.Ordinal)];
    }

    // y is the line above. Returns the bottom.
    public float Draw(in Canvas c, float x, float y, float w)
    {
        c.Text(Fonts.Heading, x, y + 15f, 32f, c.P.Text, "My Circles");
        if (editing)
        {
            if (c.TextButton("##circledone", x + w - c.TextButtonWidth("Done"), y + 15f, "Done")) Done();
        }
        else if (c.IconButton("##circles", x + w - 34f, y + 14f, 34f, Fonts.Icon19, Icons.Pencil, c.P.Quiet, "Edit"))
        {
            Edit();
        }
        Refresh();

        var top = y + 51f;
        var list = c.From(x - 10f, top);
        if (dragged is not null) Drag(list);
        var bottom = DrawParts(list, w + 10f);
        DrawDeleting(c);
        return top + bottom + 16f;
    }

    // Everything at its place, or on the way there. What is dragged comes last, in front of the rest.
    private float DrawParts(in Canvas c, float w)
    {
        DrawHighlight(c, w);
        var y = 0f;
        var created = false;
        for (var i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            if (part.Rest)
            {
                // Below My Circles, above those who can still be put there.
                y = DrawCreate(c, y, w);
                created = true;
            }
            y = DrawPart(c, part, y, w);
        }
        if (!created) y = DrawCreate(c, y, w);
        if (dragged is FriendCircle circle) DrawDraggedCircle(c, circle, w);
        else if (dragged is Friend friend) DrawFriend(c, friend, places[friend.Ident], w, false);
        return y;
    }

    // Behind the one place where the dragged friend lands. It slides along with the rows that make room.
    private void DrawHighlight(in Canvas c, float w)
    {
        var held = dragged as Friend;
        if (held is null && target is null) return;
        var top = 0f;
        foreach (var part in parts)
        {
            if (part.Rest) top += CreateHeight;
            var bottom = top + HeightOf(part);
            if (held is null ? KeyOf(part) == target : part.Friends.Contains(held))
            {
                if (target is null) highlight = 0f;
                target = KeyOf(part);
                var to = held is null ? 0f : 1f;
                highlight = Dragging.Reduced ? to : to + (highlight - to) * MathF.Exp(-ImGui.GetIO().DeltaTime / HighlightTime);
                if (held is null && highlight < 0.02f) break;
                var (from, end) = (places.Slide(TopKey, top), places.Slide(BottomKey, bottom));
                var colour = c.P.OnCard(c.P.Accent);
                c.Rect(0f, from, w, end - from, colour, 9f, alpha: 0.09f * highlight);
                c.Border(0f, from, w, end - from, colour, 9f, 1.5f, 0.75f * highlight);
                return;
            }
            top = bottom;
        }
        target = null;
    }

    // The soft light on whoever was just dropped.
    private void DrawGlow(in Canvas c, float y, float height, float w)
    {
        var part = (float)(ImGui.GetTime() - dropped.At) / GlowTime;
        if (part >= 1f)
        {
            dropped = default;
            return;
        }
        c.Rect(0f, y, w, height, c.P.OnCard(c.P.Accent), 9f, alpha: 0.17f * (Dragging.Reduced ? 1f : 1f - Ease.InOut(part)));
    }

    private float DrawPart(in Canvas c, Part part, float y, float w)
    {
        if (part.Circle is { } circle)
        {
            var at = circle == dragged ? y : Slide(circle, y);
            if (circle != dragged && IsVisible(c, at, HeaderHeight, w)) DrawHeader(c, part, circle, at, w);
            else if (circle == named) ImGui.SetScrollFromPosY(c.At(0f, at).Y - ImGui.GetWindowPos().Y);
            y += HeaderHeight;
            if (!circle.Open) return y + RowsOf(part);
            if (part.Friends.Count == 0 && circle != dragged)
            {
                c.Text(Fonts.Body, Indent(true) + 10f, at + HeaderHeight, RowHeight, c.P.Quiet, editing ? "Drag friends here" : "Nobody yet");
            }
            if (part.Friends.Count == 0) return y + RowHeight;
        }
        else if (part.Rest || editing || config.Me.Circles.Count > 0)
        {
            if (part.Friends.Count == 0 && !editing) return y;
            var at = Slide(KeyOf(part), y);
            c.Text(Fonts.Tag, 10f, at + 4f, LabelHeight - 4f, c.P.Quiet, part.Rest ? "Other friends" : "No Circle");
            y += LabelHeight;
        }
        var bottom = part.Circle is null ? y + part.Friends.Count * RowHeight : y + RowsOf(part);
        var moves = part.Circle is not null && part.Circle == dragged;
        foreach (var friend in part.Friends)
        {
            if (!ReferenceEquals(friend, dragged) && !moves) DrawFriend(c, friend, Slide(friend.Ident, y), w, part.Circle is not null);
            y += RowHeight;
        }
        return bottom;
    }

    private float DrawCreate(in Canvas c, float y, float w)
    {
        var at = Slide(CreateKey, y);
        if (IsVisible(c, at, CreateHeight, w) && c.QuietButton("##create", 14f, at + 6f, Icons.Plus, "Create Circle", c.P.Quiet))
        {
            named = new FriendCircle { Name = "New Circle" };
            config.Me.Circles.Add(named);
            config.Save();
            Edit();
        }
        return y + CreateHeight;
    }

    private static bool IsVisible(in Canvas c, float y, float height, float w) => ImGui.IsRectVisible(c.At(0f, y), c.At(w, y + height));

    private float Indent(bool inCircle) => editing ? Grip : inCircle ? 12f : 0f;

    // Only while editing.
    private float Slide(object key, float to) => editing ? places.Slide(key, to) : to;

    private void DrawHeader(in Canvas c, Part part, FriendCircle circle, float y, float w)
    {
        ImGui.PushID(RuntimeHelpers.GetHashCode(circle));
        if (dropped.Key == circle) DrawGlow(c, y, HeaderHeight, w);
        if (editing) DrawHeaderEditor(c, part, circle, y, w);
        else
        {
            if (c.Hit("##open", 0f, y, w, HeaderHeight, out var hovered)) Toggle(circle);
            if (hovered) c.Rect(0f, y, w, HeaderHeight, c.P.Hover, 9f);
            Widgets.CircleIcon(c, 10f, y + 9f, circle.Icon, config.Me.FreeCompany?.Crest);
            c.TextFit(Fonts.Strong, 48f, y, HeaderHeight, c.P.Text, circle.Name, w - 130f);
            Span<char> count = stackalloc char[8];
            count.TryWrite($"{part.Friends.Count}", out var length);
            c.Text(Fonts.Tag, w - 40f - c.Width(Fonts.Tag, count[..length]), y, HeaderHeight, c.P.Quiet, count[..length]);
            c.Icon(Fonts.Icon17, circle.Open ? Icons.CaretUp : Icons.CaretDown, w - 27f, y + (HeaderHeight - 17f) / 2f, c.P.Quiet);
        }
        ImGui.PopID();
    }

    private void Toggle(FriendCircle circle)
    {
        circle.Open = !circle.Open;
        config.Save();
    }

    private void DrawHeaderEditor(in Canvas c, Part part, FriendCircle circle, float y, float w)
    {
        DrawGrip(c, circle, y, HeaderHeight);
        var icon = circle.Icon;
        if (EmojiPicker.Symbol(c, Grip, y + 6f, ref icon, config.Me.FreeCompany?.Crest))
        {
            circle.Icon = icon;
            config.Save();
        }
        var name = circle.Name;
        if (named == circle)
        {
            ImGui.SetKeyboardFocusHere();
            named = null;
        }
        if (c.Input("##name", Grip + 42f, y + 7f, MathF.Min(300f, w - Grip - 42f - 82f), 32f, ref name, "Name")) circle.Name = FriendCircle.Cut(name);
        if (ImGui.IsItemDeactivatedAfterEdit()) config.Save();
        if (c.IconButton("##delete", w - 76f, y + 6f, 34f, Fonts.Icon19, Icons.Trash, c.P.Quiet, "Delete", danger: true))
        {
            if (circle.Friends.Count == 0) Delete(circle);
            else
            {
                (deleting, asking) = (circle, true);
                (anchorMin, anchorMax) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
                question.Text = $"Do you want to delete the Circle \"{circle.Name}\"? The friends in it will stay your friends.";
            }
        }
        if (c.IconButton("##open", w - 38f, y + 6f, 34f, Fonts.Icon17, circle.Open ? Icons.CaretUp : Icons.CaretDown, c.P.Quiet, circle.Open ? "Close" : "Open")) Toggle(circle);
    }

    private void DrawGrip(in Canvas c, object what, float y, float height)
    {
        if (!Dragging.DrawGrip(c, y, height, what == dragged)) return;
        (dragged, grabbed) = (what, (ImGui.GetMousePos().Y - c.At(0f, y).Y) / c.S);
        places[Key(what)] = y;
        var circle = what is Friend friend ? config.Me.CircleOf(friend.Ident) : null;
        origin = (circle, circle?.Copy().Order, what is Friend taken && config.Me.InCircles(taken.Ident));
    }

    private static object Key(object what) => what is Friend friend ? friend.Ident : what;

    private static object KeyOf(Part part) => part.Circle ?? (object)(part.Rest ? RestKey : WithoutKey);

    // Whatever the mouse is over takes it in at once, and the rest gives way.
    private void Drag(in Canvas c)
    {
        // The friend list was loaded again meanwhile.
        if (dragged is Friend old) dragged = social!.Friends.FirstOrDefault(friend => friend.Ident == old.Ident);
        var gone = dragged is null || places.IsGone(Key(dragged));
        // Let go, or not drawn for a while.
        if (dragged is null || gone || !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            if (gone) target = null;
            else if (dragged is Friend held && IsElsewhere(held.Ident))
                dropped = (config.Me.CircleOf(held.Ident) is { Open: false } closed ? closed : held.Ident, ImGui.GetTime());
            dragged = null;
            config.Save();
            return;
        }
        var y = (ImGui.GetMousePos().Y - c.At(0f, 0f).Y) / c.S - grabbed;
        places[Key(dragged)] = y;
        Dragging.ScrollAtEdges(c);
        if (dragged is FriendCircle circle) MoveCircle(circle, y);
        else if (dragged is Friend friend) MoveFriend(friend, y + RowHeight / 2f);
    }

    // Whether they are in another place than where they were taken from.
    private bool IsElsewhere(string ident) => config.Me.CircleOf(ident) != origin.Circle || config.Me.InCircles(ident) != origin.Inside
        || !(origin.Circle?.Order ?? []).SequenceEqual(origin.Order ?? []);

    private float HeightOf(Part part) => part.Circle is null ? LabelHeight + part.Friends.Count * RowHeight : HeaderHeight + RowsOf(part);

    // A Circle that is closed or was empty makes room for the friend held over it. Otherwise what is above gets shorter and it slips away from under the mouse.
    private float RowsOf(Part part)
    {
        var held = dragged is Friend friend && part.Friends.Contains(friend) ? 1 : 0;
        return (!part.Circle!.Open ? held : part.Friends.Count == held ? held + 1 : part.Friends.Count) * RowHeight;
    }

    private void MoveCircle(FriendCircle circle, float y)
    {
        var all = config.Me.Circles;
        var at = all.IndexOf(circle);
        if (at >= 0) Dragging.Reorder(at, all.Count, y, i => HeightOf(parts[i]), Swap);

        void Swap(int first)
        {
            (all[first], all[first + 1]) = (all[first + 1], all[first]);
            (parts[first], parts[first + 1]) = (parts[first + 1], parts[first]);
        }
    }

    // middle: of the row that is dragged.
    private void MoveFriend(Friend friend, float middle)
    {
        var (bottom, top, over) = (0f, 0f, parts[0]);
        foreach (var part in parts)
        {
            if (part.Rest) bottom += CreateHeight;
            if (middle < bottom) break;
            (over, top) = (part, bottom);
            bottom += HeightOf(part);
        }
        if (over.Friends.Contains(friend))
        {
            if (over.Circle is { Open: true } circle && MoveInside(circle, friend, (int)MathF.Floor((middle - top - HeaderHeight) / RowHeight), over.Friends)) Arrange();
            return;
        }
        if (over.Rest) config.Me.LeaveCircles(friend.Ident);
        else config.Me.PutInCircle(friend.Ident, over.Circle);
        // Whoever only passed through it on the way out has not put it in an order, and whoever comes back is where they were.
        origin.Circle?.Restore(origin.Order);
        Arrange();
    }

    // Whoever comes from elsewhere is at their place by name, unless the player has put this Circle in an order.
    private bool MoveInside(FriendCircle circle, Friend friend, int to, List<Friend> shown) =>
        circle == origin.Circle ? circle.Move(friend, to, shown, origin.Order) : circle.Order is not null && circle.Move(friend, to, shown, null, added: true);

    // With everyone in it, on a card of its own.
    private void DrawDraggedCircle(in Canvas c, FriendCircle circle, float w)
    {
        if (parts.Find(part => part.Circle == circle) is not { } part) return;
        var y = places[circle];
        Dragging.Lift(c, y, HeightOf(part), w);
        DrawHeader(c, part, circle, y, w);
        if (!circle.Open) return;
        for (var i = 0; i < part.Friends.Count; i++)
        {
            var at = y + HeaderHeight + i * RowHeight;
            // So that they stay together when it is let go.
            places[part.Friends[i].Ident] = at;
            DrawFriend(c, part.Friends[i], at, w, true);
        }
    }

    private void Delete(FriendCircle circle)
    {
        config.Me.DeleteCircle(circle);
        config.Save();
    }

    private void DrawDeleting(in Canvas c)
    {
        const float width = 300f;
        if (deleting is null) return;
        if (asking) ImGui.OpenPopup("##deletecircle");
        asking = false;
        var height = 74f + question.Height(c, Fonts.Body, width - 32f, 21f);
        if (!Popup.Begin("##deletecircle", c.P, width, height, anchorMin, anchorMax, out var box))
        {
            deleting = null;
            return;
        }
        if (Popup.Ask(box, question, width, height, "Delete")) Delete(deleting);
        Popup.End();
    }

    private void DrawFriend(in Canvas list, Friend friend, float y, float width, bool inCircle)
    {
        // While editing every friend is here, and most of them are out of view.
        if (!IsVisible(list, y, RowHeight, width)) return;
        ImGui.PushID(friend.Ident.GetHashCode());
        if (ReferenceEquals(friend, dragged)) Dragging.Lift(list, y, RowHeight, width);
        // Not the hover state of the row's own button: that ends where the small buttons begin.
        else if (dragged is null && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(list.At(0f, y), list.At(width, y + RowHeight))) list.Rect(0f, y, width, RowHeight, list.P.Hover, 9f);
        if (dropped.Key is string ident && ident == friend.Ident) DrawGlow(list, y, RowHeight, width);
        if (editing) DrawGrip(list, friend, y, RowHeight);
        var indent = Indent(inCircle);
        DrawRow(list.From(indent, y), friend, width - indent);
        ImGui.PopID();
    }

    private void DrawRow(in Canvas c, Friend friend, float w)
    {
        var person = new Person(friend.Ident, friend.Name, friend.World);
        var hover = Palette.Mix(c.P.Selected, c.P.Text, 0.055);
        var nameWidth = MathF.Min(220f, w - (editing ? 258f : 264f));
        var noteX = 62f + Math.Clamp(ScreenshotMode.On ? Sidebar.CoveredName : c.Width(Fonts.Medium, friend.Name), MathF.Min(96f, nameWidth), nameWidth);
        if (c.Hit("##row", 0f, 0f, noteX, RowHeight, out var hovered)) show(ProfileTarget.Of(friend, relay));
        if (hovered) c.Tip(Canvas.StateName(friend.Online ? friend.State : null));
        Sidebar.DrawFriend(c, friend, 10f, 0f, RowHeight, Fonts.Medium, nameWidth);

        var note = actions.HasNote(friend.Ident);
        if (c.IconButton("##note", noteX, 4f, 34f, Fonts.Icon19, Icons.Note, note ? c.P.TagText : c.P.Quiet, actions.NoteTip(friend.Ident), note ? c.P.TagFill : null, hover))
            actions.OpenNote(person);

        if (editing)
        {
            DrawEditButtons(c, person, w, hover);
            return;
        }
        var at = w - 142f;
        if (c.IconButton("##tell", at, 4f, 34f, Fonts.Icon20, Icons.Chat, c.P.Body, "Send a tell", hoverFill: hover)) actions.Tell(person);
        var noInvite = PlayerActions.WhyNoInvite(person);
        if (c.IconButton("##invite", at + 36f, 4f, 34f, Fonts.Icon20, Icons.Users, c.P.Body, noInvite ?? "Invite to party", hoverFill: hover, enabled: noInvite is null)) actions.Invite(person);
        if (c.IconButton("##visit", at + 72f, 4f, 34f, Fonts.Icon20, Icons.House, c.P.Body, "Visit house", hoverFill: hover)) actions.VisitHouse(person);
        if (c.IconButton("##block", at + 108f, 4f, 34f, Fonts.Icon20, Icons.Block, c.P.Body, "Block", danger: true)) actions.AskBlock(person);
    }

    // The eye shows what is so now, as in ScreenshotMode: with a line through it once they are hidden.
    private void DrawEditButtons(in Canvas c, Person person, float w, uint hover)
    {
        var at = w - 156f;
        var links = config.Me.Profile.Links;
        if (links.Count > 0)
        {
            var some = false;
            for (var i = 0; i < links.Count && !some; i++) some = links[i].IsHiddenFrom(person.Ident);
            if (c.IconButton("##links", at, 4f, 34f, Fonts.Icon19, Icons.Link, some ? c.P.TagText : c.P.Quiet, "Connections they can see", some ? c.P.TagFill : null, hover))
                actions.OpenConnections(person);
        }
        var hidden = config.Hidden.Contains(person.Ident);
        if (c.IconButton("##hide", at + 38f, 4f, 34f, Fonts.Icon20, hidden ? Icons.Hide : Icons.Show, hidden ? c.P.TagText : c.P.Quiet, hidden ? "Unhide" : "Hide from me",
            hidden ? c.P.TagFill : null, hover))
        {
            if (hidden) actions.Unhide(person.Ident);
            else actions.Hide(person);
        }
        if (c.IconButton("##unfriend", at + 76f, 4f, 34f, Fonts.Icon20, Icons.UserMinus, c.P.Quiet, "Remove friend", danger: true)) actions.AskUnfriend(person);
        var inside = actions.InCircles(person.Ident);
        if (c.IconButton("##circle", at + 118f, 4f, 34f, Fonts.Icon20, inside ? Icons.HeartMinus : Icons.HeartPlus, c.P.Body, inside ? "Remove from My Circles" : "Add to My Circles", c.P.Button, c.P.ButtonHover))
            actions.ToggleCircles(person);
    }
}
