using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace Bolla.Ui;

// The frame of our windows. Push in PreDraw, Pop in PostDraw.
internal static class WindowTheme
{
    public const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;

    public static void Push(Palette palette)
    {
        var s = ImGuiHelpers.GlobalScale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 14f * s);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Rgb.ToAbgr(palette.Window));
        ImGui.PushStyleColor(ImGuiCol.Border, Rgb.ToAbgr(palette.Border));
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, 0);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Rgb.ToAbgr(palette.Border));
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Rgb.ToAbgr(palette.Border));
    }

    public static void Pop()
    {
        ImGui.PopStyleColor(5);
        ImGui.PopStyleVar(4);
    }
}
