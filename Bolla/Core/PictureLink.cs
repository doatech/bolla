using System;
using System.Text.RegularExpressions;

namespace Bolla.Core;

// Where a picture is shown, which decides how large it has to be.
public enum PictureUse { Bubble, Portrait, Banner }

// Profile pictures live on Discord or Postimages; a profile only carries the link. Only these exact shapes are ever stored or fetched,
// so a profile cannot make its viewers' PCs talk to a server its owner controls. The server checks the same patterns.
public static partial class PictureLink
{
    [GeneratedRegex(@"\Ahttps://cdn\.discordapp\.com/(?:(?:avatars|banners)/[0-9]{15,20}|guilds/[0-9]{15,20}/users/[0-9]{15,20}/(?:avatars|banners))/(?:a_)?[0-9a-f]{32}\.png\z")]
    private static partial Regex Discord();

    // Postimages finds a picture by its code alone and ignores the name after it. The one players paste is their file's, often with a date
    // or a character's name in it, so it is replaced.
    [GeneratedRegex(@"\Ahttps://i\.postimg\.cc/[A-Za-z0-9]{8}/picture\.png\z")]
    private static partial Regex Postimages();

    [GeneratedRegex(@"\A(?:https?://)?(?:cdn\.discordapp\.com|media\.discordapp\.net)(/(?:(?:avatars|banners)/[0-9]{15,20}|guilds/[0-9]{15,20}/users/[0-9]{15,20}/(?:avatars|banners))/(?:a_)?[0-9a-f]{32})(?:\.[a-z0-9]{3,4})?(?:\?.*)?\z", RegexOptions.IgnoreCase)]
    private static partial Regex PastedDiscord();

    [GeneratedRegex(@"\A(?:https?://)?i\.postimg\.cc/([A-Za-z0-9]{8})/[^/?#]+(?:\?.*)?\z", RegexOptions.IgnoreCase)]
    private static partial Regex PastedPostimages();

    public static bool IsCanonical(string? link) => link is not null && (Discord().IsMatch(link) || Postimages().IsMatch(link));

    // Null with a problem to show when the pasted text is not a link we accept.
    public static string? Parse(string pasted, out string? problem)
    {
        problem = null;
        var text = pasted.Trim();
        if (PastedDiscord().Match(text) is { Success: true } discord) return $"https://cdn.discordapp.com{discord.Groups[1].Value.ToLowerInvariant()}.png";
        if (PastedPostimages().Match(text) is { Success: true } postimages)
        {
            // Ignoring case, the pattern also takes a few letters outside ASCII (the Kelvin sign for k).
            var link = $"https://i.postimg.cc/{postimages.Groups[1].Value}/picture.png";
            if (IsCanonical(link)) return link;
        }
        problem = text.Contains("discordapp", StringComparison.OrdinalIgnoreCase) && text.Contains("/attachments/", StringComparison.OrdinalIgnoreCase)
            ? "Picture links from Discord chats stop working after a while, so Bolla doesn't accept them. Upload the picture to Postimages instead and paste the \"Direct link\" from there."
            : text.Contains("postimg.cc/", StringComparison.OrdinalIgnoreCase)
                ? "Bolla can't use this Postimages link, because it needs the one called \"Direct link\"."
                : "Bolla can't use this link for a picture, so use a link to a Discord avatar or banner, or the \"Direct link\" from Postimages.";
        return null;
    }

    // What is really downloaded: from Discord a still picture at the size it is shown at. Postimages has only one size, usually up to 1280 pixels.
    // zoom: how many times larger than its frame the picture is, 0 when it has no frame of its own.
    public static string FetchUrl(string canonical, PictureUse use, int zoom = 0)
    {
        if (Postimages().IsMatch(canonical)) return canonical;
        if (Discord().IsMatch(canonical)) return $"{canonical}?size={use switch { PictureUse.Bubble when zoom < 2 => 128, PictureUse.Portrait when zoom < 2 => 256, PictureUse.Bubble when zoom == 2 => 256, PictureUse.Bubble or PictureUse.Portrait => 512, _ => 1024 }}";
        throw new ArgumentException("not a canonical picture link", nameof(canonical));
    }
}
