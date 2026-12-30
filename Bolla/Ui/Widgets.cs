using System;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;

namespace Bolla.Ui;

// Profile text comes from other players via the server: draw it only with TextUnformatted / AddText,
// never as a format string, widget label or ID (labels parse ## and ###).
internal static class Widgets
{
    // displayName: "" when it must not be seen, not even its first letter.
    // back and ink: the colours of the circle and the letter for someone without a picture, 0xRRGGBB.
    public static void Avatar(ImDrawListPtr dl, Vector2 center, float radius, Profile profile, string displayName, IDalamudTextureWrap? picture, Face letters,
        uint back, uint ink)
    {
        var r = new Vector2(radius, radius);
        if (picture is not null)
        {
            var (uv0, uv1) = PictureFrame.Part(picture.Size, r, profile.AvatarFrame);
            dl.AddImageRounded(picture.Handle, center - r, center + r, uv0, uv1, 0xFFFFFFFF, radius);
            return;
        }

        dl.AddCircleFilled(center, radius, Rgb.ToAbgr(back));

        if (GameArt.DrawCentred(dl, profile.Icon, center, radius * 0.72f)) return;

        if (displayName.Length == 0)
        {
            dl.AddCircleFilled(center - new Vector2(0f, radius * 0.24f), radius * 0.29f, Rgb.ToAbgr(ink));
            dl.PathArcTo(center + new Vector2(0f, radius * 0.6f), radius * 0.5f, MathF.PI, MathF.Tau);
            dl.PathFillConvex(Rgb.ToAbgr(ink));
            return;
        }

        var first = WideText.Initial(displayName);
        Span<char> initial = stackalloc char[first.Length];
        first.ToUpperInvariant(initial);
        letters.DrawCentred(dl, center, radius * 1.1f, Rgb.ToAbgr(ink), initial);
    }

    public static void Avatar(ImDrawListPtr dl, Vector2 center, float radius, Profile profile, string displayName, IDalamudTextureWrap? picture, Face letters) =>
        Avatar(dl, center, radius, profile, displayName, picture, letters, profile.Color, Palette.Contrast(0xFFFFFF, profile.Color) >= 3 ? 0xFFFFFF : Palette.Default.Text);

    // One of the player's own connections in a row, covered in ScreenshotMode. isHint: no connection yet, only what to write there.
    public static void LinkLabel(in Canvas c, float x, float y, float h, uint ink, string label, float width, bool isHint = false)
    {
        if (ScreenshotMode.On && !isHint) c.Cover(x, y, h, ProfileView.CoveredHandle, 11f, ink);
        else c.TextFit(Fonts.For(label, Fonts.Medium, Fonts.Body), x, y, h, ink, label, width);
    }

    // A tab at the bottom of a small window. Returns true when it was clicked.
    public static bool Tab(in Canvas c, float x, float y, float w, float h, char icon, string label, bool on)
    {
        var clicked = c.Hit(label, x, y, w, h - 1f, out var hovered);
        var ink = on ? c.P.TagText : hovered ? c.P.Text : c.P.Quiet;
        var centre = x + w / 2f;
        if (on) c.Rect(centre - 26f, y + 6f, 52f, 27f, c.P.TagFill, 13.5f);
        c.Icon(Fonts.Icon21, icon, centre - 10.5f, y + 9f, ink);
        c.Text(Fonts.Small, centre - c.Width(Fonts.Small, label) / 2f, y + 34f, 18f, ink, label);
        return clicked;
    }

    // In a box of 28. crest: of the player's own Free Company, for a Circle that shows it.
    public static void CircleIcon(in Canvas c, float x, float y, string icon, string? crest)
    {
        if (icon == FriendCircle.Crest) Crest(c, x + 1f, y - 4f, crest ?? "");
        else Fonts.Name.DrawCentred(c.Dl, c.At(x + 14f, y + 14f), Fonts.Name.Size * 0.9f, Rgb.ToAbgr(c.P.Text), icon);
    }

    // The Free Company's crest in the 36 high line of its name, or the design's heart when it has none.
    public static void Crest(in Canvas c, float x, float y, string crestHex)
    {
        const float size = 26f;
        if (!CrestArt.TryGet(crestHex, size * c.S, out var crest)) Fonts.Icon19.DrawIcon(c.Dl, c.At(x + 4f, y + 8.5f), Rgb.ToAbgr(Canvas.Red), Icons.HeartFill);
        else if (crest is not null) c.Dl.AddImage(crest.Handle, c.At(x, y + 5f), c.At(x + size, y + 5f + size));
    }
}
