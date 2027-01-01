using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Utility;

namespace Bolla.Ui;

// Shown in the main window instead of the profile while the gear is on.
internal sealed class SettingsPane(Configuration config, RelayClient relay, PlayerActions actions, DiscordConnection discord, DiscordButton connect, Action disconnect)
{
    // The privacy page (server/privacy.html) has the same address, and says the same about where to report a profile.
    private const string ContactEmail = "bolla@sent.com";
    // Straight to Discord, not by way of /discord on our server: it has to work while that is down too. The server has the same link.
    private const string DiscordInvite = "https://discord.gg/q3MrMVny9Q";

    private bool narrow;
    private float Pad => OwnProfile.Margin(narrow);
    // The cards are a little wider than the tabs and the texts.
    private const float Outdent = 4f;

    private enum Tab { Privacy, Bubbles, Players, About }

    private readonly Cards cards = new();
    // One wrapped text per paragraph on the page, in the order they are drawn.
    private readonly List<WrappedText> texts = [];
    private int nextText;
    private Tab tab;
    private SocialSnapshot? social;
    private int revision = -1;
    private (string Ident, string Name, string World, bool Blocked)[] players = [];
    private readonly DeleteBox delete = new(config, relay.Poke);
    // The long text about what Bolla needs is on the page instead of the tabs, and starts at its top.
    private bool toTop;
    // Where the licences are, once opening them didn't work. Set on a background thread.
    private volatile string? licencesAt;

    public bool ShowsText { get; private set; }

    // To the tabs, on the one from before.
    public void Open() => ShowsText = false;

    public void OpenSharing()
    {
        Open();
        tab = Tab.Privacy;
    }

    public bool ShowsBubbles => tab == Tab.Bubbles && !ShowsText;

    // Of the long text, with the way back to the tabs.
    public void DrawTitle(in Canvas c, float x, float y, float h)
    {
        if (c.IconButton("##back", x, y + (h - 34f) / 2f, 34f, Fonts.Icon20, Icons.Back, c.P.HeadQuiet, "Back")) Open();
        c.Text(Fonts.Heading, x + 44f, y, h, c.P.HeadText, PrivacyText.Needs);
    }

    // Returns the height it needs.
    public float Draw(in Canvas c, float width, float height)
    {
        nextText = 0;
        narrow = OwnProfile.IsNarrow(width);
        RefreshPlayers();
        var column = width - 2f * Pad;
        cards.Start(Pad - Outdent, column + 2f * Outdent);
        var bleed = OwnProfile.Bleed(narrow);
        if (c.P.HasCard) c.Rect(Pad - bleed, 0f, column + 2f * bleed, MathF.Max(lastHeight, height - 12f), c.P.Card, 14f);
        var top = c.P.HasCard ? 14f : 0f;
        var y = ShowsText ? top : DrawTabs(c, top, column) + 50f;
        if (ShowsText) DrawText(c, ref y, column);
        else switch (tab)
        {
            case Tab.Privacy: DrawPrivacy(c, ref y); break;
            case Tab.Bubbles: DrawBubbles(c, ref y); break;
            case Tab.Players: DrawPlayers(c, ref y, column); break;
            default: DrawAbout(c, ref y, column); break;
        }
        lastHeight = y + 8f;
        return c.P.HasCard ? lastHeight + 12f : lastHeight + 8f;
    }

    private float lastHeight;

    // Returns the top of the last row: they take two when the window is narrow.
    private float DrawTabs(in Canvas c, float y, float column)
    {
        var x = Pad;
        // All four fit in one row of the smallest window.
        var inset = narrow ? 9f : 14f;
        for (var each = Tab.Privacy; each <= Tab.About; each++)
        {
            var label = each switch
            {
                Tab.Privacy => "Privacy",
                Tab.Bubbles => "Bubbles",
                Tab.Players => "Players",
                _ => "About",
            };
            var w = c.Width(Fonts.Strong, label) + 2f * inset;
            if (x + w > Pad + column) (x, y) = (Pad, y + 40f);
            if (c.Hit(label, x, y, w, 36f, out var hovered)) tab = each;
            if (tab == each || hovered) c.Rect(x, y, w, 36f, tab == each ? c.P.Selected : c.P.Hover, 9f);
            c.Text(Fonts.Strong, x + inset, y, 36f, tab == each ? c.P.Text : c.P.Quiet, label);
            x += w + (narrow ? 2f : 4f);
        }
        return y;
    }

    // text may come from the server: it is only drawn.
    private void Paragraph(in Canvas c, ref float y, float w, string text, uint rgb, Face? face = null, float line = 20f)
    {
        if (nextText == texts.Count) texts.Add(new WrappedText());
        var wrapped = texts[nextText++];
        wrapped.Text = text;
        y += wrapped.Draw(c, face ?? Fonts.Small, Pad, y, w, line, rgb);
    }

    // One of the settings was flipped or chosen in this frame.
    private bool changed;

    private bool Switch(in Canvas c, string id, ref float y, Sign sign, string label, bool on, string what = "", bool active = true)
    {
        var start = c.BeginInactive(!active);
        changed |= cards.Switch(c, id, ref y, sign, label, what, ref on);
        c.EndInactive(!active, start);
        return on;
    }

    private void Keep()
    {
        if (!changed) return;
        changed = false;
        config.Save();
        relay.Poke();
    }

    private void DrawPrivacy(in Canvas c, ref float y)
    {
        cards.Title(c, ref y, ScreenshotMode.Name(config.MyName, "This character"));
        var card = cards.Open(c, y);
        DrawConnect(card, ref y);
        DrawShare(card, ref y);
        cards.Close(ref y);

        // Those about the own profile stay active without one, to be chosen before it is shared.
        cards.Title(c, ref y, "All your characters");
        card = cards.Open(c, y);
        config.ShareBubbleStatus = Switch(card, "##sharestatus", ref y, new(Icons.TalkFill, Hue.Blue), "Share my status in my bubble", config.ShareBubbleStatus, PrivacyText.BubbleStatus);
        config.ShareJob = Switch(card, "##job", ref y, new(Icons.SwordFill, Hue.Amber), "Share my job with friends", config.ShareJob);
        config.ShareFc = Switch(card, "##fc", ref y, new(Icons.HeartFill, Hue.Pink), "Share my Free Company", config.ShareFc);
        cards.Close(ref y);

        card = cards.Open(c, y);
        DrawAskers(card, ref y);
        config.ShowPictures = Switch(card, "##pictures", ref y, new(Icons.PictureFill, Hue.Violet), "Show pictures", config.ShowPictures);
        if (discord.Name is { } account && cards.Button(card, "##discord", ref y, new(Icons.DiscordFill, Hue.Discord), "Discord", account.Length == 0 || ScreenshotMode.On ? "Connected" : account, "Disconnect", anyLetter: true)) disconnect();
        // Only a debug build has more than one.
        if (BollaServer.All.Length > 1) DrawServer(card, ref y);
        cards.Close(ref y);

        cards.Title(c, ref y, "Your data");
        card = cards.Open(c, y);
        if (cards.Link(card, "##text", ref y, new(Icons.CloudFill, Hue.Grey), PrivacyText.Needs, PrivacyText.NeedsInOneLine, Icons.CaretRight)) ShowsText = toTop = true;
        // Discord wants it linked in here.
        if (cards.Link(card, "##policy", ref y, new(Icons.ShieldFill, Hue.Grey), "Privacy policy", "", Icons.Outside)) Util.OpenLink($"{BollaServer.Url}/privacy");
        cards.Close(ref y);
        DrawDanger(c, ref y);
        Keep();
    }

    private static readonly Connection Disconnected = Connection.Off("");
    // How the connection stands, and what was made of it: the text for each state is only put together once.
    private (Connection? Of, int Seconds, string Text) standing;

    private void DrawConnect(in Canvas c, ref float y)
    {
        // The relay may only notice after its next attempt that it was switched off.
        var now = config.Me.Online ? relay.Connection : Disconnected;
        var failing = now.State == LinkState.Failing;
        var seconds = failing ? relay.SecondsToRetry : 0;
        if (!ReferenceEquals(standing.Of, now) || standing.Seconds != seconds) standing = (now, seconds, Words(now, seconds));
        var stillOpen = config.Me is { ShareProfile: true, Online: false };
        var hue = now.State switch { LinkState.Connected => Hue.Green, LinkState.Failing => Hue.Red, _ => Hue.Grey };
        var on = config.Me.Online;
        // Can contain an error message from the server or Windows.
        changed |= cards.Switch(c, "##online", ref y, new(Icons.PlugFill, hue), "Connect", stillOpen ? PrivacyText.StillOpen : standing.Text, ref on,
            stillOpen || failing ? c.P.OnCard(Canvas.Danger) : null, anyLetter: now.Detail.Length > 0);
        config.Me.Online = on;

        // When the profile was refused, the reason is where it is shared.
        static string Words(Connection now, int seconds) => now.State switch
        {
            LinkState.Connected => $"{now.Title}, {now.PingMs} ms{(now.Refused || now.Detail.Length == 0 ? "" : ". ")}{(now.Refused ? "" : now.Detail)}",
            LinkState.Failing => $"{now.Title}. {(seconds > 0 ? $"Trying again in {seconds} s." : "Trying again now.")}{(now.Detail.Length > 0 ? "\n" : "")}{now.Detail}",
            _ => now.Detail.Length > 0 ? $"{now.Title}. {now.Detail}" : now.Title,
        };
    }

    private (string Detail, string Seen, bool Lost, string Text) refused = ("", "", false, "");

    private void DrawShare(in Canvas c, ref float y)
    {
        var share = config.Me.ShareProfile;
        var now = config.Me.Online ? relay.Connection : Disconnected;
        var isRefused = now is { State: LinkState.Connected, Refused: true };
        var what = delete.ShareText(isConnected: now.State == LinkState.Connected && !isRefused);
        var lost = isRefused && share && now is { Taken: true, NeedsDiscord: false };
        if (isRefused)
        {
            // While it is shared, that nobody gets to see it takes the place of who does.
            var seen = share ? "" : what;
            if (refused.Detail != now.Detail || refused.Seen != seen || refused.Lost != lost)
                refused = (now.Detail, seen, lost, $"{seen}{(share ? "" : "\n")}{now.Detail}{(lost ? $" {PrivacyText.SendClaim}" : "")}");
            what = refused.Text;
        }
        if (cards.Switch(c, "##share", ref y, new(Icons.UserFill, Hue.Purple), "Share my profile", what, ref share, ink: isRefused ? c.P.Text : null, anyLetter: isRefused)) delete.SetShared(share);
        if (isRefused && now.NeedsDiscord)
        {
            connect.Draw(c, cards.Left, ref y, cards.Width);
            y += 14f;
        }
        else if (lost)
        {
            if (c.TextButton("##claim", cards.Left, y, "Copy claim code") && relay.ClaimCode() is { } code)
            {
                ImGui.SetClipboardText(code);
                PlayerActions.Notify("Copied.", NotificationType.Info);
            }
            y += 46f;
        }
    }

    private void DrawAskers(in Canvas c, ref float y)
    {
        var none = config.Askers != Askers.Near ? "" : !config.Me.ShareProfile ? PrivacyText.NoneNotShared : config.Invisible ? PrivacyText.NoneOffline : "";
        var picked = (Askers)cards.Choice(c, "##askers", ref y, new(Icons.UserPlusFill, Hue.Teal), "Friend requests from", none, (int)config.Askers, "Everyone", "Players near me", "Nobody");
        changed |= picked != config.Askers;
        config.Askers = picked;
    }

    private static readonly string[] Servers = [.. BollaServer.All.Select(server => server.Name)];

    private void DrawServer(in Canvas c, ref float y)
    {
        var now = Math.Max(0, Array.FindIndex(BollaServer.All, server => server.Url == config.ServerUrl));
        var picked = cards.Choice(c, "##server", ref y, new(Icons.CloudFill, Hue.Grey), "Server", BollaServer.All[now].Url, now, Servers);
        if (picked == now) return;
        config.ServerUrl = BollaServer.All[picked].Url;
        changed = true;
    }

    private (string Name, string Text) deletes = ("", "");

    // Not there while the server has nothing of this character.
    private void DrawDanger(in Canvas c, ref float y)
    {
        if (!delete.Offered && !delete.IsWaiting) return;
        var red = c.P.OnCard(Canvas.Danger);
        cards.Title(c, ref y, "Danger zone", red);
        var card = cards.Open(c, y);
        var name = ScreenshotMode.Name(config.MyName, "this character");
        if (deletes.Name != name) deletes = (name, $"Delete {name}'s data");
        // The question that comes next has the name in it anyway.
        var title = c.Width(Fonts.Medium, deletes.Text) <= cards.Width - c.TextButtonWidth("Delete") - 12f ? deletes.Text : "Delete this character's data";
        if (delete.IsWaiting) cards.Row(card, ref y, new(Icons.TrashFill, Hue.Red), title, delete.WaitingText, 0f);
        else if (cards.Button(card, "##delete", ref y, new(Icons.TrashFill, Hue.Red), title, PrivacyText.Deletes, "Delete", danger: true)) delete.Ask();
        cards.Close(ref y, red);
        delete.Draw(c);
    }

    private void DrawText(in Canvas c, ref float y, float w)
    {
        if (toTop) ImGui.SetScrollY(0f);
        toTop = false;
        c.Text(Fonts.Tag, Pad, y, 22f, c.P.Text, "In short");
        y += 23f;
        foreach (var line in PrivacyText.InShort)
        {
            Paragraph(c, ref y, w, line, c.P.Quiet);
            y += 6f;
        }
        y += 12f;
        foreach (var (title, text) in PrivacyText.Full)
        {
            c.Text(Fonts.Tag, Pad, y, 22f, c.P.Text, title);
            y += 23f;
            foreach (var part in text)
            {
                Paragraph(c, ref y, w, part, c.P.Quiet);
                y += 6f;
            }
            y += 12f;
        }
    }

    private void DrawBubbles(in Canvas c, ref float y)
    {
        // Some also change the player's own bubble, which shows here without a connection.
        var shown = config.ShowOverlay;
        var others = shown && config.Me.Online;
        cards.Title(c, ref y, "When bubbles show");
        var card = cards.Open(c, y);
        config.ShowOverlay = Switch(card, "##show", ref y, new(Icons.ChatFill, Hue.Purple), "Show bubbles above players", shown);
        config.HideInDutyAndCombat = Switch(card, "##duty", ref y, new(Icons.SwordFill, Hue.Red), "Hide in combat", config.HideInDutyAndCombat, active: shown);
        config.ShowOwnPill = Switch(card, "##own", ref y, new(Icons.SmileyFill, Hue.Pink), "Show my own bubble", config.ShowOwnPill, active: others && config.Me.ShareProfile && !config.Invisible);
        config.BubbleDistance = Slider(card, "##distance", ref y, new(Icons.RulerFill, Hue.Teal), "Show within", config.BubbleDistance, 5f, 50f, "yalms", others);
        config.MaxPills = (int)Slider(card, "##count", ref y, new(Icons.StackFill, Hue.Blue), "Bubbles at once", config.MaxPills, 1f, 50f, "", others);
        cards.Close(ref y);

        cards.Title(c, ref y, "How they look");
        card = cards.Open(c, y);
        config.BubblePictureOnly = Switch(card, "##pictureonly", ref y, new(Icons.PictureFill, Hue.Violet), "Show only pictures", config.BubblePictureOnly, active: shown);
        config.BubbleSize = (int)Slider(card, "##size", ref y, new(Icons.SizeFill, Hue.Blue), "Size", config.BubbleSize, Configuration.SmallestSize, Configuration.LargestSize, "%", shown, 5f);
        config.BubbleOpacity = (int)Slider(card, "##opacity", ref y, new(Icons.OpacityFill, Hue.Teal), "Opacity", config.BubbleOpacity, 0f, 100f, "%", shown);
        config.PillOffset = Slider(card, "##offset", ref y, new(Icons.UpDownFill, Hue.Amber), "Move up", config.PillOffset, -100f, 100f, "px", shown);
        cards.Close(ref y);

        cards.Title(c, ref y, "Preview");
        card = cards.Open(c, y);
        DrawPreviewChoice(card, ref y, others);
        config.CardSize = (int)Slider(card, "##cardsize", ref y, new(Icons.SizeFill, Hue.Blue), "Size", config.CardSize, Configuration.SmallestSize, Configuration.LargestSize, "%", shown, 5f);
        cards.Close(ref y);
        Keep();

        if (c.TextButton("##reset", Pad - Outdent, y, "Reset", enabled: !config.HasDefaultBubbles))
        {
            config.ResetBubbles();
            relay.Poke();
        }
        y += 32f;
    }

    private void DrawPreviewChoice(in Canvas c, ref float y, bool active)
    {
        var start = c.BeginInactive(!active);
        var click = cards.Choice(c, "##preview", ref y, new(Icons.ClickFill, Hue.Purple), "Open the preview on", "", config.PreviewOnClick ? 1 : 0, "Hover", "Click") == 1;
        c.EndInactive(!active, start);
        if (click == config.PreviewOnClick) return;
        config.PreviewOnClick = click;
        config.Save();
    }

    // Saved when let go.
    private float Slider(in Canvas c, string id, ref float y, Sign sign, string label, float value, float min, float max, string unit, bool active, float step = 1f)
    {
        var start = c.BeginInactive(!active);
        if (cards.Slider(c, id, ref y, narrow, sign, label, ref value, min, max, unit, step)) config.Save();
        c.EndInactive(!active, start);
        return value;
    }

    private void RefreshPlayers()
    {
        var now = relay.Social;
        if (ReferenceEquals(now, social) && revision == config.Revision) return;
        (social, revision) = (now, config.Revision);
        players = [.. config.Hidden.Select(ident => Row(ident, false)), .. now.Blocked.Select(ident => Row(ident, true))];
    }

    private (string, string, string, bool) Row(string ident, bool blocked) =>
        config.Known.TryGetValue(ident, out var known) && known.Name.Length > 0
            ? (ident, known.Name, GameArt.World(known.World), blocked)
            : (ident, $"Player {ident[..Math.Min(8, ident.Length)]}", "", blocked);

    private void DrawPlayers(in Canvas c, ref float y, float w)
    {
        if (players.Length == 0)
        {
            Paragraph(c, ref y, w, "You haven't hidden or blocked anyone", c.P.Quiet);
            return;
        }
        Canvas card = default;
        for (var i = 0; i < players.Length; i++)
        {
            var (ident, name, world, blocked) = players[i];
            // Those who are hidden come first, then those who are blocked.
            if (i == 0 || blocked != players[i - 1].Blocked)
            {
                if (i > 0) cards.Close(ref y);
                cards.Title(c, ref y, blocked ? "Blocked" : "Hidden");
                card = cards.Open(c, y);
            }
            ImGui.PushID(i);
            if (cards.Button(card, "##undo", ref y, blocked ? new(Icons.BlockFill, Hue.Red) : new(Icons.HideFill, Hue.Grey), name, ScreenshotMode.On ? "" : world, blocked ? "Unblock" : "Unhide",
                enabled: !actions.IsBusy(ident), covered: ScreenshotMode.On))
            {
                if (blocked) actions.Unblock(ident);
                else actions.Unhide(ident);
            }
            ImGui.PopID();
        }
        cards.Close(ref y);
    }

    // For PrivacyText.Terms.
    private static readonly Sign[] TermSigns = [new(Icons.ShowFill, Hue.Purple), new(Icons.ScalesFill, Hue.Amber), new(Icons.BuoyFill, Hue.Teal)];

    private void DrawAbout(in Canvas c, ref float y, float w)
    {
        cards.Title(c, ref y, Version);
        var card = cards.Open(c, y);
        for (var i = 0; i < PrivacyText.Terms.Length; i++)
        {
            var (title, text) = PrivacyText.Terms[i];
            cards.Row(card, ref y, TermSigns[i], title, text, 0f);
        }
        cards.Close(ref y);

        card = cards.Open(c, y);
        if (cards.Link(card, "##invite", ref y, new(Icons.DiscordFill, Hue.Discord), "Join Bolla's Discord server", "", Icons.Outside)) Util.OpenLink(DiscordInvite);
        if (cards.Button(card, "##contact", ref y, new(Icons.TalkFill, Hue.Blue), "Contact us about a profile",
            $"If someone's profile breaks the rules, send us the character's name and home world. The fastest way is a private message to a moderator on our Discord server. You can also email {ContactEmail}.", "Copy email"))
        {
            ImGui.SetClipboardText(ContactEmail);
            PlayerActions.Notify("Copied.", NotificationType.Info);
        }
        if (cards.Link(card, "##licences", ref y, new(Icons.FileFill, Hue.Grey), "Licences", "Copyright (C) 2026 doatech. Licensed under the AGPL-3.0-only, without any warranty.", Icons.Outside)) OpenLicences();
        cards.Close(ref y);
        // In the font that has all letters: the name of a Windows user can be in it.
        if (licencesAt is { } path) Paragraph(c, ref y, w, path, c.P.Body, Fonts.Body, 21f);
    }

    // The .csproj makes the file.
    private void OpenLicences()
    {
        var path = Path.Combine(Plugin.PluginInterface.AssemblyLocation.DirectoryName!, "Licences.txt");
        _ = Task.Run(() =>
        {
            try
            {
                using var opened = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                licencesAt = null;
            }
            catch (Exception e)
            {
                Plugin.Log.Warning(e, "Could not open the licences");
                licencesAt = $"Couldn't open the file. It's here:\n{path}";
            }
        });
    }

    private static readonly string Version = $"Bolla {typeof(SettingsPane).Assembly.GetName().Version?.ToString(3)}";
}
