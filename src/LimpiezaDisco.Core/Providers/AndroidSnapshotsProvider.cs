namespace LimpiezaDisco.Core.Providers;

public sealed class AndroidSnapshotsProvider : ICategoryProvider
{
    public CleanupCategory Category { get; } = new(
        "android-snapshots",
        "Snapshots del emulador Android",
        "Borra el snapshot de arranque rápido (*.avd/snapshots/default_boot). El próximo arranque será más lento (cold boot). No borra userdata ni los snapshots que guardaste con nombre.",
        RiskLevel.Safe);

    public bool IsSupported => HostPlatform.IsDesktop;

    public IReadOnlyList<string> GetRoots()
    {
        var avd = Path.Combine(KnownPaths.Home, ".android", "avd");
        if (!Directory.Exists(avd))
        {
            return [];
        }

        return Directory.GetDirectories(avd, "*.avd")
            .Select(static d => Path.Combine(d, "snapshots", "default_boot"))
            .Where(Directory.Exists)
            .ToList();
    }
}
