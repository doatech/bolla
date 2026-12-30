using System;
using System.Text;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// What every text field needs because of WideText, and where the cursor was, for what gets put in from outside, such as an emoji.
internal static class WideField
{
    // The field that was written in last. Its cursor counts the characters WideText has in fields, without the breaks of WrapInput.
    public static (uint Field, int Cursor) Last;
    // ImGui can't undo past a text that was changed from outside: in 1.88 it would put things back in the wrong place.
    private static uint withoutUndo;

    private static readonly ImGui.ImGuiInputTextCallbackDelegate Always = OnAlways;
    // The field being drawn.
    private static uint current;

    public static bool Input(string id, string hint, ref string text, int length, ImGuiInputTextFlags flags)
    {
        var (field, me) = (WideText.ToField(text), ImGui.GetID(id));
        if (withoutUndo == me) flags |= ImGuiInputTextFlags.NoUndoRedo;
        current = me;
        var changed = ImGui.InputTextWithHint(id, hint, ref field, length, flags | ImGuiInputTextFlags.CallbackAlways, Always);
        AfterCopy();
        if (changed) text = WideText.FromField(field);
        return changed;
    }

    private static unsafe int OnAlways(scoped ref ImGuiInputTextCallbackData data)
    {
        if (Paste(ref data, multiline: false)) withoutUndo = current;
        Remember(current, new ReadOnlySpan<byte>(data.Buf, data.CursorPos));
        return 0;
    }

    public static void Remember(uint field, ReadOnlySpan<byte> before)
    {
        var cursor = 0;
        for (var i = 0; i < before.Length; i++)
        {
            if (before[i] == '\r') i++;
            else if ((before[i] & 0xC0) != 0x80) cursor++;
        }
        if (before.IndexOf("\uFE0F"u8) >= 0) cursor -= WideText.Pairs(Encoding.UTF8.GetString(before));
        Last = (field, cursor);
    }

    // Where the cursor was, or at the end of a field that wasn't written in.
    public static string Insert(uint field, string text, string more)
    {
        var (now, put) = (WideText.ToField(text), WideText.ToField(more));
        var at = Last.Field == field ? Math.Min(Last.Cursor, now.Length) : now.Length;
        (Last, withoutUndo) = ((field, at + put.Length), field);
        return WideText.FromField(now.Insert(at, put));
    }

    // For whatever is too wide for it, ImGui pastes a sign that stands for an unknown character. In the callback of a field: puts the real text in instead.
    public static unsafe bool Paste(ref ImGuiInputTextCallbackData data, bool multiline)
    {
        var io = ImGui.GetIO();
        if (!(io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.V)) && !(io.KeyShift && ImGui.IsKeyPressed(ImGuiKey.Insert))) return false;
        if (ImGui.GetClipboardText() is not { } clipboard || !WideText.Needs(clipboard)) return false;
        var (all, seen) = (new StringBuilder(), new StringBuilder());
        foreach (var c in clipboard)
        {
            if (c < ' ' && !(multiline && c == '\n')) continue;
            all.Append(c);
            if (!char.IsLowSurrogate(c)) seen.Append(char.IsHighSurrogate(c) ? '\uFFFD' : c);
        }
        var (whole, pasted) = (WideText.ToField(all.ToString()), Encoding.UTF8.GetBytes(seen.ToString()));
        var (start, length) = (data.CursorPos - pasted.Length, pasted.Length);
        // Not what was expected, for example because there was no room.
        if (start < 0 || !new ReadOnlySpan<byte>(data.Buf + start, length).SequenceEqual(pasted)) return false;
        var bytes = Encoding.UTF8.GetByteCount(whole);
        if (data.BufTextLen - length + bytes >= data.BufSize) return false;
        fixed (ImGuiInputTextCallbackData* raw = &data)
        {
            var edit = new ImGuiInputTextCallbackDataPtr(raw);
            edit.DeleteChars(start, length);
            edit.InsertChars(start, whole);
        }
        data.CursorPos = data.SelectionStart = data.SelectionEnd = start + bytes;
        return true;
    }

    // After a field was drawn: what it copied are the characters only Bolla knows.
    public static void AfterCopy()
    {
        if (!ImGui.IsItemActive()) return;
        var io = ImGui.GetIO();
        var copied = io.KeyCtrl && (ImGui.IsKeyPressed(ImGuiKey.C) || ImGui.IsKeyPressed(ImGuiKey.X) || ImGui.IsKeyPressed(ImGuiKey.Insert))
            || io.KeyShift && ImGui.IsKeyPressed(ImGuiKey.Delete);
        if (!copied || ImGui.GetClipboardText() is not { } clipboard) return;
        var real = WideText.FromField(clipboard);
        if (!ReferenceEquals(real, clipboard)) ImGui.SetClipboardText(real);
    }
}
