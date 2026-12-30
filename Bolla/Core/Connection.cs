using System;

namespace Bolla.Core;

public enum LinkState { Connecting, Off, Connected, Failing }

// Where the relay stands, in words for the player. Detail can hold the server's own: only draw it, unformatted.
// Refused: connected, but the server does not take our profile. PingMs: how long the last answer took.
// Taken: refused because another install has this character. NeedsDiscord: refused until the player connects Discord. Down: failing for so long that it is not just a hiccup. RetryAt: when the next attempt is while failing, on the relay's clock.
public sealed record Connection(LinkState State, string Title, string Detail = "", bool Refused = false, bool Taken = false, bool NeedsDiscord = false, int PingMs = 0, bool Down = false, DateTime RetryAt = default)
{
    public const string Unreachable = "Can't reach the server", ServerProblem = "The server has a problem", OtherVersion = "Bolla may need an update",
        TooMany = "Too many requests";

    public static readonly Connection Connecting = new(LinkState.Connecting, "Connecting…");

    public static Connection Off(string why) => new(LinkState.Off, "Not connected", why);
}
