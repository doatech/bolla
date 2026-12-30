using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiNotification;

namespace Bolla.Ui;

// What can be done with another player, and the small boxes that go with it.
internal sealed class PlayerActions(Configuration config, RelayClient relay)
{
    private const int MaxNote = 500;
    private const float BoxWidth = 300f, MenuWidth = 200f, ConnectionsTop = 60f, ConnectionStep = 36f, CircleCell = 40f;
    private const int CirclesPerRow = 6;
    private static readonly Person Nobody = new("", "", 0);

    private enum Box { None, Note, Unfriend, Block, More, Connections, Circles }

    private readonly HashSet<string> busy = [];
    private readonly WrapInput noteInput = new();
    private readonly WrappedText question = new();
    private Box box, opening;
    private Person person = Nobody;
    private Vector2 anchorMin, anchorMax;
    private string note = "";
    private OwnCharacter chosenFor = new();
    private FriendCircle?[] choices = [];

    // Someone was hidden or blocked: their profile has nothing left to show.
    public event Action<string>? Gone;

    // For when the server hasn't told us our friends.
    public string WhyNoFriends() =>
        !config.Me.ShareProfile && !config.IsStored ? "Share your profile first"
        : !config.Me.Online ? "Turn on Connect first"
        : relay.Connection is { State: LinkState.Failing } failing ? failing.Title
        : relay.Connection.NeedsDiscord ? "Connect Discord to share"
        : relay.Connection.Refused ? "Not shared. See Settings"
        : "Not connected yet";

    public bool IsBusy(string ident)
    {
        lock (busy) return busy.Contains(ident);
    }

    public void Tell(Person p) => Report(GameActions.SendTell(p.Name, p.World));
    public void Invite(Person p) => Report(GameActions.Invite(p.Name, p.World));
    public static string? WhyNoInvite(Person p) => GameActions.WhyNoInvite(p.Name, p.World);
    public void VisitHouse(Person p) => Report(GameActions.VisitHouse(p.Name, p.World));
    public void ViewPlate(Person p) => Report(GameActions.ViewPlate(p.Name, p.World));

    // done: what to say when it worked, for places that don't show it themselves.
    public void AddFriend(Person p, string? done = null)
    {
        Remember(p);
        config.Save();
        Run(p.Ident, relay.AddFriendAsync(p.Ident), done: done);
    }

    public void RemoveFriend(Person p, string? done = null)
    {
        Run(p.Ident, relay.RemoveFriendAsync(p.Ident), leavesCircles: true, done: done);
    }

    public void Unblock(string ident) => Run(ident, relay.UnblockAsync(ident));

    public void Hide(Person p)
    {
        Remember(p);
        config.Hidden.Add(p.Ident);
        config.Save();
        Gone?.Invoke(p.Ident);
    }

    public void Unhide(string ident)
    {
        config.Hidden.Remove(ident);
        config.Save();
    }

    public bool InCircles(string ident) => config.Me.InCircles(ident);

    // Out of My Circles, or into one of them: which one is asked when there are any.
    public void ToggleCircles(Person p)
    {
        if (!config.Me.LeaveCircles(p.Ident))
        {
            (chosenFor, choices) = (config.Me, config.Me.CircleChoices());
            if (choices.Length > 1)
            {
                Open(Box.Circles, p);
                return;
            }
            config.Me.PutInCircle(p.Ident, null);
        }
        config.Save();
    }

    // Each opens next to the button that was just clicked.
    public void OpenNote(Person p)
    {
        if (ScreenshotMode.On && HasNote(p.Ident)) return;
        note = config.Notes.GetValueOrDefault(p.Ident, "");
        Open(Box.Note, p);
    }

    public void AskUnfriend(Person p) => Open(Box.Unfriend, p);
    public void AskBlock(Person p) => Open(Box.Block, p);
    public void OpenMore(Person p) => Open(Box.More, p);
    public void OpenConnections(Person p) => Open(Box.Connections, p);

    public string NoteTip(string ident) => config.Notes.TryGetValue(ident, out var text) ? ScreenshotMode.On ? "Your note is hidden" : text : "Note";
    public bool HasNote(string ident) => config.Notes.ContainsKey(ident);

    private void Open(Box what, Person p)
    {
        (opening, person) = (what, p);
        (anchorMin, anchorMax) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
    }

    // Once per frame, at the window's own level.
    public void DrawBoxes(Palette palette)
    {
        if (opening != Box.None)
        {
            (box, opening) = (opening, Box.None);
            var name = ScreenshotMode.Name(person.Name, "this player");
            question.Text = box switch
            {
                Box.Unfriend => $"Remove {name} from your friends?",
                Box.Block => relay.Social.RelationTo(person.Ident) == Relation.Friend ? $"Do you want to block {name}? This will also end your friend connection." : $"Block {name}?",
                _ => "",
            };
            ImGui.OpenPopup("##player");
        }
        if (box == Box.None) return;
        var width = box switch { Box.More => MenuWidth, Box.Circles => 12f + MathF.Min(choices.Length, CirclesPerRow) * CircleCell, _ => BoxWidth };
        var height = box switch
        {
            Box.Note => 178f,
            Box.More => 96f,
            Box.Circles => 12f + ((choices.Length - 1) / CirclesPerRow + 1) * CircleCell,
            Box.Connections => ConnectionsTop + config.Me.Profile.Links.Count * ConnectionStep + 8f,
            _ => 76f + question.Height(Canvas.ForWindow(palette), Fonts.Body, width - 32f, 21f),
        };
        if (!Popup.Begin("##player", palette, width, height, anchorMin, anchorMax, out var c))
        {
            if (box == Box.Note) config.Save();
            box = Box.None;
            return;
        }
        if (box == Box.Note) DrawNote(c);
        else if (box == Box.More) DrawMore(c);
        else if (box == Box.Connections) DrawConnections(c);
        else if (box == Box.Circles) DrawCircles(c);
        else DrawQuestion(c, width, height);
        Popup.End();
    }

    private void DrawNote(in Canvas c)
    {
        c.Text(Fonts.Tag, 16f, 12f, 20f, c.P.Text, "Note");
        c.Text(Fonts.Small, 52f, 12f, 20f, c.P.Quiet, "Only you can see it.");
        if (ImGui.IsWindowAppearing()) ImGui.SetKeyboardFocusHere();
        if (c.TextArea("##note", 12f, 40f, BoxWidth - 24f, 84f, noteInput, ref note)) SaveNote();
        c.Counter(BoxWidth - 16f, 12f, 20f, note.Length, MaxNote);
        if (note.Length > 0 && c.TextButton("##delete", 12f, 134f, "Delete", danger: true))
        {
            note = "";
            SaveNote();
            ImGui.CloseCurrentPopup();
        }
        if (c.TextButton("##done", BoxWidth - 12f - c.TextButtonWidth("Done"), 134f, "Done")) ImGui.CloseCurrentPopup();
    }

    // Kept as it is typed, written to disk when the box closes.
    private void SaveNote()
    {
        var text = note.Trim();
        if (text.Length > MaxNote) text = text[..(WideText.Splits(text, MaxNote) ? MaxNote - 1 : MaxNote)];
        if (text.Length == 0) config.Notes.Remove(person.Ident);
        else config.Notes[person.Ident] = text;
        Remember(person);
    }

    private void DrawMore(in Canvas c)
    {
        // Friends stay in the lists while hidden, so their profile can still be opened.
        var hidden = config.Hidden.Contains(person.Ident);
        if (c.MenuRow("##hide", 6f, 6f, 188f, hidden ? Icons.Show : Icons.Hide, hidden ? "Unhide" : "Hide from me",
            hidden ? "" : "They still see you."))
        {
            if (hidden) Unhide(person.Ident);
            else Hide(person);
            ImGui.CloseCurrentPopup();
        }
        if (c.MenuRow("##copy", 6f, 48f, 188f, Icons.Copy, "Copy player ID"))
        {
            ImGui.SetClipboardText(person.Ident);
            ImGui.CloseCurrentPopup();
        }
    }

    // Only the symbols. The heart is for friends without a Circle.
    private void DrawCircles(in Canvas c)
    {
        // Another character logged in meanwhile, or they are no friend any more.
        if (chosenFor != config.Me || relay.Social.FriendOf(person.Ident) is null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }
        for (var i = 0; i < choices.Length; i++)
        {
            var circle = choices[i];
            var (x, y) = (6f + i % CirclesPerRow * CircleCell, 6f + i / CirclesPerRow * CircleCell);
            ImGui.PushID(i);
            var clicked = c.Hit("##put", x, y, CircleCell, CircleCell, out var hovered);
            ImGui.PopID();
            if (hovered) c.Rect(x, y, CircleCell, CircleCell, c.P.Hover, 9f);
            if (circle is null) c.Icon(Fonts.Icon20, Icons.Heart, x + 10f, y + 10f, c.P.Quiet);
            else Widgets.CircleIcon(c, x + 6f, y + 6f, circle.Icon, config.Me.FreeCompany?.Crest);
            if (hovered) c.Tip(circle?.Name ?? "No Circle");
            if (!clicked) continue;
            chosenFor.PutInCircle(person.Ident, circle);
            config.Save();
            ImGui.CloseCurrentPopup();
        }
    }

    // Which of the player's own connections this friend gets.
    private void DrawConnections(in Canvas c)
    {
        if (ScreenshotMode.On) c.Cover(16f, 12f, 20f, Sidebar.CoveredName, 11f, c.P.Text);
        else c.TextFit(Fonts.Tag, 16f, 12f, 20f, c.P.Text, person.Name, BoxWidth - 32f);
        c.Text(Fonts.Small, 16f, 32f, 20f, c.P.Quiet, "Connections they can see");
        var links = config.Me.Profile.Links;
        for (var i = 0; i < links.Count; i++)
        {
            var (link, y) = (links[i], ConnectionsTop + i * ConnectionStep);
            ImGui.PushID(i);
            c.Icon(Fonts.Icon21, Icons.OfSite(link.Kind), 16f, y + 7.5f, c.P.Text);
            Widgets.LinkLabel(c, 49f, y, ConnectionStep, c.P.Text, LinkSite.Label(link), BoxWidth - 107f);
            var on = !link.IsHiddenFrom(person.Ident);
            if (c.Switch("##sees", BoxWidth - 46f, y + 9f, ref on, hitLeft: BoxWidth - 62f)) Reveal(i, on);
            ImGui.PopID();
        }
    }

    private void Reveal(int index, bool show)
    {
        var profile = config.Me.Profile.Normalized();
        var link = profile.Links[index];
        // Whoever is no friend any more can see it again then, so only one of them makes room, and only when it is needed.
        if (!show && link.HiddenFrom?.Count >= Link.MaxHiddenFrom && relay.Social is { Loaded: true } social
            && link.HiddenFrom.FirstOrDefault(ident => social.FriendOf(ident) is null) is { } former) link = link.Hide(former, false);
        if (!show && link.HiddenFrom?.Count >= Link.MaxHiddenFrom)
        {
            Report($"You can hide a connection from at most {Link.MaxHiddenFrom} friends.");
            return;
        }
        profile.Links[index] = link.Hide(person.Ident, !show).Normalized();
        config.Me.Profile = profile;
        config.Save();
        relay.Poke();
    }

    private void DrawQuestion(in Canvas c, float width, float height)
    {
        if (!Popup.Ask(c, question, width, height, box == Box.Block ? "Block" : "Remove")) return;
        if (box == Box.Block)
        {
            Remember(person);
            config.Save();
            Run(person.Ident, relay.BlockAsync(person.Ident), leavesCircles: true);
            Gone?.Invoke(person.Ident);
        }
        else
        {
            RemoveFriend(person);
        }
    }

    // The server only knows hashes, so names for the lists in Settings are kept here.
    private void Remember(Person p) => config.Known[p.Ident] = new KnownPlayer { Name = p.Name, World = p.World };

    private void Run(string ident, Task<string?> action, bool leavesCircles = false, string? done = null)
    {
        lock (busy) busy.Add(ident);
        var me = config.Me;
        _ = action.ContinueWith(t =>
        {
            lock (busy) busy.Remove(ident);
            if (t.IsFaulted) Plugin.Log.Error(t.Exception!, "A friend action failed");
            var problem = t.IsCompletedSuccessfully ? t.Result : "That didn't work, so try again.";
            if (problem is null && done is not null) Notify(done, NotificationType.Success);
            else Report(problem);
            // The windows read the Circles while they draw, so it only changes on their thread.
            if (problem is null && leavesCircles) _ = Plugin.Framework.RunOnFrameworkThread(() =>
            {
                if (me.LeaveCircles(ident)) config.Save();
            });
        }, TaskScheduler.Default);
    }

    public static void Report(string? problem)
    {
        if (problem is not null) Notify(problem, NotificationType.Warning);
    }

    // What fits on the one line of a small notification. Dalamud cuts off the rest, so a longer text gets a big one.
    private const int OneLine = 36;

    // clicked: the notification can be clicked, and goes away then.
    public static void Notify(string text, NotificationType type, Action? clicked = null)
    {
        _ = Plugin.Framework.RunOnFrameworkThread(() =>
        {
            // No title of our own: Dalamud writes the plugin's name below it.
            var shown = Plugin.Notifications.AddNotification(new Notification { Content = text, Type = type, Minimized = text.Length <= OneLine });
            if (clicked is null) return;
            shown.Click += args =>
            {
                args.Notification.DismissNow();
                clicked();
            };
        });
    }
}
