using Bolla.Core;

namespace Bolla.Tests;

// Friends are named by their ident here. Capital letters: online.
public class FriendCircleTests
{
    private static List<Friend> Friends(string all) => [.. all.Select(c => new Friend($"{char.ToLower(c)}", $"{char.ToLower(c)}", 73, char.IsUpper(c), 0, ""))];

    private static FriendCircle Circle(string friends, string? order = null) => new() { Friends = [.. friends.Select(c => $"{c}")], Order = order?.Select(c => $"{c}").ToList() };

    private static string Shown(FriendCircle circle, string all) => string.Concat(circle.Arranged(Friends(all)).Select(f => f.Online ? f.Ident.ToUpper() : f.Ident));

    // Drags one friend over all of these places without letting go.
    private static void Drag(FriendCircle circle, string all, string who, params int[] places)
    {
        var before = circle.Copy().Order;
        foreach (var to in places) circle.Move(Friends(all).Single(f => f.Ident == who), to, circle.Arranged(Friends(all)), before);
    }

    [Fact]
    public void WithoutAnOrderItGoesByNameWithThoseOnlineFirst() => Assert.Equal("BDac", Shown(Circle("dcba"), "zaBcD"));

    [Fact]
    public void TheOwnOrderCountsAmongThoseOnlineAndThoseOffline()
    {
        var circle = Circle("abcde", "ecadb");
        Assert.Equal("ecadb", Shown(circle, "abcde"));
        Assert.Equal("ECADB", Shown(circle, "ABCDE"));
        Assert.Equal("CDeab", Shown(circle, "abCDe"));
    }

    [Fact]
    public void AFriendIsMovedUpAndDown()
    {
        var circle = Circle("abcd");
        Drag(circle, "ABCD", "a", 1, 2);
        Assert.Equal("BCAD", Shown(circle, "ABCD"));
        Drag(circle, "ABCD", "d", 0);
        Assert.Equal("DBCA", Shown(circle, "ABCD"));
        Drag(circle, "ABCD", "b", 99);
        Assert.Equal("DCAB", Shown(circle, "ABCD"));
        Drag(circle, "ABCD", "b", -1);
        Assert.Equal("BDCA", Shown(circle, "ABCD"));
    }

    [Fact]
    public void NobodyIsMovedPastTheLineBetweenOnlineAndOffline()
    {
        var circle = Circle("abcd");
        Drag(circle, "ABcd", "a", 3);
        Assert.Equal("BAcd", Shown(circle, "ABcd"));
        Drag(circle, "ABcd", "d", 0);
        Assert.Equal("BAdc", Shown(circle, "ABcd"));
    }

    [Fact]
    public void WhoComesOnlineIsAtTheirPlaceInTheOrder()
    {
        var circle = Circle("abcd");
        Drag(circle, "AbCD", "d", 0);
        Assert.Equal("DACb", Shown(circle, "AbCD"));
        Assert.Equal("DABC", Shown(circle, "ABCD"));
        Assert.Equal("DABC", string.Concat(circle.Order!).ToUpper());
    }

    [Fact]
    public void PuttingSomeoneBackChangesNothing()
    {
        var circle = Circle("abcd");
        Drag(circle, "AbCD", "a", 1, 2, 1, 0);
        Assert.Null(circle.Order);

        circle = Circle("abcd", "dbca");
        Drag(circle, "AbCD", "d", 1, 2, 1, 0);
        Assert.Equal(["d", "b", "c", "a"], circle.Order);
    }

    [Fact]
    public void SomeoneNewComesLastOnlyWhereThereIsAnOrder()
    {
        var me = new OwnCharacter();
        me.Circles.AddRange([Circle("bcd", "dcb"), Circle("wxz")]);
        me.PutInCircle("a", me.Circles[0]);
        me.PutInCircle("y", me.Circles[1]);
        Assert.Equal("DAcb", Shown(me.Circles[0], "AbcD"));
        Assert.Equal("wxyz", Shown(me.Circles[1], "wxyz"));

        // Also whoever was in it before.
        me.PutInCircle("d", me.Circles[1]);
        me.PutInCircle("d", me.Circles[0]);
        Assert.Equal("cbad", Shown(me.Circles[0], "abcd"));
        Assert.Null(me.Circles[1].Order);
    }

    [Fact]
    public void SomeoneDraggedInIsWhereTheyAreHeld()
    {
        var circle = Circle("abc", "cab");
        circle.Add("d");
        var held = Friends("ABCD")[3];
        foreach (var (to, shown) in new[] { (1, "CDAB"), (0, "DCAB"), (3, "CABD"), (2, "CADB") })
        {
            circle.Move(held, to, circle.Arranged(Friends("ABCD")), null, added: true);
            Assert.Equal(shown, Shown(circle, "ABCD"));
        }
    }

    [Fact]
    public void AnOrderFromBeforeKeepsOnlyWhoIsStillInTheCircle()
    {
        var circle = Circle("abc", "cab");
        var before = circle.Copy().Order;
        circle.Remove("a");
        circle.Add("d");
        circle.Restore(before);
        Assert.Equal(["c", "b", "d"], circle.Order);
    }
}
