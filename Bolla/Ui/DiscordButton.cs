using System.Threading.Tasks;
using Bolla.Core;
using Dalamud.Interface.ImGuiNotification;

namespace Bolla.Ui;

// "Connect Discord" where sharing needs it. How it went is a notification, because the player may be anywhere in the game by then.
internal sealed class DiscordButton(DiscordConnection discord)
{
    private readonly WrappedText text = new();
    private Task? running;

    public bool IsConnected => discord.Name is not null;

    public void Connect()
    {
        if (running is { IsCompleted: false }) return;
        running = discord.ConnectAsync().ContinueWith(done =>
        {
            if (done.IsCanceled || discord.IsUnloaded) return;
            if (done.IsCompletedSuccessfully)
            {
                if (done.Result is null) PlayerActions.Notify("You declined on Discord's page, so Discord isn't connected.", NotificationType.Warning);
                else PlayerActions.Notify("Connected to Discord.", NotificationType.Success);
                return;
            }
            var error = done.Exception!.InnerException;
            if (error is not DiscordException) Plugin.Log.Error(error, "Could not connect Discord");
            PlayerActions.Notify((error as DiscordException)?.Message ?? "That didn't work, so try again.", NotificationType.Warning);
        }, TaskScheduler.Default);
    }

    public void Draw(in Canvas c, float x, ref float y, float w)
    {
        if (running is null or { IsCompleted: true })
        {
            if (c.TextButton("##connectdiscord", x, y, "Connect Discord", icon: Icons.OfSite("discord"))) Connect();
            y += 32f;
        }
        else if (DrawWaiting(c, x, ref y, w, discord.IsWaiting, text)) discord.Cancel();
    }

    // True when the player cancels.
    public static bool DrawWaiting(in Canvas c, float x, ref float y, float w, bool inBrowser, WrappedText text)
    {
        c.Spinner(x + 9f, y + 16f, 7f, c.P.Quiet);
        c.Text(Fonts.Body, x + 27f, y, 32f, c.P.Text, inBrowser ? "Waiting for your browser" : "Asking Discord");
        var cancels = inBrowser && c.TextButton("##nodiscord", x + w - c.TextButtonWidth("Cancel"), y, "Cancel");
        y += 32f;
        if (!inBrowser) return false;
        text.Text = "Approve Bolla in your browser and then come back to the game.";
        y += 6f + text.Draw(c, Fonts.Small, x, y + 6f, w, 18f, c.P.Quiet);
        return cancels;
    }
}
