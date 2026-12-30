using System;
using System.Collections.Generic;
using System.Linq;

namespace Bolla.Core;

// How a profile and its bubble look, without pictures and texts: its colours, and the Pop with all that belongs to it. As in Profile.
public readonly record struct Look(Theme Theme, uint? Bubble, uint? Glow, string Pattern, bool PatternInBubbleColour, uint? PatternColour, bool ShortBubble, bool CropBottom)
{
    public static Look Of(Profile p) => new(Theme.Of(p), p.Bubble, p.Glow, p.Pattern, p.PatternInBubbleColour, p.PatternColour, p.ShortBubble, p.CropBottom);

    public void ApplyTo(Profile p)
    {
        Theme.ApplyTo(p);
        (p.Bubble, p.Glow, p.Pattern, p.PatternInBubbleColour, p.PatternColour, p.ShortBubble, p.CropBottom) = (Bubble, Glow, Pattern, PatternInBubbleColour, PatternColour, ShortBubble, CropBottom);
    }

    // From a file that was edited by hand.
    internal Look Repaired()
    {
        var profile = new Profile();
        ApplyTo(profile);
        return Of(profile.Normalized());
    }
}

// A look the player keeps under a name, to put it on again. On this PC only.
public sealed record Preset(string Name, Look Look)
{
    public const int Most = 5, MaxName = FriendCircle.MaxName;

    // For one the player gave no name: the lowest number that is free.
    public static string FreeName(IEnumerable<Preset> others)
    {
        var taken = others.Select(preset => preset.Name).ToHashSet();
        for (var i = 1; ; i++)
        {
            if (!taken.Contains($"Preset {i}")) return $"Preset {i}";
        }
    }

    // As they are kept: each with a name.
    internal static List<Preset> Repaired(IEnumerable<Preset?>? presets)
    {
        var kept = (presets ?? []).OfType<Preset>().Take(Most).Select(preset => new Preset(Profile.Clean(preset.Name, MaxName), preset.Look.Repaired())).ToList();
        for (var i = 0; i < kept.Count; i++)
        {
            if (kept[i].Name.Length == 0) kept[i] = kept[i] with { Name = FreeName(kept) };
        }
        return kept;
    }
}
