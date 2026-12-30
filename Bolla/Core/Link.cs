using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Bolla.Core;

// A connection: which site, and the name there. The address is always built from a site we know, so a click can't take a viewer
// to a page of the owner's choosing. The exception is Other, where Handle is the whole address: Bolla shows it and asks before it opens.
public sealed partial record Link(string Kind, string Handle)
{
    public const int MaxHiddenFrom = 30;
    public const string Other = "other", Spotify = "spotify";

    // What the owner calls it, for sites where the handle doesn't say (LinkSite.TakesName). Goes and stays with the handle.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; init; }
    // The server gives it to friends alone. Only the owner sees that this is on.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool FriendsOnly { get; init; }
    // By ident: friends who don't get it all the same. Replaced, never mutated in place: the relay thread reads it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? HiddenFrom { get; init; }
    // The profile shows the name as text only: a click neither opens nor copies it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool NoButton { get; init; }

    [JsonIgnore]
    public bool IsValid => Kind is not null && Handle is not null && KindPattern().IsMatch(Kind)
        && (Kind == Other ? WebAddress.IsCanonical(Handle) && Profile.Clean(Name, Profile.MaxLinkName).Length > 0
            : HandlePattern().IsMatch(Handle) || Kind == "discord" && DottedPattern().IsMatch(Handle));

    public bool IsHiddenFrom(string ident) => HiddenFrom?.Contains(ident) == true;

    public Link Hide(string ident, bool hide)
    {
        var others = (HiddenFrom ?? []).Where(other => other != ident);
        return this with { HiddenFrom = hide ? [.. others, ident] : [.. others] };
    }

    // As the server accepts it.
    internal Link Normalized() => this with
    {
        Name = Profile.Clean(Name, Profile.MaxLinkName) is { Length: > 0 } name ? name : null,
        HiddenFrom = HiddenFrom?.Where(Ident.IsValid).Distinct().Take(MaxHiddenFrom).ToList() is { Count: > 0 } idents ? idents : null,
    };

    [GeneratedRegex(@"\A[a-z]{1,16}\z")] private static partial Regex KindPattern();
    [GeneratedRegex(@"\A[A-Za-z0-9_][A-Za-z0-9_.-]{0,63}\z")] private static partial Regex HandlePattern();
    // Discord alone lets a name start with a dot. It never becomes part of an address: only an ID does.
    [GeneratedRegex(@"\A\.[A-Za-z0-9_][A-Za-z0-9_.-]{0,62}\z")] private static partial Regex DottedPattern();
}

// Url is what a click opens (null: nothing to open, the handle is copied instead).
// TakesName: the player types what to call it as well.
public sealed record LinkSite(string Kind, string Name, string Example, string? UrlFormat, params string[] Hosts)
{
    public static readonly IReadOnlyList<LinkSite> All =
    [
        new("discord", "Discord", "Name or link", null, "discord.com", "discordapp.com"),
        new("instagram", "Instagram", "Name or link", "https://www.instagram.com/{0}", "instagram.com"),
        new("kofi", "Ko-fi", "Name or link", "https://ko-fi.com/{0}", "ko-fi.com"),
        new("twitch", "Twitch", "Name or link", "https://www.twitch.tv/{0}", "twitch.tv"),
        new("x", "X", "Name or link", "https://x.com/{0}", "x.com", "twitter.com"),
        new("bluesky", "Bluesky", "Name or link", "https://bsky.app/profile/{0}", "bsky.app"),
        new("youtube", "YouTube", "Name or link", "https://www.youtube.com/@{0}", "youtube.com"),
        new("carrd", "Carrd", "Name or link", "https://{0}.carrd.co", "carrd.co"),
        new(Link.Spotify, "Spotify", "Link to your profile", "https://open.spotify.com/user/{0}", "open.spotify.com"),
        new(Link.Other, "Other", "https://", null),
    ];

    public bool TakesName => Kind is Link.Spotify or Link.Other;

    // Also asked while drawing, so nothing is allocated.
    public static LinkSite? Of(Link link)
    {
        for (var i = 0; i < All.Count; i++)
        {
            if (All[i].Kind == link.Kind) return All[i];
        }
        return null;
    }

    // What stands for it in a list. The ID in a Spotify link says nothing.
    public static string Label(Link link) => Of(link) is not { TakesName: true } site ? link.Handle : link.Name is { Length: > 0 } name ? name : site.Name;

    public string? Url(string handle) => Kind switch
    {
        Link.Other => handle,
        "discord" => IsDiscordId(handle) ? $"https://discord.com/users/{handle}" : null,
        "carrd" when !IsHostName(handle) => null,
        _ => string.Format(UrlFormat!, handle),
    };

    // What the player edits: Parse makes the same handle of it again.
    public string ToEdit(string handle) => Kind == Link.Spotify ? Url(handle)! : handle;

    // Why these can't be used, null when they can.
    public string? Problem(string input, string name)
    {
        if (TakesName && name.Trim().Length > Profile.MaxLinkName) return $"The name can have {Profile.MaxLinkName} letters.";
        if (Kind == Link.Other && Profile.Clean(name, Profile.MaxLinkName).Length == 0) return "Give it a name.";
        if (Parse(input) is not null) return null;
        return Kind switch
        {
            Link.Other when WebAddress.Parse(input, out var tooLong) is null && tooLong => "This link is too long for Bolla.",
            Link.Other when input.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase) => "Bolla can't use this address, so enter a normal web address without a port or an IP address.",
            Link.Other => "Enter a web address that starts with https://",
            Link.Spotify => "This needs the link to your Spotify profile.",
            _ => $"Enter your {Name} name or the link to your {Name} profile.",
        };
    }

    // The connection a pasted address stands for, with its site. Link is null for something on a known site that is no profile. Nothing for what isn't an address.
    public static (LinkSite Site, Link? Link)? OfAddress(string input)
    {
        var text = input.Trim();
        var scheme = text.IndexOf("://", StringComparison.Ordinal);
        var bare = scheme < 0 ? text : text[(scheme + 3)..];
        var end = bare.IndexOfAny(['/', '?', '#']);
        var host = (end < 0 ? bare : bare[..end]).ToLowerInvariant();
        if (!host.Contains('.')) return null;
        foreach (var site in All)
        {
            if (site.IsHost(host)) return (site, site.Parse(text));
        }
        // Not without the scheme: a name can have a dot in it.
        return scheme >= 0 && All[^1].Parse(text) is { } other ? (All[^1], other) : null;
    }

    private bool IsHost(string host) => Kind == "carrd" && host.EndsWith(".carrd.co", StringComparison.Ordinal)
        || Hosts.Any(h => host == h || host == "www." + h || host == "m." + h);

    // Takes a plain name, @name or the address of a profile page. Null when it is none of those. The name of an Other still has to be added.
    public Link? Parse(string input)
    {
        var text = input.Trim();
        if (text.Length == 0) return null;
        if (Kind == Link.Other) return WebAddress.Parse(text, out _) is { } address ? new Link(Kind, address) : null;
        var bare = text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? text[8..]
            : text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? text[7..] : text;
        var end = bare.IndexOfAny(['?', '#']);
        if (end >= 0) bare = bare[..end];
        var parts = bare.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var host = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";
        string? handle;
        if (Kind == "carrd" && host.EndsWith(".carrd.co", StringComparison.Ordinal)) handle = host == "www.carrd.co" ? null : host[..^".carrd.co".Length];
        else if (IsHost(host)) handle = FromPath(parts);
        // The name someone has on Spotify is not the one in the address: taken for that, it would open the profile of someone else.
        else handle = parts.Length == 1 && bare.Length == text.Length && Kind != Link.Spotify ? text : null;
        handle = handle?.TrimStart('@') ?? "";
        if (Kind == "carrd" && !IsHostName(handle)) return null;
        if (Kind == "bluesky" && handle.Length > 0 && !handle.Contains('.')) handle += ".bsky.social";
        var link = new Link(Kind, handle);
        return link.IsValid ? link : null;
    }

    // Null for a link to something else on the site, such as a post; its first part would pass for a name.
    private string? FromPath(string[] parts) => Kind switch
    {
        "discord" => parts.Length > 2 && parts[1] == "users" && IsDiscordId(parts[2]) ? parts[2] : null,
        "bluesky" => parts.Length > 2 && parts[1] == "profile" ? parts[2] : null,
        "youtube" => parts.Length > 1 && parts[1].StartsWith('@') ? parts[1] : null,
        "carrd" => null,
        // Some links have a language first. With more behind the name it is a playlist.
        Link.Spotify => parts is [_, "user", _] or [_, ['i', 'n', 't', 'l', '-', ..], "user", _] ? parts[^1] : null,
        _ => parts.Length > 1 && !NotNames.Contains(parts[1]) ? parts[1] : null,
    };

    private static readonly HashSet<string> NotNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "p", "reel", "reels", "stories", "explore", "tv", // Instagram
        "i", "home", "intent", "share", "search", "hashtag", // X
        "s", "shop", "videos", "directory", // Ko-fi, Twitch
    };

    // On Carrd the name is part of the address's host, where less is allowed.
    private static bool IsHostName(string handle) =>
        handle.Length is > 0 and <= 63 && handle[0] != '-' && handle[^1] != '-' && handle.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    private static bool IsDiscordId(string handle) => handle.Length is >= 15 and <= 20 && handle.All(char.IsAsciiDigit);
}
