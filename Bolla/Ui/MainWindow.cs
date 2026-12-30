using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Dalamud.Utility;

namespace Bolla.Ui;

// The one window of the plugin: friends on the left, a profile or the settings on the right. When it is too narrow for both, they become
// pages with tabs at the bottom, like on a phone. While someone else's profile takes the place of the own one, the whole window has its
// owner's colours.
public sealed class MainWindow : Window, IDisposable
{
    private static readonly Vector2 Normal = new(920f, 900f), Smallest = new(420f, 480f), Bar = new(236f, Top + 1f);
    // The first page is a window of its own for ImGui, so the size and place the player gave the other one are kept.
    private const string MainName = "Bolla###BollaMain", FirstName = "Bolla###BollaFirst";
    private const float Top = 53f, TwoColumns = 860f, Tabs = 58f;

    private enum Page { Profile, Friends, Settings, Other }

    private readonly Configuration config;
    private readonly RelayClient relay;
    private readonly Func<BubblesNear> bubblesNear;
    private readonly AgreementPage agreement;
    private readonly PlayerActions actions;
    private readonly Sidebar sidebar;
    private readonly OwnProfile profile;
    private readonly OtherProfile other;
    private readonly SettingsPane settings;
    private readonly WindowPop pop;
    private readonly MessageBanner banner;
    private Page page;
    private bool minimized;
    private readonly DiscordButton connect;
    // What is still asked for then may be answered afterwards.
    private volatile bool disposed;
    // How the window was when someone else's profile came up, to go back to.
    private (Page Page, bool Open, bool Minimized) before;
    // Set for the one frame that has to give the window this size again.
    private Vector2? restore;
    private Vector2 size = Normal;
    private float agreementHeight = 520f;

    public MainWindow(Configuration config, RelayClient relay, Pictures pictures, Func<Session?> session, Func<IReadOnlyList<Pill>> nearby, Func<BubblesNear> bubblesNear, DiscordConnection discord)
        : base(MainName, WindowTheme.Flags)
    {
        (this.config, this.relay, this.bubblesNear) = (config, relay, bubblesNear);
        connect = new DiscordButton(discord);
        agreement = new AgreementPage(config, connect, () =>
        {
            config.Save();
            relay.Poke();
        });
        actions = new PlayerActions(config, relay);
        // On this PC it works at once. Discord may not hear of it, and then only the player can end it there.
        Action disconnect = () => discord.DisconnectAsync().ContinueWith(ended =>
        {
            if (!disposed && !(ended.IsCompletedSuccessfully && ended.Result)) PlayerActions.Notify("Discord didn't confirm that you disconnected, so to be safe, remove Bolla under Authorized Apps on Discord too.", NotificationType.Warning);
        }, TaskScheduler.Default);
        sidebar = new Sidebar(config, relay, Show, actions);
        profile = new OwnProfile(config, relay, pictures, session, new Circles(config, relay, Show, actions), actions, discord, disconnect);
        other = new OtherProfile(relay, pictures, actions, nearby);
        actions.Gone += ident =>
        {
            if (ident == other.Ident) CloseOther();
        };
        settings = new SettingsPane(config, relay, actions, discord, connect, disconnect);
        banner = new MessageBanner(config, relay);
        AllowBackgroundBlur = false;
        pop = new WindowPop(this);
        DisableFadeInFadeOut = true;
    }

    // The game's right-click menu uses the same, so both know when a request is still on its way.
    internal PlayerActions Actions => actions;

    public void ToggleSettings()
    {
        if (IsOpen && page == Page.Settings && !minimized) IsOpen = false;
        else
        {
            settings.Open();
            (IsOpen, page) = (true, Page.Settings);
        }
        Expand();
    }

    public void ShowSharing()
    {
        OpenSharing();
        Show();
    }

    public void Show()
    {
        IsOpen = true;
        Expand();
    }

    // What was being edited on the own page is still there when the player comes back to it.
    public void Show(ProfileTarget target)
    {
        if (target.Ident == config.MyIdent)
        {
            page = Page.Profile;
        }
        else
        {
            if (page != Page.Other) before = (page, IsOpen, minimized);
            page = Page.Other;
            other.Show(target, profile.Theme);
        }
        Show();
        BringToFront();
    }

    // The player's profile came back from another PC, and what is being edited was made of the one before.
    public void StartAgain() => profile.StartAgain();

    public bool Shows(string ident) =>
        IsOpen && !minimized && (page == Page.Other ? other.Ident == ident : page == Page.Profile && config.MyIdent == ident);

    // What the bubble above the player will look like, while they are changing it in here.
    internal BubblePreview? Preview => !IsOpen || minimized || FirstPage ? null
        : page switch { Page.Profile => profile.Preview, Page.Settings when settings.ShowsBubbles => profile.WithBubble, _ => null };

    // A second click on a bubble leaves everything as it was before the first.
    public void Toggle(ProfileTarget target)
    {
        if (!Shows(target.Ident)) Show(target);
        else if (page == Page.Other && before.Open) (page, minimized) = (before.Page, before.Minimized);
        else IsOpen = false;
    }

    public void CloseOther()
    {
        if (page == Page.Other) page = before.Page;
    }

    public override void PreOpenCheck()
    {
        pop.Next();
        if (!IsOpen) profile.TakeDiscordWhileClosed();
    }

    public override void OnOpen() => Expand();

    public override void OnClose()
    {
        CloseOther();
        profile.ClosePipette();
    }

    private void Expand()
    {
        if (minimized) (minimized, restore) = (false, size);
    }

    public override void PreDraw()
    {
        profile.Refresh();
        if (page == Page.Other) other.Refresh();
        if (FirstPage)
        {
            (Size, SizeCondition, SizeConstraints) = (new Vector2(AgreementPage.Width, MathF.Min(agreementHeight, Screen.Y)), ImGuiCond.Always, null);
        }
        else if (minimized)
        {
            (Size, SizeCondition, SizeConstraints) = (Bar, ImGuiCond.Always, null);
        }
        else
        {
            // Back from the small bar: once to the full size, from then on as the player leaves it.
            (Size, SizeCondition) = (Fitting(restore ?? Normal), restore is null ? ImGuiCond.FirstUseEver : ImGuiCond.Always);
            SizeConstraints = new WindowSizeConstraints { MinimumSize = Smallest, MaximumSize = new Vector2(1400f, 2000f) };
            restore = null;
        }
        WindowName = FirstPage ? FirstName : MainName;
        // Not saved while minimized, so the next start finds the full size.
        Flags = minimized ? WindowTheme.Flags | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings : WindowTheme.Flags;
        WindowTheme.Push(FirstPage ? Palette.Default : Colours);
    }

    // The small bar shows nobody's profile, so it keeps the player's own colours.
    private Palette Colours => page == Page.Other && !minimized ? other.Palette : profile.Palette;

    // The own profile is there, and being edited.
    private bool Edits => page == Page.Profile && profile.Editing;

    private bool FirstPage => agreement.Shown && !minimized;

    private static Vector2 Screen => ImGuiHelpers.MainViewport.Size / ImGuiHelpers.GlobalScale - new Vector2(20f, 40f);

    private static Vector2 Fitting(Vector2 size) => Vector2.Max(Smallest, Vector2.Min(size, Screen));

    public override void PostDraw()
    {
        WindowTheme.Pop();
        pop.After();
    }

    public void Dispose()
    {
        pop.Dispose();
        profile.ClosePipette();
        disposed = true;
        profile.DropDiscord();
    }

    public override void Draw()
    {
        pop.Begin();
        DrawContent();
        pop.End();
    }

    private void DrawContent()
    {
        if (FirstPage)
        {
            KeepButtonOnScreen();
            agreementHeight = agreement.Draw(Canvas.ForWindow(Palette.Default), () => IsOpen = false);
            return;
        }

        var c = Canvas.ForWindow(Colours);
        if (minimized)
        {
            DrawBar(c);
            return;
        }
        size = ImGui.GetWindowSize() / c.S;
        var (width, height) = (size.X, size.Y);
        // The window's border is one pixel at every scale.
        var edge = 1f / c.S;
        // The page comes before the buttons that lead to another one, so that one starts with a whole frame in its own colours.
        if (width < TwoColumns)
        {
            DrawSmall(c, width, height, edge);
        }
        else
        {
            c.Backdrop(Sidebar.Width + 1f, edge, width - Sidebar.Width - 1f - edge, height - 2f * edge, 14f - edge, ImDrawFlags.RoundCornersRight);
            DrawPane(c, Sidebar.Width + 1f, Top, width - Sidebar.Width - 2f, height - Top - 1f);
            DrawTitle(c, width);
            if (Edits) profile.DrawSide(height);
            else if (sidebar.Draw(c, height, page is Page.Profile or Page.Friends, page == Page.Other ? other.Ident : null, OpenSharing)) page = Page.Profile;
            DrawLogo(c);
            if (Edits) profile.DrawCard(c, Sidebar.Width + 10f, Top, width - Sidebar.Width - 20f, height - Top - OwnProfile.BarHeight);
        }
        c.ResizeHandle(width, height, width < TwoColumns ? c.P.Quiet : c.P.HeadQuiet);
        actions.DrawBoxes(c.P);
    }

    // The place it had before may be too low for this page. Not while the player drags it.
    private static void KeepButtonOnScreen()
    {
        if (ImGui.IsMouseDown(ImGuiMouseButton.Left) || ImGui.IsWindowDocked()) return;
        var (pos, screen) = (ImGui.GetWindowPos(), ImGui.GetWindowViewport());
        var highest = screen.Pos.Y + screen.Size.Y - ImGui.GetWindowHeight();
        if (pos.Y > highest) ImGui.SetWindowPos(pos with { Y = MathF.Max(screen.Pos.Y, highest) });
    }

    private void DrawPane(in Canvas c, float x, float y, float w, float h, bool withBanner = true)
    {
        // Separate ids, so each keeps its own scroll position.
        var bar = Edits && size.X >= TwoColumns ? OwnProfile.BarHeight : 0f;
        // As wide as what is on the page.
        var margin = OwnProfile.Margin(OwnProfile.IsNarrow(w));
        var covered = withBanner ? banner.Height(c, w - 2f * margin) : 0f;
        profile.Covered = covered;
        var pane = c.BeginScroll(page switch { Page.Settings => settings.ShowsText ? "##sent" : "##settings", Page.Other => "##other", _ => profile.PaneId }, x, y, w, h - bar);
        var needed = page switch { Page.Settings => settings.Draw(pane, w, h), Page.Other => other.Draw(pane, w), _ => profile.Draw(pane, w) };
        Canvas.EndScroll(pane, needed + covered, inset: 3f);
        if (covered > 0f) banner.Draw(c, x + margin, y + h - bar, w - 2f * margin, covered);
        if (bar > 0f) profile.DrawBar(c.From(x, y + h - bar), w);
    }

    private void DrawSmall(in Canvas c, float width, float height, float edge)
    {
        var bottom = height - Tabs;
        var sheet = Edits ? profile.SheetHeight((bottom - Top) * 0.68f) : 0f;
        if (page == Page.Friends)
        {
            c.Rect(1f, Top, width - 2f, bottom - Top, c.P.Sidebar);
            var margin = OwnProfile.Margin(true) + 1f;
            var covered = banner.Height(c, width - 2f * margin);
            sidebar.DrawPage(c, Top, width, bottom, OpenSharing, covered);
            if (covered > 0f) banner.Draw(c, margin, bottom, width - 2f * margin, covered);
        }
        else
        {
            var notice = 22f;
            var (others, text) = (page == Page.Other, page == Page.Settings && settings.ShowsText);
            var end = bottom - sheet;
            // Before the notice, which stands on it. Reaches behind the sheet's round corners.
            c.Backdrop(edge, Top, width - 2f * edge, end - Top + (sheet > 0f ? OwnProfile.SheetRound : 0f), 0f, ImDrawFlags.None);
            var top = Top + (others || text || (page == Page.Profile && DrawNotice(c, ref notice, Top + 4f)) ? 48f : 10f);
            // An open sheet leaves too little room for a banner.
            DrawPane(c, 1f, top, width - 2f, end - top, withBanner: sheet == 0f);
            if (others && other.DrawTitle(c, 16f, Top + 2f, 44f, width - 38f)) CloseOther();
            if (text) settings.DrawTitle(c, 16f, Top + 2f, 44f);
        }

        c.Rect(1f, 1f, width - 2f, Top - 1f, c.P.Sidebar, 13f, ImDrawFlags.RoundCornersTop);
        DrawLogo(c);
        Sidebar.ExitButton(c, width - 165f, 10f);
        ScreenshotMode.Button(c, width - 127f, 10f, c.P.Quiet);
        if (c.IconButton("##minimize", width - 89f, 10f, 34f, Fonts.Icon20, Icons.CaretUp, c.P.Quiet, "Minimize")) minimized = true;
        if (c.IconButton("##close", width - 51f, 10f, 34f, Fonts.Icon20, Icons.X, c.P.Quiet, "Close")) IsOpen = false;

        var line = Palette.Mix(c.P.Sidebar, c.P.Text, 0.1);
        c.Line(1f, Top - 1f, width - 2f, line);
        if (Edits) profile.DrawSheet(c, bottom - sheet, width, sheet);
        c.Rect(1f, bottom, width - 2f, Tabs - 1f, c.P.Sidebar, 13f, ImDrawFlags.RoundCornersBottom);
        c.Line(1f, bottom, width - 2f, line);
        if (Edits)
        {
            profile.DrawSmallBar(c, width, bottom, Tabs);
            return;
        }
        DrawTab(c, Page.Profile, 0, width, bottom, Icons.User, "My profile");
        DrawTab(c, Page.Friends, 1, width, bottom, Icons.Users, "Friends");
        DrawTab(c, Page.Settings, 2, width, bottom, Icons.Gear, "Settings");
    }

    private void DrawTab(in Canvas c, Page tab, int index, float width, float y, char icon, string label)
    {
        var w = (width - 26f) / 3f;
        var x = 13f + index * w;
        if (Widgets.Tab(c, x, y, w, Tabs, icon, label, page == tab))
        {
            page = tab;
            settings.Open();
        }
        if (tab == Page.Friends && sidebar.Requests > 0) c.Dl.AddCircleFilled(c.At(x + w / 2f + 12f, y + 11f), 4.5f * c.S, Rgb.ToAbgr(Canvas.Red));
    }

    private void OpenSharing()
    {
        settings.OpenSharing();
        page = Page.Settings;
    }

    private void DrawBar(in Canvas c)
    {
        c.Rect(1f, 1f, Bar.X - 2f, Bar.Y - 2f, c.P.Sidebar, 13f);
        DrawLogo(c);
        if (c.IconButton("##expand", Bar.X - 83f, 10f, 34f, Fonts.Icon20, Icons.CaretDown, c.P.Quiet, "Expand")) Expand();
        if (c.IconButton("##close", Bar.X - 45f, 10f, 34f, Fonts.Icon20, Icons.X, c.P.Quiet, "Close")) IsOpen = false;
    }

    private void DrawTitle(in Canvas c, float width)
    {
        var left = Sidebar.Width + 29f;
        var showSettings = page == Page.Settings;
        if (page == Page.Other)
        {
            if (other.DrawTitle(c, left - 7f, 1f, 52f, width - 170f - left)) CloseOther();
        }
        else if (showSettings && settings.ShowsText)
        {
            settings.DrawTitle(c, left - 7f, 1f, 52f);
        }
        else
        {
            var title = showSettings ? "Settings" : profile.Title;
            c.Text(Fonts.Heading, left, 1f, 52f, c.P.HeadText, title);
            if (!showSettings)
            {
                var x = left + c.Width(Fonts.Heading, title) + 12f;
                DrawNotice(c, ref x, 7f);
            }
        }
        ScreenshotMode.Button(c, width - 165f, 10f, c.P.HeadQuiet);
        if (c.IconButton("##gear", width - 127f, 10f, 34f, Fonts.Icon21, Icons.Gear, c.P.HeadQuiet, showSettings ? "Back" : "Settings",
            showSettings ? c.P.Selected : null))
        {
            page = showSettings ? Page.Profile : Page.Settings;
            settings.Open();
        }
        if (c.IconButton("##minimize", width - 89f, 10f, 34f, Fonts.Icon20, Icons.CaretUp, c.P.HeadQuiet, "Minimize")) minimized = true;
        if (c.IconButton("##close", width - 51f, 10f, 34f, Fonts.Icon20, Icons.X, c.P.HeadQuiet, "Close")) IsOpen = false;
    }

    private void DrawLogo(in Canvas c)
    {
        LogoBubble.Draw(c, bubblesNear());
        LogoArt.Draw(c);
    }

    // Why others don't see the profile, or not as it is now. False when they do. x: where it starts, and then where there is room again.
    private bool DrawNotice(in Canvas c, ref float x, float y)
    {
        var (text, button) = !config.Me.Online ? ("Not connected", "Connect")
            : !config.Me.ShareProfile ? ("Not shared", "Share")
            : relay.Connection.Down ? (relay.Connection.Title, "Details")
            : relay.Connection.NeedsDiscord ? ("Not shared", "Connect Discord")
            : relay.Connection.Refused ? ("Not shared", "Details")
            : config.Invisible ? ("Appearing offline", "")
            : ("", "");
        if (text.Length == 0) return false;
        c.Text(Fonts.Small, x, y, 40f, c.P.HeadQuiet, text);
        x += c.Width(Fonts.Small, text) + 12f;
        if (button.Length == 0) return true;
        var clicked = c.TextButton("##turnon", x, y + 5f, button, h: 30f);
        x += c.TextButtonWidth(button) + 12f;
        if (clicked)
        {
            OpenSharing();
            if (relay.Connection.NeedsDiscord && config.Me is { Online: true, ShareProfile: true }) connect.Connect();
        }
        return true;
    }
}
