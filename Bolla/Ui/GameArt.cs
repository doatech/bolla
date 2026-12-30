using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using Lumina.Data.Files;
using Lumina.Excel.Sheets;

namespace Bolla.Ui;

// Icons and names from the game's own files.
internal static class GameArt
{
    public const uint GoldJobIcon = 62000;
    private const uint OnlineIcon = 61505;
    private static readonly Dictionary<uint, string> worlds = [];
    // Dalamud only remembers the icons it found, and looks for any other in the game's files again on every call. The id can come from
    // another player's profile. Per size, because an icon may exist in only one of them.
    private static readonly HashSet<(uint Id, bool HiRes)> missing = [];

    // Null while it loads or when there is no such icon.
    public static IDalamudTextureWrap? Icon(uint id, bool hiRes = true)
    {
        if (id == 0 || missing.Contains((id, hiRes))) return null;
        if (Plugin.Textures.TryGetFromGameIcon(new GameIconLookup(id, hiRes: hiRes), out var icon)) return icon.TryGetWrap(out var wrap, out _) ? wrap : null;
        // Someone trying out numbers would fill it up.
        if (missing.Count >= 1000) missing.Clear();
        missing.Add((id, hiRes));
        return null;
    }

    private static readonly Dictionary<uint, Task<Vector2>> middles = [];

    // With its sign in the middle, which it isn't in the icon itself. half: of the icon's width. False while it loads or when there is no such icon.
    public static bool DrawCentred(ImDrawListPtr dl, uint id, Vector2 centre, float half)
    {
        if (id == 0) return false;
        if (!middles.TryGetValue(id, out var middle))
        {
            if (middles.Count >= 1000) middles.Clear();
            middles[id] = middle = ReadMiddleAsync(id);
        }
        if (Icon(id) is not { } art || !middle.IsCompletedSuccessfully) return false;
        var from = centre - middle.Result * 2f * half;
        dl.AddImage(art.Handle, from, from + new Vector2(2f * half));
        return true;
    }

    // In a method of its own, or drawing would make a delegate every time.
    private static Task<Vector2> ReadMiddleAsync(uint id) => Task.Run(() => ReadMiddle(id));

    // Off the game thread. From the same file as Dalamud's texture, which another plugin may have replaced.
    private static Vector2 ReadMiddle(uint id)
    {
        var plain = new Vector2(0.5f);
        try
        {
            if (!Plugin.Textures.TryGetIconPath(new GameIconLookup(id), out var path)) return plain;
            path = Plugin.Replaced.GetSubstitutedPath(path);
            if (!path.EndsWith(".tex", StringComparison.OrdinalIgnoreCase)) return plain;
            var file = Path.IsPathRooted(path) ? Plugin.Data.GameData.GetFileFromDisk<TexFile>(path) : Plugin.Data.GetFile<TexFile>(path);
            // Larger ones are pictures, not signs.
            if (file is not { Header: { Width: <= 256, Height: <= 256 } size }) return plain;
            return IconSign.Middle(file.ImageData, size.Width, size.Height) ?? plain;
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not measure an icon");
            return plain;
        }
    }

    public static IDalamudTextureWrap? Job(uint job) => job is 0 or > 100 ? null : Small(GoldJobIcon + job);

    // The icons of the game's own friend list. state: one of SocialStates, null when offline.
    public static IDalamudTextureWrap? Status(string? state) => Small(state switch
    {
        null => 61504,
        SocialStates.Busy => 61509,
        SocialStates.Away => 61511,
        SocialStates.Party => 61522,
        SocialStates.Roleplaying => 61545,
        SocialStates.Camera when camera.IsCompletedSuccessfully => camera.Result,
        _ => OnlineIcon,
    });

    // Read once, off the game thread.
    private static readonly Task<uint> camera = Task.Run(LoadCamera);

    private static uint LoadCamera()
    {
        try
        {
            if (Plugin.Data.GetExcelSheet<OnlineStatus>().TryGetRow(18, out var row) && row.Icon > 0) return row.Icon;
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "Could not read the icon of the camera mode");
        }
        return OnlineIcon;
    }

    // About 20 px on screen: shrinking the large version that far makes it jagged.
    private static IDalamudTextureWrap? Small(uint id) => Icon(id, hiRes: ImGuiHelpers.GlobalScale > 1.4f);

    // Remembered, so drawing never looks anything up in a sheet.
    public static string World(uint id)
    {
        if (id == 0) return "";
        if (worlds.TryGetValue(id, out var name)) return name;
        return worlds[id] = Plugin.Data.GetExcelSheet<World>().TryGetRow(id, out var row) ? row.Name.ExtractText() : "";
    }
}
