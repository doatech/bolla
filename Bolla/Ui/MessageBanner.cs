using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// A message from our server to everyone, until the player closes it. Another message shows again.
// It lies on the bottom of the page, so nothing moves when it comes or goes.
internal sealed class MessageBanner(Configuration config, RelayClient relay)
{
    private const float Gap = 12f, Inset = 12f, Icon = 30f, TextAt = Inset + Icon + 12f, Close = 28f, TitleLine = 22f, Line = 18f, Round = 12f;
    // As in the settings (Cards).
    private const uint Amber = 0xC97F1B;

    // The server is not trusted, and the page needs its room.
    private readonly WrappedText text = new() { MaxLines = 5 };
    // Worked out once for each palette and type.
    private Palette? palette;
    private MessageType type;
    private (uint Fill, uint Square, uint Icon, uint Title, uint Text) colours;

    // How much of the page it covers, 0 without a message. What scrolls there gets as much room at its end.
    public float Height(in Canvas c, float w)
    {
        if (relay.Message is not { } message || config.ClosedMessage == message) return 0f;
        text.Text = message.Body;
        return 2f * Inset + TitleLine + text.Height(c, Fonts.Small, TextWidth(w), Line) + Gap;
    }

    // After the page, and only when Height is not 0. bottom: of the page.
    public void Draw(in Canvas c, float x, float bottom, float w, float height)
    {
        if (relay.Message is not { } message) return;
        if (!ReferenceEquals(palette, c.P) || type != message.Type) (palette, type, colours) = (c.P, message.Type, ColoursOf(c.P, message.Type));
        height -= Gap;
        ImGui.SetCursorScreenPos(c.At(x, bottom - Gap - height));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        // Of its own, so that the mouse doesn't reach the page below it.
        ImGui.BeginChild("##banner", new Vector2(w, height) * c.S, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground);
        ImGui.PopStyleVar();
        var box = Canvas.ForWindow(c.P);
        box.Shadow(0f, 0f, w, height, Round);
        box.Rect(0f, 0f, w, height, colours.Fill, Round);
        box.Border(0f, 0f, w, height, colours.Square, Round);
        box.Rect(Inset, Inset, Icon, Icon, colours.Square, 9f);
        box.Icon(Fonts.Icon19, type switch { MessageType.Warning => Icons.Warning, MessageType.Problem => Icons.PlugFill, _ => Icons.Info }, Inset + 5.5f, Inset + 5.5f, colours.Icon);
        box.TextFit(Fonts.Tag, TextAt, Inset, TitleLine, colours.Title, message.Title, TextWidth(w));
        text.Draw(box, Fonts.Small, TextAt, Inset + TitleLine, TextWidth(w), Line, colours.Text);
        if (box.IconButton("##hide", w - Close - 8f, 8f, Close, Fonts.Icon17, Icons.X, colours.Text, "Hide this message"))
        {
            config.ClosedMessage = message;
            config.Save();
        }
        ImGui.EndChild();
    }

    private static float TextWidth(float w) => w - TextAt - Close - Inset;

    private static (uint, uint, uint, uint, uint) ColoursOf(Palette p, MessageType type)
    {
        var hue = type switch { MessageType.Warning => Amber, MessageType.Problem => Canvas.Red, _ => p.Accent };
        // Those two have to stand out from a coloured window too.
        var fill = Palette.Mix(p.Lightest, hue, type == MessageType.Info ? 0.14 : 0.2);
        var square = Palette.Mix(fill, hue, 0.2);
        return (fill, square, Palette.Readable(hue, square), Palette.Readable(p.HeadText, fill), Palette.Readable(p.HeadQuiet, fill));
    }
}
