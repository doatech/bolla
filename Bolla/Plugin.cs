using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Bolla.Core;
using Bolla.Core.Drawings;
using Bolla.Ui;
using Dalamud.Game.Command;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Networking.Http;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using Lumina.Excel.Sheets;

namespace Bolla;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/bolla";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IGameGui GameGui { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static ITextureProvider Textures { get; private set; } = null!;
    [PluginService] internal static ITextureSubstitutionProvider Replaced { get; private set; } = null!;
    [PluginService] internal static ITextureReadbackProvider Readback { get; private set; } = null!;
    [PluginService] internal static IKeyState Keys { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IDataManager Data { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IContextMenu ContextMenu { get; private set; } = null!;
    [PluginService] internal static INotificationManager Notifications { get; private set; } = null!;
    [PluginService] internal static IReliableFileStorage Files { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    public Configuration Config { get; }

    private readonly ProfileCache cache = new();
    private readonly DiscordConnection discord;
    private readonly RelayClient relay;
    private readonly NearbyPlayers nearby;
    private readonly Pictures pictures;
    private readonly WindowSystem windows = new("Bolla");
    private readonly MainWindow mainWindow;
    private readonly Overlay overlay;
    private readonly PlayerMenu playerMenu;
    private readonly Alerts alerts = new();
    // The relay task is not awaited on unload, so its callbacks can still arrive afterwards.
    private volatile bool disposed;

    public Plugin()
    {
        Config = Configuration.Load();

        // As GameArt.World, but that one is only for the game thread.
        var worlds = Data.GetExcelSheet<World>().Where(world => world.Name.ExtractText().Length > 0).Select(world => world.RowId).ToHashSet();
        Action<string> log = message => { if (!disposed) Log.Information("{Message}", message); };
        discord = new DiscordConnection(new DiscordSignIn(NewHttpHandler, Util.OpenLink, log),
            Path.Combine(PluginInterface.ConfigDirectory.FullName, "discord.bin"), WindowsSecret.Encrypt, WindowsSecret.Decrypt, log);
        _ = discord.LoadAsync();
        relay = new RelayClient(NewHttpHandler(), () => nearby?.Session, Config.RelaySettings, cache, log, OnPublishedChanged)
        {
            Worlds = worlds, Around = () => nearby!.Around(), BlockedChanged = OnBlockedChanged, FriendsFetched = OnFriendsFetched, DiscordAccess = discord.AccessAsync, Returned = OnReturned, NotShownChanged = OnNotShownChanged,
        };
        discord.Changed += relay.RetryRefused;
        nearby = new NearbyPlayers(Config, relay, OnCharacterChanged);

        pictures = new Pictures(Config);
        Fonts.Load(PluginInterface.UiBuilder.FontAtlas);
        mainWindow = new MainWindow(Config, relay, pictures, () => nearby.Session, () => nearby.Pills, () => nearby.BubblesNear, discord);
        windows.AddWindow(mainWindow);
        overlay = new Overlay(Config, nearby, mainWindow, pictures);
        playerMenu = new PlayerMenu(relay, mainWindow.Actions, () => nearby.Session);

        CommandManager.AddHandler(Command, new CommandInfo((_, _) => mainWindow.Toggle())
        {
            HelpMessage = "Open or close the Bolla window.",
        });

        PluginInterface.UiBuilder.Draw += Draw;
        PluginInterface.UiBuilder.OpenConfigUi += mainWindow.ToggleSettings;
        PluginInterface.UiBuilder.OpenMainUi += mainWindow.Toggle;
        Framework.Update += nearby.Update;
        Framework.Update += CheckConnection;
        relay.RequestReceived += OnRequestReceived;
        relay.Start();

        _ = Task.Run(Warm);
    }

    public void Dispose()
    {
        disposed = true;
        discord.Unload();
        discord.Cancel();
        playerMenu.Dispose();
        relay.Dispose();
        Framework.Update -= CheckConnection;
        Framework.Update -= nearby.Update;
        PluginInterface.UiBuilder.OpenMainUi -= mainWindow.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi -= mainWindow.ToggleSettings;
        PluginInterface.UiBuilder.Draw -= Draw;
        CommandManager.RemoveHandler(Command);
        windows.RemoveAllWindows();
        mainWindow.Dispose();
        Fonts.Dispose();
        pictures.Dispose();
        CrestArt.Dispose();
        LogoArt.Dispose();
        PopArt.Dispose();
        // A note that is still open has not been saved yet.
        Config.Save();
        Config.FinishSaving();
    }

    // .NET tries the addresses of a server one after the other, so for someone whose IPv6 is broken every request would time out before it gets
    // to IPv4. This tries them almost at once and takes the first that answers.
    internal static SocketsHttpHandler NewHttpHandler() => new() { ConnectCallback = CancellableConnect.Of(new HappyEyeballsCallback().ConnectCallback) };

    // .NET compiles a method when it first runs. For the first frame of a window that is hundreds at once, which froze the game for a moment.
    // Not the drawings: they are many, few of them are ever seen, and they run on another thread.
    private void Warm()
    {
        const BindingFlags all = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        try
        {
            // Takes a moment the first time, too.
            Pops.Background("");
            Data.GetExcelSheet<World>();
            foreach (var type in typeof(Plugin).Assembly.GetTypes().Where(type => !type.ContainsGenericParameters && !type.IsSubclassOf(typeof(Delegate)) && type.Namespace != typeof(PopParts).Namespace))
            {
                foreach (var method in type.GetMembers(all).OfType<MethodBase>().Where(method => !method.IsAbstract && !method.ContainsGenericParameters))
                {
                    if (disposed) return;
                    RuntimeHelpers.PrepareMethod(method.MethodHandle);
                }
            }
        }
        catch (Exception e)
        {
            Log.Debug(e, "Could not prepare the windows");
        }
    }

    private void Draw()
    {
        overlay.Draw();
        windows.Draw();
        pictures.Tidy();
    }

    private void OnCharacterChanged(bool ask)
    {
        // It may show what a friend shows only to the character before.
        mainWindow.CloseOther();
        if (ask) mainWindow.Show();
    }

    private void CheckConnection(IFramework framework)
    {
        // It can wait until the fight is over.
        if (!Config.Me.Online || !ClientState.IsLoggedIn || GameState.InDutyOrCombat) return;
        if (alerts.Next(relay.Connection, TimeSpan.FromMilliseconds(Environment.TickCount64)) is { } text)
            PlayerActions.Notify(text, NotificationType.Warning, mainWindow.ShowSharing);
    }

    private void OnRequestReceived(IReadOnlyList<Person> people)
    {
        if (disposed) return;
        _ = Framework.RunOnFrameworkThread(() =>
        {
            if (disposed) return;
            PlayerActions.Notify(people.Count == 1 ? $"{ScreenshotMode.Name(people[0].Name, "Someone")} wants to be friends." : $"{people.Count} players want to be friends.", NotificationType.Info);
        });
    }

    private void OnPublishedChanged(string ident, bool published, bool wasDeleted)
    {
        if (disposed) return;
        _ = Framework.RunOnFrameworkThread(() =>
        {
            if (disposed || Config.SetStored(ident, published)) return;
            if (wasDeleted) PlayerActions.Notify("That character's profile, friends and blocks are gone from our server now.", NotificationType.Success);
            else PlayerActions.Notify(PrivacyText.NothingToDelete, NotificationType.Warning);
        });
    }

    private void OnNotShownChanged(string ident, bool notShown)
    {
        if (disposed) return;
        _ = Framework.RunOnFrameworkThread(() =>
        {
            if (!disposed) Config.SetNotShown(ident, notShown);
        });
    }

    private Task OnReturned(string ident, Profile profile) => Framework.RunOnFrameworkThread(() =>
    {
        if (disposed || Config.Characters.GetValueOrDefault(ident) is not { } character) return;
        character.Profile = profile;
        Config.Save();
        if (ident == Config.MyIdent) mainWindow.StartAgain();
    });

    private void OnBlockedChanged(string ident, IReadOnlySet<string> blocked)
    {
        if (disposed) return;
        _ = Framework.RunOnFrameworkThread(() =>
        {
            if (disposed || Config.Characters.GetValueOrDefault(ident) is not { } character || blocked.SetEquals(character.Blocked)) return;
            character.Blocked = [.. blocked];
            Config.Save();
        });
    }

    private void OnFriendsFetched(string ident, Uri server, IReadOnlySet<string> friends)
    {
        if (disposed) return;
        _ = Framework.RunOnFrameworkThread(() =>
        {
            // Not if the profile was deleted meanwhile, and the friends with it.
            if (!disposed && Config.PublishedIdents.Contains(ident) && Config.Characters.GetValueOrDefault(ident) is { DeletionDue: false } character && character.SetFriends(server, friends)) Config.Save();
        });
    }
}
