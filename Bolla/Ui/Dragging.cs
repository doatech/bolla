using System;
using System.Collections.Generic;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// Moves the rows of a list that is put in order by dragging, so that they slide out of the way.
internal sealed class Dragging
{
    public const float Grip = 26f;
    // How fast what gives way slides, and how close to the edge the page starts to scroll while something is dragged.
    private const float SlideTime = 0.06f, ScrollEdge = 50f, ScrollSpeed = 500f;

    // Where each thing was in the last frame it was drawn, so that it can slide from there.
    private readonly Dictionary<object, (float Y, int Frame)> places = [];

    public static bool Reduced => Plugin.PluginInterface.UiBuilder.ShouldUseReducedMotion;

    public float this[object key]
    {
        get => places[key].Y;
        set => places[key] = (value, ImGui.GetFrameCount());
    }

    // Not drawn for a while.
    public bool IsGone(object key) => places[key].Frame < ImGui.GetFrameCount() - 1;

    public void Clear() => places.Clear();

    // Something that wasn't there in the last frame is at its place at once.
    public float Slide(object key, float to)
    {
        var frame = ImGui.GetFrameCount();
        var from = places.TryGetValue(key, out var last) && last.Frame >= frame - 1 ? last.Y : to;
        var y = Reduced || MathF.Abs(to - from) < 0.5f ? to
            : from + (to - from) * (1f - MathF.Exp(-ImGui.GetIO().DeltaTime / SlideTime));
        places[key] = (y, frame);
        return y;
    }

    // The dots that something is dragged by. True when the mouse has just taken hold of them.
    public static bool DrawGrip(in Canvas c, float y, float height, bool held)
    {
        c.Hit("##grip", 0f, y, Grip - 2f, height, out var hovered);
        var taken = ImGui.IsItemActivated();
        c.Icon(Fonts.Icon20, Icons.Grip, 3f, y + (height - 20f) / 2f, hovered || held || taken ? c.P.Text : c.P.Quiet);
        return taken;
    }

    // The card under what is dragged.
    public static void Lift(in Canvas c, float y, float height, float w)
    {
        c.Rect(0f, y, w, height, c.P.Card, 9f);
        c.Border(0f, y, w, height, c.P.Border, 9f);
    }

    public static void ScrollAtEdges(in Canvas c)
    {
        var (mouse, top, height) = (ImGui.GetMousePos().Y, ImGui.GetWindowPos().Y, ImGui.GetWindowHeight());
        var edge = ScrollEdge * c.S;
        var by = mouse < top + edge ? mouse - top - edge : mouse > top + height - edge ? mouse - top - height + edge : 0f;
        if (by != 0f) ImGui.SetScrollY(Math.Clamp(ImGui.GetScrollY() + Math.Clamp(by / edge, -1f, 1f) * ScrollSpeed * c.S * ImGui.GetIO().DeltaTime, 0f, ImGui.GetScrollMaxY()));
    }

    // y: where the top of the one at this index is now. Past the middle of its neighbour the two change places: swap gets the index of the first of them.
    public static void Reorder(int at, int count, float y, Func<int, float> heightOf, Action<int> swap)
    {
        var slot = 0f;
        for (var i = 0; i < at; i++) slot += heightOf(i);
        while (at > 0 && y < slot - heightOf(at - 1) / 2f)
        {
            at--;
            slot -= heightOf(at);
            swap(at);
        }
        while (at < count - 1 && y > slot + heightOf(at + 1) / 2f)
        {
            slot += heightOf(at + 1);
            swap(at);
            at++;
        }
    }
}
