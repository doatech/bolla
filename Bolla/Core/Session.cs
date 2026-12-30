using System.Collections.Generic;
using System.Linq;

namespace Bolla.Core;

// The local character, read from the game. Job and State (one of SocialStates) go only to friends, Fc into the published profile;
// Name and World leave the PC only with a friend request or its acceptance.
public sealed record Session(string Ident, string Name = "", uint World = 0, uint Job = 0, string State = SocialStates.Online, FreeCompany? Fc = null);

public static class SocialStates
{
    public const string Online = "online", Away = "away", Busy = "busy", Party = "party", Roleplaying = "rp", Camera = "camera";

    // What a player can set, besides Online. Not a party: the game always knows that.
    public static readonly string[] Picks = [Away, Busy, Roleplaying];

    // The game's own commands that set state: one of Picks, or Online, which ends the others. statuses: as in FromGame.
    // Said this way they work in every language of the game, and with "on" and "off" they never do the opposite.
    public static IEnumerable<string> Commands(string state, ulong statuses) =>
        state == Online ? Picks.Where(pick => (statuses & Bit(pick)) != 0).Select(pick => Command(pick) + " off") : [Command(state) + " on"];

    private static string Command(string pick) => pick switch { Away => "/away", Busy => "/busy", _ => "/roleplaying" };
    private static ulong Bit(string pick) => 1UL << pick switch { Away => 17, Busy => 12, _ => 22 };

    // Bits 33 to 39: leader or member of an alliance, a party or a cross-world party.
    private const ulong Parties = 0x7FUL << 33;

    // statuses has a bit for each row of the game's OnlineStatus sheet that applies. Which one wins is the game's own order.
    public static string FromGame(ulong statuses, bool inParty = false) =>
        (statuses & Bit(Busy)) != 0 ? Busy
        : (statuses & Bit(Away)) != 0 ? Away
        : (statuses & 1UL << 18) != 0 ? Camera
        : (statuses & Bit(Roleplaying)) != 0 ? Roleplaying
        : inParty || (statuses & Parties) != 0 ? Party
        : Online;

    // Anything else, from a newer Bolla, counts as online.
    public static string Known(string? state) => state is Away or Busy or Party or Roleplaying or Camera ? state : Online;
}
