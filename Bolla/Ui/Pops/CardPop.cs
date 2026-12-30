using System;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The pattern or the background of one card.
internal sealed class CardPop
{
    // What a pattern has for itself below the text, to the edge of the card. A background shows more of itself with it.
    private const float Room = 46f;

    private readonly PopScene scene = new();
    private PopPattern? pattern;
    private PopBackground? background;
    private bool own;
    // How much of the background is cut off, in the design's pixels, and whether that is at its bottom.
    private float cropped;
    private bool atBottom;
    private PopText name, second, status;

    // Whether Written is needed.
    public bool FillsCard => background is not null;

    // How much higher it makes the card. Always before the rest, which uses what it finds.
    public float Height(Profile profile)
    {
        pattern = Pops.Pattern(profile.Pattern);
        background = Pops.Background(profile.Pattern);
        own = background is not null && Pops.InItsOwn(background, profile);
        var isShort = background is not null && profile.ShortBubble;
        // A flag shows all of its stripes at any height.
        (cropped, atBottom) = (isShort && !background!.IsFlag ? Room : 0f, profile.CropBottom);
        return (pattern is not null || background is not null) && !isShort ? Room : 0f;
    }

    // Where the card has its texts, in the design's pixels. A background is quiet there.
    public void Written(PopText name, PopText second, PopText status) => (this.name, this.second, this.status) = (Small(name), Small(second), Small(status));

    // In the background's pixels, whose top may be cut off.
    private PopText Small(PopText text)
    {
        if (text == default) return default;
        var above = atBottom ? 0f : cropped;
        return new(text.Left / PopArt.Pixel, (text.Top + above) / PopArt.Pixel, text.Right / PopArt.Pixel, (text.Bottom + above) / PopArt.Pixel);
    }

    // On the surface at min, whose bottom it fills. height: of the open card, in the design's pixels. s: the scale. The light along the surface's edge stays free.
    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, float height, float s, float round, BubbleColours colours, float alpha)
    {
        if (pattern is null && background is null) return;
        var still = Plugin.PluginInterface.UiBuilder.ShouldUseReducedMotion;
        var step = (int)(ImGui.GetTime() * Pops.StepsPerSecond);
        var (from, to) = (min + new Vector2(s), min + size - new Vector2(s));
        if (pattern is not null)
        {
            from.Y = MathF.Max(from.Y, min.Y + size.Y - Room * s);
            PopArt.DrawPattern(dl, from, to, round - s, ImDrawFlags.RoundCornersBottom, pattern, still ? 0 : step, colours.Ink, alpha, PopPattern.Width);
            return;
        }
        // It stands on the lower edge, in the middle. While the card opens there is only room for some of it. One that is cut off is as large as at full height.
        const float edge = 1f / PopArt.Pixel;
        var rows = (int)MathF.Ceiling((height + cropped) / PopArt.Pixel);
        var bottom = atBottom ? rows - cropped / PopArt.Pixel : rows;
        var part = Vector2.Min(size / (PopArt.Pixel * s), new Vector2(PopBackground.Width, height / PopArt.Pixel));
        var left = (PopBackground.Width - part.X) / 2f;
        scene.Draw(dl, from, to, new(background!, Tones(colours), PopBackground.Width, rows, PopArt.Enlarged(PopArt.Pixel * s), still ? Pops.StillStep : step, name, second, status),
            new Vector2(left + edge, bottom - part.Y + edge), new Vector2(left + part.X - edge, bottom - edge), round - s, alpha);
    }

    // The colour as it can be read on the card.
    public uint InkOn(uint colour, BubbleColours colours) => background is null ? Ink.On(colour, colours.Surface) : Ink.On(colour, Tones(colours).Lightest, Tones(colours).Darkest);

    private PopTones Tones(BubbleColours colours) => PopArt.TonesOf(background!, colours, own);
}
