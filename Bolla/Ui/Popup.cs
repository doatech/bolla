using System;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// Small boxes above a window, in the window's own colours.
internal static class Popup
{
    // Next to the last item: below it, or above when there is no room. When it returns true, End must follow.
    public static bool Begin(string id, Palette palette, float width, float height, Vector2 anchorMin, Vector2 anchorMax, out Canvas canvas)
    {
        var s = Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
        var size = new Vector2(width, height) * s;
        var screen = ImGui.GetWindowViewport();
        var x = MathF.Min(anchorMax.X, screen.Pos.X + screen.Size.X) - size.X;
        var y = anchorMax.Y + 6f * s;
        if (y + size.Y > screen.Pos.Y + screen.Size.Y) y = anchorMin.Y - 6f * s - size.Y;
        ImGui.SetNextWindowPos(Vector2.Max(new Vector2(x, y), screen.Pos));
        ImGui.SetNextWindowSize(size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 11f * s);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 1f);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Rgb.ToAbgr(palette.Card));
        ImGui.PushStyleColor(ImGuiCol.Border, Rgb.ToAbgr(palette.Border));
        var open = ImGui.BeginPopup(id, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoMove);
        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(3);
        canvas = open ? Canvas.ForWindow(palette) : default;
        return open;
    }

    // A question with "Cancel" and the button that does it, which take 60 at the bottom. True once that one is clicked. Either closes the box.
    public static bool Ask(in Canvas c, WrappedText question, float width, float height, string yes)
    {
        question.Draw(c, Fonts.Body, 16f, 14f, width - 32f, 21f, c.P.Text);
        var no = c.TextButton("##no", 12f, height - 44f, "Cancel");
        var clicked = c.TextButton("##yes", width - 12f - c.TextButtonWidth(yes), height - 44f, yes, danger: true);
        if (no || clicked) ImGui.CloseCurrentPopup();
        return clicked;
    }

    public static void End() => ImGui.EndPopup();
}
