using System.Collections.Generic;
using System.Linq;

namespace Bolla.Core;

// A player as the server told us, only kept when Name@World really hashes to Ident.
public sealed record Person(string Ident, string Name, uint World);

// Whom the player takes friend requests from. Sent as they are called here; the server keeps the other requests to itself.
public enum Askers { Everyone, Near, Nobody }

public enum Relation { None, Asked, AsksUs, Friend }

public sealed record Friend(string Ident, string Name, uint World, bool Online, uint Job, string State);

// An immutable snapshot, replaced as a whole. Loaded is false until the server has answered for the current character.
public sealed record SocialSnapshot(
    bool Loaded, IReadOnlyList<Friend> Friends, IReadOnlyList<Person> Incoming, IReadOnlySet<string> Outgoing, IReadOnlySet<string> Blocked)
{
    public static readonly SocialSnapshot Empty = new(false, [], [], new HashSet<string>(), new HashSet<string>());

    // Asked for every bubble on every scan, and LINQ would allocate each time.
    public Friend? FriendOf(string ident)
    {
        for (var i = 0; i < Friends.Count; i++)
        {
            if (Friends[i].Ident == ident) return Friends[i];
        }
        return null;
    }

    public Relation RelationTo(string ident) => FriendOf(ident) is not null ? Relation.Friend
        : Outgoing.Contains(ident) ? Relation.Asked
        : Incoming.Any(p => p.Ident == ident) ? Relation.AsksUs : Relation.None;
}
