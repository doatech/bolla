using System.Net;
using System.Net.Sockets;
using Bolla.Core;

namespace Bolla.Tests;

public class CancellableConnectTests
{
    [Fact]
    public async Task AConnectionThatNeverEndsDoesNotHoldUpTheNext()
    {
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var attempts = 0;
        using var handler = new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromMilliseconds(200),
            ConnectCallback = CancellableConnect.Of(async (context, ct) =>
            {
                if (++attempts == 1) await new TaskCompletionSource().Task; // as Dalamud's does once it is cancelled
                var client = new TcpClient();
                await client.ConnectAsync(IPAddress.Loopback, context.DnsEndPoint.Port, ct);
                return client.GetStream();
            }),
        };
        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(5) };
        var url = $"http://127.0.0.1:{((IPEndPoint)server.LocalEndpoint).Port}";
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => http.GetAsync(url));

        var answer = http.GetAsync(url);
        using var accepted = await server.AcceptTcpClientAsync().WaitAsync(TimeSpan.FromSeconds(5));
        await accepted.GetStream().WriteAsync("HTTP/1.1 204 No Content\r\n\r\n"u8.ToArray());
        Assert.Equal(HttpStatusCode.NoContent, (await answer).StatusCode);
        Assert.Equal(2, attempts);
    }
}
