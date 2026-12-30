using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Bolla.Core;

// Must stay byte-for-byte stable: other clients compute the same hashes, and the server expects /^[0-9a-f]{32}$/.
public static class Ident
{
    public static string ForCharacter(string name, uint homeWorldId) => Hash($"ident:{name}@{homeWorldId}");

    // All the server is told of the players around us: the first four hex characters, as a number.
    public static ushort Prefix(string ident) => ushort.Parse(ident.AsSpan(0, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);

    public static bool IsValid(string? value) => value is { Length: 32 } && value.All(char.IsAsciiHexDigitLower);

    private static string Hash(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)), 0, 16);
}
