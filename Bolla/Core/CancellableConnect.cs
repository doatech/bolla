using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Bolla.Core;

public static class CancellableConnect
{
    // Dalamud's HappyEyeballsCallback never returns when .NET cancels it, which happens when a server doesn't answer at all for about 15 seconds.
    // .NET then waits for that connection forever and opens no other one, so the server stayed out of reach until the plugin was loaded again.
    public static Func<SocketsHttpConnectionContext, CancellationToken, ValueTask<Stream>> Of(Func<SocketsHttpConnectionContext, CancellationToken, ValueTask<Stream>> connect) =>
        (context, ct) => new(connect(context, ct).AsTask().WaitAsync(ct));
}
