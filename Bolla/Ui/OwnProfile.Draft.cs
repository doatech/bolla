using System;
using System.Collections.Generic;
using System.Linq;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiNotification;

namespace Bolla.Ui;

// What is being edited: nothing of it counts before Save, and each change can be undone.
internal sealed partial class OwnProfile
{
    private enum Viewer { You, Friend, Others }

    // The box that is open. Theme, Visibility and Pop only in a small window: in a wide one they are always there.
    private enum Card { None, Picture, Banner, Link, Add, Theme, Visibility, Pop }

    // A connection while it is edited. The same one all the time, also when it was undone and done again.
    private sealed class LinkDraft(LinkSite site, string text, string name)
    {
        public LinkSite Site { get; } = site;
        public string Text = text, Name = name;
        public bool FriendsOnly, NoButton;
        // Picked in My Circles, not here.
        public IReadOnlyList<string>? HiddenFrom { get; init; }
        // Why it can't be used, "" when it can.
        public string Problem = "";
        private (string Text, string? Name) known;
        private Link? link;
        public string Shown => Site.TakesName ? string.IsNullOrWhiteSpace(Name) ? Site.Name : Name : string.IsNullOrWhiteSpace(Text) ? Site.Name : Text;
        public bool IsEmpty => string.IsNullOrWhiteSpace(Text) && (!Site.TakesName || string.IsNullOrWhiteSpace(Name));
        // Null while there is a problem.
        public Link? Parsed => link is null ? null : link with { Name = Site.TakesName ? Name : null, FriendsOnly = FriendsOnly, NoButton = NoButton, HiddenFrom = HiddenFrom };

        public void Check()
        {
            if (known == (Text, Name)) return;
            (known, Problem) = ((Text, Name), Site.Problem(Text, Name) ?? "");
            link = Problem.Length > 0 ? null : Site.Parse(Text);
        }
    }

    private readonly record struct LinkState(LinkDraft Link, string Text, string Name, bool FriendsOnly, bool NoButton);

    // Everything that can be undone.
    private sealed record State(Profile Profile, string Avatar, string Banner, LinkState[] Links, Preset[] Presets, int Loaded);

    // While something is being edited.
    private Steps<State>? steps;
    private Profile draft = new();
    // As the draft would be saved. Made again with every change, not in every frame.
    private Profile preview = new();
    // The same as whoever is picked to view it as gets it. Null when they get nothing.
    private Profile? seenPreview;
    private string avatarText = "", bannerText = "";
    private string? avatarProblem, bannerProblem;
    private readonly List<LinkDraft> links = [];
    // Of sites only a newer version knows. They stay as they are, and where they are.
    private readonly List<(int At, Link Link)> unknownLinks = [];
    // Replaced when something changes, never changed itself: the steps have it too. loaded: the one that is worn, -1 for none.
    private Preset[] presets = [];
    private int loaded = -1;
    private Viewer viewer;
    private Card card;
    private LinkDraft? openLink;
    // touched: the player changed something in this frame. isStep: that is a step of its own, whatever is being written in now. asking: whether to drop it. tried: to save it, although something is wrong.
    private bool touched, isStep, asking, tried, toTop;

    public bool Editing => steps is not null;
    private bool IsFull => links.Count + unknownLinks.Count >= Profile.MaxLinks;
    private bool ForFriends => draft.Audience == Profile.Friends;

    private void Edit()
    {
        draft = preview = config.Me.Profile.Normalized();
        seenPreview = preview;
        (avatarText, bannerText, avatarProblem, bannerProblem) = (draft.Avatar, draft.Banner, null, null);
        links.Clear();
        unknownLinks.Clear();
        for (var i = 0; i < draft.Links.Count; i++)
        {
            var link = draft.Links[i];
            if (LinkSite.Of(link) is { } site) links.Add(new LinkDraft(site, site.ToEdit(link.Handle), link.Name ?? "") { FriendsOnly = link.FriendsOnly, NoButton = link.NoButton, HiddenFrom = link.HiddenFrom });
            else unknownLinks.Add((i, link));
        }
        presets = [.. config.Me.Presets];
        // The look may be another one since: a profile that came back from another PC.
        loaded = config.Me.LoadedPreset is >= 0 and var worn && worn < presets.Length && presets[worn].Look == Look.Of(draft) ? worn : -1;
        steps = new Steps<State>(Current());
        (viewer, card, openLink, newTag, newStatus) = (Viewer.You, Card.None, null, null, null);
        (touched, asking, tried, toTop, changed) = (false, false, false, true, true);
        (picking, side, sheetTab) = (null, 0, 0);
        ShowPopGroup();
        WideField.Last = default;
    }

    public void StartAgain()
    {
        if (!Editing || owner != config.Me) return;
        // One step, so what was written so far is only an undo away.
        var before = steps!;
        Edit();
        before.Add(Current(), 0, false, Environment.TickCount64);
        steps = before;
        PlayerActions.Notify("Your profile from your other PC is back.", NotificationType.Info);
    }

    private void Stop()
    {
        if (asked is not null) asked.Fills = false;
        (steps, viewer, card, openLink, newStatus, touched, changed) = (null, Viewer.You, Card.None, null, null, false, true);
    }

    private State Current() => new(draft.Copy(), avatarText, bannerText, links.Select(link => new LinkState(link, link.Text, link.Name, link.FriendsOnly, link.NoButton)).ToArray(), presets, loaded);

    // After a change: what the player is still typing in or dragging goes on as the same step.
    private void Keep()
    {
        touched = false;
        if (steps is null) return;
        TakeLinks();
        steps.Add(Current(), isStep ? 0 : ImGuiP.GetActiveID(), ImGui.IsMouseDown(ImGuiMouseButton.Left), Environment.TickCount64);
        (isStep, asking, changed) = (false, false, true);
    }

    private void TakeLinks()
    {
        foreach (var link in links) link.Check();
        var taken = links.Select(link => link.Parsed).OfType<Link>().ToList();
        foreach (var (at, link) in unknownLinks) taken.Insert(Math.Min(at, taken.Count), link);
        draft.Links = taken;
    }

    private void GoTo(State state)
    {
        discordNews = null;
        draft = state.Profile.Copy();
        (avatarText, bannerText) = (state.Avatar, state.Banner);
        (presets, loaded) = (state.Presets, state.Loaded);
        (avatarProblem, bannerProblem) = (ProblemOf(avatarText), ProblemOf(bannerText));
        links.Clear();
        foreach (var (link, text, name, friendsOnly, noButton) in state.Links)
        {
            (link.Text, link.Name, link.FriendsOnly, link.NoButton) = (text, name, friendsOnly, noButton);
            links.Add(link);
        }
        TakeLinks();
        linkPlaces.Clear();
        if (card == Card.Link && !links.Contains(openLink!) || card == Card.Add && IsFull) Close();
        changed = true;
    }

    private static string? ProblemOf(string text)
    {
        string? problem = null;
        if (text.Trim().Length > 0) PictureLink.Parse(text, out problem);
        return problem;
    }

    private void Save()
    {
        if (touched) Keep();
        links.RemoveAll(link => link.IsEmpty);
        TakeLinks();
        // A link that can't be used left the draft without a picture: saving now would delete the old one.
        var wrong = links.Find(link => link.Problem.Length > 0);
        if (avatarProblem is not null || bannerProblem is not null || wrong is not null)
        {
            (tried, viewer, changed) = (true, Viewer.You, true);
            Open(avatarProblem is not null ? Card.Picture : bannerProblem is not null ? Card.Banner : Card.Link, wrong);
            showIcons = false;
            return;
        }
        if (steps!.CanUndo)
        {
            KeepPresets();
            Publish(draft);
        }
        Stop();
    }

    private void Cancel()
    {
        if (steps!.CanUndo) asking = true;
        else Stop();
    }

    private bool IsFriendsOnly(string field) => draft.FriendsOnly.Contains(field);

    private void SetFriendsOnly(string field, bool on)
    {
        var others = draft.FriendsOnly.Where(other => other != field);
        draft.FriendsOnly = on ? [.. others, field] : [.. others];
        touched = true;
    }

    private void LookAs(Viewer who)
    {
        if (viewer == who) return;
        (viewer, changed, toTop) = (who, true, true);
        if (who != Viewer.You) Close();
    }
}
