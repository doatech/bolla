using System.Collections.Generic;
using System.Linq;

namespace Bolla.Core;

// What can be behind the text of an opened bubble: a pattern along its bottom, or a background that fills it. Only the id is in the profile, as Pattern.
public static class Pops
{
    // They move in steps, so that they do the same at any frame rate.
    public const int StepsPerSecond = 8;
    // A step on which every background looks good, for when nothing moves.
    public const int StillStep = 40;

    // Null for none, and for one that only a newer version knows.
    // Asked for in every frame, and a lambda that knows the id would take memory each time.
    public static PopPattern? Pattern(string id)
    {
        foreach (var pattern in PopPattern.All)
        {
            if (pattern.Id == id) return pattern;
        }
        return null;
    }

    public static PopBackground? Background(string id) => backgrounds.GetValueOrDefault(id);

    private static readonly Dictionary<string, PopBackground> backgrounds = PopBackground.Groups.SelectMany(group => group.Backgrounds).ToDictionary(background => background.Id);

    // A background brings the colours of the opened bubble along. Null without one, or when the player wants their own.
    public static BubbleColours? ColoursOf(Profile profile) => Background(profile.Pattern) is { } background && InItsOwn(background, profile) ? background.Bubble : null;

    // Whether it is drawn in its own colours, not in shades of the player's.
    public static bool InItsOwn(PopBackground background, Profile profile) => background.IsFlag || !profile.PatternInBubbleColour;

    // The same rule as in server/src/validate.ts. A newer version may know more of them than this one.
    public static string Normalized(string? id) => id is { Length: > 0 and <= 16 } && id.All(char.IsAsciiLetterLower) ? id : "";
}
