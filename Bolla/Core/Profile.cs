using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Bolla.Core;

// Crest is the game's 64-bit crest value as 16 hex digits, "" when the company has none.
public sealed record FreeCompany(string Name, string Crest = "");

// Also what the server sends for a player. RelayClient sends the same fields, but leaves out the unset ones.
public sealed class Profile
{
    public const int MaxName = 32, MaxStatus = 80, MaxBio = 500, MaxTags = 8, MaxTag = 24, MaxLinks = 8, MaxLinkName = 32;
    public const uint DefaultColor = 0x57419E;
    public const string Everyone = "everyone", Friends = "friends";
    // The fields that can be shown to friends only, by their names on the wire.
    public static readonly IReadOnlyList<string> Restrictable = ["status", "bio", "tags", "fc", "links"];
    private const uint MaxIcon = 999_999;

    public string Name { get; set; } = "";
    public string Status { get; set; } = "";
    public string Bio { get; set; } = "";
    public List<string> Tags { get; set; } = [];
    public uint Color { get; set; } = DefaultColor; // 0xRRGGBB
    public uint Icon { get; set; }                   // game icon id, 0 = none

    // The rest is unset (null, "" or empty) until the player fills it in. Colours are 0xRRGGBB; null = Bolla's own look.
    public uint? Background { get; set; }
    // What the background fades to at the bottom; null = one colour all the way.
    public uint? BackgroundEnd { get; set; }
    public uint? Panel { get; set; }
    public uint? Text { get; set; }
    // The bubble above the player's head; null = as the accent colour, Color.
    public uint? Bubble { get; set; }
    // Around that bubble while the mouse is on it, and always around the one it opens into; null = as the bubble.
    public uint? Glow { get; set; }
    // The name in the profile, not the one on the bubble; null = as the text.
    public uint? NameColor { get; set; }
    // Their status is not for the bubble above them, only for its preview and the profile. Filled in from the settings when publishing.
    public bool NoBubbleStatus { get; set; }
    // Canonical links only, see PictureLink.
    public string Avatar { get; set; } = "";
    public string Banner { get; set; } = "";
    // Null = the middle, as large as it fits.
    public PictureFrame? AvatarFrame { get; set; }
    public PictureFrame? BannerFrame { get; set; }
    // What is behind the text of the opened bubble, see Pops.
    public string Pattern { get; set; } = "";
    // Only for a background that fills the opened bubble: it is in shades of PatternColour instead of its own colours.
    // The first one's name is from when it had no colour of its own yet.
    public bool PatternInBubbleColour { get; set; }
    public uint? PatternColour { get; set; }
    // Also only for a background: the opened bubble is only as high as its text, and the background's top is cut off, or its bottom.
    public bool ShortBubble { get; set; }
    public bool CropBottom { get; set; }
    // Filled in from the game when publishing, never by hand.
    public FreeCompany? Fc { get; set; }
    public List<Link> Links { get; set; } = [];
    public List<string> FriendsOnly { get; set; } = [];
    public string Audience { get; set; } = Everyone;

    // As it is, for later. Its lists are replaced when something changes, never changed themselves.
    public Profile Copy() => (Profile)MemberwiseClone();

    // Mirrors parseProfile in server/src/validate.ts, so the server never rejects the result for its content.
    public Profile Normalized() => new()
    {
        Name = Clean(Name, MaxName),
        Status = Clean(Status, MaxStatus),
        Bio = Clean(Bio, MaxBio, multiline: true),
        Tags = (Tags ?? []).Select(tag => Clean(tag, MaxTag)).Where(tag => tag.Length > 0).Take(MaxTags).ToList(),
        Color = Color & 0xFFFFFF,
        Icon = Math.Min(Icon, MaxIcon),
        Background = Background & 0xFFFFFF,
        BackgroundEnd = BackgroundEnd & 0xFFFFFF,
        Panel = Panel & 0xFFFFFF,
        Text = Text & 0xFFFFFF,
        Bubble = Bubble & 0xFFFFFF,
        Glow = Glow & 0xFFFFFF,
        NameColor = NameColor & 0xFFFFFF,
        NoBubbleStatus = NoBubbleStatus,
        Avatar = PictureLink.IsCanonical(Avatar) ? Avatar : "",
        Banner = PictureLink.IsCanonical(Banner) ? Banner : "",
        AvatarFrame = PictureFrame.Normalized(AvatarFrame, PictureLink.IsCanonical(Avatar) ? Avatar : ""),
        BannerFrame = PictureFrame.Normalized(BannerFrame, PictureLink.IsCanonical(Banner) ? Banner : ""),
        Pattern = Pops.Normalized(Pattern),
        PatternInBubbleColour = PatternInBubbleColour,
        // Up to 0.2.98 it was the bubble's.
        PatternColour = PatternColour & 0xFFFFFF ?? (PatternInBubbleColour ? Bubble & 0xFFFFFF ?? BubbleColours.For(null, Color & 0xFFFFFF).Fill : null),
        ShortBubble = ShortBubble,
        CropBottom = CropBottom,
        Fc = Normalized(Fc),
        Links = (Links ?? []).Where(link => link is { IsValid: true }).Take(MaxLinks).Select(link => link.Normalized()).ToList(),
        FriendsOnly = Restrictable.Where(field => FriendsOnly?.Contains(field) == true).ToList(),
        Audience = Audience == Friends ? Friends : Everyone,
    };

    // As the server gives it to a friend, or to anyone else near. Null when they get nothing. What is hidden from single friends is still there.
    public Profile? SeenBy(bool friend)
    {
        if (!friend && Audience == Friends) return null;
        var seen = Normalized();
        if (!friend)
        {
            if (seen.FriendsOnly.Contains("status")) seen.Status = "";
            if (seen.FriendsOnly.Contains("bio")) seen.Bio = "";
            if (seen.FriendsOnly.Contains("tags")) seen.Tags = [];
            if (seen.FriendsOnly.Contains("fc")) seen.Fc = null;
            seen.Links = seen.FriendsOnly.Contains("links") ? [] : seen.Links.Where(link => !link.FriendsOnly).ToList();
        }
        return seen;
    }

    internal static FreeCompany? Normalized(FreeCompany? fc)
    {
        var name = Clean(fc?.Name, MaxName);
        if (name.Length == 0) return null;
        return new FreeCompany(name, fc!.Crest is { Length: 16 } crest && crest.All(char.IsAsciiHexDigitLower) ? crest : "");
    }

    internal static string Clean(string? value, int max, bool multiline = false)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (multiline) value = value.Replace("\r\n", "\n");

        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            // U+FEFF: JavaScript's trim() strips it and C#'s doesn't; dropping it keeps a lone one from becoming an empty tag on the server.
            if ((c < 0x20 || c == 0x7F || c == '\uFEFF') && !(multiline && c == '\n')) continue;
            sb.Append(c);
        }

        var s = sb.ToString().Trim();
        if (s.Length <= max) return s;
        var cut = WideText.Splits(s, max) ? max - 1 : max;
        return s[..cut].TrimEnd();
    }
}
