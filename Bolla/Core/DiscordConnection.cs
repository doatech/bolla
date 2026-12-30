using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Bolla.Core;

// The player's Discord account, from "Connect Discord" until "Disconnect". One for all characters on this PC. What it takes to ask Discord again
// is in one file of its own, encrypted, and is read from there each time: another game on the same PC may have renewed it.
// Everything runs on the thread pool, also when it is called from the game's thread.
public sealed class DiscordConnection(DiscordSignIn signIn, string file, Func<byte[], byte[]> encrypt, Func<byte[], byte[]> decrypt, Action<string> log)
{
    private const string CannotSave = "Bolla can't save the Discord connection on this PC.";

    private sealed record Saved(string Refresh, string Name);

    // One at a time, as a way back in works only once: here, and with the other games on this PC.
    private static readonly TimeSpan OthersTurn = TimeSpan.FromSeconds(50);
    private readonly SemaphoreSlim turn = new(1, 1);
    private volatile string? name;
    private Task<DiscordAccount?>? connecting;
    private CancellationTokenSource stop = new();
    private volatile CancellationTokenSource? waiting;
    private volatile bool isUnloaded;

    // Null when not connected, "" when Bolla can't use the name.
    public string? Name => name;
    // For the player to approve in the browser.
    public bool IsWaiting => waiting is not null;
    // Connected or disconnected. On a thread-pool thread.
    public event Action? Changed;

    public Task LoadAsync() => InTurnAsync(() => Task.FromResult(Read() is not null));

    // Null when the player said no on Discord. Only one at a time, wherever they click. This and Cancel are for the game's thread.
    public Task<DiscordAccount?> ConnectAsync()
    {
        if (connecting is { IsCompleted: false } && !stop.IsCancellationRequested) return connecting;
        var mine = stop = new CancellationTokenSource();
        return connecting = Task.Run(async () =>
        {
            var account = await ConnectAsync(mine);
            if (account is not null) Changed?.Invoke();
            return account;
        });
    }

    public void Cancel() => stop.Cancel();

    private async Task<DiscordAccount?> ConnectAsync(CancellationTokenSource mine)
    {
        try
        {
            // In another game on this PC the player may have connected already.
            var isConnected = await InTurnAsync(() => Task.FromResult(Read() is not null));
            mine.Token.ThrowIfCancellationRequested();
            if (isConnected) return await ReadAgainAsync();
            waiting = mine;
            if (await signIn.SignInAsync(Arrived, mine.Token) is not var (account, refresh)) return null;
            return await InTurnAsync(async () =>
            {
                await SaveAsync(new(refresh, account.Name ?? ""));
                return account;
            });
        }
        finally
        {
            Arrived();
        }

        // Another one may have begun after this one was cancelled.
        void Arrived() => Interlocked.CompareExchange(ref waiting, null, mine);
    }

    public async Task<DiscordAccount> ReadAgainAsync() =>
        await RenewAsync(signIn.ReadAgainAsync, account => account.Name ?? "") ?? throw new DiscordException("Discord isn't connected any more, so you'll need to connect it again.");

    // For Bolla's server to ask Discord whose it is. Null when not connected, or not any more.
    public Task<string?> AccessAsync() => RenewAsync(signIn.AccessAsync, _ => null);

    // ask: with the way back in, and what to do with the next one. nameOf: null when it didn't find out.
    private Task<T?> RenewAsync<T>(Func<string, Action<string>, Task<T>> ask, Func<T, string?> nameOf) where T : class => InTurnAsync(async () =>
    {
        if (Read() is not { } saved) return null;
        var refresh = saved.Refresh;
        try
        {
            var answer = await ask(refresh, next => Write(saved with { Refresh = refresh = next }));
            if (nameOf(answer) is { } now && now != saved.Name) await SaveAsync(new(refresh, now));
            return answer;
        }
        catch (DiscordException e) when (e.IsOver)
        {
            Forget();
            return null;
        }
        catch (Exception e) when (IsOfFile(e))
        {
            throw await GiveUpAsync(refresh, e);
        }
    });

    // Whether Discord confirmed it. On this PC it is gone either way.
    public async Task<bool> DisconnectAsync()
    {
        name = null;
        var isEnded = await InTurnAsync(async () =>
        {
            var isThere = File.Exists(file);
            var saved = Read();
            name = null;
            var isDone = saved is null ? !isThere : await signIn.SignOutAsync(saved.Refresh);
            // If the game ends before that, or nobody can be told any more, the player still sees next time that Bolla is connected.
            if (isDone || !isUnloaded) Forget();
            return isDone;
        });
        Changed?.Invoke();
        return isEnded;
    }

    public bool IsUnloaded => isUnloaded;
    public void Unload() => isUnloaded = true;

    private Task<T> InTurnAsync<T>(Func<Task<T>> work) => Task.Run(async () =>
    {
        await turn.WaitAsync();
        try
        {
            using var others = await LockAsync();
            return await work();
        }
        finally
        {
            turn.Release();
        }
    });

    // Null when it can't be had: then without it, rather than not at all.
    private async Task<FileStream?> LockAsync()
    {
        var until = DateTime.UtcNow + OthersTurn;
        while (true)
        {
            try
            {
                return new FileStream(file + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception e) when (IsInUse(e) && DateTime.UtcNow < until)
            {
                await Task.Delay(100);
            }
            catch (Exception e) when (IsOfFile(e))
            {
                return null;
            }
        }
    }

    // A virus scanner or a backup may have the file open for a moment.
    private static T Patiently<T>(Func<T> work)
    {
        for (var tries = 5; ; tries--)
        {
            try
            {
                return work();
            }
            catch (Exception e) when (tries > 1 && (IsInUse(e) || e is UnauthorizedAccessException))
            {
                Thread.Sleep(100);
            }
        }
    }

    // Not when something isn't there: those have types of their own.
    private static bool IsInUse(Exception e) => e.GetType() == typeof(IOException);

    private async Task SaveAsync(Saved saved)
    {
        try
        {
            Write(saved);
        }
        catch (Exception e) when (IsOfFile(e))
        {
            throw await GiveUpAsync(saved.Refresh, e);
        }
    }

    // Nothing that can't be found again later stays open at Discord.
    private async Task<DiscordException> GiveUpAsync(string refresh, Exception e)
    {
        log($"Could not save the Discord connection: {e.GetType().Name}");
        Forget();
        await signIn.SignOutAsync(refresh);
        return new(CannotSave, e);
    }

    private static bool IsOfFile(Exception e) => e is IOException or UnauthorizedAccessException or CryptographicException;

    private void Write(Saved saved)
    {
        // Never half a file, also when the game ends in the middle of it.
        var next = file + ".new";
        var data = encrypt(JsonSerializer.SerializeToUtf8Bytes(saved));
        Patiently(() =>
        {
            File.WriteAllBytes(next, data);
            File.Move(next, file, overwrite: true);
            return true;
        });
        name = saved.Name;
    }

    private Saved? Read()
    {
        Saved? saved = null;
        try
        {
            if (File.Exists(file)) saved = JsonSerializer.Deserialize<Saved>(decrypt(Patiently(() => File.ReadAllBytes(file))));
        }
        catch (Exception e) when (IsOfFile(e) || e is JsonException)
        {
            // Such as one that was copied from another PC.
            log($"Could not read the Discord connection: {e.GetType().Name}");
        }
        if (saved is not { Refresh.Length: > 0, Name: not null }) saved = null;
        name = saved?.Name;
        return saved;
    }

    private void Forget()
    {
        name = null;
        try
        {
            Patiently(() =>
            {
                File.Delete(file);
                File.Delete(file + ".new");
                return true;
            });
        }
        catch (Exception e) when (IsOfFile(e))
        {
            log($"Could not delete the Discord connection: {e.GetType().Name}");
        }
    }
}
