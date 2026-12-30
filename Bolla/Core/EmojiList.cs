using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Bolla.Core;

public sealed record Emoji(string Text, string Words)
{
    public string Name => Words.Split(',')[0];

    // Every word of the search, at least the beginning of it.
    public bool Fits(string search) => search.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word => $" {Words}".Contains($" {word}"));
}

// Icon: the emoji that stands for all of them.
public sealed record EmojiGroup(string Icon, string Name, IReadOnlyList<Emoji> All);

// The emoji to pick from, in the order everyone knows from their phone.
public static class EmojiList
{
    // "# 🍕 Food and drink" starts a group; every other line is an emoji, a space, its name and more words to find it by.
    public static IReadOnlyList<EmojiGroup> Read(TextReader file)
    {
        var groups = new List<EmojiGroup>();
        while (file.ReadLine() is { } line)
        {
            var parts = line.Split(' ', 3);
            if (parts is ["#", var icon, var name]) groups.Add(new EmojiGroup(icon, name, new List<Emoji>()));
            else if (parts.Length > 1 && groups.Count > 0) ((List<Emoji>)groups[^1].All).Add(new Emoji(parts[0], line[(parts[0].Length + 1)..]));
        }
        return groups;
    }

    // Those with every word of the search, at least the beginning of it. Names first.
    public static IReadOnlyList<Emoji> Find(IEnumerable<EmojiGroup> groups, string search)
    {
        var wanted = search.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return groups.SelectMany(group => group.All).Where(emoji => wanted.All(word => $" {emoji.Words}".Contains($" {word}")))
            .OrderBy(emoji => wanted.All(word => $" {emoji.Name}".Contains($" {word}")) ? 0 : 1).ToList();
    }
}
