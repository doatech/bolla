using System;
using System.Linq;
using System.Numerics;
using Bolla.Core;
using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Utility;

namespace Bolla.Ui;

// The bundled fonts, one Face per size and weight the design uses. Sizes are the design's CSS sizes.
internal static class Fonts
{
    // The merged font covers most of what players write: Dalamud's Japanese set plus accented letters, Greek, Cyrillic, all symbols, single Korean letters and small forms.
    // Extra has the rest: emoji, decorated letters and signs from other scripts.
    private static readonly ushort[] PlayerText = [0x20, 0x24F, 0x370, 0x4FF, 0x2000, 0x2BFF, 0x3131, 0x3163, 0x3200, 0x32FF, 0xFE30, 0xFE6F, .. GlyphRangesJapanese.GlyphRanges.SkipWhile(c => c < 0x3000)];

    public static Face Name { get; private set; } = null!;
    public static Face Heading { get; private set; } = null!;
    public static Face Strong { get; private set; } = null!;
    public static Face Body { get; private set; } = null!;
    public static Face Medium { get; private set; } = null!;
    public static Face Tag { get; private set; } = null!;
    public static Face Small { get; private set; } = null!;
    public static Face Icon17 { get; private set; } = null!;
    public static Face Icon19 { get; private set; } = null!;
    public static Face Icon20 { get; private set; } = null!;
    public static Face Icon21 { get; private set; } = null!;

    // As large as the player wants the bubbles and their card.
    public static Face BubbleName { get; private set; } = null!;
    public static Face BubbleStatus { get; private set; } = null!;
    public static Face CardName { get; private set; } = null!;
    public static Face CardText { get; private set; } = null!;

    private const long SettleMs = 500;
    // Between the sizes of the texts it is copied into.
    private const float ExtraEm = 20f;

    private static readonly System.Collections.Generic.List<Face> All = [];
    // Of the status in a bubble, next to that of Body.
    private const float StatusZoom = 13f / 15f;
    // For those four, and only while they have a size of their own, so the other fonts never wait for them.
    private static IFontAtlas? sized;
    // One in each atlas.
    private static IFontHandle? extra, sizedExtra;
    private static (float Bubble, float Card, bool Status, float Scale) sizes = (1f, 1f, false, 0f);
    private static long settledAt = long.MaxValue;

    public static void Load(IFontAtlas atlas)
    {
        extra = Face.CreateExtra(atlas, ExtraEm);
        Name = Text(atlas, "Bold", 23, playerText: true);
        Heading = Text(atlas, "SemiBold", 18);
        Strong = Text(atlas, "SemiBold", 16, playerText: true);
        Body = Text(atlas, "Regular", 15, playerText: true);
        Medium = Text(atlas, "Medium", 15);
        Tag = Text(atlas, "SemiBold", 14, playerText: true);
        Small = Text(atlas, "Medium", 13);
        Icon17 = Icons(atlas, 17);
        Icon19 = Icons(atlas, 19);
        Icon20 = Icons(atlas, 20);
        Icon21 = Icons(atlas, 21);
        BubbleName = Add(new Face(Tag));
        BubbleStatus = Add(new Face(Body));
        CardName = Add(new Face(Strong));
        CardText = Add(new Face(Body));
        (sizes, settledAt) = ((1f, 1f, false, 0f), long.MaxValue);
    }

    // Every frame. A new size shows at once, with the normal letters made larger or smaller, and sharp ones follow when it has stayed the same for a moment.
    // True once they do. status: whether the bubbles show it.
    public static bool Resize(float bubble, float card, bool status)
    {
        var now = Environment.TickCount64;
        var scale = ImGuiHelpers.GlobalScale;
        if (sizes != (bubble, card, status, scale))
        {
            (sizes, settledAt) = ((bubble, card, status, scale), now + SettleMs);
            BubbleName.Resize(bubble);
            BubbleStatus.Resize(bubble * StatusZoom);
            CardName.Resize(card);
            CardText.Resize(card);
            DropSized();
        }
        if (now < settledAt) return false;
        settledAt = long.MaxValue;
        if (!(BubbleName.NeedsOwn || CardName.NeedsOwn || CardText.NeedsOwn || (status && BubbleStatus.NeedsOwn))) return true;
        sized = Plugin.PluginInterface.UiBuilder.CreateFontAtlas(FontAtlasAutoRebuildMode.Async);
        using (sized.SuppressAutoRebuild())
        {
            sizedExtra = Face.CreateExtra(sized, MathF.Min(ExtraEm * MathF.Max(bubble, card), Face.LargestOwn / scale));
            BubbleName.Build(sized, sizedExtra);
            if (status) BubbleStatus.Build(sized, sizedExtra);
            CardName.Build(sized, sizedExtra);
            CardText.Build(sized, sizedExtra);
        }
        return true;
    }

    // A face without the letters of other languages, or the one that has them when the text needs it.
    public static Face For(ReadOnlySpan<char> text, Face face, Face withAll) => text.ContainsAnyExceptInRange('\0', '\u00FF') ? withAll : face;

    public static void Dispose()
    {
        foreach (var face in All) face.Dispose();
        All.Clear();
        extra?.Dispose();
        extra = null;
        DropSized();
        EmojiArt.Dispose();
    }

    private static void DropSized()
    {
        sizedExtra?.Dispose();
        sized?.Dispose();
        (sizedExtra, sized) = (null, null);
    }

    private static Face Text(IFontAtlas atlas, string weight, float size, bool playerText = false) =>
        Add(new Face(atlas, $"Fonts.Figtree-{weight}.ttf", size, 0.95f, 0.25f, playerText ? PlayerText : null, extra));

    private static Face Icons(IFontAtlas atlas, float size) => Add(new Face(atlas, "Fonts.Phosphor.ttf", size, 0.9375f, 0.0625f, null, null));

    private static Face Add(Face face)
    {
        All.Add(face);
        return face;
    }
}

internal sealed class Face : IDisposable
{
    // Height of the merged CJK font's line, in its own em.
    private const float CjkLine = 1.448f;

    private readonly Func<IFontAtlas, float, IFontHandle?, IFontHandle> create;
    private readonly float normalEm, ascent;
    // Whose letters stand in, made larger or smaller, while this one has none of its own. Null for the normal sizes.
    private readonly Face? normal;
    private IFontHandle? handle;
    private bool own;
    private int frame = -1;
    private ImFontPtr font;
    private float size;
    private bool ready;

    // ascent and descent are the font's own, in em. ImGui's size is ascent plus descent, a CSS size is one em.
    public Face(IFontAtlas atlas, string resource, float em, float ascent, float descent, ushort[]? merged, IFontHandle? extra)
    {
        (normalEm, this.ascent) = (em, ascent);
        create = (into, size, more) => into.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
        {
            var font = tk.AddFontFromStream(typeof(Face).Assembly.GetManifestResourceStream(resource)!, Config(size * (ascent + descent)), false, resource);
            tk.Font = font;
            if (merged is null) return;
            // Thousands of glyphs: three times as wide each would take up most of the atlas.
            var others = Config(size * CjkLine);
            others.OversampleH = 1;
            others.MergeFont = font;
            others.GlyphRanges = merged;
            tk.AddDalamudAssetFont(DalamudAsset.NotoSansCjkMedium, others);
            tk.AttachExtraGlyphsForDalamudLanguage(others);
        }).OnPostBuild(tk =>
        {
            if (merged is null || more is null) return;
            try
            {
                if (tk.GetFont(more) is { IsNull: false } from) tk.CopyGlyphsAcrossFonts(from, tk.Font, missingOnly: true);
                EmojiArt.Colour(tk, ascent + descent);
            }
            catch (Exception ex)
            {
                // Without them a text has gaps. Passed on, there would be no letters at all.
                Plugin.Log.Error(ex, "Could not add the emoji to a font");
            }
        }));
        handle = create(atlas, em, extra);
    }

    // The characters of Fonts/Extra.ttf, thousands of them. Drawn into the atlas once, in one size, and shown by the texts of every size:
    // for each on its own they would take up several times the room. Never written with itself.
    public static IFontHandle CreateExtra(IFontAtlas atlas, float em) => atlas.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
    {
        const string resource = "Fonts.Extra.ttf";
        var config = Config(em * 1.2f);
        config.OversampleH = 1;
        config.GlyphRanges = [0x20, 0xFFFE, 0];
        tk.Font = tk.AddFontFromStream(typeof(Face).Assembly.GetManifestResourceStream(resource)!, config, false, resource);
    }));

    // The same one, in a size that can change.
    public Face(Face normal) => (this.normal, create, normalEm, ascent) = (normal, normal.create, normal.normalEm, normal.ascent);

    // How much larger than normal.
    public float Zoom { get; private set; } = 1f;

    private float Em => normalEm * Zoom;

    public void Resize(float zoom)
    {
        handle?.Dispose();
        (handle, Zoom, frame) = (null, zoom, -1);
    }

    // In screen pixels. Every size has thousands of letters, and their pictures take up four times the memory at twice the size.
    public const float LargestOwn = 40f;

    // Whether its size is worth letters of its own. Above LargestOwn those of the normal size are made larger, which is a little less sharp.
    public bool NeedsOwn => Zoom != 1f && Em * ImGuiHelpers.GlobalScale <= LargestOwn;

    public void Build(IFontAtlas atlas, IFontHandle? extra) => handle = NeedsOwn ? create(atlas, Em, extra) : null;

    // Letters keep their exact spacing (no snapping to whole pixels), and no gamma: that is meant for light text on dark.
    private static SafeFontConfig Config(float sizePx) => new() { SizePx = sizePx, OversampleH = 3, OversampleV = 1, PixelSnapH = false, RasterizerGamma = 1f };

    public bool Ready
    {
        get
        {
            Refresh();
            return ready;
        }
    }

    // In screen pixels.
    public float Size
    {
        get
        {
            Refresh();
            return size;
        }
    }

    public float Width(ReadOnlySpan<char> text)
    {
        if (text.IsEmpty) return 0f;
        Refresh();
        if (!WideText.Needs(text)) return ImGui.CalcTextSizeA(font, size, float.MaxValue, 0f, text, out _).X;
        Span<char> narrow = text.Length <= OnStack ? stackalloc char[text.Length] : new char[text.Length];
        return ImGui.CalcTextSizeA(font, size, float.MaxValue, 0f, narrow[..WideText.Show(text, narrow)], out _).X;
    }

    // Draws one line the way a browser does: centred in a line box that starts at top. All in screen pixels.
    public void Draw(ImDrawListPtr dl, float x, float top, float lineHeight, uint abgr, ReadOnlySpan<char> text)
    {
        if (text.IsEmpty) return;
        Refresh();
        Write(dl, size, new Vector2(Canvas.Px(x), TextTop(top, lineHeight)), abgr, text);
    }

    // The longest text there is fits.
    private const int OnStack = 512;

    private void Write(ImDrawListPtr dl, float height, Vector2 at, uint abgr, ReadOnlySpan<char> text)
    {
        if (!WideText.Needs(text))
        {
            dl.AddText(font, height, at, abgr, text);
            return;
        }
        Span<char> narrow = text.Length <= OnStack ? stackalloc char[text.Length] : new char[text.Length];
        dl.AddText(font, height, at, abgr, narrow[..WideText.Show(text, narrow)]);
    }

    // In a height of its own, in screen pixels.
    public void DrawCentred(ImDrawListPtr dl, Vector2 centre, float height, uint abgr, ReadOnlySpan<char> text)
    {
        var width = MathF.Ceiling(Width(text));
        Write(dl, height, centre - new Vector2(width / size, 1f) * height / 2f, abgr, text);
    }

    // The icon's box starts at min, like an svg of the face's size. Nothing is drawn while the font loads: the default font has no such glyphs.
    public void DrawIcon(ImDrawListPtr dl, Vector2 min, uint abgr, char icon)
    {
        Refresh();
        if (!ready) return;
        ReadOnlySpan<char> text = [icon];
        dl.AddText(font, size, new Vector2(Canvas.Px(min.X), Canvas.Px(Canvas.Px(min.Y) + ascent * size) - ImGuiAscent()), abgr, text);
    }

    public IDisposable Push()
    {
        Refresh();
        return own ? handle!.Push() : normal!.Push();
    }

    public void Dispose() => handle?.Dispose();

    private float TextTop(float top, float lineHeight)
    {
        if (!ready) return Canvas.Px(top + (lineHeight - size) / 2f);
        return Canvas.Px(top + (lineHeight - size) / 2f + ascent * Em * ImGuiHelpers.GlobalScale) - ImGuiAscent();
    }

    // Where ImGui puts the baseline below the text position.
    private float ImGuiAscent() => own ? MathF.Floor(ascent * Em * ImGuiHelpers.GlobalScale + 1f) : normal!.ImGuiAscent() * Zoom;

    // The font stays valid until the frame is drawn, so it is fetched once per frame rather than for every text.
    private void Refresh()
    {
        var now = ImGui.GetFrameCount();
        if (now == frame) return;
        frame = now;
        var available = handle is { Available: true };
        own = available || normal is null;
        if (!own)
        {
            normal!.Refresh();
            (font, size, ready) = (normal.font, normal.size * Zoom, normal.ready);
            return;
        }
        ready = available;
        using (handle!.Push())
        {
            font = ImGui.GetFont();
            size = ImGui.GetFontSize();
        }
    }
}
