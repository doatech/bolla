using System;
using System.Linq;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// State: one of SocialStates. WithBubble: the bubble and the card it opens into, instead of only the card.
internal readonly record struct BubblePreview(Profile Profile, string Name, string CharacterName, string State, bool WithBubble = false);

// "My Profile" in the main window: the player's own profile, and the way into editing it. What is edited, and how it is kept or dropped, is in OwnProfile.Draft.cs,
// the page it is edited on in OwnProfile.Page.cs, the boxes that open on it in OwnProfile.Cards.cs, and theme, visibility and presets next to it in OwnProfile.Side.cs, OwnProfile.Colours.cs and OwnProfile.Presets.cs.
internal sealed partial class OwnProfile
{
    private readonly Configuration config;
    private readonly RelayClient relay;
    private readonly Pictures pictures;
    private readonly Func<Session?> session;
    // seen: what a friend or the others get to see of what is edited.
    private readonly ProfileView view, seen;
    private readonly Circles circles;
    private readonly PlayerActions actions;
    private readonly StatusMenu status;
    private readonly DiscordConnection discord;
    private readonly Action disconnect;

    private OwnCharacter? owner;
    private bool changed = true;
    private (Profile? Profile, string Name, uint World) shown;
    private float cardBottom;
    // The status that is written on the page itself, null while there is none.
    private string? newStatus;
    private bool focusStatus;
    // In a narrow window the margins are smaller.
    private bool narrow;
    private float Pad => Margin(narrow);
    // How much of the bottom of the page a banner lies on.
    public float Covered { get; set; }

    public static bool IsNarrow(float width) => width < 590f;
    public static float Margin(bool narrow) => narrow ? 22f : 28f;
    // How far the card reaches past the text on it.
    public static float Bleed(bool narrow) => narrow ? 12f : 16f;
    public static float BannerHeight(float column) => MathF.Min(224f, column * BannerSize.Ratio);

    public OwnProfile(Configuration config, RelayClient relay, Pictures pictures, Func<Session?> session, Circles circles, PlayerActions actions, DiscordConnection discord, Action disconnect)
    {
        this.config = config;
        (this.discord, this.disconnect) = (discord, disconnect);
        this.relay = relay;
        this.pictures = pictures;
        this.session = session;
        this.circles = circles;
        this.actions = actions;
        view = new ProfileView(pictures) { StateButton = StatusMenu.ButtonWidth };
        seen = new ProfileView(pictures);
        status = new StatusMenu(config, relay);
    }

    public Palette Palette => view.Palette;
    public Theme Theme => Theme.Of(view.Profile);
    public string Title => Editing && viewer == Viewer.You ? "Edit profile" : "My profile";
    // Each keeps its own scroll position.
    public string PaneId => !Editing ? "##profile" : viewer == Viewer.You ? "##editprofile" : "##seenprofile";

    // While it is edited, so that the player sees how it looks on the bubble.
    public BubblePreview? Preview => Editing && seenPreview is { } profile ? PreviewOf(profile) : null;

    // For the settings of the bubbles.
    public BubblePreview? WithBubble => PreviewOf(Editing ? preview : config.Me.Profile, withBubble: true);

    // Not before the window has seen that another character is logged in: name and draft are still those of the one before.
    private BubblePreview? PreviewOf(Profile profile, bool withBubble = false) => owner != config.Me ? null
        : new(profile, profile.Name.Length > 0 && !view.CoversName ? profile.Name : shown.Name, shown.Name, session()?.State ?? SocialStates.Online, withBubble);

    // Before anything is drawn, so the whole window has this frame's colours.
    public void Refresh()
    {
        pipette.StopWhenGone();
        // What was being written belongs to the character before.
        if (owner != config.Me) Stop();
        owner = config.Me;
        TakeDiscord();
        if (touched) Keep();
        var me = session();
        var profile = Editing ? draft : config.Me.Profile;
        // In PvP there is no session, and ScreenshotMode still has to know the name it covers.
        var name = me?.Name is { Length: > 0 } known ? known : config.MyName is { Length: > 0 } last ? last : "Your name";
        var wanted = (profile, name, me?.World ?? 0);
        view.Fc = config.ShareFc ? me?.Fc : null;
        if (changed || shown != wanted)
        {
            view.Set(profile, name, wanted.Item3);
            if (Editing) preview = profile.Normalized();
            seenPreview = viewer == Viewer.You ? preview : profile.SeenBy(viewer == Viewer.Friend);
            // Filled buttons are hard to see on the sidebar's colour.
            sidePalette = view.Palette with { Button = view.Palette.Selected, ButtonHover = Palette.Mix(view.Palette.Selected, view.Palette.Text, 0.055) };
            if (Editing && viewer != Viewer.You) seen.Set(seenPreview ?? new Profile(), name, wanted.Item3);
        }
        (shown, changed) = (wanted, false);
        view.NameIsEdited = seen.NameIsEdited = Editing;
        view.HidesStatus = newStatus is not null;
        view.Job = seen.Job = me?.Job ?? 0;
        view.State = seen.State = me is null || config.Invisible || !config.Me.Online || !config.Me.ShareProfile ? null : me.State;
        seen.Fc = viewer == Viewer.Others && IsFriendsOnly("fc") ? null : view.Fc;
    }

    // From y = 0, below the title row. Returns the height it needs.
    public float Draw(in Canvas c, float width)
    {
        narrow = IsNarrow(width);
        var column = width - 2f * Pad;
        if (toTop) ImGui.SetScrollY(0f);
        toTop = false;
        return !Editing ? DrawOwn(c, column) : viewer == Viewer.You ? DrawPage(c, column) : DrawSeen(c, column);
    }

    private float DrawOwn(in Canvas c, float column)
    {
        var y = view.DrawBanner(c, Pad, 0f, column, BannerHeight(column));
        y = DrawHead(c, y, column);
        if (view.Fc is not null)
        {
            view.DrawFreeCompany(c, Pad, y + 10f, column);
            y += 46f;
        }
        y += 12f;

        BeginCard(c, y, column);
        var first = true;

        void Separate(in Canvas canvas)
        {
            if (!first) canvas.Line(Pad, y, column);
            first = false;
        }

        if (view.HasAbout)
        {
            Separate(c);
            DrawPlateButton(c, Pad + c.Width(Fonts.Heading, ProfileView.AboutTitle) + 10f, y + 13f);
            y = view.DrawAbout(c, Pad, y, column) + 16f;
        }
        if (view.HasLinks)
        {
            Separate(c);
            y = DrawLinks(c, y, column) + 12f;
        }
        if (circles.Shown)
        {
            Separate(c);
            y = circles.Draw(c, Pad, y, column);
        }
        else if (circles.CanStart)
        {
            Separate(c);
            if (c.QuietButton("##addcircles", Pad, y + 10f, Icons.Plus, "Create Circle", c.P.Quiet)) circles.Edit();
            y += 52f;
        }
        return EndCard(c, y);
    }

    // A panel colour turns the sections into one card, which has to be there before what stands on it: its height is the last frame's.
    private void BeginCard(in Canvas c, float y, float column)
    {
        if (c.P.HasCard) c.Rect(Pad - Bleed(narrow), y, column + 2f * Bleed(narrow), cardBottom - y, c.P.Card, 14f);
        else c.Line(Pad, y, column);
    }

    private float EndCard(in Canvas c, float y)
    {
        cardBottom = y;
        return c.P.HasCard ? y + 12f : y;
    }

    // As a friend or the others see it.
    private float DrawSeen(in Canvas c, float column)
    {
        if (viewer == Viewer.Others && ForFriends)
        {
            const string nothing = "Others can't see your profile";
            c.Icon(Fonts.Icon21, Icons.Hide, Pad + (column - 21f) / 2f, 90f, c.P.HeadQuiet);
            c.Text(Fonts.Body, Pad + (column - c.Width(Fonts.Body, nothing)) / 2f, 118f, 24f, c.P.HeadQuiet, nothing);
            return 160f;
        }
        var y = seen.DrawBanner(c, Pad, 0f, column, BannerHeight(column));
        y = seen.DrawHead(c, Pad, y, column, 0f, out _);
        if (seen.Fc is not null)
        {
            seen.DrawFreeCompany(c, Pad, y + 10f, column);
            y += 46f;
        }
        if (!seen.HasAbout && !seen.HasLinks) return y + 12f;
        y += 12f;
        BeginCard(c, y, column);
        if (seen.HasAbout) y = seen.DrawAbout(c, Pad, y, column) + 16f;
        if (seen.HasLinks)
        {
            if (seen.HasAbout) c.Line(Pad, y, column);
            y = seen.DrawLinks(c, Pad, y, column) + 14f;
        }
        return EndCard(c, y);
    }

    private float DrawHead(in Canvas c, float banner, float column)
    {
        const float gap = 8f;
        // Nothing to look at yet: the way to change that stands out.
        var empty = view.Profile is { Bio.Length: 0, Tags.Count: 0, Links.Count: 0, Avatar.Length: 0, Banner.Length: 0 };
        var edit = narrow ? "Edit" : "Edit profile";
        var (width, plate) = (c.TextButtonWidth(edit, icon: true), !view.HasAbout);
        var buttons = width + gap + (plate ? OtherProfile.ActionSize + gap : 0f);
        var bottom = view.DrawHead(c, Pad, banner, column, buttons, out var statusEnd);
        var right = Pad + column;
        if (c.TextButton("##edit", right - width, banner + 6f, edit, primary: empty, icon: Icons.Pencil)) Edit();
        if (plate) DrawPlateButton(c, right - width - gap - OtherProfile.ActionSize, banner + 4f);
        status.Draw(c, view.StateLeft, view.StateTop, view.State, session()?.State);
        return DrawStatus(c, banner, bottom, statusEnd, right - buttons, right);
    }

    // The status can be changed right here, without the rest of the profile. Next to the name there is room for it from statusEnd to right, below it up to edge. Returns the bottom.
    private float DrawStatus(in Canvas c, float banner, float bottom, float statusEnd, float right, float edge)
    {
        var left = Pad + ProfileView.TextLeft;
        if (newStatus is not null)
        {
            var beside = right - statusEnd >= 260f;
            var (x, y) = beside ? (statusEnd, banner + 5f) : (left, bottom + 2f);
            DrawStatusField(c, x, y, MathF.Min(420f, (beside ? right : edge) - x), newStatus);
            return beside ? bottom : bottom + 40f;
        }
        if (view.Profile.Status.Length > 0)
        {
            var (x, y, w, h) = view.StatusArea;
            if (c.Hit("##status", x - 6f, y, w + 12f, h, out var hovered)) StartStatus();
            if (!hovered) return bottom;
            c.Dl.AddRectFilled(c.At(x - 6f, y), c.At(x + w + 6f, y + h), Rgb.ToAbgr(c.P.HeadText, 0.08f), 8f * c.S);
            c.Tip("Change status");
            return bottom;
        }
        const string add = "Status";
        var fits = statusEnd + c.Width(Fonts.Body, add) + 36f < right;
        if (c.QuietButton("##status", fits ? statusEnd + 2f : left + 1f, fits ? banner + 7f : bottom, Icons.Plus, add, c.P.HeadQuiet, 30f)) StartStatus();
        return fits ? bottom : bottom + 30f;
    }

    private void StartStatus() => (newStatus, focusStatus) = (config.Me.Profile.Status, true);

    private void DrawStatusField(in Canvas c, float x, float y, float w, string text)
    {
        const float h = 34f;
        if (focusStatus) ImGui.SetKeyboardFocusHere();
        focusStatus = false;
        var field = w - 2f * h;
        c.Input("##newstatus", x, y, field, h, ref text, "Status", Fonts.Strong, beside: Beside(text.Length, Profile.MaxStatus), ink: Ink.On(StatusColour.Of(view.State), c.P.Field));
        var (done, cancelled) = (ImGui.IsItemDeactivated() && EnterPressed, ImGui.IsItemDeactivated() && ImGui.IsKeyPressed(ImGuiKey.Escape));
        InField(c, "##newstatus", x + field, y, h, ref text, Profile.MaxStatus);
        done |= c.IconButton("##savestatus", x + field, y, h, Fonts.Icon19, Icons.Check, c.P.OnWindow(c.P.Accent), "Save");
        cancelled |= c.IconButton("##nostatus", x + field + h, y, h, Fonts.Icon19, Icons.X, c.P.HeadQuiet, "Cancel");
        newStatus = done || cancelled ? null : text;
        if (!done) return;
        var profile = config.Me.Profile.Normalized();
        profile.Status = text;
        Publish(profile);
    }

    private static bool EnterPressed => ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter);

    // What is left free in a field, at its right, for what InField draws there.
    private static float Beside(int length, int most) => length < most * 0.8f ? 36f : 82f;

    // The emoji and, near the limit, how much is left. right: of the field. True when an emoji was put in.
    private static bool InField(in Canvas c, string field, float right, float y, float h, ref string text, int most)
    {
        c.Counter(right - 40f, y, h, text.Length, most);
        return EmojiPicker.Button(c, field, right - EmojiPicker.ButtonSize - 1f, y + (h - EmojiPicker.ButtonSize) / 2f, ref text, most);
    }

    // As on the profiles of others, and with the same limits.
    private void DrawPlateButton(in Canvas c, float x, float y)
    {
        var me = session();
        if (c.IconButton("##plate", x, y, OtherProfile.ActionSize, Fonts.Icon20, Icons.Plate, c.P.Body, "Adventurer Plate", c.P.Button, c.P.ButtonHover, 10f, enabled: me is not null))
            actions.ViewPlate(new Person(me!.Ident, me.Name, me.World));
    }

    private float DrawLinks(in Canvas c, float y, float column)
    {
        var me = config.Me;
        var bottom = view.DrawLinks(c, Pad, y, column, me.LinksClosed);
        if (c.IconButton("##closelinks", Pad + c.Width(Fonts.Heading, ProfileView.LinksTitle) + 6f, y + 14f, 34f, Fonts.Icon17, me.LinksClosed ? Icons.CaretDown : Icons.CaretUp, c.P.Quiet, me.LinksClosed ? "Open" : "Close"))
        {
            me.LinksClosed = !me.LinksClosed;
            config.Save();
        }
        return bottom;
    }

    // The window is gone, and with it what the pipette was opened from.
    public void ClosePipette() => pipette.Stop();

    private void Publish(Profile profile)
    {
        config.Me.Profile = profile.Normalized();
        changed = true;
        config.Save();
        relay.Poke();
    }
}
