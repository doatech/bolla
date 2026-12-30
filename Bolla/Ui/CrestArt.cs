using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Lumina.Data.Files;

namespace Bolla.Ui;

// Free Company crests as textures, each put together once from the game's own pictures. Game thread only.
internal static class CrestArt
{
    // Far more than are ever on screen, and about a megabyte at most.
    private const int Max = 64;
    private static readonly Dictionary<(string Hex, int Size), Task<IDalamudTextureWrap?>> made = [];

    // False when there is nothing to show for this crest. art is null while it loads. size: in pixels on screen.
    public static bool TryGet(string hex, float size, out IDalamudTextureWrap? art)
    {
        art = null;
        if (hex.Length == 0) return false;
        var key = (hex, size <= 32f ? 32 : size <= 64f ? 64 : 128);
        if (!made.TryGetValue(key, out var load))
        {
            if (made.Count >= Max) Dispose();
            made[key] = load = Start(hex, key.Item2);
        }
        if (!load.IsCompleted) return true;
        if (load.IsCompletedSuccessfully) art = load.Result;
        return art is not null;
    }

    // On its own, because a method with a lambda like this one takes memory on every call.
    private static Task<IDalamudTextureWrap?> Start(string hex, int size) => Task.Run(() => LoadAsync(hex, size));

    private static async Task<IDalamudTextureWrap?> LoadAsync(string hex, int size)
    {
        try
        {
            if (Crest.Read(hex) is not { } crest) return null;
            var (pattern, shield, emblem) = (Layer(crest.PatternIcon), Layer(crest.ShieldIcon), Layer(crest.EmblemIcon));
            if (emblem is null && (pattern is null || shield is null)) return null;
            return await Plugin.Textures.CreateFromRawAsync(RawImageSpecification.Bgra32(size, size), crest.Draw(pattern, shield, emblem, size), "Bolla crest");
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not draw a Free Company crest");
            return null;
        }
    }

    // The number can come from another player's profile, so there may be no such icon.
    private static CrestLayer? Layer(uint icon)
    {
        if (icon == 0) return null;
        var path = $"ui/icon/{icon / 1000 * 1000:D6}/{icon:D6}";
        return (Plugin.Data.GetFile<TexFile>(path + "_hr1.tex") ?? Plugin.Data.GetFile<TexFile>(path + ".tex")) is { } file
            ? new CrestLayer(file.ImageData, file.Header.Width, file.Header.Height) : null;
    }

    // Dalamud frees a texture at the end of the frame, so one drawn just now stays valid.
    public static void Dispose()
    {
        foreach (var load in made.Values)
            _ = load.ContinueWith(done => { if (done.IsCompletedSuccessfully) done.Result?.Dispose(); }, TaskScheduler.Default);
        made.Clear();
    }
}
