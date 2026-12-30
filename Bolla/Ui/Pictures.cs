using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;

namespace Bolla.Ui;

// Profile pictures as textures, in memory only. Game thread only.
public sealed class Pictures(Configuration config) : IDisposable
{
    // A banner takes up to about four megabytes of the graphics card's memory, the others next to nothing.
    private const int MaxLarge = 24, MaxSmall = 100;
    private const long InUseMs = 2000, SettleMs = 500, KeepLargeMs = 60_000, TidyMs = 10_000;
    private static readonly TimeSpan RetryFailed = TimeSpan.FromMinutes(10);

    private sealed class Entry(Task<IDalamudTextureWrap> load)
    {
        public Task<IDalamudTextureWrap> Load { get; } = load;
        public long LastUsed { get; set; }
        public long Started { get; } = Environment.TickCount64;
    }

    // For how large bubbles and cards the small ones were made.
    private float smallFor = SmallNeeded(config);
    // The interface scale they were made for, and the one there is now, which they follow once it has stayed the same for a moment.
    private float scaledFor, scale;
    private long settledAt, tidiedAt;
    // In pixels of the screen, as it was drawn last.
    private float bannerWidth;

    private readonly PictureDownloader downloader = new(Plugin.NewHttpHandler());
    private readonly CancellationTokenSource stop = new();
    // Zoom: as in PictureLink.FetchUrl, for a banner the step of BannerSize. A picture that shows larger is loaded larger.
    private readonly Dictionary<(string Link, PictureUse Use, int Zoom), Entry> entries = [];

    public IDalamudTextureWrap? Avatar(Profile profile, PictureUse use) => Get(profile.Avatar, use, profile.AvatarFrame);
    public IDalamudTextureWrap? Banner(Profile profile) => Get(profile.Banner, PictureUse.Banner, profile.BannerFrame);

    // For drawing it. width: on the screen, which decides how large it is loaded.
    public IDalamudTextureWrap? Banner(Profile profile, float width)
    {
        bannerWidth = width;
        return Banner(profile);
    }

    // Null while loading, when it failed or when pictures are off; the caller draws the default instead. Starts the download on first use.
    private IDalamudTextureWrap? Get(string canonical, PictureUse use, PictureFrame? frame)
    {
        var zoom = ZoomOf(use, frame);
        if (Find(canonical, use, zoom) is not { } entry) return null;
        if (entry.Load.IsCompletedSuccessfully) return entry.Load.Result;
        // While someone zooms, the one from before stays.
        for (var other = LargestZoom; other >= 1; other--)
        {
            if (!entries.TryGetValue((canonical, use, other), out var before) || !before.Load.IsCompletedSuccessfully) continue;
            before.LastUsed = entry.LastUsed;
            return before.Load.Result;
        }
        return null;
    }

    // Also BannerSize.Steps.
    private const int LargestZoom = PictureFrame.Largest / 100;

    private int ZoomOf(PictureUse use, PictureFrame? frame) => use == PictureUse.Banner ? BannerSize.Step(bannerWidth, frame)
        : frame is null ? 1 : Math.Clamp((frame.Zoom + 99) / 100, 1, LargestZoom);

    // Starts it too. False when it is there, failed, or none may be shown.
    public bool IsLoading(string canonical, PictureUse use, PictureFrame? frame = null) => Find(canonical, use, ZoomOf(use, frame)) is { Load.IsCompleted: false };

    // For the editor: null = fine or still loading, otherwise why this picture can't be shown.
    public string? Problem(string canonical, PictureUse use, PictureFrame? frame) =>
        Find(canonical, use, ZoomOf(use, frame))?.Load.Exception?.InnerException switch
        {
            null => null,
            InvalidDataException e => e.Message,
            _ => "Bolla couldn't read this picture.",
        };

    private Entry? Find(string canonical, PictureUse use, int zoom)
    {
        if (ReleaseIfOff() || canonical.Length == 0) return null;

        var key = (canonical, use, zoom);
        var now = Environment.TickCount64;
        FollowScale(now);
        if (entries.TryGetValue(key, out var entry) && entry.Load.IsCompleted && !entry.Load.IsCompletedSuccessfully
            && now - entry.Started > RetryFailed.TotalMilliseconds)
        {
            entries.Remove(key);
            Release(entry);
            entry = null;
        }
        if (entry is null)
        {
            if (!PictureLink.IsCanonical(canonical) || !HasRoom(use == PictureUse.Bubble, now)) return null;
            entries[key] = entry = new Entry(LoadAsync(canonical, use, zoom, stop.Token));
        }
        entry.LastUsed = now;
        return entry;
    }

    // True while no pictures are shown. Those loaded before are not kept then.
    public bool ReleaseIfOff()
    {
        if (config.Me.Agreed && config.Me.Online && config.ShowPictures) return false;
        if (entries.Count > 0) ReleaseAll();
        return true;
    }

    // Once in every frame. A banner or portrait that nobody looks at any more is released; the downloaded file is still there if it is needed again.
    public void Tidy()
    {
        var now = Environment.TickCount64;
        if (now - tidiedAt < TidyMs) return;
        tidiedAt = now;
        foreach (var (key, entry) in entries)
        {
            // One that failed takes no memory, and stays so that it isn't tried again too soon.
            if (key.Use == PictureUse.Bubble || !entry.Load.IsCompletedSuccessfully || now - entry.LastUsed < KeepLargeMs) continue;
            entries.Remove(key);
            Release(entry);
        }
    }

    // Makes room when there is none. False when all are on screen: replacing one of those would only load it again on the next frame.
    private bool HasRoom(bool small, long now)
    {
        var alike = entries.Where(e => e.Key.Use == PictureUse.Bubble == small).ToList();
        if (alike.Count < (small ? MaxSmall : MaxLarge)) return true;
        var (key, entry) = alike.MinBy(e => e.Value.LastUsed);
        if (now - entry.LastUsed < InUseMs) return false;
        entries.Remove(key);
        Release(entry);
        return true;
    }

    private Task<IDalamudTextureWrap> LoadAsync(string canonical, PictureUse use, int zoom, CancellationToken ct)
    {
        // What it is shown at. Drawn much smaller than it is, ImGui would skip most of a picture's pixels and leave it ragged.
        var enough = use == PictureUse.Banner ? BannerSize.Enough(zoom)
            : new Vector2((use == PictureUse.Bubble ? BubbleCard.PictureSize * smallFor : ProfileView.PortraitSize) * scaledFor * zoom);
        return Task.Run(async () =>
        {
            var bytes = await downloader.GetAsync(canonical, use, ct, zoom);
            try
            {
                var picture = await Plugin.Textures.CreateFromImageAsync(bytes, "Bolla picture", ct);
                if (PictureHeader.IsDeep(bytes)) picture = await Plugin.Textures.CreateFromExistingTextureAsync(picture, new() { DxgiFormat = PictureLooks.Bgra }, cancellationToken: ct);
                // Each halving takes the average of all pixels.
                while (picture.Width / 2 >= enough.X && picture.Height / 2 >= enough.Y)
                    picture = await Plugin.Textures.CreateFromExistingTextureAsync(picture, new() { NewWidth = picture.Width / 2, NewHeight = picture.Height / 2 }, cancellationToken: ct);
                return picture;
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                Plugin.Log.Warning(e, "Could not read a picture");
                throw;
            }
        }, ct);
    }

    private static float SmallNeeded(Configuration config) => MathF.Max(config.CardSize, config.BubbleSize * 0.7f) / 100f;

    // After the player changed the size: they are loaded again when they are drawn next.
    public void ResizeSmall()
    {
        var needed = SmallNeeded(config);
        if (needed == smallFor) return;
        smallFor = needed;
        LoadAgain(PictureUse.Bubble);
    }

    private void FollowScale(long now)
    {
        if (scale != ImGuiHelpers.GlobalScale) (scale, settledAt) = (ImGuiHelpers.GlobalScale, now + SettleMs);
        if (scaledFor == scale || (entries.Count > 0 && now < settledAt)) return;
        scaledFor = scale;
        LoadAgain(PictureUse.Bubble);
        LoadAgain(PictureUse.Portrait);
    }

    private void LoadAgain(PictureUse use)
    {
        foreach (var (key, entry) in entries.Where(e => e.Key.Use == use).ToList())
        {
            entries.Remove(key);
            Release(entry);
        }
    }

    // The texture itself is freed by Dalamud at the end of the frame, so one drawn just now stays valid.
    private static void Release(Entry entry) =>
        _ = entry.Load.ContinueWith(t =>
        {
            if (t.IsCompletedSuccessfully) t.Result.Dispose();
            else _ = t.Exception; // observed
        }, TaskScheduler.Default);

    private void ReleaseAll()
    {
        foreach (var entry in entries.Values) Release(entry);
        entries.Clear();
        downloader.Forget();
    }

    public void Dispose()
    {
        stop.Cancel();
        ReleaseAll();
        downloader.Dispose();
    }
}
