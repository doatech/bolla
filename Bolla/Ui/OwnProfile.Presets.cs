using System;
using System.Linq;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// Whole looks under a name, to put on again: theme, colours and Pop. Like everything here, nothing of it counts before Save.
internal sealed partial class OwnProfile
{
    // A new one can be named at once.
    private bool focusPreset;

    // perRow: how many next to each other. titled: not where the tab already says it. Returns the bottom.
    private float DrawPresets(in Canvas c, float x, float y, float w, float gap, int perRow, bool titled = true)
    {
        const float step = TileHeight + 26f;
        if (titled)
        {
            c.Text(Fonts.Small, x + 1f, y, 18f, c.P.Quiet, "Presets");
            y += 23f;
        }
        var each = (w - (perRow - 1) * gap) / perRow;
        ImGui.PushID("##presets");
        for (var i = 0; i <= presets.Length; i++)
        {
            var (left, top) = (x + i % perRow * (each + gap), y + i / perRow * step);
            ImGui.PushID(i);
            if (i == presets.Length) DrawNewPreset(c, left, top, each);
            else DrawPreset(c, left, top, each, i);
            ImGui.PopID();
        }
        y += (presets.Length + perRow) / perRow * step;
        if (loaded >= 0) y = DrawPresetName(c, x, y + 2f, w);
        ImGui.PopID();
        return y;
    }

    private void DrawPreset(in Canvas c, float x, float y, float w, int index)
    {
        var (name, look) = presets[index];
        var (clicked, lit) = DrawTile(c, x, y, w, TileHeight + 20f, look.Theme, index == loaded);
        // The opened bubble: two of the same theme can have another Pop.
        var worn = Pops.Background(look.Pattern);
        var bubble = worn is null ? look.Bubble ?? BubbleColours.For(null, look.Theme.Color).Fill : worn.IsFlag || !look.PatternInBubbleColour ? worn.Bubble.Fill : look.PatternColour ?? worn.Bubble.Fill;
        c.Rect(x + w - 25f, y + 14f, 17f, 9f, bubble, 4.5f);
        c.Border(x + w - 25f, y + 14f, 17f, 9f, look.Theme.Background ?? Palette.Default.Window, 4.5f);
        var face = Fonts.For(name, Fonts.Small, Fonts.Body);
        var width = c.Width(face, name);
        c.TextFit(face, x + MathF.Max(0f, (w - width) / 2f), y + TileHeight + 3f, 18f, lit ? c.P.Text : c.P.Body, name, w);
        if (width > w && ImGui.IsItemHovered()) c.Tip(name);
        if (!clicked) return;
        // A second click lets go of it: the look stays, and what is changed from then on doesn't go there.
        if (index == loaded) loaded = -1;
        else
        {
            look.ApplyTo(draft);
            loaded = index;
            ShowPopGroup();
        }
        touched = true;
    }

    private void DrawNewPreset(in Canvas c, float x, float y, float w)
    {
        var full = presets.Length >= Preset.Most;
        var clicked = c.Hit("##new", x, y, w, TileHeight + 20f, out var hovered) && !full;
        var start = c.Dl.VtxBuffer.Size;
        if (hovered && !full) c.Rect(x, y, w, TileHeight, c.P.Hover, 9f);
        c.Border(x, y, w, TileHeight, hovered && !full ? c.P.Text : Palette.Mix(c.P.Sidebar, c.P.Text, 0.18), 9f);
        c.Icon(Fonts.Icon19, Icons.Plus, x + (w - 19f) / 2f, y + (TileHeight - 19f) / 2f, c.P.Body);
        const string label = "New";
        c.Text(Fonts.Small, x + (w - c.Width(Fonts.Small, label)) / 2f, y + TileHeight + 3f, 18f, c.P.Body, label);
        if (full) Bubble.Fade(c.Dl, start, 0.4f);
        if (hovered) c.Tip(full ? "You already have 5 presets, which is the limit, so you'll need to delete one before you can save another." : "Save this look as a preset");
        if (!clicked) return;
        presets = [.. presets, new Preset(Preset.FreeName(presets), Look.Of(draft))];
        (loaded, focusPreset, touched) = (presets.Length - 1, true, true);
    }

    // Of the one that is loaded. Returns the bottom.
    private float DrawPresetName(in Canvas c, float x, float y, float w)
    {
        var name = presets[loaded].Name;
        // Each has a field of its own: ImGui doesn't let go of what was written in the last one.
        ImGui.PushID(loaded);
        if (focusPreset) ImGui.SetKeyboardFocusHere();
        focusPreset = false;
        if (c.Input("##name", x, y, w - FieldHeight - 4f, FieldHeight, ref name, "Name", Fonts.Tag))
        {
            presets = [.. presets.Select((preset, i) => i == loaded ? preset with { Name = FriendCircle.Cut(name) } : preset)];
            touched = true;
        }
        var deletes = c.IconButton("##delete", x + w - FieldHeight, y, FieldHeight, Fonts.Icon19, Icons.Trash, c.P.Quiet, "Delete", danger: true);
        ImGui.PopID();
        if (deletes)
        {
            presets = [.. presets.Where((_, i) => i != loaded)];
            (loaded, touched) = (-1, true);
        }
        return y + FieldHeight + 4f;
    }

    // With Save: the one that is loaded gets the look as it is now.
    private void KeepPresets()
    {
        var look = Look.Of(draft.Normalized());
        (config.Me.Presets, config.Me.LoadedPreset) = (Preset.Repaired(presets.Select((preset, i) => i == loaded ? preset with { Look = look } : preset)), loaded);
    }
}
