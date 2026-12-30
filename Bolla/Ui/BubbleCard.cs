using System;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;

namespace Bolla.Ui;

// What a bubble opens into after a click, or while the mouse is on it if the player wants that. In its place, with the status, and in its colour unless a background brings another.
internal sealed class BubbleCard
{
    public const float PictureSize = 48f;
    private const float Width = 276f, Pad = 10f, TextLeft = 18f, Right = 16f, Round = 28f, NameLeft = Pad + PictureSize + 12f, NameLine = 21f, StatusLine = 21f, CrestSize = 18f, CrestRoom = CrestSize + 5f;
    // The icon stands on the picture's edge at its lower right, with nothing behind it.
    private const float BadgeAt = Pad + PictureSize - 6f;

    // As many lines as the longest name and status take in ordinary letters, Japanese ones too.
    private readonly WrappedText title = new() { MaxLines = 4 }, status = new() { MaxLines = 6 };

    private readonly CardPop pop = new();

    private float titleHeight, statusHeight, popHeight, head;
    private bool second, covered;
    // Of their Free Company, "" for none.
    private string crest = "";

    // In screen pixels. Always before Draw, which uses what it finds.
    public Vector2 Measure(string name, string characterName, Profile profile, FreeCompany? company)
    {
        (title.Text, status.Text, second) = (name, profile.Status, name != characterName);
        covered = ScreenshotMode.Covers(name, characterName);
        if (covered) title.Text = " ";
        // Only for its scale: there is no window yet to draw in.
        var c = new Canvas(default, Vector2.Zero, Palette.Default, Fonts.CardName.Zoom);
        crest = company is not null && CrestArt.TryGet(company.Crest, CrestSize * c.S, out _) ? company.Crest : "";
        titleHeight = title.Height(c, Fonts.CardName, Width - TitleLeft - Right, NameLine);
        head = MathF.Max(PictureSize, titleHeight + (second ? 19f : 0f));
        statusHeight = status.Height(c, Fonts.CardText, Width - TextLeft - Right, StatusLine);
        popHeight = pop.Height(profile);
        if (pop.FillsCard)
        {
            pop.Written(new(TitleLeft, TitleTop, TitleLeft + title.LongestLine(Fonts.CardName) / c.S, TitleTop + titleHeight),
                second ? new(NameLeft, TitleTop + titleHeight, NameLeft + SecondWidth(c, characterName), TitleTop + titleHeight + 19f) : default,
                statusHeight > 0f ? new(TextLeft, StatusTop, TextLeft + status.LongestLine(Fonts.CardText) / c.S, StatusTop + statusHeight) : default);
        }
        return new Vector2(Width, Height) * c.S;
    }

    private float Height => Pad + head + (statusHeight > 0f ? 9f + statusHeight + 12f : Pad) + popHeight;

    // glow: the colour around it. state: one of SocialStates. opacity: that of the bubbles, as in BubbleColours.
    public void Draw(ImDrawListPtr dl, Vector2 at, string name, string characterName, Profile profile, IDalamudTextureWrap? picture, BubbleColours colours, uint glow, float opacity, string state)
    {
        var c = On(dl, at, colours, opacity);
        Bubble.Shine(c, Width, Height, Round, glow, opacity, 1f);
        Bubble.Surface(c, Width, Height, Round, colours.Fill, BubbleColours.OfCard(opacity));
        pop.Draw(dl, at, new Vector2(Width, Height) * c.S, Height, c.S, Round * c.S, colours, BubbleColours.OfCard(opacity));
        DrawPicture(c, name, profile, picture, colours);
        DrawBadge(c, state);
        DrawTitle(c, colours);
        DrawSecond(c, characterName, colours);
        DrawCrest(c);
        DrawStatus(c, colours, state);
    }

    // On its way between the bubble and the card: what both have moves from one place to the other, the rest appears.
    // Everything is drawn as on the open card and then changed, so it ends up exactly there.
    public void DrawOpening(ImDrawListPtr dl, Vector2 at, in Bubble.Start bubble, CardLook look, string name, string characterName, Profile profile, IDalamudTextureWrap? picture, BubbleColours colours, uint glow, float opacity, string state)
    {
        var (all, grown) = (dl.VtxBuffer.Size, look.Grown);
        // On the way, the bubble's colours turn into the card's.
        var way = Math.Clamp(grown, 0f, 1f);
        var between = bubble.Colours == colours ? colours : new BubbleColours(Palette.Mix(bubble.Colours.Fill, colours.Fill, way), way < 0.5f ? bubble.Colours.Ink : colours.Ink);
        var c = On(dl, at, between, opacity);
        var (min, size) = Shape(bubble.Pos, bubble.Size, at, new Vector2(Width, Height) * c.S, grown);
        var s = float.Lerp(bubble.Scale, c.S, grown);
        var round = float.Lerp(bubble.Round, Round * c.S, grown);
        var surface = new Canvas(dl, min, Palette.Default, s / ImGuiHelpers.GlobalScale);
        Bubble.Shine(surface, size.X / s, size.Y / s, round / s, glow, opacity, float.Lerp(bubble.Shine, 1f, way));
        Bubble.Surface(surface, size.X / s, size.Y / s, round / s, between.Fill,
            float.Lerp(opacity, BubbleColours.OfCard(opacity), way), bubble.Look.Glow * MathF.Max(0f, 1f - grown));
        pop.Draw(dl, min, size, Height, s, round, colours, BubbleColours.OfCard(opacity) * look.Rest);

        var first = dl.VtxBuffer.Size;
        DrawPicture(c, name, profile, picture, between);
        var badge = dl.VtxBuffer.Size;
        DrawBadge(c, state);
        var badgeAt = c.At(BadgeAt, BadgeTop);
        Bubble.Move(dl, badge, badgeAt, badgeAt, look.Rest);
        Bubble.Fade(dl, badge, look.Rest);
        var centre = c.At(Pad + PictureSize / 2f, Middle);
        Bubble.Move(dl, first, centre, Vector2.Lerp(bubble.PictureCentre, centre, grown), float.Lerp(bubble.PictureRadius / (PictureSize / 2f * c.S), 1f, grown));

        // The bubble may cut a name that the card breaks into lines, so one takes over from the other on the way.
        first = dl.VtxBuffer.Size;
        var titleAt = c.At(TitleLeft, TitleTop + (NameLine - 1f) / 2f);
        var nameAt = Vector2.Lerp(bubble.NameAt, titleAt, grown);
        var letters = float.Lerp(bubble.Letters.Size * bubble.Look.Size, Fonts.CardName.Size, grown);
        if (grown < 0.6f) bubble.WriteName(dl, c.Outline, nameAt, letters, bubble.Look.Name * MathF.Min(1f, (0.6f - grown) / 0.4f));
        var title = dl.VtxBuffer.Size;
        DrawTitle(c, colours);
        Bubble.Fade(dl, title, MathF.Min(1f, grown / 0.4f) * float.Lerp(bubble.Look.Name, 1f, MathF.Min(1f, grown)));
        var rest = dl.VtxBuffer.Size;
        DrawSecond(c, characterName, colours);
        DrawCrest(c);
        Bubble.Fade(dl, rest, look.Rest);
        Bubble.Move(dl, title, titleAt, nameAt, letters / Fonts.CardName.Size);
        rest = dl.VtxBuffer.Size;
        DrawStatus(c, colours, state);
        Bubble.Fade(dl, rest, look.Rest);
        // Stays under the picture, so it comes out of the lower edge.
        Bubble.Move(dl, rest, at, min, 1f);
        Bubble.Within(dl, first, min, min + size, s);
        Bubble.Fade(dl, all, bubble.Look.Alpha);
    }

    // Where the edge is on the way from the bubble to the card.
    public static (Vector2 Min, Vector2 Size) Shape(Vector2 bubble, Vector2 bubbleSize, Vector2 at, Vector2 size, float grown) =>
        (Vector2.Lerp(bubble, at, grown), Vector2.Lerp(bubbleSize, size, grown));

    private static Canvas On(ImDrawListPtr dl, Vector2 at, BubbleColours colours, float opacity) =>
        new(dl, at, Palette.Default, Fonts.CardName.Zoom) { Outline = Bubble.OutlineOf(colours, opacity) };

    private float Middle => Pad + head / 2f;
    private float BadgeTop => Middle + PictureSize / 2f - 6f;
    private float TitleLeft => second || crest.Length == 0 ? NameLeft : NameLeft + CrestRoom;
    private float StatusTop => Pad + head + 9f;
    private float TitleTop => Pad + (head - titleHeight - (second ? 19f : 0f)) / 2f;

    private void DrawPicture(in Canvas c, string name, Profile profile, IDalamudTextureWrap? picture, BubbleColours colours) =>
        Widgets.Avatar(c.Dl, c.At(Pad + PictureSize / 2f, Middle), PictureSize / 2f * c.S, profile, covered ? "" : name, picture, Fonts.Name, colours.Ink, colours.Fill);

    private void DrawBadge(in Canvas c, string state) => c.Presence(state, BadgeAt - 9f, BadgeTop - 9f);

    private void DrawTitle(in Canvas c, BubbleColours colours)
    {
        if (covered) c.Cover(TitleLeft, TitleTop, NameLine, 110f, 13f, colours.Ink);
        else title.Draw(c, Fonts.CardName, TitleLeft, TitleTop, Width - TitleLeft - Right, NameLine, colours.Ink);
    }

    // The character's own name, under a nickname.
    private void DrawSecond(in Canvas c, string characterName, BubbleColours colours)
    {
        if (!second) return;
        var (x, y) = (crest.Length > 0 ? NameLeft + CrestRoom : NameLeft, TitleTop + titleHeight);
        if (ScreenshotMode.On) c.Cover(x, y, 19f, 96f, 11f, colours.Ink);
        else c.TextFit(Fonts.CardText, x, y, 19f, colours.Ink, characterName, Width - x - Right);
    }

    private float SecondWidth(in Canvas c, string characterName) => MathF.Min((crest.Length > 0 ? CrestRoom : 0f) + c.Width(Fonts.CardText, characterName), Width - NameLeft - Right);

    // In front of the character's own name, on whichever line that is.
    private void DrawCrest(in Canvas c)
    {
        var (y, lineHeight) = second ? (TitleTop + titleHeight, 19f) : (TitleTop, NameLine);
        if (!CrestArt.TryGet(crest, CrestSize * c.S, out var art) || art is null) return;
        var min = c.At(NameLeft, y + (lineHeight - CrestSize) / 2f);
        c.Dl.AddImage(art.Handle, min, min + new Vector2(CrestSize * c.S));
    }

    private void DrawStatus(in Canvas c, BubbleColours colours, string state)
    {
        if (statusHeight > 0f) status.Draw(c, Fonts.CardText, TextLeft, StatusTop, Width - TextLeft - Right, StatusLine, pop.InkOn(StatusColour.Of(state), colours));
    }
}
