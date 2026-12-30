using System.Linq;

namespace Bolla.Core;

// Our own server. It has two names for the same machine and database: it moved from the old one, which older versions still use.
internal static class BollaServer
{
    public const string Url = "https://bolla.dev";
    private const string OldUrl = "https://bolla.frieren.pro";

    // What the settings offer. Another server needs only a line here.
    public static readonly (string Name, string Url)[] All =
    [
        ("Bolla", Url),
#if DEBUG
        ("Local test server", "http://127.0.0.1:8787"),
#endif
    ];

    // Until 0.2.52 any address could be typed in. One that is not offered must not stay in use: nobody could see or change it.
    public static string Offered(string? saved) => All.Any(server => server.Url == saved) ? saved! : Url;

    // Tokens keep the old name for good. Made with the new one they would lock everybody out of the profiles they already have.
    public static string TokenOrigin(string origin) => origin == $"{Url}:443" ? $"{OldUrl}:443" : origin;
}
