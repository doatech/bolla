using System;
using System.Collections.Generic;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The theme: a whole one, or its single colours. Next to the profile, so all of it shows how they look.
internal sealed partial class OwnProfile
{
    private const float TileHeight = 46f, PipetteSize = 28f, HexWidth = 96f, ColourRow = 34f;

    // The text colour follows by itself.
    private static readonly (string Name, Theme Theme)[] Looks =
    [
        ("Bolla", Theme.Default),
        ("Rose", new(0xB8336A, 0xFFF3F6, 0xFFFFFF)),
        ("Peach", new(0xB4501E, 0xFFF1E6, 0xFFFAF5)),
        ("Moss", new(0x2F7D4A, 0xEEF6EC, 0xFAFDF9)),
        ("Sea", new(0x1F6F94, 0xE8F3F8, 0xF8FCFE)),
        ("Night", new(0xB7A4F5, 0x1B1A26, 0x262535)),
        ("Wine", new(0xF08CB0, 0x2A161F, 0x38202B)),
        ("Forest", new(0x7FD1A2, 0x14211C, 0x1E2F28)),
    ];
    // In columns, the quiet ones on the left and the strong ones on the right.
    private static readonly (string Name, Vibe Vibe)[] Vibes =
        [("Pastel", Vibe.Pastel), ("Sunset", Vibe.Sunset), ("Bold", Vibe.Bold), ("Mono", Vibe.Monochrome), ("Earthy", Vibe.Earthy), ("Neon", Vibe.Neon)];

    // In the order they are shown: from the large areas to the details, and each one before those that follow it.
    private enum Swatch { Background, Gradient, Panel, Accent, Text, Name, Bubble, Glow, Pop }

    // The last one is in the Pop tab.
    private static readonly Swatch[] Order = Enum.GetValues<Swatch>()[..^1];

    private readonly Surprise surprise = new(Random.Shared);
    // Whose picker is open.
    private Swatch? picking, clicked;
    private bool justOpened;
    // The name's colour was changed: the page shows it, also when it was scrolled away or the sheet covers it.
    private bool revealName;
    // What the picker shows, and the colour it stands for.
    private (Swatch Which, uint Colour, Hsv Now) picked;
    private string hexText = "";
    private readonly Pipette pipette = new();
    private readonly PictureLooks looks = new();

    // A whole theme. perRow: how many next to each other. Returns the bottom.
    private float DrawThemes(in Canvas c, float x, float y, float w, float gap, int perRow)
    {
        looks.Refresh(draft, pictures);
        // The ring around the chosen one needs the first pixels.
        y = DrawLooks(c, x, y + 2f, (w - (perRow - 1) * gap) / perRow, gap, perRow);
        y = DrawPictureLooks(c, x, y, w, gap, perRow);
        return DrawSurprise(c, x, y + 8f, w, perRow == 4 ? 3 : 6);
    }

    private float DrawColours(in Canvas c, float x, float y, float w)
    {
        foreach (var which in Order) y = Row(c, x, y, w, which);
        TogglePicker();
        return y;
    }

    // Not before all rows are drawn: the one that closes may be above.
    private void TogglePicker()
    {
        if (clicked is { } chosen) (picking, clicked, justOpened) = (picking == chosen ? null : chosen, null, true);
    }

    // Each one a small profile in its own colours.
    private float DrawLooks(in Canvas c, float x, float y, float w, float gap, int perRow)
    {
        const float step = TileHeight + 26f;
        for (var i = 0; i < Looks.Length; i++)
        {
            var (name, look) = Looks[i];
            var (left, top) = (x + i % perRow * (w + gap), y + i / perRow * step);
            ImGui.PushID(i);
            var lit = DrawLook(c, left, top, w, TileHeight + 20f, look);
            ImGui.PopID();
            c.Text(Fonts.Small, left + (w - c.Width(Fonts.Small, name)) / 2f, top + TileHeight + 3f, 18f, lit ? c.P.Text : c.P.Body, name);
        }
        return y + (Looks.Length + perRow - 1) / perRow * step;
    }

    // One row of what the player's own pictures suggest, half of it from each when there are two. Returns the bottom.
    private float DrawPictureLooks(in Canvas c, float x, float y, float width, float gap, int count)
    {
        if (!looks.Any) return y;
        var (avatar, banner) = (looks.Avatar, looks.Banner);
        var both = avatar.Length > 0 && banner.Length > 0;
        y += 3f;
        c.Text(Fonts.Small, x + 1f, y, 18f, c.P.Quiet, both ? "From your pictures" : avatar.Length > 0 ? "From your picture" : "From your banner");
        y += 21f;
        ImGui.PushID("##pictures");
        var w = (width - (count - 1) * gap) / count;
        for (var i = 0; i < count; i++)
        {
            var second = both ? i >= count / 2 : avatar.Length == 0;
            var themes = second ? banner : avatar;
            var at = both ? i % (count / 2) : i;
            if (at >= themes.Length) continue;
            ImGui.PushID(i);
            DrawLook(c, x + i * (w + gap), y, w, TileHeight, themes[at]);
            ImGui.PopID();
        }
        ImGui.PopID();
        return y + TileHeight + 5f;
    }

    // h: what can be clicked. Returns true when it is chosen or the mouse is on it.
    private bool DrawLook(in Canvas c, float x, float y, float w, float h, Theme look)
    {
        var (clicked, lit) = DrawTile(c, x, y, w, h, look, Theme.Of(draft) == look);
        if (clicked) Wear(look);
        return lit;
    }

    private static (bool Clicked, bool Lit) DrawTile(in Canvas c, float x, float y, float w, float h, Theme look, bool chosen)
    {
        var clicked = c.Hit("##look", x, y, w, h, out var hovered);
        var back = look.Background ?? Palette.Default.Window;
        var end = look.BackgroundEnd ?? back;
        var card = look.Panel ?? Palette.Mix(end, look.Color, 0.12);
        c.Fade(x, y, w, TileHeight, back, end, 9f);
        c.Rect(x + 4f, y + 4f, w - 8f, 15f, Palette.Mix(back, look.Color, 0.34), 5f);
        c.Rect(x + 4f, y + TileHeight - 18f, w - 8f, 14f, card, 5f);
        c.Rect(x + 9f, y + TileHeight - 14f, w * 0.52f, 2f, Palette.Mix(card, look.Color, 0.75), 1f);
        c.Rect(x + 9f, y + TileHeight - 10f, w * 0.32f, 2f, Palette.Mix(card, look.Color, 0.4), 1f);
        var portrait = c.At(x + 14f, y + 18f);
        c.Dl.AddCircleFilled(portrait, 8f * c.S, Rgb.ToAbgr(back));
        c.Dl.AddCircleFilled(portrait, 6f * c.S, Rgb.ToAbgr(look.Color));
        c.Border(x, y, w, TileHeight, chosen || hovered ? c.P.Text : Palette.Mix(c.P.Sidebar, c.P.Text, 0.18), 9f, chosen ? 2f : 1f);
        return (clicked, chosen || hovered);
    }

    // Any colours at all, or below that in one of the vibes. Returns the bottom.
    private float DrawSurprise(in Canvas c, float x, float y, float w, int perRow)
    {
        const float gap = 6f, h = 30f;
        if (c.TextButton("##any", x, y, "Surprise me", h: 36f, width: w, icon: Icons.Dice)) Wear(surprise.Next(null));
        y += 36f + gap;

        var border = Palette.Mix(c.P.Sidebar, c.P.Text, 0.18);
        var each = (w - (perRow - 1) * gap) / perRow;
        for (var i = 0; i < Vibes.Length; i++)
        {
            var (at, top) = (x + i % perRow * (each + gap), y + i / perRow * (h + gap));
            var (name, vibe) = Vibes[i];
            if (c.Hit(name, at, top, each, h, out var hovered)) Wear(surprise.Next(vibe));
            if (hovered) c.Rect(at, top, each, h, c.P.Hover, 9f);
            c.Border(at, top, each, h, border, 9f);
            c.Text(Fonts.Tag, at + (each - c.Width(Fonts.Tag, name)) / 2f, top, h, hovered ? c.P.Text : c.P.Body, name);
        }
        return y + (Vibes.Length + perRow - 1) / perRow * (h + gap) - gap;
    }

    // With the top left corner at x and y.
    private void DrawBubble(in Canvas c, float x, float y, float shine)
    {
        var name = view.CoversName ? "" : view.Name;
        var content = Bubble.Content.Text(name, "", Fonts.Tag);
        Bubble.Draw(c.Dl, c.At(x + content.Width / 2f, y + FieldHeight / 2f), content, draft, pictures.Avatar(draft, PictureUse.Bubble),
            BubbleColours.For(draft.Bubble, draft.Color), config.Opacity, BubbleLook.Settled, Fonts.Tag, shine);
    }

    // What it is, and the colour. A click opens the picker below it, or closes it. Returns the bottom.
    private float Row(in Canvas c, float x, float y, float w, Swatch which)
    {
        const float height = 104f, h = ColourRow;
        var card = height + PipetteSize + 13f + (which is Swatch.Bubble or Swatch.Glow ? 40f : 0f);
        var colour = Shown(which);
        // Only a background has a colour, and a flag keeps its own.
        var off = which == Swatch.Pop && Pops.Background(draft.Pattern) is null or { IsFlag: true };
        var open = picking == which && !off;
        ImGui.PushID((int)which);
        var start = c.BeginInactive(off);
        // Around the line and what belongs to it.
        if (open) c.Rect(x - 6f, y, w + 12f, h + card, c.P.Hover, 11f);
        // Before the line itself: what comes first gets the click.
        if (open)
        {
            var left = x + w - 32f - HexWidth;
            DrawHex(c, left, y + 4f, h - 8f, which, colour);
            if (CanReset(which) && c.IconButton("##reset", left - 30f, y + 4f, 26f, Fonts.Icon17, Icons.Reset, c.P.Quiet, "Reset", hoverFill: c.P.Selected, round: 7f)) Pick(which, null);
        }
        if (c.Hit("##colour", x - 6f, y, w + 12f, h, out var hovered)) clicked = which;
        if (hovered && !open) c.Rect(x - 6f, y, w + 12f, h, c.P.Hover, 9f);
        c.Text(Fonts.Body, x + 1f, y, h, c.P.Text, Label(which));
        DrawSwatch(c, x + w - 24f, y + (h - 24f) / 2f, 24f, which, colour);
        c.EndInactive(off, start);
        y += h;
        if (open)
        {
            DrawPicker(c, x, y + 5f, w, height, which, colour);
            if (which is Swatch.Bubble or Swatch.Glow) DrawBubble(c, x, y + height + PipetteSize + 12f, which == Swatch.Glow ? 1f : 0f);
            y += card + 4f;
            if (justOpened) ImGui.SetScrollY(MathF.Max(ImGui.GetScrollY(), y * c.S - ImGui.GetWindowHeight()));
            justOpened = false;
        }
        ImGui.PopID();
        return y;
    }

    // Takes a colour away that the profile can do without.
    private bool CanReset(Swatch which) => IsSet(which) && which is not (Swatch.Accent or Swatch.Background or Swatch.Pop);

    private static string Label(Swatch which) => which switch { Swatch.Name => "Name", Swatch.Text => "Text", Swatch.Accent => "Buttons", Swatch.Panel => "Panels", Swatch.Gradient => "Fade", Swatch.Bubble => "Bubble", Swatch.Glow => "Glow", Swatch.Pop => "Colour", _ => "Background" };

    // Struck through when there is none. The other colours always are one, their own or the one they follow.
    private void DrawSwatch(in Canvas c, float x, float y, float size, Swatch which, uint colour)
    {
        c.Rect(x, y, size, size, colour, 7f);
        c.Border(x, y, size, size, c.P.Border, 7f);
        if (which is Swatch.Gradient or Swatch.Panel && !IsSet(which))
            c.Dl.AddLine(c.At(x + 5f, y + size - 5f), c.At(x + size - 5f, y + 5f), Rgb.ToAbgr(Palette.Readable(c.P.Quiet, colour)), 1.5f * c.S);
    }

    // To pick a colour with the mouse, here or anywhere on the screen. Whatever is changed shows at once.
    private void DrawPicker(in Canvas c, float x, float y, float w, float h, Swatch which, uint colour)
    {
        if (picked.Which != which || picked.Colour != colour) picked = (which, colour, Hsv.Of(colour));
        var tone = picked.Now;
        if (c.ColourPicker(x, y, w, h, ref tone, beside: PipetteSize + 6f))
        {
            picked = (which, tone.ToRgb(), tone);
            if (picked.Colour != colour) Pick(which, picked.Colour);
        }
        if (pipette.Draw(c, x + w - PipetteSize, y + h + 3f, PipetteSize) is { } found && found != colour) Pick(which, found);
    }

    // Also of a colour that follows another one.
    private void DrawHex(in Canvas c, float x, float y, float h, Swatch which, uint colour)
    {
        if (c.Input("##hex", x, y, HexWidth, h, ref hexText, face: Fonts.Small) && Rgb.Parse(hexText) is { } typed && typed != colour) Pick(which, typed);
        // While someone types in it, it is theirs.
        else if (!ImGui.IsItemActive() && Shown(which) is var now && (hexText.Length != 7 || Rgb.Parse(hexText) != now)) hexText = $"#{now:X6}";
    }

    private void Pick(Swatch which, uint? colour)
    {
        switch (which)
        {
            case Swatch.Accent: draft.Color = colour ?? Profile.DefaultColor; break;
            case Swatch.Background: draft.Background = colour; break;
            case Swatch.Gradient: draft.BackgroundEnd = colour; break;
            case Swatch.Panel: draft.Panel = colour; break;
            case Swatch.Text: draft.Text = colour; break;
            case Swatch.Name: draft.NameColor = colour; break;
            case Swatch.Bubble: draft.Bubble = colour; break;
            case Swatch.Glow: draft.Glow = colour; break;
            // Otherwise its own colours would hide what was just picked.
            case Swatch.Pop: (draft.PatternColour, draft.PatternInBubbleColour) = (colour, true); break;
        }
        revealName = which == Swatch.Name;
        touched = true;
    }

    private uint Shown(Swatch which) => which switch
    {
        Swatch.Accent => draft.Color,
        Swatch.Background => draft.Background ?? Palette.Default.Window,
        Swatch.Gradient => draft.BackgroundEnd ?? draft.Background ?? Palette.Default.Window,
        Swatch.Panel => draft.Panel ?? view.Palette.Card,
        Swatch.Text => draft.Text ?? view.Palette.Text,
        Swatch.Name => draft.NameColor ?? draft.Text ?? view.NameInk,
        Swatch.Glow => BubbleColours.GlowOf(draft.Glow, BubbleColours.For(draft.Bubble, draft.Color).Fill),
        Swatch.Pop => Pops.ColoursOf(draft)?.Fill ?? draft.PatternColour ?? Shown(Swatch.Bubble),
        _ => draft.Bubble ?? BubbleColours.For(null, draft.Color).Fill,
    };

    private bool IsSet(Swatch which) => which switch
    {
        Swatch.Gradient => draft.BackgroundEnd is not null,
        Swatch.Panel => draft.Panel is not null,
        Swatch.Text => draft.Text is not null,
        Swatch.Name => draft.NameColor is not null,
        Swatch.Bubble => draft.Bubble is not null,
        Swatch.Glow => draft.Glow is not null,
        _ => true,
    };

    private void Wear(Theme theme)
    {
        if (theme == Theme.Of(draft)) return;
        theme.ApplyTo(draft);
        touched = true;
    }
}
