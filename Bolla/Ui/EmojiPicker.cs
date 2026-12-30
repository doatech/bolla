using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The button next to a text field that puts an emoji into it, where the cursor was. The same for every field.
internal static class EmojiPicker
{
    public const float ButtonSize = 34f;
    private const float Width = 332f, Height = 336f, Pad = 12f, Cell = 38f, Top = 98f;
    private const int PerRow = 8;

    // Read off the game thread.
    private static readonly Task<IReadOnlyList<EmojiGroup>> groups = Task.Run(Load);
    private static int group;
    private static string search = "", searched = "";
    private static IReadOnlyList<Emoji> found = [];

    // In a field, at its right. field: the id of the field, drawn in the same window. most: how long its text may be. Returns true when an emoji was put in.
    public static bool Button(in Canvas c, string field, float x, float y, ref string text, int most)
    {
        var target = ImGui.GetID(field);
        ImGui.PushID(field);
        if (c.IconButton("##emoji", x, y, ButtonSize, Fonts.Icon20, Icons.Smiley, Palette.Readable(c.P.Quiet, c.P.Field), "Emoji"))
        {
            (search, searched, found) = ("", "", []);
            ImGui.OpenPopup("##emojis");
        }
        var picked = DrawPopup(c, most - text.Length, forCircle: false, null);
        ImGui.PopID();
        if (picked is null) return false;
        text = WideField.Insert(target, text, picked.Text);
        return true;
    }

    // The symbol of a Circle, in a box of 34: any emoji, a sign that is pasted into the search, or the crest of the player's own Free Company, if there is one.
    public static bool Symbol(in Canvas c, float x, float y, ref string icon, string? crest)
    {
        if (c.Hit("##symbol", x, y, ButtonSize, ButtonSize, out var hovered))
        {
            (search, searched, found) = ("", "", []);
            ImGui.OpenPopup("##emojis");
        }
        c.Rect(x, y, ButtonSize, ButtonSize, hovered ? c.P.ButtonHover : c.P.Button, 9f);
        Widgets.CircleIcon(c, x + 3f, y + 3f, icon, crest);
        if (hovered) c.Tip("Symbol");
        if (DrawPopup(c, int.MaxValue, forCircle: true, crest) is not { } picked) return false;
        icon = picked.Text;
        return true;
    }

    private static Emoji? DrawPopup(in Canvas c, int room, bool forCircle, string? crest)
    {
        if (!Popup.Begin("##emojis", c.P, Width, Height, ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), out var box)) return null;
        Emoji? picked = null;
        if (groups.IsCompletedSuccessfully && groups.Result.Count > 0) picked = Draw(box, groups.Result, room, forCircle, crest);
        if (forCircle && picked is not null) ImGui.CloseCurrentPopup();
        Popup.End();
        return picked;
    }

    private static readonly Emoji FreeCompany = new(FriendCircle.Crest, "free company crest, fc");

    private static Emoji? Draw(in Canvas c, IReadOnlyList<EmojiGroup> all, int room, bool forCircle, string? crest)
    {
        // The search is not where the emoji goes.
        var target = WideField.Last;
        c.Input("##find", Pad, Pad, Width - 2f * Pad, 32f, ref search, forCircle ? "Search or paste" : "Search");
        WideField.Last = target;
        if (search != searched)
        {
            (searched, found) = (search, EmojiList.Find(all, search));
            var sign = search.Trim();
            // Nobody searches for one of these by typing it.
            if (forCircle && sign.Length > 0 && !char.IsAsciiLetterOrDigit(sign[0])) found = [new Emoji(WideText.Initial(sign).ToString(), "Use this symbol")];
            else if (crest is not null && search.Length > 0 && FreeCompany.Fits(search)) found = [FreeCompany, .. found];
        }

        const float tab = (Width - 2f * Pad) / 8f;
        for (var i = 0; i < all.Count; i++)
        {
            ImGui.PushID(i);
            if (c.Hit("##group", Pad + i * tab, 50f, tab, 34f, out var hovered)) (group, search, searched) = (i, "", "");
            ImGui.PopID();
            if (i == group && search.Length == 0) c.Rect(Pad + i * tab, 50f, tab, 34f, c.P.Selected, 9f);
            else if (hovered) c.Rect(Pad + i * tab, 50f, tab, 34f, c.P.Hover, 9f);
            Fonts.Body.DrawCentred(c.Dl, c.At(Pad + (i + 0.5f) * tab, 67f), Fonts.Body.Size * 1.1f, Rgb.ToAbgr(i == group ? c.P.Text : c.P.Quiet), all[i].Icon);
            if (hovered) c.Tip(all[i].Name);
        }
        c.Line(Pad, 90f, Width - 2f * Pad);

        var shown = search.Length > 0 ? found : all[Math.Min(group, all.Count - 1)].All;
        if (shown.Count == 0)
        {
            c.Text(Fonts.Body, Pad, Top + 6f, 24f, c.P.Quiet, "Nothing found.");
            return null;
        }
        // An id of its own for each group, so each keeps its place.
        ImGui.PushID(search.Length > 0 ? -1 : group);
        if (crest is not null && search.Length == 0)
        {
            // In front of every group, so it is always there to see.
            if (withCrest?[1] != shown[0]) withCrest = [FreeCompany, .. shown];
            shown = withCrest!;
        }
        var picked = DrawGrid(c.BeginScroll("##grid", Pad, Top, Width - 2f * Pad + 6f, Height - Top - 8f), shown, room, crest);
        ImGui.PopID();
        return picked;
    }

    private static List<Emoji>? withCrest;

    private static Emoji? DrawGrid(in Canvas c, IReadOnlyList<Emoji> shown, int room, string? crest)
    {
        Emoji? picked = null;
        // Only the rows that can be seen.
        var first = Math.Max(0, (int)(ImGui.GetScrollY() / (Cell * c.S)));
        var last = first + (int)((Height - Top) / Cell) + 1;
        for (var i = first * PerRow; i < Math.Min(shown.Count, (last + 1) * PerRow); i++)
        {
            var (x, y) = (i % PerRow * Cell, i / PerRow * Cell);
            ImGui.PushID(i);
            // One that would be cut off again when saving is no use.
            var fits = shown[i].Text.Length <= room;
            if (c.Hit("##pick", x, y, Cell, Cell, out var hovered) && fits) picked = shown[i];
            ImGui.PopID();
            if (hovered) c.Rect(x, y, Cell, Cell, c.P.Hover, 9f);
            if (shown[i] == FreeCompany) Widgets.CircleIcon(c, x + 5f, y + 5f, FriendCircle.Crest, crest);
            else Fonts.Name.DrawCentred(c.Dl, c.At(x + Cell / 2f, y + Cell / 2f), Fonts.Name.Size, Rgb.ToAbgr(c.P.Text, fits ? 1f : 0.4f), shown[i].Text);
            if (hovered) c.Tip(fits ? shown[i].Name : "No room");
        }
        Canvas.EndScroll(c, (shown.Count + PerRow - 1) / PerRow * Cell);
        return picked;
    }

    private static IReadOnlyList<EmojiGroup> Load()
    {
        try
        {
            using var reader = new StreamReader(typeof(EmojiPicker).Assembly.GetManifestResourceStream("Fonts.Emoji.txt")!);
            return EmojiList.Read(reader);
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "Could not load the emoji");
            return [];
        }
    }
}
