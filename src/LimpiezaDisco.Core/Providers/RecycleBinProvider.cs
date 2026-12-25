using System.Runtime.InteropServices;

namespace LimpiezaDisco.Core.Providers;

public sealed class RecycleBinProvider : ICategoryProvider
{
    private const uint SherbNoConfirmation = 0x00000001;
    private const uint SherbNoProgressUi = 0x00000002;
    private const uint SherbNoSound = 0x00000004;
    private const int AlreadyEmpty = unchecked((int)0x8000FFFF); // E_UNEXPECTED

    public CleanupCategory Category { get; } = new(
        "recycle-bin",
        "Papelera",
        "Vacía la papelera de reciclaje. Los archivos que enviaste ahí se pierden.",
        RiskLevel.Safe);

    public bool IsSupported => HostPlatform.IsDesktop;

    public bool IsSharedRoot => true;

    public IReadOnlyList<string> GetRoots()
    {
        if (OperatingSystem.IsWindows())
        {
            // Solo la papelera de este usuario: es lo único que vacía SHEmptyRecycleBin.
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var sid = identity.User?.Value;
            return sid is null
                ? []
                : DriveInfo.GetDrives()
                    .Where(static d => d.DriveType == DriveType.Fixed && d.IsReady)
                    .Select(d => Path.Combine(d.RootDirectory.FullName, "$Recycle.Bin", sid))
                    .Where(Directory.Exists)
                    .ToList();
        }

        var trash = HostPlatform.IsMac
            ? Path.Combine(KnownPaths.Home, ".Trash")
            : Path.Combine(KnownPaths.Home, ".local", "share", "Trash");
        return Directory.Exists(trash) ? [trash] : [];
    }

    public IReadOnlyList<PathCleanOutcome> Empty(bool dryRun)
    {
        var roots = GetRoots();
        if (dryRun || !OperatingSystem.IsWindows())
        {
            var scope = new CleanScope(KeepRoot: true);
            return roots.Select(root => PathDeleter.TryDelete(root, dryRun, scope)).ToList();
        }

        var before = roots.Sum(static r => FolderSize.Calculate(r));
        var hr = SHEmptyRecycleBin(IntPtr.Zero, null, SherbNoConfirmation | SherbNoProgressUi | SherbNoSound);
        if (hr is not 0 and not AlreadyEmpty)
        {
            return [new PathCleanOutcome("papelera", false, 0, $"HRESULT 0x{hr:X8}")];
        }

        var after = roots.Sum(static r => FolderSize.Calculate(r));
        return [new PathCleanOutcome("papelera", true, Math.Max(0, before - after), null)];
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, uint dwFlags);
}
