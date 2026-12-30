using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;

namespace Bolla.Ui;

// The picture and the banner on the page: a click opens what can be set for them, and dragging moves them in their frame.
internal sealed partial class OwnProfile
{
    // Where the picture was when the mouse took hold of it, and whether it was moved since.
    private PictureFrame held = new();
    private bool moved;

    private void DrawPictures(in Canvas c, float bannerBottom, float column)
    {
        const float size = ProfileView.AvatarSize, middle = size / 2f;
        var top = bannerBottom - 30f;
        // The picture stands on the banner, so it comes first.
        DrawHandle(c, Card.Picture, Pad, top, size, size, new Vector2(ProfileView.PortraitSize), "Change picture");
        DrawHandle(c, Card.Banner, Pad, 0f, column, bannerBottom, new Vector2(column, bannerBottom), "Change banner");

        var accent = c.P.Accent;
        if (card == Card.Picture) c.Dl.AddCircle(c.At(Pad + middle, top + middle), (middle - 1f) * c.S, Rgb.ToAbgr(accent), 0, 2.5f * c.S);
        var (x, y) = (Pad + size - 13f, top + size - 15f);
        c.Hole(c.At(x, y), 15f * c.S);
        c.Badge(x, y, 12.5f, Fonts.Icon17, Icons.Picture, accent);
        (x, y) = (Pad + column - 27f, bannerBottom - 27f);
        c.Hole(c.At(x, y), 18f * c.S);
        c.Badge(x, y, 15.5f, Fonts.Icon19, Icons.Picture, accent);
    }

    // box: what the picture fills.
    private void DrawHandle(in Canvas c, Card what, float x, float y, float w, float h, Vector2 box, string tip)
    {
        var banner = what == Card.Banner;
        var picture = banner ? pictures.Banner(draft) : pictures.Avatar(draft, PictureUse.Portrait);
        var (link, frame) = banner ? (draft.Banner, draft.BannerFrame) : (draft.Avatar, draft.AvatarFrame);
        var clicked = c.Hit(banner ? "##banner" : "##picture", x, y, w, h, out var hovered);
        AnchorOf(what);
        if (ImGui.IsItemActivated()) (held, moved) = (frame ?? new(), false);
        if (picture is not null && ImGui.IsItemActive())
        {
            var by = ImGui.GetMouseDragDelta(ImGuiMouseButton.Left, 0f);
            moved |= by.Length() > 4f * c.S;
            if (moved && held.Dragged(by, picture.Size, box * c.S) is var to && to != (frame ?? new())) SetFrame(banner, to);
        }
        if (IsUpdating(what) || picture is null && pictures.IsLoading(link, banner ? PictureUse.Banner : PictureUse.Portrait, frame))
        {
            c.Dl.AddCircleFilled(c.At(x + w / 2f, y + h / 2f), 15f * c.S, Rgb.ToAbgr(0x181422, 0.62f));
            c.Spinner(x + w / 2f, y + h / 2f, 8f, 0xFFFFFF);
        }
        else if (picture is not null && (card == what || moved && ImGui.IsItemActive()))
        {
            c.Badge(x + w / 2f, y + h / 2f, 15f, Fonts.Icon19, Icons.Move, 0x181422, 0.62f);
            if (hovered) ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
        }
        else if (hovered)
        {
            c.Tip(tip);
        }
        if (clicked && !moved) Toggle(what);
    }
}
