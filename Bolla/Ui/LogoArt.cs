using System;
using System.IO.Compression;
using System.Numerics;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;

namespace Bolla.Ui;

// The lettering at the top of the window. It is drawn as glass, so on its own it is hardly there on a light or a very dark theme.
// The picture has the plain shape of the letters above the lettering itself: the shape goes behind it, in the palette's colour.
internal static class LogoArt
{
    public const float Width = 80f, Height = 32f;

    // Each half of the picture in the file, which is packed: blue, green, red, alpha.
    private const int FullWidth = 320, FullHeight = 128;

    // Its shadows would make a pastel muddy.
    private const float GlassOnLight = 0.75f;

    private static IDalamudTextureWrap? art;
    private static Task<IDalamudTextureWrap?>? next;
    // What art has, or next will have.
    private static Vector2 made;

    // Without a place of its own it is where the main window has it in every form, so it stays still when that is minimized.
    public static void Draw(in Canvas c, float x = 26f, float y = 11f)
    {
        // Each of its pixels is one on screen. While a new size is made, the old one is stretched.
        var size = new Vector2(Canvas.Px(Width * c.S), Canvas.Px(Height * c.S));
        if (next is { IsCompleted: true })
        {
            // Dalamud frees a texture at the end of the frame, so one drawn just now stays valid.
            art?.Dispose();
            art = next.Result;
            next = null;
        }
        if (next is null && made != size)
        {
            made = size;
            next = Start((int)size.X, (int)size.Y);
        }
        if (art is null) return;
        var at = c.At(x, y);
        var min = new Vector2(Canvas.Px(at.X), Canvas.Px(at.Y));
        c.Dl.AddImage(art.Handle, min, min + size, Vector2.Zero, new Vector2(1f, 0.5f), Rgb.ToAbgr(c.P.Logo));
        c.Dl.AddImage(art.Handle, min, min + size, new Vector2(0f, 0.5f), Vector2.One, Rgb.ToAbgr(0xFFFFFF, c.P.LogoOnLight ? GlassOnLight : 1f));
    }

    // On its own, because a method with a lambda like this one takes memory on every call.
    private static Task<IDalamudTextureWrap?> Start(int width, int height) => Task.Run(() => LoadAsync(width, height));

    private static async Task<IDalamudTextureWrap?> LoadAsync(int width, int height)
    {
        try
        {
            const int half = FullWidth * FullHeight * 4;
            var full = new byte[half * 2];
            await using (var file = new GZipStream(typeof(LogoArt).Assembly.GetManifestResourceStream("Logo.logo.bgra.gz")!, CompressionMode.Decompress))
                await file.ReadExactlyAsync(full);
            // One by one, so that nothing of one gets into the edge of the other.
            byte[] both =
            [
                .. Shrink.To(full.AsSpan(0, half), FullWidth, FullHeight, width, height),
                .. Shrink.To(full.AsSpan(half), FullWidth, FullHeight, width, height),
            ];
            return await Plugin.Textures.CreateFromRawAsync(RawImageSpecification.Bgra32(width, height * 2), both, "Bolla logo");
        }
        catch (Exception e)
        {
            Plugin.Log.Warning(e, "Could not load the logo");
            return null;
        }
    }

    public static void Dispose()
    {
        art?.Dispose();
        _ = next?.ContinueWith(done => done.Result?.Dispose(), TaskScheduler.Default);
        (art, next, made) = (null, null, default);
    }
}
