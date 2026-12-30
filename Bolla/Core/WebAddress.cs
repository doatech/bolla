using System;
using System.Text.RegularExpressions;

namespace Bolla.Core;

// The address of an Other connection, which its owner picks freely. It is always a page on a named host, written in one way only, so that
// what the viewer is shown before it opens is what the browser goes to: no user name in front of the host, no port, no IP address, the host in
// lower-case ASCII (other scripts as xn--), no ".." in the path, which the browser would resolve, and everything unusual as %. Checked in server/src/validate.ts as well.
public static partial class WebAddress
{
    public const int MaxLength = 200;
    private const string Scheme = "https://";

    public static bool IsCanonical(string? address) => address is { Length: <= MaxLength } && Pattern().IsMatch(address);

    // The canonical form of what someone typed or pasted, null when there is none. Without a scheme it is taken as https.
    // tooLong: it would be one, but for its length, in which one letter of another script can count as nine.
    public static string? Parse(string input, out bool tooLong)
    {
        tooLong = false;
        var text = input.Trim();
        if (!text.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)) text = Scheme + text;
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length > 0 || !uri.IsDefaultPort) return null;
        string host;
        try
        {
            host = uri.IdnHost.ToLowerInvariant();
        }
        catch (UriFormatException)
        {
            // Such as "example.com…", the way a page shows a shortened address: TryCreate lets it pass.
            return null;
        }
        var address = $"{Scheme}{host}{uri.PathAndQuery}{uri.Fragment}";
        tooLong = address.Length > MaxLength;
        return IsCanonical(address) ? address : null;
    }

    // Of a canonical one.
    public static string Host(string address) => address[Scheme.Length..address.IndexOf('/', Scheme.Length)];

    [GeneratedRegex(@"\Ahttps://(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+(?:[a-z]{2,63}|xn--[a-z0-9-]{1,59})(?:/(?!(?:\.|%2[Ee]){1,2}(?:[/?#]|\z))(?:[A-Za-z0-9._~!$&'()*+,;=:@[\]-]|%[0-9A-Fa-f]{2})*)+(?:\?(?:[/?]|[A-Za-z0-9._~!$&'()*+,;=:@[\]-]|%[0-9A-Fa-f]{2})*)?(?:#(?:[/?#]|[A-Za-z0-9._~!$&'()*+,;=:@[\]-]|%[0-9A-Fa-f]{2})*)?\z")]
    private static partial Regex Pattern();
}
