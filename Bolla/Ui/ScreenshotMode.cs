using System;

namespace Bolla.Ui;

// Covers the names of characters, friends and Free Companies and the accounts behind connections, in all of Bolla and only on this screen,
// so a picture of it can be shared. Everything else stays as it is. Not saved: off again after a restart.
// What takes the place of a text always has the same size, so it doesn't tell how long the text is.
internal static class ScreenshotMode
{
    public static bool On { get; private set; }

    // For the name on a profile: a nickname stays, unless the character's name is in it.
    public static bool Covers(string name, string characterName) => On && name.Contains(characterName, StringComparison.OrdinalIgnoreCase);

    // For a name inside a sentence.
    public static string Name(string name, string instead) => On ? instead : name;

    // The switch in a window's title row. The eye shows what is so now: open while the info shows, with a line through it while it's hidden.
    public static void Button(in Canvas c, float x, float y, uint ink)
    {
        if (c.IconButton("##screenshot", x, y, 34f, Fonts.Icon21, On ? Icons.Hide : Icons.Show, ink,
            On ? "Show personal info" : "Hide personal info")) On = !On;
    }
}
