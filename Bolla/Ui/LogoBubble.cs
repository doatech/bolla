using System;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The small bubble behind the last "a" of the lettering: whether there are bubbles near the player, on every page. Otherwise someone alone can't tell whether Bolla works.
internal static class LogoBubble
{
    private const uint Green = 0x35A65C, Grey = 0x857F94;
    // Its middle, for the lettering where the main window has it.
    private const float X = 111f, Y = 26f, Radius = 4.2f;
    // How far up and down it floats, how far to the sides, and how many seconds up and down take. Less than this and nobody sees it move.
    private const float Float = 2.5f, Sway = 0.8f, Period = 3.2f;

    // Before the lettering, so that the glow lies behind it.
    public static void Draw(in Canvas c, BubblesNear near)
    {
        if (near == BubblesNear.Unknown) return;
        var some = near == BubblesNear.Some;
        var (x, y) = (X, Y);
        if (some && !Plugin.PluginInterface.UiBuilder.ShouldUseReducedMotion)
        {
            // To the sides at half the speed, so that it drifts instead of going up and down a line.
            var turn = ImGui.GetTime() / Period * Math.Tau;
            (x, y) = (X + Sway * (float)Math.Sin(turn / 2.0), Y + Float * (float)Math.Sin(turn));
        }
        var (at, r, ink) = (c.At(x, y), Radius * c.S, Palette.Readable(some ? Green : Grey, c.P.Sidebar));
        if (some)
        {
            for (var i = 5; i > 0; i--) c.Dl.AddCircleFilled(at, r + 1.2f * i * c.S, Rgb.ToAbgr(Green, 0.07f));
        }
        c.Dl.AddCircleFilled(at, r, Rgb.ToAbgr(some ? Green : ink, some ? 0.85f : 0.15f));
        c.Dl.AddCircle(at, r, Rgb.ToAbgr(ink, some ? 1f : 0.8f), 0, 1.1f * c.S);
        if (some)
        {
            c.Dl.AddCircleFilled(at - new Vector2(0.32f, 0.36f) * r, 0.27f * r, Rgb.ToAbgr(0xFFFFFF, 0.9f));
            return;
        }
        // Nothing to click, so the window can still be dragged there.
        ImGui.SetCursorScreenPos(c.At(X - 8f, Y - 8f));
        ImGui.Dummy(new Vector2(16f, 16f) * c.S);
        if (ImGui.IsItemHovered()) c.Tip("No bubbles near you");
    }
}
