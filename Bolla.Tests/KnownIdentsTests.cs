using System.Text;
using Bolla.Core;

namespace Bolla.Tests;

public class KnownIdentsTests
{
    private static readonly byte[] Luna = Encoding.UTF8.GetBytes("Luna Stardust"), Mira = Encoding.UTF8.GetBytes("Mira Moon");

    [Fact]
    public void RemembersWhoSomeoneIs()
    {
        var known = new KnownIdents();
        Assert.Null(known.Find(7, Luna, 66));
        var added = known.Add(7, Luna, 66, "Luna Stardust");
        Assert.Equal(("Luna Stardust", Ident.ForCharacter("Luna Stardust", 66), Ident.Prefix(added.Ident)), (added.Name, added.Ident, added.Prefix));
        Assert.Same(added, known.Find(7, Luna, 66));
    }

    // The game gives the ids of players who left to others: one must never get another's bubble.
    [Fact]
    public void DoesNotTakeSomeoneElseWithTheSameIdForThem()
    {
        var known = new KnownIdents();
        known.Add(7, Luna, 66, "Luna Stardust");
        Assert.Null(known.Find(7, Mira, 66));
        Assert.Null(known.Find(7, Luna, 67));
        Assert.Null(known.Find(8, Luna, 66));
        known.Add(7, Mira, 66, "Mira Moon");
        Assert.Equal("Mira Moon", known.Find(7, Mira, 66)?.Name);
    }

    [Fact]
    public void KeepsItsOwnCopyOfTheName()
    {
        var known = new KnownIdents();
        var memory = (byte[])Luna.Clone();
        known.Add(7, memory, 66, "Luna Stardust");
        Mira.CopyTo(memory, 0);
        Assert.Null(known.Find(7, memory, 66));
        Assert.NotNull(known.Find(7, Luna, 66));
    }
}
