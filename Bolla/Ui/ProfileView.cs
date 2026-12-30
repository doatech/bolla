using System;
using System.Collections.Generic;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Utility;

namespace Bolla.Ui;

// The parts of a profile, drawn the same way for the player's own and for someone else's. x and w are the content column.
internal sealed class ProfileView(Pictures pictures)
{
    public const float RowHeight = 42f;
    // The picture itself, inside its ring.
    public const float PortraitSize = AvatarSize - 8f;
    public const float AvatarSize = 92f, TextLeft = AvatarSize + 16f;
    private const float PlainBanner = 96f;
    private const float CoveredName = 150f;
    public const float CoveredHandle = 96f;
    public const float CoveredCompany = 124f;

    // Text: the name there. Url null: a click copies Handle. Asks: a click shows the address first.
    private sealed record LinkRow(char Icon, string Text, string Tip, string Handle = "", string? Url = null, bool Clickable = false, bool Asks = false)
    {
        public bool Copies => Clickable && Url is null;
    }

    private readonly WrappedText bio = new(), status = new();
    private readonly List<LinkRow> links = [];
    // who: the character and its world. Only the world on the player's own page, and when the name above is already the character's.
    private string characterName = "", homeWorld = "", who = "";
    private long copiedUntil;
    private const float QuestionWidth = 320f;
    // The address a click asked about, "" for none, and the row it was on.
    private string asked = "";
    private bool asking;
    private Vector2 askedMin, askedMax;
    private readonly WrappedText question = new(), address = new(), warning = new() { Text = PrivacyText.OpenOther };

    public Profile Profile { get; private set; } = new();
    public Palette Palette { get; private set; } = Palette.Default;
    public uint NameInk => Profile.NameColor is { } own ? OnWindow(own) : HeadInk;
    public uint TextInk => Profile.Text is { } own ? OnCard(own) : Palette.Text;
    private uint HeadInk => Profile.Text is { } own ? OnWindow(own) : Palette.HeadText;
    private uint BodyInk => Profile.Text is { } own ? OnCard(own) : Palette.Body;
    private uint OnWindow(uint colour) => Ink.On(colour, Palette.Lightest, Palette.Darkest);
    private uint OnCard(uint colour) => Palette.HasCard ? Ink.On(colour, Palette.Card) : OnWindow(colour);
    public string Name { get; private set; } = "";
    // While it is being written: with one letter missing it would no longer count as the character's name.
    public bool NameIsEdited { get; set; }
    public bool CoversName => ScreenshotMode.On && NameIsEdited || ScreenshotMode.Covers(Name, characterName);
    public uint Job { get; set; }
    // As in ProfileTarget.
    public string? State { get; set; }
    public FreeCompany? Fc { get; set; }
    // The player's own page draws the status itself, as a button this wide, at StateLeft and StateTop.
    public float StateButton { get; init; }
    public float StateLeft { get; private set; }
    public float StateTop { get; private set; }
    // Where the status was drawn, nowhere while the player writes it.
    public (float X, float Y, float W, float H) StatusArea { get; private set; }
    public bool HidesStatus { get; set; }

    public bool HasAbout => Profile.Bio.Length > 0 || Profile.Tags.Count > 0;
    public bool HasLinks => links.Count > 0;

    // Works out everything that doesn't change from frame to frame. Call it again after changing the profile.
    public void Set(Profile profile, string characterName, uint world)
    {
        Profile = profile;
        Palette = Palette.For(profile);
        Name = profile.Name.Length > 0 ? profile.Name : characterName;
        bio.Text = profile.Bio;
        status.Text = profile.Status;
        (this.characterName, homeWorld) = (characterName, GameArt.World(world));
        who = StateButton > 0f || Name == characterName ? homeWorld : $"{characterName} from {homeWorld}";
        links.Clear();
        foreach (var link in profile.Links)
        {
            if (link is null || LinkSite.Of(link) is not { } site) continue;
            var icon = Icons.OfSite(link.Kind);
            if (link.IsValid && link.NoButton) links.Add(new LinkRow(icon, LinkSite.Label(link), link.Kind == Link.Other ? link.Handle : site.Name));
            if (!link.IsValid || link.NoButton) continue;
            var url = site.Url(link.Handle);
            // The only name of a Discord profile link is a long number.
            var text = link.Kind == "discord" && url is not null ? site.Name : LinkSite.Label(link);
            links.Add(new LinkRow(icon, text, url is not null ? $"Open {url}" : $"Copy {site.Name} name", link.Handle, url, true, link.Kind == Link.Other));
        }
    }

    // Returns the bottom edge.
    public float DrawBanner(in Canvas c, float x, float y, float w, float height)
    {
        if (Profile.Banner.Length == 0) height = PlainBanner;
        if (pictures.Banner(Profile, w * c.S) is { } picture)
        {
            var (min, size) = (c.At(x, y), new Vector2(w, height) * c.S);
            var (uv0, uv1) = PictureFrame.Part(picture.Size, size, Profile.BannerFrame);
            c.Dl.AddImageRounded(picture.Handle, min, min + size, uv0, uv1, 0xFFFFFFFF, 16f * c.S);
            return y + height;
        }
        c.Rect(x, y, w, height, Palette.Mix(c.P.Window, c.P.Accent, 0.16), 16f);
        c.Dl.PushClipRect(c.At(x, y), c.At(x + w, y + height), true);
        ReadOnlySpan<Vector3> bubbles = [new(0.62f, 0.95f, 46f), new(0.74f, 0.35f, 26f), new(0.86f, 0.8f, 62f), new(0.95f, 0.16f, 18f), new(0.5f, 0.3f, 12f)];
        foreach (var b in bubbles)
            c.Dl.AddCircleFilled(c.At(x + w * b.X, y + height * b.Y), b.Z * c.S, Rgb.ToAbgr(Palette.Mix(c.P.Window, c.P.Accent, 0.26)));
        c.Dl.PopClipRect();
        return y + height;
    }

    public void DrawPortrait(in Canvas c, float x, float bannerBottom)
    {
        var centre = c.At(x + AvatarSize / 2f, bannerBottom - 30f + AvatarSize / 2f);
        c.Hole(centre, AvatarSize / 2f * c.S);
        Widgets.Avatar(c.Dl, centre, PortraitSize / 2f * c.S, Profile, CoversName ? "" : Name, pictures.Avatar(Profile, PictureUse.Portrait), Fonts.Name);
    }

    // Portrait, name, status and world. right: how much to leave free for buttons. Returns the bottom edge.
    public float DrawHead(in Canvas c, float x, float bannerBottom, float w, float right, out float statusEnd)
    {
        DrawPortrait(c, x, bannerBottom);
        var covered = CoversName;

        var left = x + TextLeft;
        var room = w - TextLeft - right;
        var line = bannerBottom + 8f;
        var nameRoom = room - 28f - (StateButton > 0f ? StateButton - 18f : 0f);
        var nameWidth = MathF.Min(covered ? CoveredName : c.Width(Fonts.Name, Name), nameRoom);
        if (covered) c.Cover(left, line, 28f, nameWidth, 17f, c.P.HeadText);
        else c.TextFit(Fonts.Name, left, line, 28f, NameInk, Name, nameRoom);
        (StateLeft, StateTop) = (left + nameWidth + 8f, line + 5f);
        if (StateButton == 0f && State != "") c.Presence(State, StateLeft, StateTop);
        statusEnd = left + nameWidth + (StateButton > 0f ? StateButton + 16f : State != "" ? 34f : 12f);

        var bottom = line + 52f;
        StatusArea = default;
        if (Profile.Status.Length > 0 && !HidesStatus)
        {
            var ink = OnWindow(StatusColour.Of(State));
            var statusWidth = c.Width(Fonts.Strong, Profile.Status);
            if (statusWidth <= left + room - statusEnd)
            {
                c.Text(Fonts.Strong, statusEnd, line + 2f, 23f, ink, Profile.Status);
                StatusArea = (statusEnd, line, statusWidth, 28f);
                statusEnd += statusWidth;
            }
            else
            {
                // Too long to stand next to the name: below it, as many lines as it takes.
                var height = status.Draw(c, Fonts.Strong, left, bottom + 2f, w - TextLeft, 22f, ink);
                StatusArea = (left, bottom, w - TextLeft, height + 2f);
                bottom += 2f + height;
            }
        }

        DrawWorld(c, left, line + 32f, room);
        return bottom + 2f;
    }

    // Job and home world.
    public void DrawWorld(in Canvas c, float x, float y, float w)
    {
        if (homeWorld.Length == 0) return;
        var left = x;
        if (GameArt.Job(Job) is { } job)
        {
            var min = c.At(x - 1f, y);
            c.Dl.AddImage(job.Handle, min, min + new Vector2(20f, 20f) * c.S);
            left += 23f;
        }
        var text = who;
        if (ScreenshotMode.On && who != homeWorld)
        {
            c.Cover(left, y, 20f, CoveredHandle, 11f, c.P.HeadQuiet);
            (text, left) = (homeWorld, left + CoveredHandle + 8f);
        }
        if (!c.TextFit(Fonts.Body, left, y, 20f, c.P.HeadQuiet, text, x + w - left)) return;
        ImGui.SetCursorScreenPos(c.At(left, y));
        ImGui.Dummy(new Vector2(x + w - left, 20f) * c.S);
        if (ImGui.IsItemHovered()) c.Tip(text, Fonts.Body);
    }

    public void DrawFreeCompany(in Canvas c, float x, float y, float width)
    {
        if (Fc is not { } fc) return;
        Widgets.Crest(c, x, y, fc.Crest);
        if (ScreenshotMode.On) c.Cover(x + 32f, y, 36f, MathF.Min(CoveredCompany, width - 32f), 12f, c.P.HeadText);
        else c.TextFit(Fonts.Strong, x + 32f, y, 36f, HeadInk, fc.Name, width - 32f);
    }

    // y is the line above the section. Each returns the bottom of its content.
    public const string AboutTitle = "About me", LinksTitle = "Connections";

    public float DrawAbout(in Canvas c, float x, float y, float w)
    {
        c.Text(Fonts.Heading, x, y + 15f, 32f, TextInk, AboutTitle);
        var at = y + 51f;
        if (Profile.Bio.Length > 0)
        {
            // Lines as close as in the editor, or pictures made of text fall apart.
            var line = Fonts.Body.Size / c.S;
            var around = 23f - line;
            at += bio.Draw(c, Fonts.Body, x, at + around / 2f, w, line, BodyInk) + around;
        }
        if (Profile.Tags.Count > 0) at = DrawTags(c, x, Profile.Bio.Length > 0 ? at + 10f : at + 2f, w);
        return at;
    }

    private float DrawTags(in Canvas c, float x, float y, float w)
    {
        var at = x;
        var hash = c.Width(Fonts.Tag, "#");
        foreach (var tag in Profile.Tags)
        {
            var before = tag.StartsWith('#') ? 0f : hash;
            var width = MathF.Min(w, c.Width(Fonts.Tag, tag) + 20f + before);
            if (at > x && at + width > x + w) (at, y) = (x, y + 32f);
            c.Rect(at, y, width, 26f, c.P.TagFill, 8f);
            if (before > 0f) c.Text(Fonts.Tag, at + 10f, y, 25f, c.P.TagText, "#");
            c.TextFit(Fonts.Tag, at + 10f + before, y, 25f, c.P.TagText, tag, width - 19.5f - before);
            at += width + 6f;
        }
        return y + 26f;
    }

    // closed: only on the player's own page.
    public float DrawLinks(in Canvas c, float x, float y, float w, bool closed = false)
    {
        c.Text(Fonts.Heading, x, y + 15f, 32f, TextInk, LinksTitle);
        if (closed) return y + 47f;
        var list = c.From(x - 10f, y + 51f);
        for (var i = 0; i < links.Count; i++)
        {
            ImGui.PushID(i);
            DrawLink(list, links[i], i * RowHeight, w + 10f);
            ImGui.PopID();
        }
        DrawQuestion(c);
        return y + 51f + links.Count * RowHeight;
    }

    // Before an address its owner picked freely is opened. Always all of it, however long: what is shown is what opens.
    private void DrawQuestion(in Canvas c)
    {
        if (asked.Length == 0) return;
        if (asking) ImGui.OpenPopup("##open");
        asking = false;
        const float inner = QuestionWidth - 32f;
        var addressTop = 14f + question.Height(c, Fonts.Strong, inner, 21f) + 6f;
        var warningTop = addressTop + address.Height(c, Fonts.Body, inner, 21f) + 8f;
        var height = warningTop + warning.Height(c, Fonts.Small, inner, 18f) + 58f;
        if (!Popup.Begin("##open", c.P, QuestionWidth, height, askedMin, askedMax with { X = askedMin.X + QuestionWidth * c.S }, out var box))
        {
            asked = "";
            return;
        }
        question.Draw(box, Fonts.Strong, 16f, 14f, inner, 21f, box.P.Text);
        address.Draw(box, Fonts.Body, 16f, addressTop, inner, 21f, box.P.Text);
        warning.Draw(box, Fonts.Small, 16f, warningTop, inner, 18f, box.P.Quiet);
        if (box.TextButton("##no", 12f, height - 44f, "Cancel") || ScreenshotMode.On) ImGui.CloseCurrentPopup();
        if (box.TextButton("##yes", QuestionWidth - 12f - box.TextButtonWidth("Open"), height - 44f, "Open"))
        {
            Util.OpenLink(asked);
            ImGui.CloseCurrentPopup();
        }
        Popup.End();
    }

    private void DrawLink(in Canvas c, LinkRow link, float y, float w)
    {
        var clicked = c.Hit("##link", 0f, y, w, RowHeight, out var hovered);
        if (hovered && link.Clickable) c.Rect(0f, y, w, RowHeight, c.P.Hover, 9f);
        c.Icon(Fonts.Icon21, link.Icon, 10f, y + 10.5f, TextInk);
        if (ScreenshotMode.On) c.Cover(43f, y, RowHeight, CoveredHandle, 11f, c.P.Text);
        else c.TextFit(Fonts.For(link.Text, Fonts.Medium, Fonts.Body), 43f, y, RowHeight, TextInk, link.Text, w - 43f - (link.Copies ? 40f : 10f));
        if (link.Copies) c.Icon(Fonts.Icon17, Icons.Copy, w - 27f, y + 12.5f, hovered ? c.P.Text : c.P.Quiet);
        // The browser would show whose it is.
        if (clicked && link.Clickable && !ScreenshotMode.On)
        {
            if (link.Asks)
            {
                (asked, asking, askedMin, askedMax) = (link.Handle, true, ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
                question.Text = $"Open {WebAddress.Host(asked)}?";
                address.Text = asked;
            }
            else if (link.Url is { } url)
            {
                Util.OpenLink(url);
            }
            else
            {
                ImGui.SetClipboardText(link.Handle);
                copiedUntil = Environment.TickCount64 + 2000;
            }
        }
        if (hovered) c.Tip(ScreenshotMode.On ? "Hidden" : link.Copies && Environment.TickCount64 < copiedUntil ? "Copied" : link.Tip);
    }
}
