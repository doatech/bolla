using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The player's status next to their name, and the box it opens to set the one in the game, or to look offline to everyone in Bolla.
internal sealed class StatusMenu(Configuration config, RelayClient relay)
{
    public const float ButtonWidth = 36f;
    private const float Width = 286f, Row = 40f, Title = 28f, Edge = 6f;

    // shown: as in ProfileTarget. inGame: the one of the character, null without one.
    public void Draw(in Canvas c, float x, float y, string? shown, string? inGame)
    {
        if (c.Hit("##state", x - 4f, y - 4f, ButtonWidth + 6f, 26f, out var hovered)) ImGui.OpenPopup("##states");
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (hovered)
        {
            c.Rect(x - 4f, y - 4f, ButtonWidth + 6f, 26f, c.P.Hover, 8f);
            c.Tip(Canvas.StateName(shown));
        }
        c.Presence(shown, x, y);
        c.Icon(Fonts.Icon17, Icons.CaretDown, x + 20f, y + 1f, hovered ? c.P.Text : c.P.HeadQuiet);

        var height = 4f * Edge + Title + (SocialStates.Picks.Length + 2) * Row;
        if (!Popup.Begin("##states", c.P, Width, height, min, max with { X = min.X + Width * c.S }, out var box)) return;
        var at = Edge;
        Heading(box, ref at, "Online status");
        Option(box, ref at, SocialStates.Online, inGame, "");
        Option(box, ref at, SocialStates.Away, inGame, "");
        Option(box, ref at, SocialStates.Busy, inGame, "Blocks tells and invites");
        Option(box, ref at, SocialStates.Roleplaying, inGame, "");
        box.Line(1f, at + Edge, Width - 2f, box.P.Border);
        at += 2f * Edge;
        Offline(box, at);
        Popup.End();
    }

    private static void Heading(in Canvas c, ref float y, string text)
    {
        c.Text(Fonts.Small, 16f, y, Title, c.P.Quiet, text);
        y += Title;
    }

    private void Offline(in Canvas c, float y)
    {
        c.Presence(null, 16f, y + 11f);
        c.Text(Fonts.Body, 46f, y, Row, c.P.Text, "Appear offline");
        var on = config.Invisible;
        if (c.Switch("##offline", Width - 46f, y + 11f, ref on, hitLeft: Width - 52f))
        {
            config.Invisible = on;
            config.Save();
            relay.Poke();
        }
        if (ImGui.IsItemHovered()) c.Tip(PrivacyText.Offline);
    }

    private static void Option(in Canvas c, ref float y, string pick, string? inGame, string what)
    {
        var label = Canvas.StateName(pick);
        // A party is online with something the game adds by itself. The camera mode may cover any of them.
        var chosen = inGame == pick || pick == SocialStates.Online && inGame == SocialStates.Party;
        if (c.Hit(label, 6f, y, Width - 12f, Row, out var hovered) && inGame is not null)
        {
            if (!chosen) GameActions.SetStatus(pick);
            ImGui.CloseCurrentPopup();
        }
        if (hovered && inGame is not null) c.Rect(6f, y, Width - 12f, Row, c.P.Hover, 9f);
        c.Presence(pick, 16f, y + 11f);
        c.Text(Fonts.Body, 46f, y, Row, inGame is null ? c.P.Quiet : c.P.Text, label);
        c.Text(Fonts.Small, 54f + c.Width(Fonts.Body, label), y, Row + 1f, c.P.Quiet, what);
        if (chosen) c.Icon(Fonts.Icon17, Icons.Check, Width - 33f, y + 11.5f, c.P.TagText);
        if (hovered && inGame is null) c.Tip("You can't do that right now.");
        y += Row;
    }
}
