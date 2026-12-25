namespace LimpiezaDisco.Core;

/// <summary>Límites que comparten el escaneo y el borrado, para que ambos cuenten lo mismo.</summary>
/// <param name="KeepRoot">Vacía la carpeta pero no la elimina (TEMP, ~/Library/Caches…).</param>
/// <param name="MinimumAge">Solo toca archivos con al menos esta antigüedad.</param>
/// <param name="Excluded">Subcarpetas que pertenecen a otra categoría.</param>
public sealed record CleanScope(
    bool KeepRoot = false,
    TimeSpan? MinimumAge = null,
    IReadOnlySet<string>? Excluded = null)
{
    public static CleanScope Default { get; } = new();

    internal bool IsExcluded(FileSystemInfo entry) =>
        Excluded is not null && Excluded.Contains(entry.FullName);

    internal bool IsOldEnough(FileSystemInfo entry)
    {
        if (MinimumAge is not { } age)
        {
            return true;
        }

        // Un archivo recién extraído puede conservar una fecha de modificación antigua.
        var newest = entry.LastWriteTimeUtc > entry.CreationTimeUtc
            ? entry.LastWriteTimeUtc
            : entry.CreationTimeUtc;
        return DateTime.UtcNow - newest >= age;
    }

    /// <summary>En /tmp los sockets (ssh-agent, tmux, X11) miden 0 bytes: borrarlos no libera nada y rompe sesiones.</summary>
    internal bool ShouldSkipFile(FileInfo file) =>
        !IsOldEnough(file)
        || (MinimumAge is not null && !OperatingSystem.IsWindows() && file.Length == 0);
}
