using System;
using System.Collections.Generic;

namespace Bolla.Core;

// Who the players around us are. Reading a name through Dalamud leaves a kilobyte of garbage behind, for up to a hundred
// players four times a second. So each is read once, and from then on only compared with the bytes the game holds.
public sealed class KnownIdents
{
    // Enough for a full city; past it everything is read again rather than keep every passer-by of a long session.
    private const int Max = 2000;

    public sealed record Known(string Name, string Ident)
    {
        public ushort Prefix { get; } = Core.Ident.Prefix(Ident);
        internal byte[] Raw { get; init; } = [];
        internal uint World { get; init; }
    }

    private readonly Dictionary<uint, Known> known = [];

    // Null for someone new. raw is the name as the game holds it; the game may give an entity's id to someone else later.
    public Known? Find(uint entityId, ReadOnlySpan<byte> raw, uint world) =>
        known.TryGetValue(entityId, out var entry) && entry.World == world && raw.SequenceEqual(entry.Raw) ? entry : null;

    public Known Add(uint entityId, ReadOnlySpan<byte> raw, uint world, string name)
    {
        if (known.Count >= Max) known.Clear();
        return known[entityId] = new Known(name, Ident.ForCharacter(name, world)) { Raw = raw.ToArray(), World = world };
    }

    public void Clear() => known.Clear();
}
