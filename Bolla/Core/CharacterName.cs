using System.Linq;

namespace Bolla.Core;

public static class CharacterName
{
    // Two parts, ASCII letters with ' or - or . between them, and at most the 31 bytes the game's own name fields hold.
    // Anything else must never reach a game command or a native call.
    public static bool IsValid(string name) =>
        name.Length is >= 3 and <= 31 && name.Count(c => c == ' ') == 1 && name[0] != ' ' && name[^1] != ' '
        && name.All(c => char.IsAsciiLetter(c) || c is ' ' or '\'' or '-' or '.');
}
