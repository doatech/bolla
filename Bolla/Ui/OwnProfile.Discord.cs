using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiNotification;

namespace Bolla.Ui;

// Discord in the boxes for picture, banner and the Discord connection: "Connect Discord" once, then a button that takes over what is on Discord now.
internal sealed partial class OwnProfile
{
    // From: the box it was clicked in, Link: the connection that one is for.
    private sealed class Asked(Task<DiscordAccount?> answer, Card from, LinkDraft? link, bool connects)
    {
        public Task<DiscordAccount?> Answer { get; } = answer;
        public Card From { get; } = from;
        public LinkDraft? Link { get; } = link;
        public bool Connects { get; } = connects;
        // Off when the draft it was meant for is gone. The connection itself is for all characters and goes on.
        public bool Fills { get; set; } = true;
    }

    private Asked? asked;
    // How it went, until the box is opened again or what it says isn't so any more.
    private (string Text, bool IsBad)? discordNews;
    // When the page with the boxes was last on the screen.
    private int pageFrame;
    private bool IsOnScreen => ImGui.GetFrameCount() - pageFrame <= 2;
    private readonly WrappedText discordText = new(), discordNote = new();
    private static (string Name, string Text) connectedAs = ("", "");

    // The same picture on two of them would show everyone that both belong to one player.
    private bool HasOtherProfile
    {
        get
        {
            foreach (var (ident, character) in config.Characters)
            {
                if (ident != config.MyIdent && character.ShareProfile) return true;
            }
            return false;
        }
    }

    private void AskDiscord()
    {
        DropDiscord();
        var connects = discord.Name is null;
        asked = new(connects ? discord.ConnectAsync() : AgainAsync(), card, openLink, connects);

        async Task<DiscordAccount?> AgainAsync() => await discord.ReadAgainAsync();
    }

    // Also when Bolla is unloaded.
    public void DropDiscord()
    {
        if (asked is { Connects: true }) discord.Cancel();
        // Nobody asks for it any more, so nobody would see how it ended.
        asked?.Answer.ContinueWith(answer => answer.Exception, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
        (asked, discordNews) = (null, null);
    }

    // While the window is closed, and nothing else here runs: the player may be waiting in the game for it.
    public void TakeDiscordWhileClosed()
    {
        // Another character is there now, and the draft it was for is gone.
        if (asked is not null && owner != config.Me) asked.Fills = false;
        TakeDiscord();
    }

    private void TakeDiscord()
    {
        if (asked is not { Answer.IsCompleted: true } done || IsArriving(done)) return;
        asked = null;
        if (done.Answer.IsCanceled) return;
        (string Text, bool IsBad) news;
        if (done.Answer.IsCompletedSuccessfully)
        {
            news = done.Answer.Result is not { } account ? ("You declined on Discord's page, so Discord isn't connected.", false)
                : done.Fills ? Fill(account, done.From, done.Link, done.Connects) : ("Connected to Discord.", false);
        }
        else
        {
            var error = done.Answer.Exception?.InnerException;
            if (error is not DiscordException) Plugin.Log.Error(error, "Could not ask Discord");
            news = (error is DiscordException ? error.Message : "That didn't work, so try again.", true);
        }
        Plugin.Log.Information("Discord: {News}", news.Text);
        // A click into the game on the way back closes the box.
        if (done.Fills && card == Card.None && (done.Link is null || links.Contains(done.Link))) Open(done.From, done.Link);
        var isOpen = done.Fills && card == done.From && openLink == done.Link;
        if (isOpen) (discordNews, showIcons) = (news, false);
        if ((!isOpen || !IsOnScreen) && (done.Fills || done.Connects || news.IsBad)) PlayerActions.Notify(news.Text, news.IsBad ? NotificationType.Warning : NotificationType.Success);
    }

    // The picture before stays until the new one is there to take its place.
    private bool IsArriving(Asked done)
    {
        if (!done.Fills || !IsOnScreen || !done.Answer.IsCompletedSuccessfully || done.Answer.Result is not { } account) return false;
        // Both at the same time: the bubble shows it too.
        return done.From == Card.Picture && account.Avatar is { } avatar && avatar != draft.Avatar && pictures.IsLoading(avatar, PictureUse.Portrait) | pictures.IsLoading(avatar, PictureUse.Bubble)
            || done.From == Card.Banner && account.Banner is { } banner && banner != draft.Banner && pictures.IsLoading(banner, PictureUse.Banner);
    }

    // Not while the player is still in the browser.
    private bool IsUpdating(Card what) => asked is { Fills: true } && asked.From == what && !(asked.Connects && discord.IsWaiting);

    // What was asked for is replaced. With connecting, the rest is filled in too, where there is nothing yet. All of it is one step, and counts with Save.
    // Always says how it went: often what Discord has is there already, and then nothing else on the page would move.
    private (string Text, bool IsBad) Fill(DiscordAccount account, Card from, LinkDraft? link, bool connects)
    {
        // A field that is being typed in keeps its own copy of the text, and would put that back.
        if (IsOnScreen) ImGuiP.ClearActiveID();
        var filled = new List<string>();
        var connected = connects ? "Connected. " : "";
        if (from == Card.Link)
        {
            if (account.Name is null) return ("Bolla can't use this Discord name.", true);
            if (link is null || !links.Contains(link)) return ("Connected to Discord.", false);
            if (link.Text != account.Name)
            {
                (link.Text, touched, isStep) = (account.Name, true, true);
                filled.Add("name");
            }
        }
        else
        {
            var rest = connects && !HasOtherProfile;
            if ((from == Card.Picture || rest && avatarText.Length == 0 && draft.Icon == 0) && FillPicture(banner: false, account.Avatar)) filled.Add("picture");
            if ((from == Card.Banner || rest && bannerText.Length == 0) && FillPicture(banner: true, account.Banner)) filled.Add("banner");
            if (rest && account.Name is not null && !IsFull && !links.Any(other => other.Site.Kind == "discord"))
            {
                // The player asked for a picture: who else gets to see the name is for them to decide.
                links.Add(new LinkDraft(LinkSite.All[0], account.Name, "") { FriendsOnly = true });
                (touched, isStep) = (true, true);
                filled.Add("name");
            }
        }
        var (what, isMissing, isSaved) = from switch
        {
            Card.Picture => ("picture", account.Avatar is null, config.Me.Profile.Avatar == account.Avatar),
            Card.Banner => ("banner", account.Banner is null, config.Me.Profile.Banner == account.Banner),
            _ => ("name", false, config.Me.Profile.Links.Any(known => known.Kind == "discord" && known.Handle == account.Name)),
        };
        var list = filled.Count > 1 ? $"{string.Join(", ", filled.SkipLast(1))} and {filled[^1]}" : filled.FirstOrDefault();
        if (isMissing) return ($"{connected}Your Discord account has no {what}.{(list is null ? "" : $" New {list}. Save to keep it.")}", true);
        return ($"{connected}{(list is null ? $"Your {what} is up to date." : $"New {list}.")}{(list is null && isSaved ? "" : " Save to keep it.")}", false);
    }

    // False when there is nothing to change.
    private bool FillPicture(bool banner, string? link)
    {
        // With the same one, the part of it that shows stays.
        if (link is null || link == (banner ? draft.Banner : draft.Avatar)) return false;
        SetPicture(banner, link);
        isStep = true;
        return true;
    }

    // Returns the bottom. As high while it asks and when it is done as before, so that nothing below or around it moves.
    private float DrawDiscord(in Canvas c, float x, float y, float w)
    {
        y += 10f;
        discordNote.Text = card == Card.Link ? "" : HasOtherProfile
            ? "Anyone who sees your Discord picture can use it to find your Discord account. If you use it on two characters, people can also tell that both belong to you."
            : "Anyone who sees your Discord picture can use it to find your Discord account.";
        var note = discordNote.Height(c, Fonts.Small, w, 18f);
        if (note > 0f) note += 8f;
        if (asked is { Connects: true })
        {
            var least = y + 32f + note;
            if (DiscordButton.DrawWaiting(c, x, ref y, w, discord.IsWaiting, discordText)) DropDiscord();
            return MathF.Max(y, least);
        }
        var name = discord.Name;
        var busy = asked is not null;
        if (c.TextButton("##discord", x, y, busy ? "Updating" : name is null ? "Connect Discord" : card switch { Card.Picture => "Update picture", Card.Banner => "Update banner", _ => "Update name" }, width: w, icon: Icons.OfSite("discord"), busy: busy)) AskDiscord();
        y += 32f;
        if (name is not null)
        {
            y += 6f;
            var button = c.TextButtonWidth("Disconnect");
            DrawConnected(c, name, x, y, w - button - 8f, 28f);
            if (c.TextButton("##leave", x + w - button, y, "Disconnect", h: 28f, enabled: !busy))
            {
                disconnect();
                discordNews = ("Disconnected.", false);
            }
            y += 28f;
        }
        if (discordNews is { } news)
        {
            discordText.Text = news.Text;
            return y + MathF.Max(note, 8f + discordText.Draw(c, Fonts.Small, x, y + 8f, w, 18f, news.IsBad ? c.P.OnCard(Canvas.Danger) : c.P.Text));
        }
        if (note > 0f) discordNote.Draw(c, Fonts.Small, x, y + 8f, w, 18f, c.P.Quiet);
        return y + note;
    }

    private static void DrawConnected(in Canvas c, string name, float x, float y, float w, float h)
    {
        if (connectedAs.Name != name) connectedAs = (name, $"Connected as {name}");
        c.TextFit(Fonts.Small, x, y, h, c.P.Quiet, name.Length == 0 || ScreenshotMode.On ? "Connected" : connectedAs.Text, w);
    }
}
