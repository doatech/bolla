using System;
using System.Collections.Generic;
using System.Linq;

namespace Bolla.Core;

// One of the player's own groups of friends. Kept on this PC, nobody else sees it.
[Serializable]
public sealed class FriendCircle
{
    public const int MaxName = 32;
    // The crest of the player's Free Company instead of a symbol. No text: a player can't enter it.
    public const string Crest = "crest";
    public const string FirstIcon = "💜";

    public string Name { get; set; } = "";
    // One emoji or sign, or Crest.
    public string Icon { get; set; } = FirstIcon;
    public bool Open { get; set; } = true;
    // By ident. Each friend is in one Circle at most.
    public HashSet<string> Friends { get; set; } = [];
    // The same friends in the player's own order, whether they are online or not. Null until the player moves one inside the Circle.
    public List<string>? Order { get; set; }

    internal FriendCircle Copy() => new() { Name = Name, Icon = Icon, Open = Open, Friends = [.. Friends], Order = Order is null ? null : [.. Order] };

    // Last in the player's order, if there is one.
    internal void Add(string ident)
    {
        if (Friends.Add(ident)) Order?.Add(ident);
    }

    internal bool Remove(string ident)
    {
        Order?.Remove(ident);
        return Friends.Remove(ident);
    }

    internal void Clear()
    {
        Friends.Clear();
        Order = null;
    }

    // Who of these friends is in it, as they are shown: those who are online first, then in the player's order, or by name without one.
    internal List<Friend> Arranged(IEnumerable<Friend> friends)
    {
        var place = (Order ?? []).Index().ToDictionary(at => at.Item, at => at.Index);
        return [.. friends.Where(friend => Friends.Contains(friend.Ident)).OrderByDescending(friend => friend.Online)
            .ThenBy(friend => place.GetValueOrDefault(friend.Ident, int.MaxValue)).ThenBy(friend => friend.Name, StringComparer.Ordinal)];
    }

    // Moves a friend to that place among the shown ones, but not past the line between online and offline. False when they are there already.
    // before: the order when the player took hold of them, so that putting someone back changes nothing. added: they came from elsewhere, into
    // a Circle with an order.
    internal bool Move(Friend friend, int to, IReadOnlyList<Friend> shown, List<string>? before, bool added = false)
    {
        // Asked in every frame while someone is held, and mostly they are there.
        var online = shown.Count(other => other.Online);
        var (first, last) = friend.Online ? (0, online - 1) : (online, shown.Count - 1);
        to = Math.Clamp(to, first, last);
        if (shown[to].Ident == friend.Ident) return false;

        var at = to - first;
        var others = shown.Where(other => other.Online == friend.Online && other.Ident != friend.Ident).Select(other => other.Ident).ToList();
        var all = Complete(added ? Order!.Where(ident => ident != friend.Ident).Append(friend.Ident)
            : before ?? shown.OrderBy(other => other.Name, StringComparer.Ordinal).Select(other => other.Ident));
        var was = others.Count(other => all.IndexOf(other) < all.IndexOf(friend.Ident));
        if (at == was)
        {
            Order = added || before is not null ? all : null;
            return true;
        }
        // Next to the one they were moved past last: those on the other side of the line keep their places.
        all.Remove(friend.Ident);
        all.Insert(at < was ? all.IndexOf(others[at]) : all.IndexOf(others[at - 1]) + 1, friend.Ident);
        Order = all;
        return true;
    }

    internal void Restore(List<string>? order) => Order = order is null ? null : Complete(order);

    // Everyone in the Circle once, those the order doesn't know last.
    private List<string> Complete(IEnumerable<string> order) => [.. order.Where(Friends.Contains).Concat(Friends).Distinct()];

    // From a file that was edited by hand.
    internal FriendCircle Repaired(HashSet<string> taken)
    {
        Name = Cut(Name ?? "");
        Icon = string.IsNullOrWhiteSpace(Icon) ? FirstIcon : Icon == Crest ? Crest : WideText.Initial(Icon).ToString();
        Friends = [.. (Friends ?? []).Where(ident => ident is not null && taken.Add(ident))];
        Restore(Order);
        return this;
    }

    public static string Cut(string name) => name.Length <= MaxName ? name : name[..(WideText.Splits(name, MaxName) ? MaxName - 1 : MaxName)];
}
