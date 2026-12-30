using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The profile while it is edited: the same page, with a field in place of each text.
internal sealed partial class OwnProfile
{
    // GripX: how far left of the text the dots stand that a connection is dragged by.
    private const float FieldHeight = 34f, HeadField = 38f, NameWidth = 196f, TagHeight = 30f, NewTagWidth = 170f, LinkHeight = ProfileView.RowHeight, GripX = 27f;

    private readonly WrapInput bioInput = new();
    private readonly Dragging linkPlaces = new();
    private LinkDraft? draggedLink;
    // How far below its top the mouse took it.
    private float grabbed;
    // The tag that is being written, null while there is none.
    private string? newTag;
    private bool focusTag;
    // A new field for each tag: ImGui doesn't let go of what was written in the last one.
    private int tagField;

    private float DrawPage(in Canvas c, float column)
    {
        // What was clicked opens or closes its box by itself. Anywhere else on the page closes it.
        if (card is Card.Picture or Card.Banner or Card.Link or Card.Add && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered()
            && !ImGui.IsMouseHoveringRect(anchorMin, anchorMax)) Close();

        var banner = view.DrawBanner(c, Pad, 0f, column, BannerHeight(column));
        view.DrawPortrait(c, Pad, banner);
        DrawPictures(c, banner, column);
        var y = DrawNames(c, banner, column);
        if (view.Fc is not null)
        {
            view.DrawFreeCompany(c, Pad, y + 10f, column - (IsMarked("fc") ? 110f : 0f));
            Mark(c, "fc", Pad + column, y + 10f, 36f);
            y += 46f;
        }
        y += 12f;
        BeginCard(c, y, column);
        y = DrawAboutFields(c, y, column) + 16f;
        c.Line(Pad, y, column);
        y = DrawLinkRows(c, y, column);
        return EndCard(c, y + 12f);
    }

    // Returns the bottom.
    private float DrawNames(in Canvas c, float banner, float column)
    {
        var (x, y) = (Pad + ProfileView.TextLeft - 2f, banner + 6f);
        var room = Pad + column - x;
        var name = draft.Name;
        var w = narrow ? room : NameWidth;
        if (revealName) Reveal(c, y - 6f, y + HeadField + 6f);
        revealName = false;
        // The usual one of a profile is made for the window, not for a field.
        uint? ink = (draft.NameColor ?? draft.Text) is { } own ? Ink.On(own, c.P.Field) : null;
        // Without one it is the character's.
        touched |= c.Input("##name", x, y, w, HeadField, ref name, ScreenshotMode.Name(shown.Name, "Name"), Fonts.Name, ScreenshotMode.On, Beside(ScreenshotMode.On ? 0 : name.Length, Profile.MaxName), ink, ink);
        touched |= InField(c, "##name", x + w, y, HeadField, ref name, ScreenshotMode.On ? int.MaxValue : Profile.MaxName);

        var status = draft.Status;
        var (left, top) = narrow ? (x, y + HeadField + 6f) : (x + w + 8f, y);
        w = Pad + column - left;
        touched |= c.Input("##status", left, top, w, HeadField, ref status, "Status", Fonts.Strong, beside: Beside(status.Length, Profile.MaxStatus), ink: Ink.On(StatusColour.Of(view.State), c.P.Field));
        touched |= InField(c, "##status", left + w, top, HeadField, ref status, Profile.MaxStatus);
        (draft.Name, draft.Status) = (name, status);

        y = top + HeadField + 6f;
        view.DrawWorld(c, x + 2f, y, room - (IsMarked("status") ? 112f : 2f));
        Mark(c, "status", Pad + column, y - 3f, 26f);
        return y + 22f;
    }

    // Everyone else doesn't see this part. With the whole profile for friends only there is nothing to tell apart.
    private bool IsMarked(string field) => !ForFriends && IsFriendsOnly(field);

    private void Mark(in Canvas c, string field, float right, float y, float h)
    {
        if (!IsMarked(field)) return;
        var w = MarkWidth(c);
        ImGui.PushID(field);
        if (c.Hit("##mark", right - w - 6f, y + (h - 26f) / 2f, w + 12f, 26f, out var hovered)) OpenVisibility();
        ImGui.PopID();
        if (hovered) c.Tip("Change in Visibility");
        DrawMark(c, right - w, y, h, hovered ? c.P.Text : c.P.Quiet);
    }

    private const string FriendsOnly = "Friends only";
    private static float MarkWidth(in Canvas c) => 22f + c.Width(Fonts.Small, FriendsOnly);

    private static void DrawMark(in Canvas c, float x, float y, float h, uint ink)
    {
        c.Icon(Fonts.Icon17, Icons.Users, x, y + (h - 17f) / 2f, ink);
        c.Text(Fonts.Small, x + 22f, y, h, ink, FriendsOnly);
    }

    // y is the line above. Returns the bottom.
    private float DrawAboutFields(in Canvas c, float y, float column)
    {
        c.Text(Fonts.Heading, Pad, y + 15f, 32f, view.TextInk, ProfileView.AboutTitle);
        Mark(c, "bio", Pad + column, y + 15f, 32f);
        y += 51f;
        // Reaches past the text of the page, so that what is in it stands where it does when it isn't edited.
        var (x, w) = (Pad - 10f, column + 20f);
        var height = MathF.Max(2f, Math.Min(bioInput.LineCount, 9)) * Fonts.Body.Size / c.S + 16f;
        var bio = draft.Bio;
        touched |= c.TextArea("##bio", x, y, w, height, bioInput, ref bio, beside: 38f);
        touched |= EmojiPicker.Button(c, "##bio", x + w - EmojiPicker.ButtonSize - 2f, y + 2f, ref bio, Profile.MaxBio);
        c.Counter(Pad + c.Width(Fonts.Heading, ProfileView.AboutTitle) + 74f, y - 36f, 32f, bio.Length, Profile.MaxBio);
        draft.Bio = bio;
        return DrawTagFields(c, y + height + 8f, column);
    }

    private float DrawTagFields(in Canvas c, float y, float column)
    {
        var (x, right, line) = (Pad, Pad + column, TagHeight + 6f);
        var removed = -1;
        for (var i = 0; i < draft.Tags.Count; i++)
        {
            var tag = draft.Tags[i];
            var before = tag.StartsWith('#') ? 0f : c.Width(Fonts.Tag, "#");
            var w = MathF.Min(column, before + c.Width(Fonts.Tag, tag) + 37f);
            if (x > Pad && x + w > right) (x, y) = (Pad, y + line);
            c.Rect(x, y, w, TagHeight, c.P.TagFill, 9f);
            if (before > 0f) c.Text(Fonts.Tag, x + 10f, y, TagHeight, c.P.TagText, "#");
            c.TextFit(Fonts.Tag, x + 10f + before, y, TagHeight, c.P.TagText, tag, w - before - 36f);
            ImGui.PushID(i);
            if (c.IconButton("##untag", x + w - 27f, y + 2f, 26f, Fonts.Icon17, Icons.X, c.P.TagText, "Remove", hoverFill: c.P.TagFill)) removed = i;
            ImGui.PopID();
            x += w + 6f;
        }
        if (removed >= 0) (draft.Tags, touched, isStep) = ([.. draft.Tags[..removed], .. draft.Tags[(removed + 1)..]], true, true);

        var adds = newTag is not null || draft.Tags.Count < Profile.MaxTags;
        var width = newTag is not null ? NewTagWidth : c.Width(Fonts.Tag, "Tag") + 45f;
        if (adds && x > Pad && x + width > right) (x, y) = (Pad, y + line);
        if (newTag is not null)
        {
            DrawNewTag(c, x, y, newTag);
        }
        else if (adds)
        {
            if (c.Hit("##tag", x, y, width, TagHeight, out var hovered)) (newTag, focusTag) = ("", true);
            if (hovered) c.Rect(x, y, width, TagHeight, c.P.Hover, 9f);
            c.Border(x, y, width, TagHeight, c.P.FieldBorder, 9f);
            var ink = hovered ? c.P.Text : c.P.Quiet;
            c.Icon(Fonts.Icon17, Icons.Plus, x + 10f, y + 6.5f, ink);
            c.Text(Fonts.Tag, x + 32f, y, TagHeight, ink, "Tag");
        }
        if (IsMarked("tags") && (adds ? x + width : x) + MarkWidth(c) + 12f > right) y += line;
        Mark(c, "tags", right, y, TagHeight);
        return y + TagHeight;
    }

    // Enter, a comma or a click somewhere else adds it. After the first two the next one can be written at once.
    private void DrawNewTag(in Canvas c, float x, float y, string text)
    {
        ImGui.PushID(tagField);
        if (focusTag) ImGui.SetKeyboardFocusHere();
        var opened = focusTag;
        focusTag = false;
        c.Input("##newtag", x, y, NewTagWidth, TagHeight, ref text, face: Fonts.Tag, beside: Beside(text.Length, Profile.MaxTag) - 34f);
        var (left, goesOn) = (ImGui.IsItemDeactivated(), EnterPressed || text.AsSpan().ContainsAny(',', '#') && text.Trim('#', ' ').Length > 0 && text.LastIndexOfAny([',', '#']) > 0);
        ImGui.PopID();
        c.Counter(x + NewTagWidth - 8f, y, TagHeight, text.Length, Profile.MaxTag);
        newTag = text;
        if (left && ImGui.IsKeyPressed(ImGuiKey.Escape)) newTag = null;
        else if (!opened && (left || goesOn))
        {
            var before = draft.Tags.Count;
            foreach (var part in text.Split([',', '#'], StringSplitOptions.RemoveEmptyEntries))
            {
                if (Profile.Clean(part, Profile.MaxTag) is { Length: > 0 } tag && draft.Tags.Count < Profile.MaxTags && !draft.Tags.Any(other => other.TrimStart('#') == tag)) draft.Tags = [.. draft.Tags, tag];
            }
            if (draft.Tags.Count > before) (touched, isStep) = (true, true);
            var next = goesOn && text.Length > 0 && draft.Tags.Count < Profile.MaxTags;
            (newTag, focusTag) = (next ? "" : null, next);
            tagField++;
        }
    }

    // y is the line above. Returns the bottom.
    private float DrawLinkRows(in Canvas c, float y, float column)
    {
        c.Text(Fonts.Heading, Pad, y + 15f, 32f, view.TextInk, ProfileView.LinksTitle);
        if (IsFull) c.Text(Fonts.Small, Pad + c.Width(Fonts.Heading, ProfileView.LinksTitle) + 10f, y + 16f, 32f, c.P.Quiet, Full);
        Mark(c, "links", Pad + column, y + 15f, 32f);
        y += 51f;
        // On a panel the dots would stand across its edge.
        var left = c.P.HasCard ? Pad + 12f : Pad;
        var w = Pad + column + 10f - left;
        var list = c.From(left - GripX, y);
        if (draggedLink is not null) DragLink(list);
        for (var i = 0; i < links.Count; i++)
        {
            var link = links[i];
            if (link != draggedLink) DrawLinkRow(list, link, linkPlaces.Slide(link, i * LinkHeight), w + GripX);
            // Not before the sheet of a small window takes its part of the page.
            if (link != revealLink || small && cardHeight == 0f) continue;
            Reveal(c, y + i * LinkHeight, y + (i + 1) * LinkHeight);
            revealLink = null;
        }
        // In front of the rest.
        if (draggedLink is not null) DrawLinkRow(list, draggedLink, linkPlaces[draggedLink], w + GripX);
        y += links.Count * LinkHeight;
        if (IsFull) return y;

        var clicked = c.Hit("##add", left - 10f, y, w + 10f, LinkHeight, out var hovered);
        AnchorOf(Card.Add);
        if (hovered || card == Card.Add) c.Rect(left - 10f, y, w + 10f, LinkHeight, card == Card.Add ? c.P.Selected : c.P.Hover, 9f);
        var ink = hovered ? c.P.Text : c.P.Quiet;
        c.Icon(Fonts.Icon20, Icons.Plus, left, y + 11f, ink);
        c.Text(Fonts.Body, left + 33f, y, LinkHeight, ink, "Add");
        if (clicked) Toggle(Card.Add);
        return y + LinkHeight;
    }

    private static readonly string Full = $"{Profile.MaxLinks}/{Profile.MaxLinks}";

    private void DragLink(in Canvas c)
    {
        var at = links.IndexOf(draggedLink!);
        // Let go, or not drawn for a while.
        if (at < 0 || !ImGui.IsMouseDown(ImGuiMouseButton.Left) || linkPlaces.IsGone(draggedLink!))
        {
            draggedLink = null;
            return;
        }
        var y = (ImGui.GetMousePos().Y - c.At(0f, 0f).Y) / c.S - grabbed;
        linkPlaces[draggedLink!] = y;
        Dragging.ScrollAtEdges(c);
        Dragging.Reorder(at, links.Count, y, _ => LinkHeight, first =>
        {
            (links[first], links[first + 1]) = (links[first + 1], links[first]);
            touched = true;
        });
    }

    private void DrawLinkRow(in Canvas c, LinkDraft link, float y, float w)
    {
        const float left = GripX - 10f, text = GripX + 33f;
        var open = card == Card.Link && openLink == link;
        ImGui.PushID(RuntimeHelpers.GetHashCode(link));
        if (link == draggedLink) Dragging.Lift(c, y, LinkHeight, w);
        if (Dragging.DrawGrip(c, y, LinkHeight, link == draggedLink))
        {
            (draggedLink, grabbed) = (link, (ImGui.GetMousePos().Y - c.At(0f, y).Y) / c.S);
            linkPlaces[link] = y;
            Close();
        }
        var clicked = c.Hit("##open", left + 8f, y, w - left - 8f, LinkHeight, out var hovered);
        ImGui.PopID();
        if (open) AnchorOf(Card.Link);
        if (open || hovered) c.Rect(left, y, w - left, LinkHeight, open ? c.P.Selected : c.P.Hover, 9f);
        c.Icon(Fonts.Icon21, Icons.OfSite(link.Site.Kind), GripX, y + 10.5f, c.P.Text);
        var end = w - 28f;
        c.Icon(Fonts.Icon17, Icons.CaretRight, end, y + 12.5f, hovered ? c.P.Text : c.P.Quiet);
        if (link.FriendsOnly && !ForFriends && !IsFriendsOnly("links"))
        {
            end -= MarkWidth(c) + 12f;
            DrawMark(c, end, y, LinkHeight, c.P.Quiet);
        }
        if (IsWrong(link))
        {
            end -= 28f;
            c.Icon(Fonts.Icon19, Icons.Warning, end, y + 11.5f, c.P.OnCard(Canvas.Danger));
        }
        Widgets.LinkLabel(c, text, y, LinkHeight, link.IsEmpty ? c.P.Quiet : c.P.Text, link.Shown, end - 12f - text, link.IsEmpty);
        if (!clicked) return;
        if (open) Close();
        else Open(Card.Link, link);
    }

    // Not while it is still being written, unless that was tried to save.
    private bool IsWrong(LinkDraft link) => link.Problem.Length > 0 && !link.IsEmpty && (tried || link != openLink || !typesLink);

    // Scrolls no further than it takes to have this part of the page in view, or its top when it is too high.
    private void Reveal(in Canvas c, float top, float bottom)
    {
        var (now, height) = (ImGui.GetScrollY() / c.S, ImGui.GetWindowHeight() / c.S - Covered);
        var to = MathF.Min(top, MathF.Max(now, bottom - height));
        if (to != now) ImGui.SetScrollY(MathF.Max(0f, to) * c.S);
    }
}
