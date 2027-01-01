using System;
using System.Linq;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// All the window shows while no character is logged in, and until the player has agreed for the one that is: the terms, with a wait before the
// button to agree, then the two switches.
// Agreeing only counts once both are done, so nothing is sent while the player still chooses.
internal sealed class AgreementPage(Configuration config, DiscordButton connect, Action changed)
{
    public const float Width = 560f;
    private const float Pad = 32f, Column = Width - 2f * Pad;

    // How long the terms are on the screen before the button to agree appears.
    private const float ReadingSeconds = 20f;

    private readonly WrappedText first = new(), second = new(), third = new();
    private readonly (string Title, WrappedText Text)[] sections =
        [.. PrivacyText.Terms.Prepend((PrivacyText.Needs, string.Join("\n", PrivacyText.InShort) + "\nYou can read the full text in Settings.")).Select(section => (section.Item1, new WrappedText { Text = section.Item2 }))];
    private readonly DeleteBox delete = new(config, changed);
    private OwnCharacter? choosing, reading;
    private float wait;
    private (int Seconds, string Text) countdown;

    public bool Shown => !config.Me.Agreed;

    // Returns the height the page needs.
    public float Draw(in Canvas c, Action close)
    {
        var p = c.P;
        LogoArt.Draw(c, Pad - 1f, 21f);
        if (c.IconButton("##close", Width - 50f, 14f, 34f, Fonts.Icon20, Icons.X, p.Quiet, "Close")) close();
        if (config.MyIdent is null) return DrawLoggedOut(c);
        return choosing == config.Me ? DrawChoices(c) : DrawTerms(c);
    }

    private float DrawLoggedOut(in Canvas c)
    {
        c.Text(Fonts.Heading, Pad, 74f, 28f, c.P.Text, "Log in first");
        return 102f + 32f;
    }

    // Returns the bottom.
    private float DrawHeading(in Canvas c, string text)
    {
        c.Text(Fonts.Heading, Pad, 74f, 28f, c.P.Text, text);
        c.Text(Fonts.Small, Pad, 104f, 20f, c.P.Quiet, $"Unique profile for: {ScreenshotMode.Name(config.MyName, "this character")}");
        return 136f;
    }

    // On a screen too low for all of it the text scrolls, and the button stays in view.
    private float DrawTerms(in Canvas c)
    {
        const float footer = 14f + 40f + 28f;
        if (reading != config.Me) (reading, wait) = (config.Me, config.HasReadTerms ? 0f : ReadingSeconds);

        var top = DrawHeading(c, config.Me.AgreedTerms > 0 ? "The terms have changed" : "Before you start");
        var bottom = ImGui.GetWindowHeight() / c.S - footer;
        var text = c.BeginScroll("##terms", Pad, top, Width - Pad - 8f, bottom - top);
        var y = 0f;
        foreach (var (title, section) in sections)
        {
            text.Text(Fonts.Tag, 0f, y, 24f, text.P.Text, title);
            y += 24f;
            y += section.Draw(text, Fonts.Body, 0f, y, Column, 22f, text.P.Body) + 12f;
        }
        Canvas.EndScroll(text, y);

        c.Line(Pad, bottom, Column);
        // Only while the terms are on the screen, so closing the window doesn't get around it.
        if (wait > 0f) wait -= ImGui.GetIO().DeltaTime;
        if (wait > 0f) c.Text(Fonts.Body, Pad, bottom + 14f, 40f, c.P.Quiet, Countdown((int)MathF.Ceiling(wait)));
        else if (c.TextButton("##agree", Pad, bottom + 14f, "I'm 18+ and I agree", primary: true, h: 40f)) choosing = config.Me;
        // Nobody has to agree first to get their data deleted.
        if (delete.Offered)
        {
            if (c.TextButton("##delete", Width - Pad - c.TextButtonWidth(DeleteBox.Label), bottom + 14f, DeleteBox.Label, danger: true, h: 40f)) delete.Ask();
        }
        else if (delete.IsWaiting)
        {
            var waiting = delete.WaitingText;
            c.Text(Fonts.Small, Width - Pad - c.Width(Fonts.Small, waiting), bottom + 14f, 40f, c.P.Quiet, waiting);
        }
        delete.Draw(c);
        return top + y + footer;
    }

    private string Countdown(int seconds)
    {
        if (countdown.Seconds != seconds) countdown = (seconds, $"You can agree in {seconds}s");
        return countdown.Text;
    }

    private float DrawChoices(in Canvas c)
    {
        var me = config.Me;
        var y = DrawHeading(c, "What do you want to turn on?") + 6f;
        var online = me.Online;
        if (SwitchRow(c, "##online", Pad, ref y, Column, "Connect", PrivacyText.Connect, first, ref online))
        {
            me.Online = online;
            changed();
        }
        var share = me.ShareProfile;
        if (SwitchRow(c, "##share", Pad, ref y, Column, "Share my profile", delete.ShareText(isConnected: false), second, ref share)) delete.SetShared(share);
        if (me.ShareProfile && !connect.IsConnected)
        {
            third.Text = PrivacyText.NeedsDiscord;
            y += third.Draw(c, Fonts.Small, Pad, y, Column, 19f, c.P.Text) + 8f;
            connect.Draw(c, Pad, ref y, Column);
            y += 8f;
        }
        y += 8f;
        var go = me.Online || me.ShareProfile ? "Continue" : "Continue without connecting";
        if (c.TextButton("##go", Pad, y, go, primary: true, h: 40f))
        {
            me.AgreedTerms = OwnCharacter.CurrentTerms;
            choosing = null;
            changed();
        }
        return y + 40f + 28f;
    }

    // A name, what it does in quiet text below, and the switch on the right.
    private static bool SwitchRow(in Canvas c, string id, float x, ref float y, float w, string label, string what, WrappedText text, ref bool on)
    {
        text.Text = what;
        c.Text(Fonts.Medium, x, y, 24f, c.P.Text, label);
        var clicked = c.Switch(id, x + w - 30f, y + 3f, ref on, hitLeft: w - 30f);
        y += 24f + text.Draw(c, Fonts.Small, x, y + 24f, w - 60f, 19f, c.P.Quiet) + 14f;
        return clicked;
    }
}
