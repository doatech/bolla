namespace Bolla.Core;

// The colour of a status, 0xRRGGBB. Always written through Ink, which keeps its hue and makes it readable on what is behind it.
public static class StatusColour
{
    // state: one of SocialStates, null when offline. Anything else, also "" when we can't know, counts as online.
    public static uint Of(string? state) => state switch
    {
        null => 0x4C4C4C,
        SocialStates.Away or SocialStates.Busy => 0xFF0000,
        SocialStates.Party => 0x4A86E0,
        SocialStates.Roleplaying => 0xFFE300,
        SocialStates.Camera => 0x000000,
        _ => 0x5BFD97,
    };
}
