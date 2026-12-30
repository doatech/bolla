using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;

namespace Bolla.Ui;

// The pictures of patterns, each kept for as long as it is in use, and the backgrounds that are on the screen. Game thread only.
internal static class PopArt
{
    // How large one of their pixels is, in the design's.
    public const float Pixel = 2f;

    // All patterns together take six megabytes of the graphics card's memory.
    private const long KeepMs = 60_000;

    private static readonly Dictionary<string, (Task<IDalamudTextureWrap?> Load, long LastUsed)> made = [];
    private static readonly List<PopScene> scenes = [];
    private static readonly Dictionary<(PopBackground, BubbleColours, bool), PopTones> tones = [];

    // width: how much of the pattern goes between min and max, in its own pixels.
    public static void DrawPattern(ImDrawListPtr dl, Vector2 min, Vector2 max, float round, ImDrawFlags corners, PopPattern pattern, int step, uint ink, float alpha, float width)
    {
        if (Get(pattern) is not { } art) return;
        // On the edge of a row the next one would shine through.
        const float edge = 0.5f / PopPattern.Enlarged;
        for (var i = 0; i < pattern.Layers; i++)
        {
            var layer = pattern.At(step, i);
            var from = new Vector2((layer.From + edge) / pattern.RowWidth, (layer.Row + edge / PopPattern.Height) / pattern.Rows);
            var to = new Vector2((layer.From + width - edge) / pattern.RowWidth, (layer.Row + 1f - edge / PopPattern.Height) / pattern.Rows);
            dl.AddImageRounded(art.Handle, min, max, from, to, Rgb.ToAbgr(ink, alpha), round, corners);
        }
    }

    public static PopTones TonesOf(PopBackground background, BubbleColours bubble, bool own)
    {
        if (tones.TryGetValue((background, bubble, own), out var found)) return found;
        // Someone trying out colours would fill it up.
        if (tones.Count > 200) tones.Clear();
        return tones[(background, bubble, own)] = new PopTones(background, bubble, own);
    }

    // How many pixels of a picture stand for one of a background that is this large on the screen.
    public static int Enlarged(float onScreen) => Math.Clamp((int)MathF.Ceiling(onScreen - 0.01f), 1, 4);

    // For as long as it is called in every frame.
    public static void Keep(PopScene scene)
    {
        if (scene.Frame == 0) scenes.Add(scene);
        scene.Frame = ImGui.GetFrameCount();
    }

    // Once in every frame.
    public static void Tidy()
    {
        var now = Environment.TickCount64;
        foreach (var (id, (load, lastUsed)) in made)
        {
            // One that failed takes no memory, and stays so that it isn't tried again.
            if (now - lastUsed < KeepMs || !load.IsCompletedSuccessfully || load.Result is not { } art) continue;
            made.Remove(id);
            art.Dispose();
        }
        for (var i = scenes.Count - 1; i >= 0; i--)
        {
            if (scenes[i].Frame >= ImGui.GetFrameCount() - 2) continue;
            scenes[i].Release();
            scenes.RemoveAt(i);
        }
    }

    // Null while it is made.
    private static IDalamudTextureWrap? Get(PopPattern pattern)
    {
        var load = made.TryGetValue(pattern.Id, out var known) ? known.Load : Start(pattern);
        made[pattern.Id] = (load, Environment.TickCount64);
        return load.IsCompletedSuccessfully ? load.Result : null;
    }

    // On its own, because a method with a lambda like this one takes memory on every call.
    private static Task<IDalamudTextureWrap?> Start(PopPattern pattern) => Task.Run(() => LoadAsync(pattern));

    private static async Task<IDalamudTextureWrap?> LoadAsync(PopPattern pattern)
    {
        try
        {
            return await Plugin.Textures.CreateFromRawAsync(RawImageSpecification.Bgra32(pattern.RowWidth * PopPattern.Enlarged, pattern.Rows * PopPattern.Height * PopPattern.Enlarged), pattern.Draw(), "Bolla pattern");
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not draw a pattern");
            return null;
        }
    }

    public static void Dispose()
    {
        foreach (var (load, _) in made.Values)
            _ = load.ContinueWith(done => { if (done.IsCompletedSuccessfully) done.Result?.Dispose(); }, TaskScheduler.Default);
        made.Clear();
        foreach (var scene in scenes) scene.Release();
        scenes.Clear();
    }
}
