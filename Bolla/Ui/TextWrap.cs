using System;
using System.Collections.Generic;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// Breaks text into lines like a browser does with "overflow-wrap: anywhere". ImGui's own wrapping can't set the line height.
internal static class TextWrap
{
    // Start and end of each line, without the spaces or the line break it ends on.
    public static List<Range> Lines(string text, Face face, float width)
    {
        var lines = new List<Range>();
        var start = 0;
        while (true)
        {
            var end = text.IndexOf('\n', start);
            Wrap(text, start, end < 0 ? text.Length : end, face, width, lines);
            if (end < 0) return lines;
            start = end + 1;
        }
    }

    private static void Wrap(string text, int start, int end, Face face, float width, List<Range> lines)
    {
        var (line, at, used) = (start, start, 0f);
        while (at < end)
        {
            var next = NextBreak(text, at, end);
            var word = text.AsSpan(at, next - at);
            var bare = face.Width(word.TrimEnd(' '));
            if (used + bare > width && at > line)
            {
                lines.Add(line..TrimEnd(text, line, at));
                (line, used) = (at, 0f);
                continue;
            }
            if (bare > width)
            {
                // One word that is wider than a line: as many letters as fit, at least one.
                next = at + 1;
                while (next < end && face.Width(text.AsSpan(at, next + 1 - at)) <= width) next++;
                // Never half a character: one less, or the whole of the first.
                if (next < end && WideText.Splits(text, next)) next += next - 1 > at ? -1 : 1;
                lines.Add(at..next);
                (line, at, used) = (next, next, 0f);
                continue;
            }
            used += face.Width(word);
            at = next;
        }
        if (line < end || start == end) lines.Add(line..TrimEnd(text, line, end));
    }

    private static int TrimEnd(string text, int start, int end)
    {
        while (end > start && text[end - 1] == ' ') end--;
        return end;
    }

    // A word with the spaces after it, or one CJK character.
    private static int NextBreak(string text, int at, int end)
    {
        if (IsCjk(text[at])) at++;
        else while (at < end && text[at] != ' ' && !IsCjk(text[at])) at++;
        while (at < end && text[at] == ' ') at++;
        return at;
    }

    private static bool IsCjk(char c) => c is >= '\u2E80' and <= '\u9FFF' or >= '\uAC00' and <= '\uD7A3' or >= '\uFF00' and <= '\uFFEF';
}

// Text that is wrapped once and drawn every frame.
internal sealed class WrappedText
{
    private string text = "";
    private (float Width, float Size, bool Ready) wrappedFor;
    private List<Range> lines = [];
    // The text, or as much of it as fits into MaxLines.
    private string drawn = "";

    // More than that end in "…". Some characters are as wide as a line, and other players write what they like.
    public int MaxLines { get; init; } = int.MaxValue;

    public string Text
    {
        get => text;
        set
        {
            if (text == value) return;
            text = value;
            wrappedFor = default;
        }
    }

    // Returns the height, in the canvas's pixels. Empty text has none.
    public float Draw(in Canvas c, Face face, float x, float y, float width, float lineHeight, uint rgb)
    {
        var height = Height(c, face, width, lineHeight);
        for (var i = 0; i < lines.Count; i++) c.Text(face, x, y + i * lineHeight, lineHeight - 1f, rgb, drawn.AsSpan(lines[i]));
        return height;
    }

    // Of what was last drawn, in screen pixels.
    public float LongestLine(Face face)
    {
        var width = 0f;
        foreach (var line in lines) width = MathF.Max(width, face.Width(drawn.AsSpan(line)));
        return width;
    }

    public float Height(in Canvas c, Face face, float width, float lineHeight)
    {
        var wanted = (width * c.S, face.Size, face.Ready);
        if (wrappedFor != wanted)
        {
            lines = text.Length == 0 ? [] : TextWrap.Lines(text, face, width * c.S);
            drawn = text;
            if (lines.Count > MaxLines) Shorten(face, width * c.S);
            wrappedFor = wanted;
        }
        return lines.Count * lineHeight;
    }

    private void Shorten(Face face, float width)
    {
        const string more = "…";
        var (start, end) = (lines[MaxLines - 1].Start.Value, lines[MaxLines - 1].End.Value);
        var room = width - face.Width(more);
        while (end > start && (WideText.Splits(text, end) || face.Width(text.AsSpan(start, end - start)) > room)) end--;
        drawn = text[..end] + more;
        lines.RemoveRange(MaxLines - 1, lines.Count - MaxLines + 1);
        lines.Add(start..drawn.Length);
    }
}

// ImGui's multi-line field doesn't wrap. So the breaks are written into what it edits as "\r\n" (it skips '\r' when drawing and never lets one
// be typed or pasted) and taken out again afterwards. No undo: ImGui 1.88 can't follow a callback that rewrites the text.
internal sealed class WrapInput
{
    private const string Soft = "\r\n";
    // All as WideText has them in fields.
    private string shown = "", plain = "", before = "";
    // What plain was last made from.
    private string? joined;
    private string real = "";
    private int lastCursor;
    private bool active;
    private (float Width, float Size, bool Ready) wrappedFor;

    public int LineCount { get; private set; } = 1;

    public bool Draw(string id, Vector2 size, Face face, float wrapWidth, ref string text)
    {
        var wanted = (wrapWidth, face.Size, face.Ready);
        // While it is active ImGui edits its own copy, which can't be replaced from here.
        if (text != real || shown.Length == 0 || (!active && wrappedFor != wanted))
        {
            wrappedFor = wanted;
            real = text;
            plain = WideText.ToField(text);
            before = shown = Break(plain, face, wrapWidth);
            joined = null;
        }

        var flags = ImGuiInputTextFlags.CallbackEdit | ImGuiInputTextFlags.CallbackAlways | ImGuiInputTextFlags.NoUndoRedo;
        var me = ImGui.GetID(id);
        ImGui.InputTextMultiline(id, ref shown, 8192, size, flags, (scoped ref ImGuiInputTextCallbackData data) => OnInput(ref data, me, face, wrapWidth));
        WideField.AfterCopy();
        var wasActive = active;
        active = ImGui.IsItemActive();
        // On Escape, or that button of a controller, ImGui puts back what was there when the field was clicked, and without undo everything written since would be gone.
        if (wasActive && !active && (ImGui.IsKeyPressed(ImGuiKey.Escape) || ImGui.IsKeyPressed(ImGuiKey.GamepadFaceRight)))
        {
            shown = ""; // made again from the text in the next frame
            return false;
        }
        LineCount = 1 + shown.AsSpan().Count('\n');
        if (shown == joined) return false;
        joined = shown;
        var now = Join(shown);
        if (now == plain) return false;
        plain = now;
        text = real = WideText.FromField(now);
        return true;
    }

    private unsafe int OnInput(ref ImGuiInputTextCallbackData data, uint me, Face face, float wrapWidth)
    {
        fixed (ImGuiInputTextCallbackData* raw = &data)
        {
            var edit = new ImGuiInputTextCallbackDataPtr(raw);
            if (WideField.Paste(ref data, multiline: true) || data.EventFlag == ImGuiInputTextFlags.CallbackEdit)
            {
                var bytes = new ReadOnlySpan<byte>(data.Buf, data.BufTextLen);
                var now = System.Text.Encoding.UTF8.GetString(bytes);
                var cursor = System.Text.Encoding.UTF8.GetCharCount(bytes[..data.CursorPos]);
                (now, cursor) = DeletedBreak(now, cursor);
                var left = Join(now[..cursor]);
                var joined = left + Join(now[cursor..]);
                var broken = Break(joined, face, wrapWidth);
                var bytesNow = System.Text.Encoding.UTF8.GetByteCount(broken);
                if (bytesNow < data.BufSize)
                {
                    edit.DeleteChars(0, data.BufTextLen);
                    edit.InsertChars(0, broken);
                    data.CursorPos = System.Text.Encoding.UTF8.GetByteCount(broken.AsSpan(0, After(broken, left.Length)));
                    data.SelectionStart = data.SelectionEnd = data.CursorPos;
                    before = broken;
                }
            }
            else if (data.CursorPos > 0 && data.CursorPos < data.BufTextLen && data.Buf[data.CursorPos - 1] == '\r')
            {
                // Between the two halves of a break: go on in the direction the cursor came from.
                var none = data.SelectionStart == data.SelectionEnd;
                data.CursorPos += data.CursorPos > lastCursor ? 1 : -1;
                if (none) data.SelectionStart = data.SelectionEnd = data.CursorPos;
            }
            lastCursor = data.CursorPos;
            WideField.Remember(me, new ReadOnlySpan<byte>(data.Buf, data.CursorPos));
        }
        return 0;
    }

    // Backspace or Delete took one half of a soft break: the player meant the letter on its other side.
    private (string Text, int Cursor) DeletedBreak(string now, int cursor)
    {
        if (now.Length != before.Length - 1) return (now, cursor);
        if (cursor > 1 && now[cursor - 1] == '\r' && before[cursor] == '\n') return (now.Remove(cursor - 2, 2), cursor - 2);
        if (cursor < now.Length && now[cursor] == '\n' && before[cursor] == '\r')
            return (now.Remove(cursor, Math.Min(2, now.Length - cursor)), cursor);
        return (now, cursor);
    }

    private static string Break(string text, Face face, float width)
    {
        var lines = TextWrap.Lines(text, face, width);
        var sb = new System.Text.StringBuilder(text.Length + lines.Count * 2);
        for (var i = 0; i < lines.Count; i++)
        {
            var from = lines[i].Start.Value;
            var to = i + 1 < lines.Count ? lines[i + 1].Start.Value : text.Length;
            sb.Append(text, from, to - from);
            if (i + 1 < lines.Count && text[to - 1] != '\n') sb.Append(Soft);
        }
        return sb.ToString();
    }

    private static string Join(string text) => text.Replace(Soft, "").Replace("\r", "");

    // The place in the broken text that comes after so many letters of the joined text.
    private static int After(string broken, int letters)
    {
        var at = 0;
        while (at < broken.Length && (letters > 0 || broken[at] == '\r'))
        {
            if (broken[at] == '\r') at += Soft.Length;
            else
            {
                at++;
                letters--;
            }
        }
        return at;
    }
}
