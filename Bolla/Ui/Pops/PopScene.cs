using System;
using System.Buffers;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;

namespace Bolla.Ui;

// A background in one place on the screen. Its picture is made anew with every step, on another thread, and the last one shows until then.
// Only while it is drawn: PopArt lets go of it when it isn't any more.
internal sealed class PopScene
{
    // Everything the picture depends on. Width and Height: in the background's pixels. Enlarged: how wide each of them is in the picture,
    // so that they stay sharp. Name, Second and Status: where something is written.
    public readonly record struct Wanted(PopBackground Background, PopTones Tones, int Width, int Height, int Enlarged, int Step, PopText Name, PopText Second, PopText Status);

    private PopCanvas canvas = new();
    private Wanted last;
    private Task<IDalamudTextureWrap?>? next;
    private IDalamudTextureWrap? shown;
    // How high the shown one is, in the background's pixels.
    private int shownHeight;

    // Once is enough: it would fail again with every step.
    private static bool failed;

    // When it was last drawn, 0 while PopArt doesn't have it.
    public int Frame { get; set; }

    // from and to: which part of it goes between min and max, in the background's pixels.
    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 max, in Wanted wanted, Vector2 from, Vector2 to, float round, float alpha)
    {
        PopArt.Keep(this);
        if (next is { IsCompleted: true })
        {
            if (next is { IsCompletedSuccessfully: true, Result: { } made })
            {
                shown?.Dispose();
                shown = made;
                shownHeight = last.Height;
            }
            next = null;
        }
        if (next is null && wanted != last)
        {
            last = wanted;
            next = Start(wanted, canvas);
        }
        if (shown is null || alpha <= 0f) return;
        // Until there is one of the new height, the last one stands on the lower edge as it is. One that is too low leaves the upper part free.
        // With its lower part cut off, it hangs from the upper edge instead, as far as it reaches.
        var size = new Vector2(wanted.Width, shownHeight);
        var more = new Vector2(0f, to.Y > wanted.Height - 1f ? shownHeight - wanted.Height : MathF.Min(0f, shownHeight - to.Y));
        (from, to) = (from + more, to + more);
        var corners = ImDrawFlags.RoundCornersAll;
        if (from.Y < 0f)
        {
            if (to.Y <= 0f) return;
            min.Y -= from.Y * (max.Y - min.Y) / (to.Y - from.Y);
            (from.Y, corners) = (0f, ImDrawFlags.RoundCornersBottom);
        }
        dl.AddImageRounded(shown.Handle, min, max, from / size, to / size, Rgb.ToAbgr(0xFFFFFF, alpha), round, corners);
    }

    // On its own, because a method with a lambda like this one takes memory on every call.
    private Task<IDalamudTextureWrap?> Start(Wanted wanted, PopCanvas canvas) => Task.Run(() => MakeAsync(wanted, canvas));

    private static async Task<IDalamudTextureWrap?> MakeAsync(Wanted wanted, PopCanvas canvas)
    {
        var (width, height) = (wanted.Width * wanted.Enlarged, wanted.Height * wanted.Enlarged);
        var bytes = ArrayPool<byte>.Shared.Rent(width * height * 4);
        try
        {
            Paint(wanted, canvas, bytes, width);
            return await Plugin.Textures.CreateFromRawAsync(RawImageSpecification.Bgra32(width, height), bytes.AsMemory(0, width * height * 4), "Bolla background");
        }
        catch (Exception e)
        {
            if (!failed) Plugin.Log.Warning(e, "Could not draw a background");
            failed = true;
            return null;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(bytes);
        }
    }

    private static void Paint(in Wanted wanted, PopCanvas canvas, byte[] bytes, int width)
    {
        canvas.Clear(wanted.Width, wanted.Height, [wanted.Name, wanted.Second, wanted.Status]);
        wanted.Background.Draw(canvas, wanted.Step);
        var pixels = MemoryMarshal.Cast<byte, uint>(bytes.AsSpan());
        var enlarged = wanted.Enlarged;
        for (var y = 0; y < wanted.Height; y++)
        {
            var row = pixels.Slice(y * enlarged * width, width);
            for (var x = 0; x < wanted.Width; x++)
            {
                var tone = canvas.Pixels[y * wanted.Width + x];
                // See-through ones have the bubble's colour: on the edge of a shape the two are mixed.
                row.Slice(x * enlarged, enlarged).Fill((tone == Tone.None ? 0 : 0xFF000000) | wanted.Tones.Of(tone));
            }
            for (var copy = 1; copy < enlarged; copy++) row.CopyTo(pixels.Slice((y * enlarged + copy) * width, width));
        }
    }

    public void Release()
    {
        shown?.Dispose();
        if (next is not null) _ = next.ContinueWith(done => { if (done.IsCompletedSuccessfully) done.Result?.Dispose(); }, TaskScheduler.Default);
        // It may still be painting on this one when the scene is wanted again. It also keeps up to a megabyte of the parts that never move.
        canvas = new PopCanvas();
        (shown, shownHeight, next, last, Frame) = (null, 0, null, default, 0);
    }
}
