using System;
using System.Numerics;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;

namespace Bolla.Ui;

// Picks a colour from the screen. For the game it takes one picture when it starts, and shows that in the game's place until a colour is picked:
// nothing moves away under the mouse, and there is nothing to read from the graphics card in every frame. With the button held down the mouse
// can leave the game's window, or go to a program in front of it after Alt+Tab.
internal sealed class Pipette
{
    // The magnifier: an odd number of pixels, so that one is in the middle.
    private const int Cells = 11, Middle = Cells * Cells / 2;
    private const float CellSize = 10f, LabelWidth = 148f, LabelHeight = 48f;
    private const string Id = "##screen";
    private const int Bgra = 87; // DXGI_FORMAT_B8G8R8A8_UNORM

    private sealed record Shot(IDalamudTextureWrap Picture, ScreenPicture Pixels);

    // Counts from 1 while a colour is being picked.
    private int frame;
    private Task<Shot>? taking;
    private int drawn;
    // Since the press that started it.
    private bool held;
    // Where it was then let go, in the game.
    private Vector2? dropped;
    private (Vector2 Min, Vector2 Max) button;
    // Outside the game's window.
    private Task<uint[]?>? reading;
    private bool letGo;
    private readonly uint[] cells = new uint[Cells * Cells];

    // The button, and while it is in use everything else. Returns a colour once one is picked.
    public uint? Draw(in Canvas c, float x, float y, float size)
    {
        var picking = frame > 0;
        var tip = picking ? "" : Desktop.Readable ? "Hold the mouse button and drag if you want to pick a colour from outside the game window too." : "Pick a colour from the screen";
        c.IconButton("##pipette", x, y, size, Fonts.Icon19, Icons.Pipette, c.P.Quiet, tip, picking ? c.P.Selected : null);
        if (!picking)
        {
            if (!ImGui.IsItemActivated()) return null;
            (frame, held, button) = (1, ImGui.IsMouseDown(ImGuiMouseButton.Left), (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
            ImGui.OpenPopup(Id);
        }

        drawn = ImGui.GetFrameCount();
        // A popup of its own, so that a click in it doesn't close the one the pipette may be in.
        var screen = ImGuiHelpers.MainViewport;
        ImGui.SetNextWindowViewport(screen.ID);
        ImGui.SetNextWindowPos(screen.Pos);
        ImGui.SetNextWindowSize(screen.Size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        var open = ImGui.BeginPopup(Id, ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoNav);
        ImGui.PopStyleVar(2);
        if (!open)
        {
            Stop();
            return null;
        }
        var colour = Choose(new Canvas(ImGui.GetWindowDrawList(), screen.Pos, Palette.Default), screen.Pos, screen.Size);
        if (frame == 0) ImGui.CloseCurrentPopup();
        ImGui.EndPopup();
        return colour;
    }

    // Null as long as nothing is picked. Calls Stop when it is over, with a colour or without.
    private uint? Choose(in Canvas c, Vector2 from, Vector2 size)
    {
        // Not in the frame of the click: the picture would have the pipette's own tooltip in it.
        if (frame++ == 2) taking = Take(ImGuiHelpers.MainViewport.ID);
        var escape = Plugin.Keys[VirtualKey.ESCAPE];
        // Otherwise it would also close the window.
        if (escape) Plugin.Keys[VirtualKey.ESCAPE] = false;
        if (escape || ImGui.IsMouseClicked(ImGuiMouseButton.Right))
        {
            Stop();
            return null;
        }
        if (letGo)
        {
            if (reading is { IsCompleted: false }) return null;
            var last = reading is { IsCompletedSuccessfully: true } ? reading.Result : null;
            Stop();
            return last?[Middle];
        }
        var mouse = ImGui.GetMousePos();
        // Let go on the pipette itself, it was a click, and the next one picks.
        var up = held && !(ImGui.IsMouseDown(ImGuiMouseButton.Left) && Desktop.ButtonDown);
        var released = up && !Within(mouse, button.Min, button.Max);
        if (up) held = false;
        // Another window can be in front of the game, or Bolla's own reach out of it.
        var inside = Within(mouse, from, from + size) && ImGui.GetIO().MouseHoveredViewport == ImGuiHelpers.MainViewport.ID;
        if (released)
        {
            if (inside)
            {
                dropped = mouse;
            }
            else if (!Desktop.Readable)
            {
                Stop();
                return null;
            }
            else
            {
                // Once more where it was let go: the last one may be from a little before.
                (letGo, reading) = (true, Task.Run(() => Desktop.Around(Cells)));
                return null;
            }
        }
        if (taking is not { IsCompleted: true }) return null;
        if (!taking.IsCompletedSuccessfully)
        {
            Plugin.Log.Warning(taking.Exception, "Could not take a picture of the screen");
            PlayerActions.Notify("Bolla can't read your screen right now.", NotificationType.Warning);
            Stop();
            return null;
        }
        var (picture, pixels) = taking.Result;
        c.Dl.AddImage(picture.Handle, from, from + size);

        // The picture may have come only after that.
        if (dropped is { } place) (mouse, inside) = (place, true);
        if (inside)
        {
            var at = (mouse - from) / size * new Vector2(pixels.Width, pixels.Height);
            pixels.Around((int)at.X, (int)at.Y, Cells, cells);
        }
        else
        {
            // Without the button held down a click out there goes to another program.
            if (!held || !Desktop.Readable) return null;
            if (reading is { IsCompletedSuccessfully: true, Result: { } around }) around.CopyTo(cells, 0);
            if (reading is not { IsCompleted: false }) reading = Task.Run(() => Desktop.Around(Cells));
        }
        Magnify(c, from, size, mouse, inside);
        if (!inside || (dropped is null && (held || !ImGui.IsMouseClicked(ImGuiMouseButton.Left)))) return null;
        Stop();
        return cells[Middle];
    }

    private static bool Within(Vector2 at, Vector2 min, Vector2 max) => at.X >= min.X && at.Y >= min.Y && at.X < max.X && at.Y < max.Y;

    // Around the mouse, or outside the game at the edge that is closest to it.
    private void Magnify(in Canvas c, Vector2 from, Vector2 size, Vector2 mouse, bool inside)
    {
        var cell = MathF.Max(4f, Canvas.Px(CellSize * c.S));
        var whole = new Vector2(cell * Cells);
        if (inside) ImGui.SetMouseCursor(ImGuiMouseCursor.None);
        else mouse = Vector2.Clamp(mouse, from + whole * 0.6f, from + size - whole * 0.6f);
        var min = new Vector2(Canvas.Px(mouse.X - whole.X / 2f), Canvas.Px(mouse.Y - whole.Y / 2f));
        for (var i = 0; i < cells.Length; i++)
        {
            var at = min + new Vector2(i % Cells, i / Cells) * cell;
            var corner = i switch
            {
                0 => ImDrawFlags.RoundCornersTopLeft,
                Cells - 1 => ImDrawFlags.RoundCornersTopRight,
                Cells * (Cells - 1) => ImDrawFlags.RoundCornersBottomLeft,
                Cells * Cells - 1 => ImDrawFlags.RoundCornersBottomRight,
                _ => ImDrawFlags.RoundCornersNone,
            };
            c.Dl.AddRectFilled(at, at + new Vector2(cell), Rgb.ToAbgr(cells[i]), corner == ImDrawFlags.RoundCornersNone ? 0f : cell, corner);
        }
        // White between two dark lines, so it stands out from every colour.
        var line = MathF.Max(1f, Canvas.Px(c.S));
        Frame(c.Dl, min, min + whole, 3f * line, line, cell);
        var middle = min + new Vector2(Cells / 2 * cell);
        Frame(c.Dl, middle, middle + new Vector2(cell), line, line, 0f);

        var (w, h) = (LabelWidth * c.S, LabelHeight * c.S);
        var gap = 12f * c.S;
        var y = min.Y + whole.Y + gap;
        if (y + h > from.Y + size.Y) y = min.Y - gap - h;
        var x = Math.Clamp(mouse.X - w / 2f, from.X, MathF.Max(from.X, from.X + size.X - w));
        var label = c.From((x - from.X) / c.S, (y - from.Y) / c.S);
        label.Rect(0f, 0f, LabelWidth, LabelHeight, c.P.Card, 11f);
        label.Border(0f, 0f, LabelWidth, LabelHeight, c.P.Border, 11f);
        label.Rect(9f, 9f, 30f, 30f, cells[Middle], 7f);
        label.Border(9f, 9f, 30f, 30f, c.P.Border, 7f);
        Span<char> hex = stackalloc char[7];
        hex.TryWrite($"#{cells[Middle]:X6}", out _);
        label.Text(Fonts.Medium, 48f, 5f, 21f, c.P.Text, hex);
        label.Text(Fonts.Small, 48f, 25f, 17f, c.P.Quiet, "Esc to cancel");
    }

    private static void Frame(ImDrawListPtr dl, Vector2 min, Vector2 max, float white, float dark, float round)
    {
        var by = new Vector2(white / 2f);
        dl.AddRect(min - by, max + by, 0xA0000000, round + white / 2f, ImDrawFlags.None, white + 2f * dark);
        dl.AddRect(min - by, max + by, 0xFFFFFFFF, round + white / 2f, ImDrawFlags.None, white);
    }

    // With Bolla and everything else that Dalamud draws, for the colours of a banner or portrait.
    private static async Task<Shot> Take(uint viewport)
    {
        var picture = await Plugin.Textures.CreateFromImGuiViewportAsync(new() { ViewportId = viewport });
        try
        {
            var (kind, bytes) = await Plugin.Readback.GetRawImageAsync(picture, new() { DxgiFormat = Bgra }, leaveWrapOpen: true);
            return new(picture, new(kind.Width, kind.Height, kind.Pitch, bytes));
        }
        catch
        {
            picture.Dispose();
            throw;
        }
    }

    public void Stop()
    {
        // It may still be on its way.
        taking?.ContinueWith(done =>
        {
            if (done.IsCompletedSuccessfully) done.Result.Picture.Dispose();
            else _ = done.Exception;
        }, TaskScheduler.Default);
        (frame, taking, reading, held, dropped, letGo) = (0, null, null, false, null, false);
    }

    // Before a frame is drawn. The page the pipette was opened from may be gone, and the picture is large.
    public void StopWhenGone()
    {
        if (frame > 0 && ImGui.GetFrameCount() - drawn > 1) Stop();
    }
}
