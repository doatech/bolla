using System;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace Bolla.Ui;

// Draws in the design's own pixels: every position is relative to the window (or scroll area) and scaled on the way to ImGui. Colours are 0xRRGGBB.
// Text from other players is only ever passed as text, never as an id.
internal readonly struct Canvas(ImDrawListPtr dl, Vector2 origin, Palette palette, float zoom = 1f)
{
    public const uint Danger = 0xB93440, DangerFill = 0xFBE1E3, Red = 0xD8404C, Focus = 0x7B62C9;
    private const uint TipFill = 0x1F1C26, TipText = 0xFFFFFF;

    public readonly ImDrawListPtr Dl = dl;
    public readonly Palette P = palette;
    public readonly float S = ImGuiHelpers.GlobalScale * zoom;
    // Around everything written on it, for text on something that is hardly there. 0xAABBGGRR, 0 for none.
    public uint Outline { get; init; }

    public static Canvas ForWindow(Palette palette) => new(ImGui.GetWindowDrawList(), ImGui.GetWindowPos(), palette);

    // The same canvas, counting from another place on it.
    public Canvas From(float x, float y) => new(Dl, At(x, y), P);

    // The same canvas in other colours.
    public Canvas In(Palette palette) => new(Dl, origin, palette);

    public Vector2 At(float x, float y) => origin + new Vector2(x, y) * S;

    // To a whole pixel the way browsers do: halves always go up.
    public static float Px(float v) => MathF.Floor(v + 0.5f);

    public Vector2 Snapped(float x, float y)
    {
        var at = At(x, y);
        return new Vector2(Px(at.X), Px(at.Y));
    }

    public void Rect(float x, float y, float w, float h, uint rgb, float round = 0f, ImDrawFlags corners = ImDrawFlags.None, float alpha = 1f) =>
        Dl.AddRectFilled(Snapped(x, y), Snapped(x + w, y + h), Rgb.ToAbgr(rgb, alpha), round * S, corners);

    // What is drawn from here to EndInactive looks switched off and can't be clicked, if off is set. Returns what EndInactive needs.
    public int BeginInactive(bool off)
    {
        ImGui.BeginDisabled(off);
        return Dl.VtxBuffer.Size;
    }

    public void EndInactive(bool off, int start)
    {
        ImGui.EndDisabled();
        if (off) Bubble.Fade(Dl, start, 0.4f);
    }

    // From one colour at the top to another at the bottom.
    public void Fade(float x, float y, float w, float h, uint top, uint bottom, float round = 0f, ImDrawFlags corners = ImDrawFlags.None)
    {
        var first = Dl.VtxBuffer.Size;
        Rect(x, y, w, h, top, round, corners);
        if (top != bottom) Shade(first, At(x, y).Y, At(x, y + h).Y, top, bottom);
    }

    // The window's own background, where its palette has a fade.
    public void Backdrop(float x, float y, float w, float h, float round, ImDrawFlags corners)
    {
        if (!P.Fades) return;
        backdrop = (At(x, y).Y, At(x, y + h).Y);
        Fade(x, y, w, h, P.Window, P.WindowEnd, round, corners);
    }

    // Where the backdrop is on the screen, for what has to look like a hole in something above it.
    private static (float Top, float Bottom) backdrop;

    public void Hole(Vector2 centre, float radius)
    {
        var first = Dl.VtxBuffer.Size;
        Dl.AddCircleFilled(centre, radius, Rgb.ToAbgr(P.Window));
        if (P.Fades) Shade(first, backdrop.Top, backdrop.Bottom, P.Window, P.WindowEnd);
    }

    // Recolours what was drawn since the first vertex, so a fade costs no more to draw than one colour.
    private void Shade(int first, float from, float to, uint top, uint bottom) =>
        ImGuiP.ShadeVertsLinearColorGradientKeepAlpha(Dl, first, Dl.VtxBuffer.Size, new Vector2(0f, from), new Vector2(0f, to), Rgb.ToAbgr(top), Rgb.ToAbgr(bottom));

    public void Border(float x, float y, float w, float h, uint rgb, float round, float thickness = 1f, float alpha = 1f) =>
        Dl.AddRect(Snapped(x, y), Snapped(x + w, y + h), Rgb.ToAbgr(rgb, alpha), round * S, ImDrawFlags.None, MathF.Max(1f, MathF.Floor(thickness * S)));

    public void Line(float x, float y, float w, uint rgb)
    {
        var min = Snapped(x, y);
        Dl.AddRectFilled(min, new Vector2(Snapped(x + w, y).X, min.Y + MathF.Max(1f, MathF.Floor(S))), Rgb.ToAbgr(rgb));
    }

    // Between the parts of a page. On a fade it has to be see-through: no single colour stands out from all of it.
    public void Line(float x, float y, float w)
    {
        var min = Snapped(x, y);
        Dl.AddRectFilled(min, new Vector2(Snapped(x + w, y).X, min.Y + MathF.Max(1f, MathF.Floor(S))), P.Fades && !P.HasCard ? Rgb.ToAbgr(P.Text, 0.14f) : Rgb.ToAbgr(P.Line));
    }

    public void Text(Face face, float x, float y, float lineHeight, uint rgb, ReadOnlySpan<char> text)
    {
        var at = At(x, y);
        if (Outline != 0)
        {
            // Whole pixels: the text itself stands on one.
            var by = MathF.Max(1f, Px(S));
            // Never plain white, which only the emoji are.
            var (first, ink) = (Dl.VtxBuffer.Size, Outline & 0xFFFEFFFF);
            for (var side = -by; side <= by; side += 2f * by)
            {
                face.Draw(Dl, at.X + side, at.Y - by, lineHeight * S, ink, text);
                face.Draw(Dl, at.X + side, at.Y + by, lineHeight * S, ink, text);
            }
            // Emoji have edges of their own, and don't take on a colour: ImGui draws them in plain white, times the picture.
            foreach (ref var vertex in Bubble.Since(Dl, first))
            {
                if ((vertex.Col & 0xFFFFFF) == 0xFFFFFF) vertex.Col = 0;
            }
        }
        face.Draw(Dl, at.X, at.Y, lineHeight * S, Rgb.ToAbgr(rgb), text);
    }

    // Cut with "…" when wider than width; true when it was. Returns to the caller so the full text can go into a tooltip.
    public bool TextFit(Face face, float x, float y, float lineHeight, uint rgb, string text, float width)
    {
        if (face.Width(text) <= width * S)
        {
            Text(face, x, y, lineHeight, rgb, text);
            return false;
        }
        var room = width * S - face.Width("…");
        var (low, high) = (0, text.Length);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (face.Width(text.AsSpan(0, middle)) <= room) low = middle;
            else high = middle - 1;
        }
        if (WideText.Splits(text, low)) low--;
        // In one go, or the outline of the "…" would lie on the last letter.
        Span<char> cut = low < 256 ? stackalloc char[low + 1] : new char[low + 1];
        text.AsSpan(0, low).CopyTo(cut);
        cut[low] = '…';
        Text(face, x, y, lineHeight, rgb, cut);
        return true;
    }

    // Stands in for a text in ScreenshotMode, in the middle of its line. rgb: the text's own colour.
    public void Cover(float x, float y, float lineHeight, float w, float h, uint rgb)
    {
        y += (lineHeight - h) / 2f;
        Dl.AddRectFilled(Snapped(x, y), Snapped(x + w, y + h), Rgb.ToAbgr(rgb, 0.22f), h / 2f * S);
    }

    public float Width(Face face, ReadOnlySpan<char> text) => face.Width(text) / S;

    public void Icon(Face face, char icon, float x, float y, uint rgb) => face.DrawIcon(Dl, At(x, y), Rgb.ToAbgr(rgb), icon);

    // The invisible button behind everything clickable.
    public bool Hit(string id, float x, float y, float w, float h, out bool hovered)
    {
        ImGui.SetCursorScreenPos(At(x, y));
        var clicked = ImGui.InvisibleButton(id, new Vector2(w, h) * S);
        hovered = ImGui.IsItemHovered();
        if (hovered) ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        return clicked;
    }

    public bool IconButton(string id, float x, float y, float size, Face face, char icon, uint rgb, string tip,
        uint? fill = null, uint? hoverFill = null, float round = 9f, bool danger = false, bool enabled = true)
    {
        var clicked = Hit(id, x, y, size, size, out var hovered);
        var back = hovered && enabled ? danger ? DangerFill : hoverFill ?? P.Hover : fill;
        if (back is { } colour) Rect(x, y, size, size, colour, round);
        var inset = (size - face.Size / S) / 2f;
        var ink = !enabled ? Palette.Mix(rgb, back ?? P.Window, 0.6) : hovered ? danger ? Danger : P.Text : rgb;
        Icon(face, icon, x + inset, y + inset, ink);
        if (hovered) Tip(tip);
        return clicked && enabled;
    }

    public float TextButtonWidth(ReadOnlySpan<char> label, bool icon = false) => Width(Fonts.Tag, label) + (icon ? 53f : 28f);

    // The design's small filled button ("Done"). The label is ours, never a player's text.
    // fill: another colour than the accent for a primary one. busy: what it does is still going on, which turns in place of the icon.
    public bool TextButton(string id, float x, float y, ReadOnlySpan<char> label, bool danger = false, bool primary = false, float h = 32f, bool enabled = true, float? width = null, char? icon = null, uint? fill = null, bool busy = false)
    {
        var w = width ?? TextButtonWidth(label, icon is not null);
        var clicked = Hit(id, x, y, w, h, out var hovered) && enabled && !busy;
        hovered &= enabled && !busy;
        var main = fill ?? P.Accent;
        var back = primary ? hovered ? Palette.Mix(main, P.Text, 0.15) : main
            : danger ? hovered ? DangerFill : P.Button : hovered ? P.ButtonHover : P.Button;
        if (!enabled) back = P.Button;
        var ink = !enabled ? Palette.Mix(P.Quiet, back, 0.4) : primary ? Palette.Readable(Palette.Contrast(0xFFFFFF, back) >= Palette.MinContrast ? 0xFFFFFF : Palette.Default.Text, back) : Palette.Readable(danger ? Danger : P.Accent, back);
        Rect(x, y, w, h, back, 9f);
        var left = width is null ? x + 14f : x + (w - TextButtonWidth(label, icon is not null)) / 2f + 14f;
        if (icon is { } sign)
        {
            if (busy) Spinner(left + 8.5f, y + h / 2f, 7f, ink);
            else Icon(Fonts.Icon19, sign, left - 1f, y + (h - 19f) / 2f, ink);
            left += 25f;
        }
        Text(Fonts.Tag, left, y, h, ink, label);
        return clicked;
    }

    // A quiet line that starts something ("Add a status").
    public bool QuietButton(string id, float x, float y, char icon, ReadOnlySpan<char> label, uint rgb, float h = 32f)
    {
        var w = Width(Fonts.Body, label) + 42f;
        var clicked = Hit(id, x - 8f, y, w, h, out var hovered);
        if (hovered) Rect(x - 8f, y, w, h, P.Hover, 9f);
        var ink = hovered ? P.Text : rgb;
        Icon(Fonts.Icon17, icon, x, y + (h - 17f) / 2f, ink);
        Text(Fonts.Body, x + 25f, y, h, ink, label);
        return clicked;
    }

    public bool MenuRow(string id, float x, float y, float w, char icon, ReadOnlySpan<char> label, string tip = "")
    {
        var clicked = Hit(id, x, y, w, 40f, out var hovered);
        if (hovered)
        {
            Rect(x, y, w, 40f, P.Hover, 9f);
            Tip(tip);
        }
        Icon(Fonts.Icon20, icon, x + 10f, y + 10f, P.Body);
        Text(Fonts.Body, x + 42f, y, 40f, P.Text, label);
        return clicked;
    }

    // The label sits left of the switch; right is the switch's right edge. Returns true when it was flipped.
    public bool LabelledSwitch(string id, float right, float y, float h, ReadOnlySpan<char> label, ref bool on, uint rgb)
    {
        var w = Width(Fonts.Small, label);
        Text(Fonts.Small, right - 38f - w, y, h, rgb, label);
        return Switch(id, right - 30f, y + (h - 18f) / 2f, ref on, hitLeft: w + 8f);
    }

    public bool Switch(string id, float x, float y, ref bool on, float hitLeft = 0f)
    {
        var clicked = Hit(id, x - hitLeft, y - 4f, 30f + hitLeft, 26f, out var hovered);
        if (clicked) on = !on;
        DrawSwitch(x, y, on, hovered);
        return clicked;
    }

    public void DrawSwitch(float x, float y, bool on, bool hovered)
    {
        var back = on ? P.Accent : Palette.Mix(P.Quiet, P.Card, hovered ? 0.35 : 0.5);
        Rect(x, y, 30f, 18f, back, 9f);
        Dl.AddCircleFilled(At(x + (on ? 21f : 9f), y + 9f), 6.5f * S, Rgb.ToAbgr(Palette.Readable(0xFFFFFF, back) == 0xFFFFFF ? 0xFFFFFFu : P.Card));
    }

    // In an 18 px box, like the design's rows. The game's icons have a clear edge, so they are drawn a little larger.
    public void Presence(string? state, float x, float y)
    {
        if (GameArt.Status(state) is { } art) Dl.AddImage(art.Handle, At(x - 1f, y - 1f), At(x + 19f, y + 19f));
    }

    public static string StateName(string? state) => state switch
    {
        null => "Offline",
        SocialStates.Busy => "Busy",
        SocialStates.Away => "AFK",
        SocialStates.Party => "In party",
        SocialStates.Roleplaying => "Role-playing",
        SocialStates.Camera => "Camera mode",
        _ => "Online",
    };

    // There is only ever one tooltip.
    private static readonly WrappedText tip = new();

    // Above the last item, or below it when there is no room for it. May hold a player's text: it is only drawn.
    public void Tip(string text, Face? face = null)
    {
        if (text.Length == 0) return;
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var used = face ?? Fonts.For(text, Fonts.Small, Fonts.Body);
        tip.Text = text;
        var height = tip.Height(this, used, 320f, 18f);
        var below = min.Y - ImGui.GetWindowViewport().Pos.Y < (height + 22f) * S;
        // Stays inside the game window at its sides too.
        var (left, half) = (ImGui.GetWindowViewport().Pos.X, tip.LongestLine(used) / 2f + 10f * S);
        var middle = MathF.Max(left + half, MathF.Min(left + ImGui.GetWindowViewport().Size.X - half, (min.X + max.X) / 2f));
        ImGui.SetNextWindowPos(new Vector2(middle, below ? max.Y + 8f * S : min.Y - 6f * S), ImGuiCond.Always, new Vector2(0.5f, below ? 0f : 1f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10f, 5f) * S);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 7f * S);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Rgb.ToAbgr(TipFill));
        ImGui.BeginTooltip();
        var inside = new Canvas(ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos(), P);
        tip.Draw(inside, used, 0f, 0f, 320f, 18f, TipText);
        ImGui.Dummy(new Vector2(tip.LongestLine(used), height * S));
        ImGui.EndTooltip();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(3);
    }

    // Two short lines in the corner that resizes a window.
    public void ResizeHandle(float width, float height, uint rgb)
    {
        var ink = Rgb.ToAbgr(rgb);
        Dl.AddLine(At(width - 5f, height - 14f), At(width - 14f, height - 5f), ink, 1.5f * S);
        Dl.AddLine(At(width - 5f, height - 9f), At(width - 9f, height - 5f), ink, 1.5f * S);
    }

    // A scrolling part of the window. Always followed by EndScroll, which needs the height of what was drawn.
    public Canvas BeginScroll(string id, float x, float y, float w, float h)
    {
        ImGui.SetCursorScreenPos(At(x, y));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.BeginChild(id, new Vector2(w, h) * S, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoBackground);
        ImGui.PopStyleVar();
        return new Canvas(ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos(), P);
    }

    // The design's 6 px bar. ImGui's own can't look like that: it shrinks its grip by a fixed amount.
    public static void EndScroll(in Canvas inner, float contentHeight, float inset = 0f)
    {
        var s = inner.S;
        ImGui.SetCursorPos(Vector2.Zero);
        ImGui.Dummy(new Vector2(1f, contentHeight * s));
        var (view, content) = (ImGui.GetWindowHeight(), contentHeight * s);
        var room = content - view;
        // A window that is as high as its content loses up to two pixels to rounding.
        if (room > 2f)
        {
            var width = 6f * s;
            view -= 3f * inset * s; // clear of the window's round corner
            var min = ImGui.GetWindowPos() + new Vector2(ImGui.GetWindowWidth() - width - inset * s, 0f);
            var grip = MathF.Max(24f * s, view * view / content);
            var scroll = Math.Clamp(ImGui.GetScrollY(), 0f, room);
            ImGui.SetCursorScreenPos(min);
            ImGui.InvisibleButton("##bar", new Vector2(width, view));
            if (ImGui.IsItemActive())
            {
                scroll = Math.Clamp((ImGui.GetMousePos().Y - min.Y - grip / 2f) / (view - grip), 0f, 1f) * room;
                ImGui.SetScrollY(scroll);
            }
            var hot = ImGui.IsItemHovered() || ImGui.IsItemActive();
            // The page's bar stands next to its card, on the window; those of the lists in the sidebar don't.
            var onFade = inner.P.Fades && inset > 0f;
            var gripMin = min + new Vector2(0f, scroll / room * (view - grip));
            inner.Dl.AddRectFilled(min, min + new Vector2(width, view), Bar(inner.P, onFade, 0.085f), 3f * s);
            inner.Dl.AddRectFilled(gripMin, gripMin + new Vector2(width, grip), Bar(inner.P, onFade, hot ? 0.75f : 0.43f), 3f * s);
        }
        ImGui.EndChild();

        static uint Bar(Palette p, bool onFade, float strength) => onFade ? Rgb.ToAbgr(p.HeadQuiet, strength) : Rgb.ToAbgr(Palette.Mix(p.Card, p.Quiet, strength));
    }

    // Pushes the design's look for text fields; undone by PopField. bare: what is behind it is there already.
    private void PushField(Face face, float h, bool bare = false, uint? ink = null, uint? hintInk = null)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(10f * S, MathF.Max(0f, (h * S - face.Size) / 2f)));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 9f * S);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 9f * S);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, bare ? 0f : 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, 10f * S);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, bare ? 0 : Rgb.ToAbgr(P.Field));
        ImGui.PushStyleColor(ImGuiCol.Border, Rgb.ToAbgr(P.FieldBorder));
        ImGui.PushStyleColor(ImGuiCol.Text, Rgb.ToAbgr(ink ?? P.FieldText));
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, Rgb.ToAbgr(hintInk ?? Palette.Mix(P.FieldText, P.Field, 0.45)));
        ImGui.PushStyleColor(ImGuiCol.TextSelectedBg, Rgb.ToAbgr(Focus, 0.35f));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, 0);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Rgb.ToAbgr(Palette.Mix(P.Field, P.FieldText, 0.3)));
    }

    private static void PopField()
    {
        ImGui.PopStyleColor(7);
        ImGui.PopStyleVar(5);
    }

    private const float CoveredField = 120f;

    private void DrawField(float x, float y, float w, float h)
    {
        Rect(x, y, w, h, P.Field, 9f);
        Border(x, y, w, h, P.FieldBorder, 9f);
    }

    private void FocusRing(float x, float y, float w, float h)
    {
        if (ImGui.IsItemActive()) Border(x, y, w, h, Focus, 9f, 2f);
    }

    // hint is ours or the player's own name. covered: for a text ScreenshotMode hides. It can still be typed in, as dots; when it isn't,
    // a bar takes its place, which doesn't tell how long the text is. beside: left free in the field, at its right, for what stands in it there.
    // hintInk: for a hint that is what will be shown, not just a word for what to write.
    public bool Input(string id, float x, float y, float w, float h, ref string text, string hint = "", Face? face = null, bool covered = false, float beside = 0f, uint? ink = null, uint? hintInk = null)
    {
        face ??= Fonts.Body;
        if (beside > 0f) DrawField(x, y, w, h);
        var bar = covered && text.Length > 0 && ImGuiP.GetActiveID() != ImGui.GetID(id);
        ImGui.SetCursorScreenPos(At(x, y));
        ImGui.SetNextItemWidth((w - beside) * S);
        PushField(face, h, beside > 0f, ink, hintInk);
        if (bar) ImGui.PushStyleColor(ImGuiCol.Text, 0);
        bool changed;
        using (face.Push()) changed = WideField.Input(id, hint, ref text, 1024, covered ? ImGuiInputTextFlags.Password : ImGuiInputTextFlags.None);
        if (bar) ImGui.PopStyleColor();
        PopField();
        if (bar) Cover(x + 10f, y, h, MathF.Min(CoveredField, w - 20f), 11f, P.FieldText);
        FocusRing(x, y, w, h);
        return changed;
    }

    // beside: as for Input.
    public bool TextArea(string id, float x, float y, float w, float h, WrapInput input, ref string text, float beside = 0f)
    {
        var face = Fonts.Body;
        if (beside > 0f) DrawField(x, y, w, h);
        ImGui.SetCursorScreenPos(At(x, y));
        PushField(face, 30f, beside > 0f);
        bool changed;
        using (face.Push()) changed = input.Draw(id, new Vector2(w - beside, h) * S, face, (w - beside - 30f) * S, ref text);
        PopField();
        FocusRing(x, y, w, h);
        return changed;
    }

    // Shown only near the limit; what is over it gets cut when saving.
    public void Counter(float right, float y, float h, int length, int max, bool onWindow = false)
    {
        if (length < max * 0.8f) return;
        Span<char> text = stackalloc char[16];
        text.TryWrite($"{length}/{max}", out var count);
        Text(Fonts.Small, right - Width(Fonts.Small, text[..count]), y, h, length <= max ? onWindow ? P.HeadQuiet : P.Quiet : onWindow ? P.OnWindow(Danger) : P.OnCard(Danger), text[..count]);
    }

    // Every shade of a hue, with the hues in a strip below it. now: what is picked; it keeps the hue of a colour that has none itself, such as grey.
    // Returns true when it was changed. beside: left free at the right of the strip.
    public bool ColourPicker(float x, float y, float w, float h, ref Hsv now, float beside = 0f)
    {
        const float strip = 14f, gap = 10f;
        var before = now;
        Hit("##shade", x, y, w, h, out _);
        if (ImGui.IsItemActive())
        {
            var at = (ImGui.GetMousePos() - At(x, y)) / (new Vector2(w, h) * S);
            now = now with { Saturation = Math.Clamp(at.X, 0f, 1f), Value = 1f - Math.Clamp(at.Y, 0f, 1f) };
        }
        var top = y + h + gap;
        var hues = w - beside;
        Hit("##hue", x, top - 4f, hues, strip + 8f, out _);
        // Just short of the end, which would be the first hue again.
        if (ImGui.IsItemActive()) now = now with { Hue = Math.Clamp((ImGui.GetMousePos().X - At(x, 0f).X) / (hues * S), 0f, 0.999f) };

        var (min, max) = (Snapped(x, y), Snapped(x + w, y + h));
        var full = Rgb.ToAbgr(new Hsv(now.Hue, 1f, 1f).ToRgb());
        Dl.AddRectFilledMultiColor(min, max, 0xFFFFFFFF, full, full, 0xFFFFFFFF);
        Dl.AddRectFilledMultiColor(min, max, 0x00000000, 0x00000000, 0xFF000000, 0xFF000000);
        var (left, right) = (Snapped(x, top), Snapped(x + hues, top + strip));
        for (var i = 0; i < 6; i++)
        {
            var (from, to) = (Rgb.ToAbgr(new Hsv(i / 6f, 1f, 1f).ToRgb()), Rgb.ToAbgr(new Hsv((i + 1) % 6 / 6f, 1f, 1f).ToRgb()));
            var width = (right.X - left.X) / 6f;
            Dl.AddRectFilledMultiColor(new Vector2(Px(left.X + i * width), left.Y), new Vector2(Px(left.X + (i + 1) * width), right.Y), from, to, to, from);
        }
        Border(x, y, w, h, P.Border, 0f);
        Border(x, top, hues, strip, P.Border, 0f);
        Knob(At(x + now.Saturation * w, y + (1f - now.Value) * h), now.ToRgb());
        Knob(At(x + now.Hue * hues, top + strip / 2f), new Hsv(now.Hue, 1f, 1f).ToRgb());
        return now != before;
    }

    // White in a dark ring, so it stands out from every colour.
    private void Knob(Vector2 at, uint rgb)
    {
        Dl.AddCircleFilled(at, 8.5f * S, 0x66000000);
        Dl.AddCircleFilled(at, 7.5f * S, 0xFFFFFFFF);
        Dl.AddCircleFilled(at, 5.5f * S, Rgb.ToAbgr(rgb));
    }

    // The number is rounded to a step. Returns true once the knob is let go.
    public bool Slider(string id, float x, float y, float w, ref float value, float min, float max, float step = 1f)
    {
        Hit(id, x - 8f, y, w + 16f, 32f, out var hovered);
        var held = ImGui.IsItemActive();
        if (held) value = min + MathF.Round(Math.Clamp((ImGui.GetMousePos().X - At(x, 0f).X) / (w * S), 0f, 1f) * (max - min) / step) * step;
        var knob = x + Math.Clamp((value - min) / (max - min), 0f, 1f) * w;
        Rect(x, y + 14f, w, 4f, Palette.Mix(P.Card, P.Text, 0.14), 2f);
        Rect(x, y + 14f, MathF.Max(4f, knob - x), 4f, P.Accent, 2f);
        Dl.AddCircleFilled(At(knob, y + 16f), (hovered || held ? 9f : 8f) * S, Rgb.ToAbgr(P.Accent));
        return ImGui.IsItemDeactivated();
    }

    // The same over a given width, on a bar of their own. All are as wide as each other, unless a label needs more than that.
    public int Segments(string id, float x, float y, float w, int chosen, params ReadOnlySpan<string> labels)
    {
        const float h = 34f, edge = 3f;
        ImGui.PushID(id);
        Rect(x, y, w, h, P.Button, 11f);
        var each = (w - 2f * edge) / labels.Length;
        var (all, widest) = (0f, 0f);
        foreach (var label in labels) (all, widest) = (all + Width(Fonts.Tag, label), MathF.Max(widest, Width(Fonts.Tag, label)));
        var (fits, spare, left) = (widest + 8f <= each, (w - 2f * edge - all) / labels.Length, x + edge);
        for (var i = 0; i < labels.Length; i++)
        {
            ImGui.PushID(i);
            if (!fits) each = Width(Fonts.Tag, labels[i]) + spare;
            if (Hit("##segment", left, y, each, h, out var hovered)) chosen = i;
            if (i == chosen) Rect(left, y + edge, each, h - 2f * edge, P.Window, 8f);
            var ink = i == chosen ? Palette.Readable(P.Accent, P.Window) : hovered ? P.Text : Palette.Readable(P.Quiet, P.Button);
            Text(Fonts.Tag, left + (each - Width(Fonts.Tag, labels[i])) / 2f, y, h, ink, labels[i]);
            left += each;
            ImGui.PopID();
        }
        ImGui.PopID();
        return chosen;
    }

    // A sign in a circle that lies on a picture.
    public void Badge(float x, float y, float radius, Face face, char icon, uint fill, float strength = 1f)
    {
        Dl.AddCircleFilled(At(x, y), radius * S, Rgb.ToAbgr(fill, strength));
        var half = face.Size / S / 2f;
        Icon(face, icon, x - half, y - half, Palette.Contrast(0xFFFFFF, fill) >= 3 ? 0xFFFFFF : Palette.Default.Text);
    }

    // While something loads. x and y: its middle.
    public void Spinner(float x, float y, float radius, uint rgb)
    {
        var from = (float)(ImGui.GetTime() / 0.9 % 1.0) * MathF.Tau;
        Dl.AddCircle(At(x, y), radius * S, Rgb.ToAbgr(rgb, 0.25f), 0, 2f * S);
        Dl.PathArcTo(At(x, y), radius * S, from, from + MathF.Tau * 0.3f);
        Dl.PathStroke(Rgb.ToAbgr(rgb), ImDrawFlags.None, 2f * S);
    }

    // The soft edge of something that lies on the page, also outside the window it is in. Only the edge: the middle would be hidden behind it.
    public void Shadow(float x, float y, float w, float h, float round)
    {
        // down: how much lower the shadow is. inner: the corners of the hole in it, far enough in to stay hidden.
        const int steps = 10;
        const float down = 5f, inner = 7f;
        Dl.PushClipRect(At(x - 24f, y - 24f), At(x + w + 24f, y + h + 30f), false);
        for (var i = steps; i > 0; i--)
        {
            var wider = i * i * 0.22f;
            var thick = wider + round - inner;
            // ImGui draws a line on both sides of its path, half a pixel further in.
            var (half, pixel) = (wider - thick / 2f, new Vector2(0.5f));
            Dl.AddRect(At(x - half, y - half + down) - pixel, At(x + w + half, y + h + half + down) + pixel, 0x04000000u, (round + half) * S, ImDrawFlags.None, thick * S);
        }
        Dl.PopClipRect();
    }
}
