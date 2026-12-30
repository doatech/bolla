using System;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Windowing;

namespace Bolla.Ui;

// How the window pops up and goes away, in the manner of the bubbles. It opens as the real window, which takes clicks from the start: what it
// has drawn is only made smaller and fainter. Once closed it is really closed, and what still shrinks is a picture of it. Costs nothing in between.
internal sealed class WindowPop(Window window) : IDisposable
{
    // How large it is at the start and at the end, next to its real size.
    private const float Smallest = 0.9f;

    // A hundredth too large on the way: what suits a card would be a jump for something this big.
    private readonly CardMotion motion = new(beyond: 0.12f);
    private IDrawListTextureWrap? picture;
    // How the window looked in the picture. Rest is how visible its content was.
    private CardLook taken;
    // Opened again while it was still closing, the content does not start over.
    private float shown;
    private Vector2 pos, size;
    // The frame it was last drawn in, and how much of that is only the empty window.
    private int drawn = -1, empty;
    private bool last, docked;

    // Sooner than on a card: an empty window of this size would look like a flash.
    private float Content => MathF.Max(MathF.Min(1f, 2f * motion.Look.Rest), shown);

    private static bool Reduced => Plugin.PluginInterface.UiBuilder.ShouldUseReducedMotion;

    // In every frame, also while the window is closed.
    public void Next()
    {
        // Closed from outside, for example by the command: it is drawn once more for the picture. What it drew in the last frame may use
        // textures that are gone by now.
        if (!window.IsOpen && drawn == ImGui.GetFrameCount() - 1) window.IsOpen = last = true;
        motion.Update(window.IsOpen, ImGui.GetTime());
        if (picture is null) return;
        if (window.IsOpen) shown = taken.Rest;
        else if (motion.Look.Grown > 0f)
        {
            DrawPicture(picture);
            return;
        }
        Dispose();
    }

    // Around everything the window draws.
    public void Begin()
    {
        drawn = ImGui.GetFrameCount();
        (pos, size, docked) = (ImGui.GetWindowPos(), ImGui.GetWindowSize(), ImGui.IsWindowDocked());
        empty = ImGui.GetWindowDrawList().VtxBuffer.Size;
    }

    public void End()
    {
        if (motion.Look == CardLook.Open || docked || Reduced) return;
        var (dl, scale) = (ImGui.GetWindowDrawList(), Scale(motion.Look.Grown));
        // A window outside the game has nothing around it to grow into.
        if (ImGui.GetWindowViewport().ID != ImGui.GetMainViewport().ID) scale = MathF.Min(1f, scale);
        // The empty window comes first.
        Bubble.Fade(dl, empty, Content);
        Change(ImGuiP.GetCurrentWindow(), pos + size / 2f, scale, Alpha(motion.Look.Grown), 1f);
    }

    // After the window, in the same frame.
    public void After()
    {
        if (last) window.IsOpen = last = false;
        if (window.IsOpen) return;
        var complete = drawn == ImGui.GetFrameCount();
        (drawn, taken, shown) = (-1, motion.Look with { Rest = Content }, 0f);
        if (!complete || docked || Alpha(taken.Grown) <= 0f || Reduced) return;
        picture = Plugin.Textures.CreateDrawListTexture("Bolla closing");
        picture.ResizeAndDrawWindow(window.WindowName, Vector2.One);
    }

    public void Dispose()
    {
        picture?.Dispose();
        picture = null;
    }

    private static float Scale(float grown) => float.Lerp(Smallest, 1f, grown);

    private static float Alpha(float grown) => MathF.Min(1f, 2f * grown);

    // The parts that scroll, and long text fields, are windows inside the window.
    private void Change(ImGuiWindowPtr part, Vector2 centre, float scale, float alpha, float content)
    {
        var dl = part.DrawList;
        Bubble.Fade(dl, 0, alpha * content);
        Bubble.Move(dl, 0, centre, centre, scale);
        for (var i = 0; i < dl.CmdBuffer.Size; i++)
        {
            ref var clip = ref dl.CmdBuffer.Ref(i).ClipRect;
            var (min, max) = (centre + (new Vector2(clip.X, clip.Y) - centre) * scale, centre + (new Vector2(clip.Z, clip.W) - centre) * scale);
            clip = new Vector4(min, max.X, max.Y);
        }
        for (var i = 0; i < part.DC.ChildWindows.Size; i++)
        {
            if (part.DC.ChildWindows[i] is { Active: true, Hidden: false } child) Change(child, centre, scale, alpha, Content);
        }
    }

    // In the place of the window, so it stays behind what was in front of it.
    private void DrawPicture(IDrawListTextureWrap picture)
    {
        ImGui.SetNextWindowPos(pos);
        ImGui.SetNextWindowSize(size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs;
        if (ImGui.Begin(window.WindowName, flags | window.Flags & ImGuiWindowFlags.NoSavedSettings))
        {
            var (dl, middle) = (ImGui.GetWindowDrawList(), pos + size / 2f);
            var half = size / 2f * Scale(motion.Look.Grown) / Scale(taken.Grown);
            dl.PushClipRectFullScreen();
            dl.AddImage(picture.Handle, middle - half, middle + half, Vector2.Zero, Vector2.One, Rgb.ToAbgr(0xFFFFFF, Alpha(motion.Look.Grown) / Alpha(taken.Grown)));
            dl.PopClipRect();
        }
        ImGui.End();
        ImGui.PopStyleVar(2);
    }
}
