using System.Buffers.Binary;
using System.Net;
using System.Text;
using Bolla.Core;

namespace Bolla.Tests;

// Just enough of each format to be recognised; the headers follow the specifications byte by byte.
internal static class TestPicture
{
    private static byte[] Big(uint value)
    {
        var b = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(b, value);
        return b;
    }

    private static byte[] Little(uint value) => [.. Big(value).Reverse()];
    public static byte[] Chunk(string type, params byte[] content) => [.. Big((uint)content.Length), .. Encoding.ASCII.GetBytes(type), .. content, 0, 0, 0, 0];

    public static byte[] Png(uint width, uint height, params byte[] extra) =>
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. Chunk("IHDR", [.. Big(width), .. Big(height), 8, 6, 0, 0, 0]), .. extra,
        .. Chunk("IDAT", 1, 2, 3), .. Chunk("IEND"),
    ];

    public static byte[] Segment(byte marker, params byte[] content) => [0xFF, marker, (byte)(content.Length + 2 >> 8), (byte)(content.Length + 2), .. content];
    public static byte[] Sof(byte marker, int width, int height) =>
        Segment(marker, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 1, 1, 0x11, 0);

    public static byte[] Jpeg(params byte[] frame) =>
        [0xFF, 0xD8, .. Segment(0xE0, "JFIF\0"u8.ToArray()), .. frame, .. Segment(0xDA, 1, 1, 0, 0, 63, 0), 1, 2, 3, 0xFF, 0xD9];

    public static byte[] RiffChunk(string type, params byte[] content) =>
        [.. Encoding.ASCII.GetBytes(type), .. Little((uint)content.Length), .. content, .. new byte[content.Length % 2]];

    public static byte[] WebP(params byte[] chunks) => [.. "RIFF"u8, .. Little((uint)chunks.Length + 4), .. "WEBP"u8, .. chunks];
    public static byte[] Lossy(int width, int height) =>
        RiffChunk("VP8 ", 0, 0, 0, 0x9D, 0x01, 0x2A, (byte)width, (byte)(width >> 8), (byte)height, (byte)(height >> 8), 0);
    public static byte[] Lossless(uint width, uint height) => RiffChunk("VP8L", [0x2F, .. Little(width - 1 | height - 1 << 14)]);
    public static byte[] Extended(byte flags, uint width, uint height) =>
        RiffChunk("VP8X", [flags, 0, 0, 0, .. Little(width - 1)[..3], .. Little(height - 1)[..3]]);
}

public class PictureHeaderTests
{
    public static TheoryData<string, byte[]> Still => new()
    {
        { "png", TestPicture.Png(300, 200) },
        { "png with text", TestPicture.Png(300, 200, TestPicture.Chunk("tEXt", 65)) },
        { "jpeg", TestPicture.Jpeg(TestPicture.Sof(0xC0, 300, 200)) },
        { "progressive jpeg", TestPicture.Jpeg([.. TestPicture.Segment(0xC4, 0, 0), 0xFF, .. TestPicture.Sof(0xC2, 300, 200)]) },
        { "lossy webp", TestPicture.WebP(TestPicture.Lossy(300, 200)) },
        { "lossless webp", TestPicture.WebP(TestPicture.Lossless(300, 200)) },
        { "extended webp", TestPicture.WebP([.. TestPicture.Extended(0x10, 300, 200), .. TestPicture.RiffChunk("ALPH", 0), .. TestPicture.Lossy(300, 200)]) },
    };

    [Fact]
    public void DeepColoursAreFound()
    {
        var picture = TestPicture.Png(300, 200);
        Assert.False(PictureHeader.IsDeep(picture));
        picture[24] = 16;
        Assert.NotNull(PictureHeader.Read(picture));
        Assert.True(PictureHeader.IsDeep(picture));
        Assert.False(PictureHeader.IsDeep([]));
    }

    [Theory]
    [MemberData(nameof(Still))]
    public void ReadsTheSizeAndSurvivesDamage(string name, byte[] file)
    {
        Assert.Equal(((uint, uint)?)(300u, 200u), PictureHeader.Read(file));

        // Cut anywhere, or with any bytes changed: an answer, never an exception.
        for (var length = 0; length < file.Length; length++) PictureHeader.Read(file.AsSpan(0, length));
        var random = new Random(4711);
        for (var i = 0; i < 20_000; i++)
        {
            var damaged = file.ToArray();
            for (var n = random.Next(1, 5); n > 0; n--) damaged[random.Next(damaged.Length)] = random.Next(3) == 0 ? (byte)0xFF : (byte)random.Next(256);
            PictureHeader.Read(damaged);
        }
        Assert.NotEmpty(name);
    }

    public static TheoryData<string, byte[]> Refused => new()
    {
        { "empty", [] },
        { "html", "<html>not a picture</html>"u8.ToArray() },
        { "gif", [.. "GIF89a"u8, 10, 0, 10, 0, 0, 0, 0] },
        { "apng", TestPicture.Png(300, 200, TestPicture.Chunk("acTL", 0, 0, 0, 2, 0, 0, 0, 0)) },
        { "second png header", TestPicture.Png(300, 200, TestPicture.Chunk("IHDR", new byte[13])) },
        { "png without an end", TestPicture.Png(300, 200)[..^12] },
        { "png with a huge chunk", TestPicture.Png(300, 200, 0xFF, 0xFF, 0xFF, 0xFF, 65, 65, 65, 65) },
        { "jpeg without a frame", TestPicture.Jpeg() },
        { "jpeg with two frames", TestPicture.Jpeg([.. TestPicture.Sof(0xC0, 300, 200), .. TestPicture.Sof(0xC0, 9000, 9000)]) },
        { "lossless jpeg", TestPicture.Jpeg(TestPicture.Sof(0xC3, 300, 200)) },
        { "jpeg of endless scans", [.. TestPicture.Jpeg(TestPicture.Sof(0xC2, 300, 200)), .. Enumerable.Repeat(TestPicture.Segment(0xDA, 1, 1, 0, 0, 0, 0), 100).SelectMany(s => s)] },
        { "animated webp", TestPicture.WebP([.. TestPicture.Extended(0x02, 300, 200), .. TestPicture.RiffChunk("ANIM", new byte[6])]) },
        { "animation without the flag", TestPicture.WebP([.. TestPicture.Extended(0, 300, 200), .. TestPicture.RiffChunk("ANMF", new byte[16]), .. TestPicture.Lossy(300, 200)]) },
        { "webp that lies about its size", TestPicture.WebP([.. TestPicture.Extended(0, 300, 200), .. TestPicture.Lossless(16000, 16000)]) },
        { "webp without a picture", TestPicture.WebP(TestPicture.Extended(0, 300, 200)) },
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public void RefusesWhatIsNotOneStillPicture(string name, byte[] file) => Assert.True(PictureHeader.Read(file) is null, name);
}

public class PictureDownloaderTests
{
    private const string Link = "https://i.postimg.cc/AbCdE123/picture.png";

    private sealed class Host(Func<CancellationToken, Task<HttpResponseMessage>> answer) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            lock (Requests) Requests.Add(request);
            return answer(ct);
        }
    }

    private static Host Serving(HttpContent content, HttpStatusCode code = HttpStatusCode.OK) => new(_ => Task.FromResult(new HttpResponseMessage(code) { Content = content }));

    private static async Task<string> Problem(HttpMessageHandler host, string link = Link)
    {
        using var downloader = new PictureDownloader(host);
        return (await Assert.ThrowsAsync<InvalidDataException>(() => downloader.GetAsync(link, PictureUse.Portrait, CancellationToken.None))).Message;
    }

    [Fact]
    public async Task ReturnsCheckedBytesAndSaysNothingAboutUs()
    {
        var picture = TestPicture.Png(2048, 1);
        var host = Serving(new ByteArrayContent(picture)); // no content type: the bytes decide
        using var downloader = new PictureDownloader(host);
        Assert.Equal(picture, await downloader.GetAsync(Link, PictureUse.Banner, CancellationToken.None));
        var request = Assert.Single(host.Requests);
        Assert.Equal(Link, request.RequestUri!.ToString());
        Assert.Empty(request.Headers);
    }

    [Fact]
    public async Task RefusesOtherLinksWithoutAsking()
    {
        var host = Serving(new ByteArrayContent(TestPicture.Png(1, 1)));
        Assert.Contains("not a picture link", await Problem(host, "https://evil.com/AbCdE12.png"));
        Assert.Empty(host.Requests);
    }

    [Theory]
    [InlineData(302, "Bolla couldn't find a picture at this link.")]
    [InlineData(404, "Bolla couldn't find a picture at this link.")]
    [InlineData(500, "Bolla couldn't download the picture.")]
    public async Task ExplainsRefusals(int code, string message) =>
        Assert.Equal(message, await Problem(Serving(new ByteArrayContent(TestPicture.Png(1, 1)), (HttpStatusCode)code)));

    [Theory]
    [InlineData(2049, 1)]
    [InlineData(1, uint.MaxValue)]
    [InlineData(0, 1)]
    public async Task RefusesSizesOutsideTheLimit(uint width, uint height) =>
        Assert.Contains("2048", await Problem(Serving(new ByteArrayContent(TestPicture.Png(width, height)))));

    [Fact]
    public async Task StopsReadingPastFiveMegabytes()
    {
        var body = new EndlessStream();
        Assert.Contains("5 MB", await Problem(Serving(new StreamContent(body))));
        Assert.InRange(body.BytesRead, 5 << 20, 6 << 20);

        // Announced: not read at all.
        body = new EndlessStream();
        var content = new StreamContent(body);
        content.Headers.ContentLength = (5 << 20) + 1;
        Assert.Contains("5 MB", await Problem(Serving(content)));
        Assert.Equal(0, body.BytesRead);
    }

    [Fact]
    public async Task GivesUpOnASlowHostButPassesOnTheCallersCancel()
    {
        var host = new Host(async ct =>
        {
            await Task.Delay(System.Threading.Timeout.Infinite, ct);
            return null!;
        });
        using var downloader = new PictureDownloader(host) { Timeout = TimeSpan.FromMilliseconds(50) };
        var e = await Assert.ThrowsAsync<InvalidDataException>(() => downloader.GetAsync(Link, PictureUse.Portrait, CancellationToken.None));
        Assert.Contains("too long", e.Message);

        using var patient = new PictureDownloader(host);
        using var cancel = new CancellationTokenSource(50);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => patient.GetAsync(Link, PictureUse.Portrait, cancel.Token));
    }

    private static string Numbered(int i) => $"https://i.postimg.cc/AbCdE12{i}/picture.png";

    [Fact]
    public async Task AFileIsDownloadedOnceForAllSizesUntilItIsForgotten()
    {
        var host = new Host(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(TestPicture.Png(1, 1)) }));
        using var downloader = new PictureDownloader(host);
        foreach (var use in Enum.GetValues<PictureUse>())
            for (var zoom = 0; zoom <= 3; zoom++) Assert.Equal(TestPicture.Png(1, 1), await downloader.GetAsync(Link, use, CancellationToken.None, zoom));
        Assert.Single(host.Requests);

        downloader.Forget();
        await downloader.GetAsync(Link, PictureUse.Bubble, CancellationToken.None);
        Assert.Equal(2, host.Requests.Count);
    }

    [Fact]
    public async Task KeepsOnlyTheFilesUsedLast()
    {
        // 5 MB each, with bytes after the end of the picture: six fit.
        var file = new byte[5 << 20];
        TestPicture.Png(1, 1).CopyTo(file, 0);
        var host = new Host(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(file) }));
        using var downloader = new PictureDownloader(host);
        Task Get(int i) => downloader.GetAsync(Numbered(i), PictureUse.Bubble, CancellationToken.None);
        for (var i = 0; i < 6; i++) await Get(i);
        await Get(0);
        Assert.Equal(6, host.Requests.Count);
        await Get(6); // number 1 has to go
        await Get(0);
        Assert.Equal(7, host.Requests.Count);
        await Get(1);
        Assert.Equal(8, host.Requests.Count);
    }

    [Fact]
    public async Task DownloadsFourAtOnce()
    {
        var release = new TaskCompletionSource();
        var host = new Host(async _ =>
        {
            await release.Task;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(TestPicture.Png(1, 1)) };
        });
        using var downloader = new PictureDownloader(host);
        var all = Enumerable.Range(0, 10).Select(i => downloader.GetAsync(Numbered(i), PictureUse.Portrait, CancellationToken.None)).ToList();
        int Asked()
        {
            lock (host.Requests) return host.Requests.Count;
        }
        for (var i = 0; i < 250 && Asked() < 4; i++) await Task.Delay(20);
        await Task.Delay(100); // time for a fifth
        Assert.Equal(4, Asked());
        release.SetResult();
        await Task.WhenAll(all);
        Assert.Equal(10, host.Requests.Count);
    }

    private sealed class EndlessStream : Stream
    {
        public long BytesRead { get; private set; }
        public override int Read(byte[] buffer, int offset, int count)
        {
            BytesRead += count;
            return count;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
