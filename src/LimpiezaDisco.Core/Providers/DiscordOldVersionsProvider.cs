namespace LimpiezaDisco.Core.Providers;

public sealed class DiscordOldVersionsProvider : ICategoryProvider
{
    public CleanupCategory Category { get; } = new(
        "discord-old",
        "Discord (versiones antiguas)",
        "Borra carpetas app-* viejas de Discord y la carpeta download. Deja la versión más reciente. Discord no se desinstala.",
        RiskLevel.Safe);

    public bool IsSupported => OperatingSystem.IsWindows();

    public IReadOnlyList<string> GetRoots()
    {
        var local = Path.Combine(KnownPaths.LocalAppData, "Discord");
        if (!Directory.Exists(local))
        {
            return [];
        }

        var result = OldVersions(Directory.GetDirectories(local, "app-*")).ToList();
        var download = Path.Combine(local, "download");
        if (Directory.Exists(download))
        {
            result.Add(download);
        }

        return result;
    }

    /// <summary>
    /// Todas menos la más reciente, comparando como versión: como texto,
    /// "app-1.0.9100" quedaría por delante de "app-1.0.10000" y se borraría la vigente.
    /// </summary>
    public static IEnumerable<string> OldVersions(IEnumerable<string> appFolders) =>
        appFolders
            .Select(static path => (
                Path: path,
                Version: Version.TryParse(Path.GetFileName(path)["app-".Length..], out var v) ? v : null))
            .Where(static x => x.Version is not null)
            .OrderByDescending(static x => x.Version)
            .Skip(1)
            .Select(static x => x.Path);
}
