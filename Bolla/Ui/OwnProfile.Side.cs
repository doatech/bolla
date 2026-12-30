using System;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// What stands around the page while it is edited: theme, visibility and Pop, in place of the sidebar or on a sheet of a small window, and the bar with Save.
internal sealed partial class OwnProfile
{
    public const float SheetRound = 13f, BarHeight = 56f;
    private const float SideX = 14f, SideWidth = Sidebar.Width - 2f * SideX, SheetPad = 18f, StepSize = 34f, SwitchRow = 36f;

    private Palette sidePalette = Palette.Default;
    // 0 is the theme, 1 the visibility, 2 the Pop. sheetTab: whole themes, single colours or presets.
    private int side, sheetTab;

    private void OpenVisibility()
    {
        if (small) Open(Card.Visibility);
        else side = 1;
    }

    // In place of the sidebar.
    public void DrawSide(float height)
    {
        small = false;
        // From when the window was smaller.
        if (card is Card.Theme or Card.Visibility or Card.Pop) Close();
        var window = Canvas.ForWindow(sidePalette);
        Sidebar.DrawBack(window, height);
        // Looking as someone else belongs to Visibility. In a small window it can be chosen with another tab open.
        if (viewer != Viewer.You) side = 1;
        var chosen = window.Segments("##side", SideX, 53f, SideWidth, side, "Theme", "Visibility", "Pop");
        if (chosen != 1 && side == 1) LookAs(Viewer.You);
        side = chosen;

        const float top = 98f, x = 8f;
        var c = window.BeginScroll(side switch { 0 => "##theme", 1 => "##visibility", _ => "##pop" }, SideX - x, top, SideWidth + 2f * x, height - top - 12f);
        if (card != Card.None && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && ImGui.IsWindowHovered()) Close();
        float y;
        if (side == 0)
        {
            y = DrawPresets(c, x, 0f, SideWidth, 7f, 4) + 10f;
            SideLine(c, x, y, SideWidth);
            y = DrawThemes(c, x, y + 12f, SideWidth, 7f, 4) + 14f;
            SideLine(c, x, y, SideWidth);
            y = DrawColours(c, x, y + 10f, SideWidth);
        }
        else if (side == 2)
        {
            y = DrawPops(c, x, 0f, SideWidth, SideWidth, 2);
        }
        else
        {
            if (AudienceRow(c, x - 2f, 0f, SideWidth + 4f, Icons.Globe, "Everyone", !ForFriends)) SetAudience(Profile.Everyone);
            if (AudienceRow(c, x - 2f, 42f, SideWidth + 4f, Icons.Users, "Friends", ForFriends)) SetAudience(Profile.Friends);
            SideLine(c, x, 94f, SideWidth);
            y = DrawVisibility(c, x, 104f, SideWidth);
        }
        Canvas.EndScroll(c, y + 8f);
    }

    private static void SideLine(in Canvas c, float x, float y, float w) => c.Line(x, y, w, Palette.Mix(c.P.Sidebar, c.P.Text, 0.1));

    private static bool AudienceRow(in Canvas c, float x, float y, float w, char icon, string label, bool chosen)
    {
        const float h = 38f;
        var clicked = c.Hit(label, x, y, w, h, out var hovered);
        if (chosen || hovered) c.Rect(x, y, w, h, chosen ? c.P.Selected : c.P.Hover, 10f);
        var ink = chosen ? Palette.Readable(c.P.Accent, c.P.Selected) : c.P.Text;
        c.Icon(Fonts.Icon19, icon, x + 10f, y + 9.5f, ink);
        c.Text(Fonts.Tag, x + 40f, y, h, ink, label);
        if (chosen) c.Icon(Fonts.Icon17, Icons.Check, x + w - 28f, y + 10.5f, ink);
        return clicked && !chosen;
    }

    private void SetAudience(string audience) => (draft.Audience, touched) = (audience, true);

    // What stays with friends, and how it looks to them and the others. Returns the bottom.
    private float DrawVisibility(in Canvas c, float x, float y, float w)
    {
        if (!ForFriends)
        {
            c.Text(Fonts.Strong, x + 1f, y, 32f, c.P.Text, "Only friends see");
            y += 34f;
            FriendsRow(c, x, ref y, w, "status", "Status");
            FriendsRow(c, x, ref y, w, "fc", "Free Company");
            FriendsRow(c, x, ref y, w, "bio", ProfileView.AboutTitle);
            FriendsRow(c, x, ref y, w, "tags", "Tags");
            FriendsRow(c, x, ref y, w, "links", ProfileView.LinksTitle);
            if (!IsFriendsOnly("links"))
            {
                for (var i = 0; i < links.Count; i++)
                {
                    var link = links[i];
                    ImGui.PushID(i);
                    c.Icon(Fonts.Icon19, Icons.OfSite(link.Site.Kind), x + 12f, y + (SwitchRow - 19f) / 2f, c.P.Text);
                    Widgets.LinkLabel(c, x + 41f, y, SwitchRow, c.P.Text, link.Shown, w - 85f, link.IsEmpty);
                    touched |= c.Switch("##friends", x + w - 30f, y + 9f, ref link.FriendsOnly, hitLeft: w - 30f);
                    ImGui.PopID();
                    y += SwitchRow;
                }
            }
            SideLine(c, x, y + 8f, w);
            y += 18f;
        }
        c.Text(Fonts.Strong, x + 1f, y, 32f, c.P.Text, "View as");
        LookAs(ViewerChoice(c, x, y + 36f, w));
        return y + 36f + 34f;
    }

    private void FriendsRow(in Canvas c, float x, ref float y, float w, string field, string label)
    {
        var on = IsFriendsOnly(field);
        c.Text(Fonts.Body, x + 1f, y, SwitchRow, c.P.Text, label);
        ImGui.PushID(field);
        if (c.Switch("##friends", x + w - 30f, y + 9f, ref on, hitLeft: w - 30f)) SetFriendsOnly(field, on);
        ImGui.PopID();
        y += SwitchRow;
    }

    private Viewer ViewerChoice(in Canvas c, float x, float y, float w) => (Viewer)c.Segments("##viewer", x, y, w, (int)viewer, "You", "Friend", "Others");

    // A small window

    private bool small;

    // What the sheet of a small window takes of the page, 0 without one. most: how much it may.
    public float SheetHeight(float most)
    {
        small = true;
        if (!Editing || viewer != Viewer.You || card == Card.None) return 0f;
        // The first frame only finds out how high it is.
        return cardHeight > 0f ? MathF.Min(cardHeight, most) : 0f;
    }

    // Its bottom at y + height.
    public void DrawSheet(in Canvas window, float y, float width, float height)
    {
        if (!Editing || viewer != Viewer.You) return;
        pageFrame = ImGui.GetFrameCount();
        if (card == Card.None) return;
        var c = new Canvas(window.Dl, window.At(0f, 0f), sidePalette);
        var there = height > 0f;
        if (there)
        {
            c.Rect(1f, y, width - 2f, 30f, Palette.Mix(c.P.Sidebar, c.P.Text, 0.12), SheetRound, ImDrawFlags.RoundCornersTop);
            c.Rect(1f, y + 1f, width - 2f, height - 1f, c.P.Sidebar, SheetRound, ImDrawFlags.RoundCornersTop);
        }
        // The scroll bar has room beside what is in there.
        const float bleed = 14f;
        var w = width - 2f * SheetPad;
        // Under an id for each, so that none starts where the last one was scrolled to.
        ImGui.PushID((int)card);
        var box = c.BeginScroll("##sheet", SheetPad - bleed, y + 2f, w + 2f * bleed, MathF.Max(height - 2f, 1f));
        var bottom = card is Card.Theme or Card.Visibility or Card.Pop ? DrawSideSheet(box, bleed, 12f, w) : DrawMeasured(box, bleed, 12f, w);
        Canvas.EndScroll(box, bottom + 12f);
        ImGui.PopID();
        if (bottom > 0f && card != Card.None) cardHeight = bottom + 16f;
    }

    private float DrawSideSheet(in Canvas c, float x, float y, float w)
    {
        if (card == Card.Pop)
        {
            DrawClose(c, x + w, y);
            return DrawPops(c, x, y, w, w - CloseSize - 4f, 3);
        }
        var theme = card == Card.Theme;
        if (theme) sheetTab = c.Segments("##tab", x, y, 264f, sheetTab, "Themes", "Colours", "Presets");
        else if ((c.Segments("##audience", x, y, w - CloseSize - 4f, ForFriends ? 1 : 0, "Everyone", "Friends") == 1) != ForFriends) SetAudience(ForFriends ? Profile.Everyone : Profile.Friends);
        DrawClose(c, x + w, y);
        y += FieldHeight + 10f;
        return !theme ? DrawVisibility(c, x, y, w) : sheetTab switch { 0 => DrawThemes(c, x, y, w, 6f, 8), 1 => DrawColours(c, x, y, w), _ => DrawPresets(c, x, y, w, 6f, 6, titled: false) };
    }

    // In place of the tabs.
    public void DrawSmallBar(in Canvas c, float width, float y, float height)
    {
        var middle = y + (height - StepSize) / 2f;
        if (asking)
        {
            DrawQuestion(c, width - 14f, middle);
            return;
        }
        if (viewer != Viewer.You)
        {
            LookAs(ViewerChoice(new Canvas(c.Dl, c.At(0f, 0f), sidePalette), (width - 280f) / 2f, middle, 280f));
            return;
        }
        if (Widgets.Tab(c, 10f, y, 66f, height, Icons.Palette, "Theme", card == Card.Theme)) Toggle(Card.Theme);
        if (Widgets.Tab(c, 76f, y, 70f, height, Icons.Users, "Visibility", card == Card.Visibility)) Toggle(Card.Visibility);
        if (Widgets.Tab(c, 142f, y, 48f, height, Icons.Smiley, "Pop", card == Card.Pop)) Toggle(Card.Pop);
        DrawSteps(c, CancelLeft(c, width - 14f) - 2f * StepSize - 6f, middle);
        DrawSave(c, width - 14f, middle);
    }

    // Below the page of a wide window, so that it stays in view.
    public void DrawBar(in Canvas c, float width)
    {
        const float y = 11f;
        var pad = Margin(narrow: false);
        c.Line(pad, 0f, width - 2f * pad);
        if (asking)
        {
            DrawQuestion(c, width - pad, y);
            return;
        }
        DrawSteps(c, pad - 6f, y);
        DrawSave(c, width - pad, y);
    }

    private void DrawSteps(in Canvas c, float x, float y)
    {
        if (c.IconButton("##undo", x, y, StepSize, Fonts.Icon19, Icons.Undo, c.P.HeadQuiet, "Undo", enabled: steps!.CanUndo)) GoTo(steps.Undo());
        if (c.IconButton("##redo", x + StepSize, y, StepSize, Fonts.Icon19, Icons.Redo, c.P.HeadQuiet, "Redo", enabled: steps!.CanRedo)) GoTo(steps.Redo());
    }

    private static float CancelLeft(in Canvas c, float right) => right - c.TextButtonWidth("Save") - 8f - c.TextButtonWidth("Cancel");

    // Last: after it nothing may be edited any more.
    private void DrawSave(in Canvas c, float right, float y)
    {
        var start = c.Dl.VtxBuffer.Size;
        var saves = c.TextButton("##save", right - c.TextButtonWidth("Save"), y, "Save", primary: true, h: StepSize);
        if (!steps!.CanUndo) Bubble.Fade(c.Dl, start, 0.5f);
        if (saves) Save();
        else if (c.TextButton("##cancel", CancelLeft(c, right), y, "Cancel", h: StepSize)) Cancel();
    }

    private void DrawQuestion(in Canvas c, float right, float y)
    {
        const string stay = "Keep editing", leave = "Discard changes";
        var left = right - c.TextButtonWidth(leave);
        if (c.TextButton("##stay", left - 8f - c.TextButtonWidth(stay), y, stay, h: StepSize)) asking = false;
        if (c.TextButton("##discard", left, y, leave, primary: true, h: StepSize, fill: Canvas.Danger)) Stop();
    }
}
