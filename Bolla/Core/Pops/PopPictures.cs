using System.Collections.Generic;

namespace Bolla.Core;

// Small pictures that several backgrounds have, one letter for each pixel, a dot is nothing. PopCanvas.Art paints them in one tone.
internal static class PopPictures
{
    private static readonly Dictionary<string, string[]> all = new()
    {
        ["small"] = ["#.#", "###", ".#."],
        ["zed"] = ["####", "..#.", ".#..", "####"],
        ["zbig"] = ["######", "....##", "...##.", "..##..", ".##...", "######"],
    };

    public static string[] Get(string id) => all[id];
}
