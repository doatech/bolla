using System;
using System.Collections.Generic;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

internal enum Hue { Purple, Violet, Pink, Red, Amber, Green, Teal, Blue, Discord, Grey }

// The icon of a row and its colour.
internal readonly record struct Sign(char Icon, Hue Hue);

// Settings in groups. Each group is a card, and each row on it has an icon, a name, a line below that where it needs one, and its control at the right.
internal sealed class Cards
{
    // Where the text of a row starts, counted from the card.
    public const float TextAt = 54f;
    private const float Inset = 14f, Line = 18f, ButtonHeight = 32f;
    // Of a row with a name only, and where the icon and the control stay in one that is higher.
    private const float Low = 48f, Middle = 32f;

    // One wrapped text per row, in the order they are drawn.
    private readonly List<WrappedText> texts = [];
    private int nextText;
    private float x, w, top;
    private bool first;
    private Canvas page;
    // Worked out once for each palette.
    private Palette? palette;
    private Palette onCard = Palette.Default;
    private readonly (uint Fill, uint Ink)[] tints = new (uint, uint)[HueColours.Length];
    // In the order of Hue.
    private static readonly uint[] HueColours = [0x7B62C9, 0xA65BC4, 0xD9628F, Canvas.Red, 0xC97F1B, 0x35A65C, 0x2C9C97, 0x4C86DB, 0x5865F2, 0x857F94];

    // Before the first card of every frame.
    public void Start(float left, float width) => (nextText, x, w) = (0, left, width);

    // Left of it is the name of a row, right of it the edge of the card.
    public float Left => x + TextAt;
    public float Width => w - TextAt - Inset;

    public void Title(in Canvas c, ref float y, ReadOnlySpan<char> title, uint? rgb = null)
    {
        c.Text(Fonts.Tag, x + Inset, y, 20f, rgb ?? c.P.Quiet, title);
        y += 24f;
    }

    // The rows are drawn on the canvas it returns. Close has to follow in the same window.
    public Canvas Open(in Canvas c, float y)
    {
        if (!ReferenceEquals(palette, c.P))
        {
            (palette, onCard) = (c.P, c.P.OnGroup());
            for (var i = 0; i < HueColours.Length; i++) tints[i] = onCard.Tint(HueColours[i]);
        }
        (page, top, first) = (c, y, true);
        // How high the card gets shows once its rows are drawn, and it lies below them.
        c.Dl.ChannelsSplit(2);
        c.Dl.ChannelsSetCurrent(1);
        return c.In(onCard);
    }

    public void Close(ref float y, uint? edge = null)
    {
        page.Dl.ChannelsSetCurrent(0);
        page.Rect(x, top, w, y - top, onCard.Card, 12f);
        if (edge is { } rgb) page.Border(x, top, w, y - top, rgb, 12f, alpha: 0.55f);
        page.Dl.ChannelsMerge();
        y += 16f;
    }

    // room: what the control takes at the right. ink: of the text below the name. anyLetter: that text is not ours and can be in any language.
    // Returns the middle of the control.
    public float Row(in Canvas c, ref float y, Sign sign, string label, string what, float room, uint? ink = null, bool anyLetter = false, bool covered = false)
    {
        if (!first) c.Line(x + TextAt, y, w - TextAt, c.P.Line);
        first = false;
        if (nextText == texts.Count) texts.Add(new WrappedText());
        var text = texts[nextText++];
        text.Text = what;
        var face = anyLetter ? Fonts.For(what, Fonts.Small, Fonts.Body) : Fonts.Small;
        var width = Width - room;
        var height = what.Length == 0 ? Low : 34f + text.Height(c, face, width, Line) + 11f;
        var middle = MathF.Min(height / 2f, Middle);
        var (fill, tint) = tints[(int)sign.Hue];
        c.Rect(x + 13f, y + middle - 14f, 28f, 28f, fill, 8f);
        c.Icon(Fonts.Icon17, sign.Icon, x + 18.5f, y + middle - 8.5f, tint);
        if (covered) c.Cover(Left, y, height, 140f, 11f, c.P.Text);
        else if (what.Length == 0) c.TextFit(Fonts.Medium, Left, y, height, c.P.Text, label, width);
        else c.TextFit(Fonts.Medium, Left, y + 11f, 22f, c.P.Text, label, width);
        text.Draw(c, face, Left, y + 33f, width, Line, ink ?? c.P.Quiet);
        y += height;
        return y - height + middle;
    }

    // A click anywhere on the row flips it. True when it did.
    public bool Switch(in Canvas c, string id, ref float y, Sign sign, string label, string what, ref bool on, uint? ink = null, bool anyLetter = false)
    {
        var from = y;
        var middle = Row(c, ref y, sign, label, what, 46f, ink, anyLetter);
        var clicked = c.Hit(id, x, from, w, y - from, out var hovered);
        if (clicked) on = !on;
        c.DrawSwitch(x + w - Inset - 30f, middle - 9f, on, hovered);
        return clicked;
    }

    // The whole row leads somewhere: arrow says whether that is in the window.
    public bool Link(in Canvas c, string id, ref float y, Sign sign, string label, string what, char arrow)
    {
        var from = y;
        var middle = Row(c, ref y, sign, label, what, 34f);
        var clicked = c.Hit(id, x, from, w, y - from, out var hovered);
        c.Icon(Fonts.Icon17, arrow, x + w - Inset - 17f, middle - 8.5f, hovered ? c.P.Text : c.P.Quiet);
        return clicked;
    }

    public bool Button(in Canvas c, string id, ref float y, Sign sign, string label, string what, string button, bool danger = false, bool enabled = true, bool anyLetter = false, bool covered = false)
    {
        var width = c.TextButtonWidth(button);
        var middle = Row(c, ref y, sign, label, what, width + 12f, anyLetter: anyLetter, covered: covered);
        return c.TextButton(id, x + w - Inset - width, middle - ButtonHeight / 2f, button, danger, enabled: enabled);
    }

    // Shows what is chosen, and all of them in a list after a click. Returns what is chosen now.
    public int Choice(in Canvas c, string id, ref float y, Sign sign, string label, string what, int chosen, params ReadOnlySpan<string> choices)
    {
        const float row = 36f, edge = 6f;
        var width = c.Width(Fonts.Medium, choices[chosen]) + 40f;
        var middle = Row(c, ref y, sign, label, what, width + 12f);
        var (left, up) = (x + w - Inset - width, middle - ButtonHeight / 2f);
        ImGui.PushID(id);
        if (c.Hit("##chosen", left, up, width, ButtonHeight, out var hovered)) ImGui.OpenPopup("##choices");
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        c.Rect(left, up, width, ButtonHeight, hovered ? c.P.ButtonHover : c.P.Button, 9f);
        c.Text(Fonts.Medium, left + 12f, up, ButtonHeight, c.P.Text, choices[chosen]);
        c.Icon(Fonts.Icon17, Icons.CaretUpDown, left + width - 25f, middle - 8.5f, c.P.Text);
        var widest = 0f;
        foreach (var choice in choices) widest = MathF.Max(widest, c.Width(Fonts.Body, choice));
        if (Popup.Begin("##choices", page.P, widest + 64f, 2f * edge + choices.Length * row, min, max, out var box))
        {
            for (var i = 0; i < choices.Length; i++)
            {
                var at = edge + i * row;
                if (box.Hit(choices[i], edge, at, widest + 64f - 2f * edge, row, out var pointed))
                {
                    chosen = i;
                    ImGui.CloseCurrentPopup();
                }
                if (pointed) box.Rect(edge, at, widest + 64f - 2f * edge, row, box.P.Hover, 9f);
                box.Text(Fonts.Body, 16f, at, row, box.P.Text, choices[i]);
                if (i == chosen) box.Icon(Fonts.Icon17, Icons.Check, widest + 31f, at + 9.5f, box.P.TagText);
            }
            Popup.End();
        }
        ImGui.PopID();
        return chosen;
    }

    // Where there is little room, the slider is below its name. True once it is let go.
    public bool Slider(in Canvas c, string id, ref float y, bool narrow, Sign sign, string label, ref float value, float min, float max, string unit, float step)
    {
        var middle = Row(c, ref y, sign, label, "", 80f);
        Span<char> text = stackalloc char[24];
        text.TryWrite($"{value:0} {unit}", out var count);
        var shown = text[..count].TrimEnd(' ');
        c.Text(Fonts.Body, x + w - Inset - c.Width(Fonts.Body, shown), middle - 16f, 32f, c.P.Quiet, shown);
        if (!narrow) return c.Slider(id, Left + 128f, middle - 16f, Width - 206f, ref value, min, max, step);
        y += 24f;
        return c.Slider(id, Left + 8f, middle + 8f, Width - 16f, ref value, min, max, step);
    }
}
