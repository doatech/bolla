using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;

namespace Bolla.Ui;

// The emoji in their own colours, inside of the fonts: ImGui then draws them like any other character, but with the text's opacity only.
internal static class EmojiArt
{
    // As parts of the text's size: how large a picture is, how much room it gets, and how high above the line its middle is.
    private const float Size = 1.06f, Advance = 1.15f, Middle = 0.35f;

    // More than one atlas can be built at a time.
    private static readonly Lock loading = new();
    private static bool disposed;
    private static EmojiSheet? sheet;
    private static char[] places = [];
    private static IDalamudTextureWrap? art;

    // While a font is built, so not on the game's thread, and before Dalamud notes down how wide its characters are. line: how much larger than its
    // text the font is. Those the font has no character for are left out.
    public static unsafe void Colour(IFontAtlasBuildToolkitPostBuild tk, float line)
    {
        if (Share() is not { } shared) return;
        var had = tk.NewImAtlas.Textures.Size;
        var texture = tk.StoreTexture(shared, disposeOnError: true);
        // The atlas had it from another font already, and only keeps the first.
        if (texture < had) shared.Dispose();
        var font = tk.Font;
        var em = font.FontSize / line;
        var small = em * Size * tk.Scale <= EmojiSheet.SmallSide * 1.1f;
        for (var i = 0; i < places.Length; i++)
        {
            var glyph = font.FindGlyphNoFallback(places[i]);
            if (glyph == null) continue;
            var (from, to) = sheet!.Find(i, small);
            (glyph->U0, glyph->V0, glyph->U1, glyph->V1) = (from.X, from.Y, to.X, to.Y);
            (glyph->X0, glyph->X1) = ((Advance - Size) / 2f * em, (Advance + Size) / 2f * em);
            (glyph->Y0, glyph->Y1) = (font.Ascent - (Middle + Size / 2f) * em, font.Ascent - (Middle - Size / 2f) * em);
            (glyph->AdvanceX, glyph->TextureIndex, glyph->Colored, glyph->Visible) = (Advance * em, (uint)texture, 1, 1);
        }
    }

    // For one atlas to keep. Null when there is none: the emoji then stay in the colour of the text.
    private static IDalamudTextureWrap? Share()
    {
        lock (loading)
        {
            if (disposed) return null;
            if (art is null)
            {
                using var list = new StreamReader(typeof(EmojiArt).Assembly.GetManifestResourceStream("Fonts.Emoji.txt")!);
                places = [.. EmojiList.Read(list).SelectMany(group => group.All).Select(emoji => PlaceOf(emoji.Text))];
                (sheet, var pixels) = EmojiSheet.Read(typeof(EmojiArt).Assembly.GetManifestResourceStream("Fonts.Emoji.bin")!);
                if (sheet.Count != places.Length) throw new InvalidDataException("The pictures of the emoji don't belong to the list");
                art = Plugin.Textures.CreateFromRaw(RawImageSpecification.Rgba32(sheet.Width, sheet.Height), pixels, "Bolla emoji");
            }
            return art.CreateWrapSharingLowLevelResource();
        }
    }

    private static char PlaceOf(string emoji)
    {
        Span<char> into = stackalloc char[emoji.Length];
        WideText.Show(emoji, into);
        return into[0];
    }

    public static void Dispose()
    {
        lock (loading)
        {
            disposed = true;
            art?.Dispose();
        }
    }
}
