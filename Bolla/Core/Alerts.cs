using System;

namespace Bolla.Core;

// Decides when the connection is worth a notification: once per outage, and once when the server refuses the profile. The rest only shows in the windows.
// The texts have to fit on the one line of a small notification.
public sealed class Alerts
{
    // For a server that keeps going up and down.
    internal static readonly TimeSpan OutageGap = TimeSpan.FromMinutes(30);

    private bool outageTold, refusalTold;
    private TimeSpan? lastOutage;

    // now: any clock that only goes forward.
    public string? Next(Connection connection, TimeSpan now)
    {
        if (connection.Down)
        {
            if (outageTold || now - lastOutage < OutageGap) return null;
            (outageTold, lastOutage) = (true, now);
            return connection.Title == Connection.OtherVersion ? $"{connection.Title}." : $"{connection.Title}. Retrying.";
        }
        if (connection.State != LinkState.Connected) return null;
        outageTold = false;
        if (!connection.Refused || refusalTold) return null;
        refusalTold = true;
        return connection.NeedsDiscord ? "Connect Discord to share your profile." : "Your profile isn't shared.";
    }
}
