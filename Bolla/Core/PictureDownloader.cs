using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Bolla.Core;

// Fetches profile pictures. Whoever runs the picture host learns that someone looked, so the request says nothing else about us.
public sealed class PictureDownloader : IDisposable
{
    private const int MaxBytes = 5 << 20, MaxSide = 2048, MaxAtOnce = 4, MaxKept = 32 << 20;

    private readonly HttpClient http;
    private readonly SemaphoreSlim slots = new(MaxAtOnce);
    // The files used last, the newest at the end. Postimages has one file for every size, so bubble, profile and each zoom need the same one.
    private readonly List<(string Url, byte[] Bytes)> kept = [];

    public PictureDownloader(HttpMessageHandler handler)
    {
        if (handler is SocketsHttpHandler sockets)
        {
            sockets.AllowAutoRedirect = false;
            sockets.UseCookies = false; // on by default
        }
        http = new HttpClient(handler) { Timeout = System.Threading.Timeout.InfiniteTimeSpan }; // its own would not cover the body
    }

    internal TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(15);

    // The checked bytes of a still PNG, JPEG or WebP within the limits, or an exception whose Message can be shown.
    // On the thread pool from the start, so nothing of it continues on a caller's game thread.
    public Task<byte[]> GetAsync(string canonical, PictureUse use, CancellationToken ct, int zoom = 0) => Task.Run(async () =>
    {
        if (!PictureLink.IsCanonical(canonical)) throw new InvalidDataException("This is not a picture link we accept.");
        await slots.WaitAsync(ct);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        try
        {
            var url = PictureLink.FetchUrl(canonical, use, zoom);
            if (Kept(url) is { } before) return before;
            limit.CancelAfter(Timeout);
            var bytes = await DownloadAsync(url, limit.Token);
            Check(bytes);
            Keep(url, bytes);
            return bytes;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new InvalidDataException("The picture took too long to download.");
        }
        catch (Exception e) when (e is HttpRequestException or IOException && !ct.IsCancellationRequested)
        {
            throw new InvalidDataException("Bolla couldn't download the picture.", e);
        }
        finally
        {
            slots.Release();
        }
    }, ct);

    public void Forget()
    {
        lock (kept) kept.Clear();
    }

    private byte[]? Kept(string url)
    {
        lock (kept)
        {
            var at = kept.FindIndex(file => file.Url == url);
            if (at < 0) return null;
            var file = kept[at];
            kept.RemoveAt(at);
            kept.Add(file);
            return file.Bytes;
        }
    }

    private void Keep(string url, byte[] bytes)
    {
        lock (kept)
        {
            kept.RemoveAll(file => file.Url == url); // two at once
            kept.Add((url, bytes));
            for (var size = kept.Sum(file => file.Bytes.Length); size > MaxKept; size -= kept[0].Bytes.Length, kept.RemoveAt(0)) { }
        }
    }

    private async Task<byte[]> DownloadAsync(string url, CancellationToken ct)
    {
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        // A redirect is not followed: it could lead anywhere.
        if ((int)response.StatusCode is >= 300 and < 400 || response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
            throw new InvalidDataException("Bolla couldn't find a picture at this link.");
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaxBytes) throw TooBig();

        await using var body = await response.Content.ReadAsStreamAsync(ct);
        using var bytes = new MemoryStream();
        var buffer = new byte[64 * 1024];
        while (await body.ReadAsync(buffer, ct) is > 0 and var read)
        {
            if (bytes.Length + read > MaxBytes) throw TooBig();
            bytes.Write(buffer, 0, read);
        }
        return bytes.ToArray();
    }

    private static void Check(byte[] bytes)
    {
        if (PictureHeader.Read(bytes) is not var (width, height)) throw new InvalidDataException("Only PNG, JPEG and WebP pictures work, and they can't be animated.");
        if (width is < 1 or > MaxSide || height is < 1 or > MaxSide) throw new InvalidDataException($"This picture is too large, so it needs to be at most {MaxSide} x {MaxSide} pixels.");
    }

    private static InvalidDataException TooBig() => new("The picture file is too big, so it needs to be 5 MB at most.");

    public void Dispose() => http.Dispose();
}
