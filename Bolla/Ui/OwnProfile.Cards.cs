using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;

namespace Bolla.Ui;

// What opens for a picture or a connection: a box next to it, or in a small window a sheet below the page.
internal sealed partial class OwnProfile
{
    private const float CardWidth = 330f, CardPad = 14f, CloseSize = 30f;

    // Built off the game thread: done while drawing, it could stall a frame for a noticeable time.
    private readonly Task<List<(uint Icon, string Name)>> jobIcons = Task.Run(LoadJobIcons);
    private readonly WrappedText problemText = new();
    // Of what the box was opened from, on the screen.
    private Vector2 anchorMin, anchorMax;
    // In the frame before. 0 when it wasn't open yet.
    private float cardHeight;
    private bool showIcons, typesLink;
    private string addText = "";
    // What is wrong with what was pasted.
    private string? addProblem;
    // focusCard: its first field can be written in at once. revealLink: its row has to be in view.
    private bool focusCard;
    private LinkDraft? revealLink;

    private void Open(Card what, LinkDraft? link = null)
    {
        (card, openLink, revealLink, cardHeight) = (what, link, link, 0f);
        (addText, addProblem, typesLink, focusCard) = ("", null, false, what == Card.Add);
        discordNews = null;
        showIcons = avatarText.Length == 0 && draft.Icon != 0;
    }

    private void Close()
    {
        // Someone may have pasted a whole address: what is left of it is the name.
        if (openLink is { Problem.Length: 0 } link && link.Site.Parse(link.Text) is { } parsed) link.Text = link.Site.ToEdit(parsed.Handle);
        (card, openLink, cardHeight, typesLink) = (Card.None, null, 0f, false);
    }

    private void Toggle(Card what)
    {
        if (card == what) Close();
        else Open(what);
    }

    // The last item is what this box belongs to.
    private void AnchorOf(Card what)
    {
        if (card == what) (anchorMin, anchorMax) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
    }

    // In a wide window, after the page. It stays inside of x, y, w and h.
    public void DrawCard(in Canvas c, float x, float y, float w, float h)
    {
        if (!Editing || viewer != Viewer.You) return;
        pageFrame = ImGui.GetFrameCount();
        if (card is not (Card.Picture or Card.Banner or Card.Link or Card.Add)) return;
        var (from, to) = ((anchorMin - c.At(0f, 0f)) / c.S, (anchorMax - c.At(0f, 0f)) / c.S);
        var left = card is Card.Banner or Card.Link ? to.X - CardWidth - 10f : from.X;
        var top = card is Card.Banner or Card.Picture ? to.Y + 6f : from.Y - cardHeight - 6f;
        // Without room above it: below.
        if (top < y) top = to.Y + 6f;
        left = Math.Clamp(left, x, x + w - CardWidth);
        top = MathF.Max(y, MathF.Min(top, y + h - cardHeight - 8f));

        // The first frame only finds out how high it is.
        var there = cardHeight > 0f;
        ImGui.SetCursorScreenPos(c.At(left, top));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.BeginChild("##card", new Vector2(CardWidth, MathF.Max(cardHeight, 40f)) * c.S, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground);
        ImGui.PopStyleVar();
        var box = Canvas.ForWindow(c.P);
        if (there)
        {
            box.Shadow(0f, 0f, CardWidth, cardHeight, 14f);
            box.Rect(0f, 0f, CardWidth, cardHeight, c.P.Card, 14f);
            box.Border(0f, 0f, CardWidth, cardHeight, c.P.Border, 14f);
        }
        else
        {
            box.Dl.PushClipRect(Vector2.Zero, Vector2.Zero);
        }
        ImGui.PushID((int)card);
        var height = DrawMeasured(box, CardPad, CardPad - 2f, CardWidth - 2f * CardPad) + CardPad;
        ImGui.PopID();
        if (!there) box.Dl.PopClipRect();
        if (height > CardPad) cardHeight = height;
        ImGui.EndChild();
    }

    // Returns the bottom, 0 when something else was opened in there.
    private float DrawMeasured(in Canvas c, float x, float y, float w)
    {
        var before = (card, openLink);
        var bottom = DrawCardContent(c, x, y, w);
        return before == (card, openLink) ? bottom : 0f;
    }

    private float DrawCardContent(in Canvas c, float x, float y, float w) => card switch
    {
        Card.Picture => DrawPictureCard(c, x, y, w),
        Card.Banner => DrawPictureFields(c, x, y, w, banner: true),
        Card.Add => DrawAddCard(c, x, y, w),
        _ => openLink is { } link ? DrawLinkCard(c, link, x, y, w) : y,
    };

    private void DrawClose(in Canvas c, float right, float y)
    {
        if (c.IconButton("##close", right - CloseSize + 6f, y + (FieldHeight - CloseSize) / 2f, CloseSize, Fonts.Icon17, Icons.X, c.P.Quiet, "Close")) Close();
    }

    private float DrawPictureCard(in Canvas c, float x, float y, float w)
    {
        showIcons = c.Segments("##which", x, y, 156f, showIcons ? 1 : 0, "Picture", "Icon") == 1;
        DrawClose(c, x + w, y);
        y += FieldHeight + 10f;
        return showIcons ? DrawJobIcons(c, x, y, w) : DrawPictureFields(c, x, y, w, banner: false);
    }

    private float DrawPictureFields(in Canvas c, float x, float y, float w, bool banner)
    {
        ref var text = ref banner ? ref bannerText : ref avatarText;
        var use = banner ? PictureUse.Banner : PictureUse.Portrait;
        if (c.Input("##link", x, y, banner ? w - CloseSize + 2f : w, FieldHeight, ref text, "Link from Discord or Postimages", covered: ScreenshotMode.On)) SetPicture(banner, text);
        if (banner) DrawClose(c, x + w, y);
        y += FieldHeight;

        var (link, frame) = banner ? (draft.Banner, draft.BannerFrame) : (draft.Avatar, draft.AvatarFrame);
        // One that is there stays, even when it couldn't be loaded larger.
        var there = (banner ? pictures.Banner(draft) : pictures.Avatar(draft, use)) is not null;
        var wrong = (banner ? bannerProblem : avatarProblem) ?? (link.Length > 0 && !there ? pictures.Problem(link, use, frame) : null);
        // Has its place from the start.
        var loads = !there && wrong is null && pictures.IsLoading(link, use, frame);
        if (wrong is not null) y = DrawProblem(c, x, y + 8f, w, wrong);
        else if (link.Length > 0 && !(config.ShowPictures && config.Me.Online)) y = DrawNote(c, x, y + 8f, config.Me.Online ? "Pictures are turned off in your settings." : "The picture will show up once you're connected.");
        if (there || loads)
        {
            var start = c.BeginInactive(loads);
            y = DrawZoom(c, x, y + 8f, w, banner, frame);
            c.EndInactive(loads, start);
        }
        y = DrawDiscord(c, x, y, w);
        if (text.Length == 0) return y;
        return DrawRemove(c, x, y + 10f, w, out var removed) is var bottom && removed ? SetPicture(banner, "", bottom) : bottom;
    }

    private float SetPicture(bool banner, string text, float y = 0f)
    {
        string? problem = null;
        var link = text.Trim().Length == 0 ? "" : PictureLink.Parse(text, out problem) ?? "";
        if (banner) (bannerText, bannerProblem, draft.Banner, draft.BannerFrame) = (text, problem, link, null);
        else (avatarText, avatarProblem, draft.Avatar, draft.AvatarFrame) = (text, problem, link, null);
        (touched, discordNews) = (true, null);
        return y;
    }

    private static float DrawNote(in Canvas c, float x, float y, string text)
    {
        c.Text(Fonts.Small, x, y, 18f, c.P.Quiet, text);
        return y + 18f;
    }

    private float DrawProblem(in Canvas c, float x, float y, float w, string text)
    {
        var ink = c.P.OnCard(Canvas.Danger);
        c.Icon(Fonts.Icon17, Icons.Warning, x, y + 0.5f, ink);
        problemText.Text = text;
        return y + problemText.Draw(c, Fonts.Small, x + 23f, y, w - 23f, 18f, ink);
    }

    private static float DrawRemove(in Canvas c, float x, float y, float w, out bool clicked)
    {
        c.Line(x, y, w);
        clicked = c.QuietButton("##remove", x, y + 7f, Icons.Trash, "Remove", c.P.OnCard(Canvas.Danger));
        return y + 37f;
    }

    private float DrawZoom(in Canvas c, float x, float y, float w, bool banner, PictureFrame? frame)
    {
        float zoom = frame?.Zoom ?? PictureFrame.Smallest;
        var changing = frame;
        c.Icon(Fonts.Icon20, Icons.Zoom, x, y + 6f, c.P.Quiet);
        c.Slider("##zoom", x + 38f, y, w - 84f, ref zoom, PictureFrame.Smallest, PictureFrame.Largest, 5f);
        if ((int)zoom != (frame?.Zoom ?? PictureFrame.Smallest)) changing = (frame ?? new()) with { Zoom = (int)zoom };
        if (c.IconButton("##reset", x + w - 26f, y + 1f, 30f, Fonts.Icon19, Icons.Reset, c.P.Quiet, "Reset", enabled: frame is not (null or { Zoom: PictureFrame.Smallest, X: PictureFrame.Middle, Y: PictureFrame.Middle }))) changing = null;
        if (changing != frame) SetFrame(banner, changing);
        return y + 32f;
    }

    private void SetFrame(bool banner, PictureFrame? frame)
    {
        if (banner) draft.BannerFrame = frame;
        else draft.AvatarFrame = frame;
        touched = true;
    }

    private float DrawJobIcons(in Canvas c, float x, float y, float w)
    {
        var icons = jobIcons.IsCompletedSuccessfully ? jobIcons.Result : [];
        var perRow = (int)(w / 37f);
        var size = w / perRow;
        for (var i = 0; i <= icons.Count; i++)
        {
            var (icon, name) = i == 0 ? (0u, "First letter of your name") : icons[i - 1];
            var (left, top) = (x + i % perRow * size, y + i / perRow * size);
            var chosen = avatarText.Length == 0 && draft.Icon == icon;
            ImGui.PushID(i);
            if (c.Hit("##icon", left, top, size, size, out var hovered) && !chosen)
            {
                SetPicture(banner: false, "");
                draft.Icon = icon;
            }
            ImGui.PopID();
            if (chosen || hovered) c.Rect(left, top, size, size, chosen ? c.P.Selected : c.P.Hover, 9f);
            if (hovered) c.Tip(name);
            if (i == 0 && view.CoversName)
            {
                c.Cover(left + 9f, top, size, size - 18f, 11f, c.P.Text);
            }
            else if (i == 0)
            {
                var letter = WideText.Initial(view.Name);
                c.Text(Fonts.Strong, left + (size - c.Width(Fonts.Strong, letter)) / 2f, top, size, c.P.Text, letter);
            }
            else
            {
                GameArt.DrawCentred(c.Dl, icon, c.At(left + size / 2f, top + size / 2f), (size / 2f - 4f) * c.S);
            }
        }
        return y + (icons.Count / perRow + 1) * size;
    }

    // Off the game thread: Lumina sheet reads use concurrent caches.
    private static List<(uint Icon, string Name)> LoadJobIcons()
    {
        try
        {
            return Plugin.Data.GetExcelSheet<ClassJob>()
                .Where(job => job.RowId > 0 && !job.Abbreviation.IsEmpty)
                .Select(job => (GameArt.GoldJobIcon + job.RowId, job.Abbreviation.ExtractText()))
                .ToList();
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "Could not load the job icons");
            return [];
        }
    }

    private float DrawLinkCard(in Canvas c, LinkDraft link, float x, float y, float w)
    {
        const float step = FieldHeight + 8f;
        ImGui.PushID(RuntimeHelpers.GetHashCode(link));
        c.Icon(Fonts.Icon21, Icons.OfSite(link.Site.Kind), x, y + 6.5f, c.P.Text);
        c.Text(Fonts.Strong, x + 30f, y, FieldHeight, c.P.Text, link.Site.Name);
        DrawClose(c, x + w, y);
        y += step;
        // Not in the first frame, in which nothing of the box is there to be written in.
        if (focusCard && cardHeight > 0f)
        {
            ImGui.SetKeyboardFocusHere();
            focusCard = false;
        }
        typesLink = focusCard;
        if (link.Site.TakesName)
        {
            touched |= c.Input("##name", x, y, w, FieldHeight, ref link.Name, "Name", covered: ScreenshotMode.On);
            typesLink |= ImGui.IsItemActive();
            y += step;
        }
        if (c.Input("##handle", x, y, w, FieldHeight, ref link.Text, link.Site.Example, covered: ScreenshotMode.On)) (touched, discordNews) = (true, null);
        typesLink |= ImGui.IsItemActive();
        y += step;
        if (IsWrong(link)) y = DrawProblem(c, x, y, w, link.Problem) + 6f;
        if (link.Site.Kind == "discord") y = DrawDiscord(c, x, y - 10f, w) + 8f;

        var opens = !link.NoButton;
        c.Text(Fonts.Body, x, y, 32f, c.P.Text, "Clickable");
        if (c.Switch("##opens", x + w - 30f, y + 7f, ref opens, hitLeft: w - 30f)) (link.NoButton, touched) = (!opens, true);
        y += 32f;
        // Where only friends see that there are connections, there is nobody left to hide one from.
        if (!ForFriends && !IsFriendsOnly("links"))
        {
            c.Text(Fonts.Body, x, y, 32f, c.P.Text, FriendsOnly);
            touched |= c.Switch("##friends", x + w - 30f, y + 7f, ref link.FriendsOnly, hitLeft: w - 30f);
            y += 32f;
        }
        y = DrawRemove(c, x, y + 6f, w, out var removed);
        ImGui.PopID();
        if (removed)
        {
            links.Remove(link);
            touched = true;
            Close();
        }
        return y;
    }

    private float DrawAddCard(in Canvas c, float x, float y, float w)
    {
        const float row = 38f;
        if (focusCard && cardHeight > 0f)
        {
            ImGui.SetKeyboardFocusHere();
            focusCard = false;
        }
        var before = addText.Length;
        var typed = c.Input("##link", x, y, w - CloseSize + 2f, FieldHeight, ref addText, "Paste a link", covered: ScreenshotMode.On);
        var entered = ImGui.IsItemDeactivated() && EnterPressed;
        DrawClose(c, x + w, y);
        y += FieldHeight + 8f;
        if (typed) addProblem = null;
        // Not with every letter that is typed: an address is already one before it is complete.
        if ((entered || typed && addText.Length > before + 3) && LinkSite.OfAddress(addText) is var (site, link))
        {
            if (link is null) addProblem = site.Problem(addText, "");
            else Add(site, site.ToEdit(link.Handle));
        }
        if (addProblem is not null) y = DrawProblem(c, x, y, w, addProblem) + 6f;

        var half = (w + 12f) / 2f;
        for (var i = 0; i < LinkSite.All.Count; i++)
        {
            var (each, left, top) = (LinkSite.All[i], x - 6f + i % 2 * half, y + i / 2 * row);
            if (c.Hit(each.Kind, left, top, half, row, out var hovered)) Add(each, "");
            if (hovered) c.Rect(left, top, half, row, c.P.Hover, 9f);
            c.Icon(Fonts.Icon20, Icons.OfSite(each.Kind), left + 8f, top + 9f, c.P.Text);
            c.Text(Fonts.Body, left + 38f, top, row, c.P.Text, each.Name);
        }
        return y + (LinkSite.All.Count + 1) / 2 * row - 4f;
    }

    private void Add(LinkSite site, string text)
    {
        var link = new LinkDraft(site, text, "");
        links.Add(link);
        touched = true;
        Open(Card.Link, link);
        // Nothing is left to write for one that was pasted, except what to call it.
        focusCard = text.Length == 0 || site.TakesName;
    }
}
