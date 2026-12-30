// Just enough of Dalamud and of Plugin for Configuration.cs, which the tests compile as it is.
namespace Dalamud.Configuration
{
    public interface IPluginConfiguration
    {
        int Version { get; set; }
    }
}

namespace Bolla
{
    internal static class Plugin
    {
        public static readonly StandIn PluginInterface = new(), Log = PluginInterface, Files = PluginInterface;

        internal sealed class StandIn
        {
            public Dalamud.Configuration.IPluginConfiguration? Stored;
            public Action<Dalamud.Configuration.IPluginConfiguration>? Saving;
            // What GetPluginConfig throws, for a file Dalamud can't read.
            public Exception? Failing;
            public string? Backup;
            public FileInfo ConfigFile = new(Path.Combine(AppContext.BaseDirectory, "no-such-file.json"));
            public DirectoryInfo ConfigDirectory = new(AppContext.BaseDirectory);

            public Dalamud.Configuration.IPluginConfiguration? GetPluginConfig() => Failing is null ? Stored : throw Failing;
            public void SavePluginConfig(Dalamud.Configuration.IPluginConfiguration config) => Saving?.Invoke(config);
            public Task<string> ReadAllTextAsync(string path, bool forceBackup) =>
                Backup is not null && forceBackup ? Task.FromResult(Backup) : Task.FromException<string>(new FileNotFoundException());
            public void Error(Exception e, string message) { }
            public void Warning(string message) { }
            public void Warning(Exception e, string message) { }
        }
    }
}
