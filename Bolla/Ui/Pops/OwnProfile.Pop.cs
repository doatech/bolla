using System;
using System.Collections.Generic;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The pattern or the background for the opened bubble. The preview above the player's head shows it moving.
internal sealed partial class OwnProfile
{
    private const float SceneHeight = 50f;

    // What the tiles show: 0 is the patterns, then the groups of backgrounds.
    private int popGroup;
    private readonly Dictionary<PopBackground, PopScene> scenes = [];
    // What the backgrounds are drawn in, and since when. While someone drags a colour, all of them would be painted anew in every frame.
    private (BubbleColours Colours, long Since) sceneColours;

    // The one with what is worn.
    private void ShowPopGroup() => popGroup = 1 + Array.FindIndex(PopBackground.Groups, group => Array.Exists(group.Backgrounds, background => background.Id == draft.Pattern));

    private static string GroupName(int group) => group == 0 ? "Patterns" : PopBackground.Groups[group - 1].Name;

    // firstWidth: of the first line, which the sheet of a small window shares with its close button. perRow: how many tiles next to each other. Returns the bottom.
    private float DrawPops(in Canvas c, float x, float y, float w, float firstWidth, int perRow)
    {
        // Only a background has colours of its own, and a flag never has others.
        var worn = Pops.Background(draft.Pattern);
        var (off, own) = (worn is null or { IsFlag: true }, worn is not null && Pops.InItsOwn(worn, draft));
        var start = c.BeginInactive(off);
        if ((c.Segments("##popcolours", x, y, firstWidth, own ? 0 : 1, "Unique", "Custom colour") == 0) != own)
        {
            // Until they pick one, it is the bubble's.
            if (own) draft.PatternColour ??= Shown(Swatch.Bubble);
            (draft.PatternInBubbleColour, touched) = (own, true);
        }
        c.EndInactive(off, start);
        y = Row(c, x, y + 42f, w, Swatch.Pop);
        TogglePicker();
        var height = !draft.ShortBubble ? 0 : draft.CropBottom ? 2 : 1;
        start = c.BeginInactive(worn is null);
        var chosen = c.Segments("##height", x, y + 8f, w, height, "Full height", "Crop top", "Crop bottom");
        if (chosen != height) (draft.ShortBubble, draft.CropBottom, touched) = (chosen > 0, chosen == 2, true);
        c.EndInactive(worn is null, start);
        SideLine(c, x, y + 54f, w);
        y += 66f;

        DrawGroupChoice(c, x, y, w);
        return DrawPopTiles(c, x, y + FieldHeight + 12f, w, perRow);
    }

    private void DrawGroupChoice(in Canvas c, float x, float y, float w)
    {
        const float row = 30f, edge = 6f;
        if (c.Hit("##group", x, y, w, FieldHeight, out var hovered)) ImGui.OpenPopup("##groups");
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        c.Rect(x, y, w, FieldHeight, c.P.Field, 9f);
        c.Border(x, y, w, FieldHeight, c.P.FieldBorder, 9f);
        c.Text(Fonts.Tag, x + 11f, y, FieldHeight, c.P.FieldText, GroupName(popGroup));
        c.Icon(Fonts.Icon17, Icons.CaretDown, x + w - 27f, y + (FieldHeight - 17f) / 2f, hovered ? c.P.FieldText : Palette.Mix(c.P.FieldText, c.P.Field, 0.4));

        var count = PopBackground.Groups.Length + 1;
        if (!Popup.Begin("##groups", c.P, w, 2f * edge + count * row, min, max, out var box)) return;
        for (var i = 0; i < count; i++)
        {
            var (name, top) = (GroupName(i), edge + i * row);
            if (box.Hit(name, edge, top, w - 2f * edge, row, out var pointed))
            {
                popGroup = i;
                ImGui.CloseCurrentPopup();
            }
            if (pointed) box.Rect(edge, top, w - 2f * edge, row, box.P.Hover, 9f);
            box.Text(Fonts.Body, 16f, top, row, box.P.Text, name);
            if (i == popGroup) box.Icon(Fonts.Icon17, Icons.Check, w - 33f, top + 6.5f, box.P.TagText);
        }
        Popup.End();
    }

    // The first one is none, in every group. Returns the bottom.
    private float DrawPopTiles(in Canvas c, float x, float y, float w, int perRow)
    {
        const float gap = 7f, step = SceneHeight + 28f;
        var each = (w - (perRow - 1) * gap) / perRow;
        var now = Environment.TickCount64;
        var colours = BubbleColours.For(draft.Bubble, draft.Color);
        var picked = draft.PatternInBubbleColour ? BubbleColours.For(draft.PatternColour, draft.Color) : colours;
        if (picked != sceneColours.Colours && now - sceneColours.Since >= 1000 / Pops.StepsPerSecond) sceneColours = (picked, now);
        var backgrounds = popGroup == 0 ? [] : PopBackground.Groups[popGroup - 1].Backgrounds;
        var count = 1 + (popGroup == 0 ? PopPattern.All.Length : backgrounds.Length);
        for (var i = 0; i < count; i++)
        {
            var (left, top) = (x + i % perRow * (each + gap), y + i / perRow * step);
            var pattern = i > 0 && popGroup == 0 ? PopPattern.All[i - 1] : null;
            var background = i > 0 && popGroup > 0 ? backgrounds[i - 1] : null;
            var id = pattern?.Id ?? background?.Id ?? "";
            var lit = PopTile(c, left, top, each, SceneHeight, id, pattern?.Name ?? background?.Name ?? "None");
            if (background is not null) DrawScene(c, left, top, each, background);
            else if (pattern is not null)
            {
                c.Rect(left, top, each, SceneHeight, colours.Fill, 9f);
                PopArt.DrawPattern(c.Dl, c.At(left, top), c.At(left + each, top + SceneHeight), 9f * c.S, ImDrawFlags.RoundCornersAll, pattern, 0, colours.Ink, 1f, each / PopArt.Pixel);
            }
            else c.Dl.AddLine(c.At(left + each / 2f - 8f, top + SceneHeight / 2f + 8f), c.At(left + each / 2f + 8f, top + SceneHeight / 2f - 8f), Rgb.ToAbgr(c.P.Quiet), 1.5f * c.S);
            PopEdge(c, left, top, each, SceneHeight, id, lit);
        }
        return y + (count + perRow - 1) / perRow * step;
    }

    // What can be clicked, and the name below. True when it is worn or the mouse is on it.
    private bool PopTile(in Canvas c, float x, float y, float w, float h, string id, string name)
    {
        var chosen = draft.Pattern == id;
        if (c.Hit(name, x, y, w, h + 20f, out var hovered) && !chosen) (draft.Pattern, touched) = (id, true);
        c.Text(Fonts.Small, x + (w - c.Width(Fonts.Small, name)) / 2f, y + h + 3f, 18f, chosen || hovered ? c.P.Text : c.P.Body, name);
        return chosen || hovered;
    }

    // Over the picture.
    private void PopEdge(in Canvas c, float x, float y, float w, float h, string id, bool lit) =>
        c.Border(x, y, w, h, lit ? c.P.Text : Palette.Mix(c.P.Sidebar, c.P.Text, 0.18), 9f, draft.Pattern == id ? 2f : 1f);

    // Half as large as in the bubble, and still.
    private void DrawScene(in Canvas c, float x, float y, float w, PopBackground background)
    {
        var own = Pops.InItsOwn(background, draft);
        var colours = own ? background.Bubble : sceneColours.Colours;
        c.Rect(x, y, w, SceneHeight, colours.Fill, 9f);
        if (!scenes.TryGetValue(background, out var scene)) scenes[background] = scene = new PopScene();
        var columns = (int)MathF.Ceiling(w);
        scene.Draw(c.Dl, c.Snapped(x, y), c.Snapped(x + w, y + SceneHeight), new(background, PopArt.TonesOf(background, colours, own), columns, (int)SceneHeight, PopArt.Enlarged(c.S), Pops.StillStep, default, default, default),
            Vector2.Zero, new Vector2(w, SceneHeight), 9f * c.S, 1f);
    }
}
