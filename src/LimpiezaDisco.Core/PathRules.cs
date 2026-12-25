using LimpiezaDisco.Core.Providers;

namespace LimpiezaDisco.Core;

public static class PathRules
{
    public static StringComparer Comparer { get; } =
        OperatingSystem.IsLinux() || OperatingSystem.IsAndroid()
            ? StringComparer.Ordinal
            : StringComparer.OrdinalIgnoreCase;

    private static StringComparison Comparison =>
        ReferenceEquals(Comparer, StringComparer.Ordinal)
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

    public static string Normalize(string path) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    /// <summary>Verdadero si <paramref name="path"/> está dentro de <paramref name="parent"/> (no si son iguales).</summary>
    public static bool IsInside(string path, string parent)
    {
        var prefix = Path.EndsInDirectorySeparator(parent) ? parent : parent + Path.DirectorySeparatorChar;
        return path.Length > prefix.Length && path.StartsWith(prefix, Comparison);
    }

    /// <summary>Quita duplicados y rutas contenidas en otra de la lista, para no contarlas dos veces.</summary>
    public static IReadOnlyList<string> RemoveNested(IEnumerable<string> paths)
    {
        var distinct = paths.Select(Normalize).Distinct(Comparer).ToList();
        return distinct.Where(p => !distinct.Any(other => IsInside(p, other))).ToList();
    }

    /// <summary>
    /// Última red de seguridad: nunca borrar el disco, el perfil, Documentos, etc.,
    /// ni una carpeta que los contenga (por ejemplo si TMP apunta a C:\).
    /// </summary>
    public static bool IsProtected(string path)
    {
        var full = Normalize(path);
        if (Comparer.Equals(full, Path.GetPathRoot(full)))
        {
            return true;
        }

        return ProtectedFolders().Any(p => Comparer.Equals(full, p) || IsInside(p, full));
    }

    private static IEnumerable<string> ProtectedFolders()
    {
        string[] folders =
        [
            KnownPaths.Home,
            KnownPaths.LocalAppData,
            KnownPaths.Roaming,
            Path.Combine(KnownPaths.Home, "Documents"),
            Path.Combine(KnownPaths.Home, "Desktop"),
            Path.Combine(KnownPaths.Home, "Downloads"),
            Path.Combine(KnownPaths.Home, "Library"),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
        ];
        return folders.Where(Path.IsPathFullyQualified).Select(Normalize);
    }
}
