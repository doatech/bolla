using System;
using System.Linq;
using System.Numerics;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;

namespace Bolla.Ui;

// The bubble above someone who has a profile: their picture and, unless the player wants only that, nickname and status, in their accent colour. The status has the colour of what they are doing, as on the card. Sizes are the design's pixels.
// shine: how strong its glow is, from 0 to 1.
// letters: the font of the name, whose zoom is that of the whole bubble. opacity: of what is behind picture and name, as in BubbleColours.
internal static class Bubble
{
    // Larger with a status below the name, and for a picture alone.
    public const float Height = 34f, Tall = 42f;
    private const float Pad = 4f, Right = 13f, LongestName = 132f, LongestStatus = 160f, CoveredName = 56f, NameLine = 19f, StatusLine = 16f;

    private const uint White = 0xFFFAF3, Gold = 0xFFC45E;

    // What is on one, measured only once a frame. Name: "" to cover it, see ScreenshotMode. Status: "" for none.
    // StatusInk: the colour of the status, 0xRRGGBB.
    public readonly record struct Content(string Name, string Status, uint StatusInk, float Width, float Height)
    {
        public static Content PictureOnly(string name) => new(name, "", 0, Tall, Tall);

        public static Content Text(string name, string status, Face letters, uint statusInk = 0)
        {
            var s = ImGuiHelpers.GlobalScale * letters.Zoom;
            var height = status.Length > 0 ? Tall : Bubble.Height;
            var width = name.Length == 0 ? CoveredName : MathF.Min(LongestName, letters.Width(name) / s);
            if (status.Length > 0) width = MathF.Max(width, MathF.Min(LongestStatus, Fonts.BubbleStatus.Width(status) / s));
            return new(name, status, statusInk, MathF.Ceiling(height + 4f + width + Right), height);
        }

        public float PictureRadius => Height / 2f - Pad;
        public float TextLeft => Height + 4f;
        public float NameMiddle => Status.Length > 0 ? Pad + NameLine / 2f : Height / 2f;

        // Without anything to read there is nothing to fade in or out.
        public BubbleLook Look(BubbleLook look) => Width > Height ? look : look with { Name = 0f };
    }

    // In screen pixels, as large as it is at this moment.
    public static Vector2 Size(in Content content, BubbleLook look, Face letters) =>
        new Vector2(content.Height + (content.Width - content.Height) * look.Open, content.Height) * look.Size * letters.Zoom * ImGuiHelpers.GlobalScale;

    public static void Draw(ImDrawListPtr dl, Vector2 centre, in Content content, Profile profile, IDalamudTextureWrap? picture, BubbleColours colours, float opacity, BubbleLook look, Face letters, float shine = 0f)
    {
        // Drawn at its full size and fully visible, and then changed as a whole.
        var all = dl.VtxBuffer.Size;
        var size = Size(content, look with { Size = 1f }, letters);
        var c = new Canvas(dl, centre - size / 2f, Palette.Default, letters.Zoom) { Outline = OutlineOf(colours, opacity) };
        var middle = content.Height / 2f;
        if (shine > 0f) Shine(c, size.X / c.S, content.Height, middle, BubbleColours.GlowOf(profile.Glow, colours.Fill), opacity, shine);
        Surface(c, size.X / c.S, content.Height, middle, colours.Fill, opacity, look.Glow);
        Widgets.Avatar(dl, c.At(middle, middle), content.PictureRadius * c.S, profile, content.Name, picture, letters, colours.Ink, colours.Fill);
        if (look.Name > 0f)
        {
            var written = dl.VtxBuffer.Size;
            // The name does not move while the bubble opens: its right end comes out of the bubble's edge.
            var opening = look.Open < 1f;
            if (opening) dl.PushClipRect(centre - size / 2f, centre + size / 2f - new Vector2(Pad * c.S, 0f), true);
            Write(c, content, letters, colours.Ink);
            if (opening) dl.PopClipRect();
            Fade(dl, written, look.Name);
        }
        Fade(dl, all, look.Alpha);
        Scale(dl, all, centre, look.Size);
    }

    private static void Write(in Canvas c, in Content content, Face letters, uint ink)
    {
        var (x, y) = (content.TextLeft, content.NameMiddle - NameLine / 2f);
        if (content.Name.Length == 0) c.Cover(x, y, NameLine, CoveredName, 11f, ink);
        else c.TextFit(letters, x, y, NameLine, ink, content.Name, LongestName);
        if (content.Status.Length > 0) c.TextFit(Fonts.BubbleStatus, x, y + NameLine - 1f, StatusLine, content.StatusInk, content.Status, LongestStatus);
    }

    // The bubble from which a card opens, at this moment. Pos and Size: its corner and how large it is on the screen.
    public readonly record struct Start(Vector2 Pos, Vector2 Size, Content Content, Face Letters, BubbleLook Look, BubbleColours Colours, float Shine)
    {
        // How large one of the design's pixels is in it.
        public float Scale => Letters.Zoom * Look.Size * ImGuiHelpers.GlobalScale;
        public float Round => Content.Height / 2f * Scale;
        public float PictureRadius => Content.PictureRadius * Scale;
        public Vector2 PictureCentre => Pos + new Vector2(Round);
        // The left end of the name, half-way up.
        public Vector2 NameAt => Pos + new Vector2(Content.TextLeft, Content.NameMiddle) * Scale;

        // Only the text, on its way to the card's: at is where NameAt goes, letterSize how large its letters are there.
        public void WriteName(ImDrawListPtr dl, uint outline, Vector2 at, float letterSize, float alpha)
        {
            var first = dl.VtxBuffer.Size;
            var c = new Canvas(dl, Pos, Palette.Default, Letters.Zoom) { Outline = outline };
            Write(c, Content, Letters, Colours.Ink);
            Fade(dl, first, alpha);
            Move(dl, first, c.At(Content.TextLeft, Content.NameMiddle), at, letterSize / Letters.Size);
        }
    }

    public static uint OutlineOf(BubbleColours colours, float opacity) => BubbleColours.Outline(opacity) is > 0f and var alpha ? Rgb.ToAbgr(colours.Fill, alpha) : 0;

    // What the bubble and its card are made of. w and h from the canvas's origin.
    public static void Surface(in Canvas c, float w, float h, float round, uint fill, float opacity, float glow = 0f)
    {
        if (opacity <= 0f) return;
        var (min, max, s) = (c.At(0f, 0f), c.At(w, h), c.S);
        for (var ring = 3; ring > 0 && glow > 0.01f; ring--)
        {
            var wider = new Vector2(ring * 1.3f * s);
            c.Dl.AddRectFilled(min - wider, max + wider, Rgb.ToAbgr(Gold, 0.06f * glow), round * s + wider.X);
        }
        c.Dl.AddRectFilled(min, max, Rgb.ToAbgr(Palette.Mix(fill, Gold, 0.25 * glow), opacity), round * s);
        var edge = c.Dl.VtxBuffer.Size;
        Rim(c.Dl, min, max, round * s, glow, s);
        // The edge goes together with the rest.
        Fade(c.Dl, edge, opacity / BubbleColours.Opacity);
    }

    // The soft glow outside the edge of a surface: how far each ring of points is from it, and how visible the colour is there. It fades from one to the next.
    private static readonly (float Out, float Alpha)[] Rings = [(-1f, 0.62f), (1.5f, 0.42f), (4.5f, 0.17f), (9f, 0f)];

    // Before the surface, which lies on its inner edge. As see-through as that, or a glow would be left of a bubble that is hardly there.
    public static void Shine(in Canvas c, float w, float h, float round, uint colour, float opacity, float strength)
    {
        const int around = 4 * (CornerParts + 1);
        var (min, max, s, dl) = (c.At(0f, 0f), c.At(w, h), c.S, c.Dl);
        var white = ImGui.GetFontTexUvWhitePixel();
        dl.PrimReserve((Rings.Length - 1) * around * 6, Rings.Length * around);
        var first = dl.VtxCurrentIdx;
        foreach (var (beyond, alpha) in Rings)
        {
            var ink = Rgb.ToAbgr(colour, alpha * strength * MathF.Min(1f, opacity / BubbleColours.Opacity));
            for (var i = 0; i < around; i++)
            {
                var quarter = i / (CornerParts + 1);
                var centre = new Vector2(quarter is 0 or 3 ? max.X - round * s : min.X + round * s, quarter < 2 ? max.Y - round * s : min.Y + round * s);
                dl.PrimWriteVtx(centre + Round[i - quarter] * (round + beyond) * s, white, ink);
            }
        }
        for (var ring = 0; ring < Rings.Length - 1; ring++)
        {
            for (var i = 0; i < around; i++)
            {
                var (a, b) = (first + (uint)(ring * around + i), first + (uint)(ring * around + (i + 1) % around));
                dl.PrimWriteIdx((ushort)a);
                dl.PrimWriteIdx((ushort)b);
                dl.PrimWriteIdx((ushort)(b + around));
                dl.PrimWriteIdx((ushort)a);
                dl.PrimWriteIdx((ushort)(b + around));
                dl.PrimWriteIdx((ushort)(a + around));
            }
        }
    }

    // Points on a circle, from the right and clockwise. Worked out once: every bubble needs them in every frame.
    private const int CornerParts = 8;
    private static readonly Vector2[] Round = [.. Enumerable.Range(0, 4 * CornerParts + 1).Select(i => MathF.SinCos(i * MathF.Tau / (4 * CornerParts))).Select(at => new Vector2(at.Cos, at.Sin))];

    // The points of the rim being drawn: ImGui takes them all in one call, instead of one call for each. Enough for the largest card
    // there can be, with every letter of the longest name and status on a line of its own and a Pop: fewer than 532, at any scale.
    private static readonly Vector2[] RimPoints = new Vector2[600];

    // Brightest at the upper right, fading out to both sides; golden and all the way round while it appears.
    private static void Rim(ImDrawListPtr dl, Vector2 min, Vector2 max, float round, float glow, float s)
    {
        var thickness = (1f + 0.6f * glow) * s;
        var inset = new Vector2(thickness / 2f);
        var (a, b, r) = (min + inset, max - inset, round - thickness / 2f);
        var (begin, last, count) = (new Vector2(a.X, a.Y + r), new Vector2(float.MinValue), 0);
        // How much a point faces the light, 0 to 1, is this times its place, from the point where it starts.
        var slope = new Vector2(0.8f, -2f) / 1.16f / (max - min);
        var start = Vector2.Dot(slope, min) - 2f * (1f - 0.3f * 0.4f) / 1.16f + 1f;
        // Clockwise from the left. The straight sides get points in between where the light changes along them.
        Corner(new(a.X + r, a.Y + r), 2);
        Side(new(a.X + r, a.Y), new(b.X - r, a.Y));
        Corner(new(b.X - r, a.Y + r), 3);
        Side(new(b.X, a.Y + r), new(b.X, b.Y - r));
        Corner(new(b.X - r, b.Y - r), 0);
        Side(new(b.X - r, b.Y), new(a.X + r, b.Y));
        Corner(new(a.X + r, b.Y - r), 1);

        var first = dl.VtxBuffer.Size;
        dl.AddPolyline(ref RimPoints[0], count, Rgb.ToAbgr(Palette.Mix(White, Gold, 0.6 * glow)), ImDrawFlags.Closed, thickness);
        Light(Since(dl, first), slope, start, 0.11f + 0.35f * glow);

        void Corner(Vector2 centre, int quarter)
        {
            for (var i = 0; i <= CornerParts; i++) To(centre + Round[quarter * CornerParts + i] * r);
        }

        void Side(Vector2 from, Vector2 to)
        {
            var parts = (int)(Vector2.Distance(from, to) / (6f * s));
            var part = (to - from) / parts;
            var change = Math.Abs(Vector2.Dot(slope, part)) + 2f * MathF.Abs(slope.Y) * thickness;
            for (var i = 1; i < parts; i++)
            {
                var point = from + part * i;
                if (Vector2.Dot(slope, point) + change > start) To(point);
            }
        }

        // Two corners can meet in one point. Twice nearly the same one would give the line a spike.
        void To(Vector2 point)
        {
            if (last.X > float.MinValue && (Vector2.DistanceSquared(point, last) < 0.25f || Vector2.DistanceSquared(point, begin) < 0.25f)) return;
            if (count == RimPoints.Length) return;
            RimPoints[count++] = point;
            last = point;
        }
    }

    private static void Light(Span<ImDrawVert> vertices, Vector2 slope, float start, float least)
    {
        var (across, down) = (slope.X, slope.Y);
        foreach (ref var vertex in vertices)
        {
            var towards = MathF.Min(1f, vertex.Pos.X * across + vertex.Pos.Y * down - start);
            vertex.Col = Faded(vertex.Col, towards > 0f ? MathF.Min(1f, least + 0.7f * towards * towards * towards) : least);
        }
    }

    // These change what was drawn since the vertex first.
    public static void Fade(ImDrawListPtr dl, int first, float alpha)
    {
        if (alpha >= 1f) return;
        foreach (ref var vertex in Since(dl, first)) vertex.Col = Faded(vertex.Col, alpha);
    }

    private static void Scale(ImDrawListPtr dl, int first, Vector2 centre, float size)
    {
        if (size != 1f) Move(dl, first, centre, centre, size);
    }

    public static void Move(ImDrawListPtr dl, int first, Vector2 from, Vector2 to, float size)
    {
        foreach (ref var vertex in Since(dl, first)) vertex.Pos = to + (vertex.Pos - from) * size;
    }

    // Width and height on their own, for ClickPop.
    public static void Stretch(ImDrawListPtr dl, int first, Vector2 centre, Vector2 size)
    {
        if (size == Vector2.One) return;
        foreach (ref var vertex in Since(dl, first)) vertex.Pos = centre + (vertex.Pos - centre) * size;
    }

    // Lets it fade out towards the edges of a surface that is still too small for it. s: the scale of the surface.
    public static void Within(ImDrawListPtr dl, int first, Vector2 min, Vector2 max, float s)
    {
        foreach (ref var vertex in Since(dl, first))
        {
            var inside = Vector2.Min(vertex.Pos - min, max - vertex.Pos) / s;
            var visible = MathF.Min((inside.X - 4f) / 6f, (inside.Y - 2f) / 4f);
            if (visible < 1f) vertex.Col = Faded(vertex.Col, MathF.Max(0f, visible));
        }
    }

    internal static unsafe Span<ImDrawVert> Since(ImDrawListPtr dl, int first) => new(dl.VtxBuffer.Data + first, dl.VtxBuffer.Size - first);

    private static uint Faded(uint abgr, float alpha) => (uint)MathF.Round((abgr >> 24) * alpha) << 24 | abgr & 0xFFFFFF;
}
