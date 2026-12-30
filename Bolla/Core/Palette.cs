using System;
using System.Linq;

namespace Bolla.Core;

// Window is the top of the background, WindowEnd its bottom; Lightest and Darkest are the extremes of the fade between them. All four are the same without one.
// HeadText and HeadQuiet sit on it; Text, Body and Quiet on Card, or on it when HasCard is false, and on Sidebar; Text also on Selected, Hover, Button and ButtonHover; Logo on Sidebar.
// Every colour of a profile, worked out from the few the player picked. All 0xRRGGBB. With none picked it is the design's own palette.
// Text on its background never drops below MinContrast, whatever the owner chose. Their name, texts and status are written by Ink.
public sealed record Palette(
    uint Window, uint WindowEnd, uint Lightest, uint Darkest, uint Card, uint Sidebar, uint Selected, uint Hover, uint Line, uint Border, uint Button, uint ButtonHover,
    uint HeadText, uint HeadQuiet, uint Text, uint Body, uint Quiet, uint Accent, uint TagText, uint TagFill, uint Field, uint FieldText, uint FieldBorder, uint Logo, bool LogoOnLight, bool HasCard)
{
    public const double MinContrast = 4.5, LogoContrast = 1.8;
    private const uint LightInk = 0xF4F2F8;

    public static readonly Palette Default = new(
        Window: 0xFDFCFE, WindowEnd: 0xFDFCFE, Lightest: 0xFDFCFE, Darkest: 0xFDFCFE, Card: 0xFDFCFE, Sidebar: 0xF6F4F9, Selected: 0xE6E1F1, Hover: 0xECEAF1, Line: 0xE8E5EE, Border: 0xDAD6E2,
        Button: 0xF3F1F7, ButtonHover: 0xE7E3F0, HeadText: 0x1F1C26, HeadQuiet: 0x655F73, Text: 0x1F1C26, Body: 0x38333F, Quiet: 0x655F73, Accent: 0x57419E, TagText: 0x57419E,
        TagFill: 0xEFEBF8, Field: 0xFFFFFF, FieldText: 0x1F1C26, FieldBorder: 0xCFC9DC, Logo: 0xBAAFFD, LogoOnLight: true, HasCard: false);

    public bool Fades => Window != WindowEnd;

    // The colour as it can be read on the window's background, and on the card or whatever is there instead.
    public uint OnWindow(uint color) => Readable(color, Lightest, Darkest);
    public uint OnCard(uint color) => HasCard ? Readable(color, Card) : OnWindow(color);

    public static Palette For(Profile profile)
    {
        var accent = profile.Color;
        if (profile.Background is null && profile.BackgroundEnd is null && profile.Panel is null && profile.Text is null)
        {
            if (accent == Profile.DefaultColor) return Default;
            var fill = Mix(Default.Window, accent, 0.12);
            return Default with { Accent = accent, TagFill = fill, TagText = Readable(accent, fill), Logo = Soft(accent, Default.Sidebar) };
        }

        var window = profile.Background ?? Default.Window;
        var (end, ink) = (window, Ink(window));
        if (profile.BackgroundEnd is { } picked && picked != window) (window, end, ink) = Fade(window, picked);
        var (lightest, darkest) = (Luminance(window) > Luminance(end) ? window : end, DarkestOf(window, end));
        // Stands for the whole fade where a single colour is needed.
        var middle = Mix(window, end, 0.5);
        var card = profile.Panel ?? middle;
        var (cardLightest, cardDarkest) = profile.Panel is null ? (lightest, darkest) : (card, card);
        var headText = Readable(profile.Text ?? ink, lightest, darkest);
        var text = Readable(profile.Text ?? (profile.Panel is null ? ink : Ink(card)), cardLightest, cardDarkest);
        var field = Luminance(card) > 0.4 ? Mix(card, 0xFFFFFF, 0.6) : Mix(card, 0x000000, 0.25);
        var tagFill = Mix(card, accent, 0.18);
        var body = Readable(Mix(text, card, 0.10), cardLightest, cardDarkest);
        var quiet = Readable(Mix(text, card, 0.32), cardLightest, cardDarkest);
        var sidebar = profile.Panel ?? Shade(middle, text, 0.03, text, body, quiet);
        var onLight = Luminance(text) < Luminance(sidebar);
        return new Palette(
            Window: window, WindowEnd: end, Lightest: lightest, Darkest: darkest, Card: card, Sidebar: sidebar, Selected: Shade(card, text, 0.12, text), Hover: Shade(card, text, 0.08, text),
            Line: Mix(card, text, 0.10), Border: Mix(middle, headText, 0.18), Button: Shade(card, text, 0.06, text), ButtonHover: Shade(card, text, 0.12, text),
            HeadText: headText, HeadQuiet: Readable(Mix(headText, middle, 0.32), lightest, darkest), Text: text, Body: body, Quiet: quiet, Accent: accent,
            TagText: Readable(accent, tagFill), TagFill: tagFill,
            Field: field, FieldText: Readable(text, field), FieldBorder: Mix(card, text, 0.25), Logo: onLight ? Soft(accent, sidebar) : Readable(accent, sidebar), LogoOnLight: onLight, HasCard: profile.Panel is not null);
    }

    // For what is on a card of its own, one of several on the page: a shade apart from what they lie on, and all text on it can still be read.
    public Palette OnGroup()
    {
        var group = HasCard ? Shade(Card, Mix(Text, Accent, 0.35), 0.06, Text, Body, Quiet) : Sidebar;
        return this with
        {
            Card = group, HasCard = true, Line = Mix(group, Text, 0.08), Button = Tinted(0.13), ButtonHover = Tinted(0.21),
        };
        uint Tinted(double amount) => Mix(group, Accent, amount) is var tint && Contrast(Text, tint) >= MinContrast ? tint : Shade(group, Text, amount * 0.7, Text);
    }

    // A flat, pale square on the card and the icon in it, both of one hue.
    public (uint Fill, uint Ink) Tint(uint hue)
    {
        hue = Readable(hue, Card);
        var fill = Mix(Card, hue, 0.13);
        return (fill, Readable(hue, fill));
    }

    // The two colours of a fade with either light or dark text on all of it: whichever needs them changed least.
    private static (uint Top, uint End, uint Ink) Fade(uint top, uint end)
    {
        var (darker, darkened) = Fade(top, end, LightInk, 0x000000);
        var (lighter, lightened) = Fade(top, end, Default.Text, 0xFFFFFF);
        return darkened <= lightened ? (darker.Top, darker.End, LightInk) : (lighter.Top, lighter.End, Default.Text);
    }

    private static ((uint Top, uint End) Colors, int Steps) Fade(uint top, uint end, uint ink, uint towards)
    {
        var (a, b) = (top, end);
        for (var step = 1; ; step++)
        {
            var (aReadable, bReadable) = (Contrast(ink, a) >= MinContrast, Contrast(ink, b) >= MinContrast);
            if (aReadable && bReadable && Contrast(ink, DarkestOf(a, b)) >= MinContrast) return ((a, b), step);
            // One that is fine already stays as it was picked, unless it is the way between the two that is too dark.
            if (!aReadable || bReadable) a = Mix(top, towards, step / 100.0);
            if (!bReadable || aReadable) b = Mix(end, towards, step / 100.0);
        }
    }

    // Halfway between two colours it can be darker than at either end, but never lighter.
    private static uint DarkestOf(uint from, uint to)
    {
        var darkest = from;
        if (from == to) return darkest;
        const int steps = 32;
        for (var step = 1; step <= steps; step++)
        {
            var mixed = Mix(from, to, step / (double)steps);
            if (Luminance(mixed) < Luminance(darkest)) darkest = mixed;
        }
        return darkest;
    }

    // The surface a step towards its text, or away from it, or as it is: the first on which everything written there can still be read.
    private static uint Shade(uint surface, uint text, double amount, params ReadOnlySpan<uint> written)
    {
        var towards = Mix(surface, text, amount);
        if (AllReadable(written, towards)) return towards;
        var away = Mix(surface, Luminance(text) > Luminance(surface) ? 0x000000u : 0xFFFFFFu, amount);
        return AllReadable(written, away) ? away : surface;
    }

    private static bool AllReadable(ReadOnlySpan<uint> colors, uint background)
    {
        foreach (var color in colors)
        {
            if (Contrast(color, background) < MinContrast) return false;
        }
        return true;
    }

    private static uint Ink(uint background) => Luminance(background) > 0.4 ? Default.Text : LightInk;

    public static double Contrast(uint a, uint b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    // The colour itself when it can be read on the background, otherwise the nearest step towards black or white that can.
    public static uint Readable(uint color, uint background) => Readable(color, background, background);

    // The same on everything between a light and a dark background, which leave room for black or for white text.
    private static uint Readable(uint color, uint light, uint dark)
    {
        if (Contrast(color, light) >= MinContrast && Contrast(color, dark) >= MinContrast) return color;
        // Whichever end contrasts more; one of the two always reaches 4.5.
        var end = Contrast(0x000000, dark) >= Contrast(0xFFFFFF, light) ? 0x000000u : 0xFFFFFFu;
        for (var step = 1; step < 20; step++)
        {
            var mixed = Mix(color, end, step / 20.0);
            if (Contrast(mixed, light) >= MinContrast && Contrast(mixed, dark) >= MinContrast) return mixed;
        }
        return end;
    }

    // The accent for the logo on a light surface: of the same hue, but only as dark as the logo needs. Dark letters look out of place on a pastel.
    private static uint Soft(uint accent, uint surface)
    {
        var (chroma, hue) = Oklch.Of(accent);
        var (dark, light) = (0.0, 1.0);
        for (var step = 0; step < 10; step++)
        {
            var middle = (dark + light) / 2;
            if ((Luminance(surface) + 0.05) / (Luminance(Oklch.Colour(middle, chroma, hue)) + 0.05) >= LogoContrast) dark = middle;
            else light = middle;
        }
        return Oklch.Colour(dark, chroma, hue);
    }

    public static uint Mix(uint from, uint to, double amount)
    {
        uint Channel(int shift) => (uint)Math.Round((from >> shift & 0xFF) * (1 - amount) + (to >> shift & 0xFF) * amount) << shift;
        return Channel(16) | Channel(8) | Channel(0);
    }

    private static double Luminance(uint rgb) =>
        0.2126 * Linear(rgb >> 16 & 0xFF) + 0.7152 * Linear(rgb >> 8 & 0xFF) + 0.0722 * Linear(rgb & 0xFF);

    // Worked out once: a theme with a fade needs thousands of these, and the editor makes one in every frame while a colour is dragged.
    private static readonly double[] LinearOf = [.. Enumerable.Range(0, 256).Select(channel =>
    {
        var v = channel / 255.0;
        return v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
    })];

    internal static double Linear(uint channel) => LinearOf[channel];
}
