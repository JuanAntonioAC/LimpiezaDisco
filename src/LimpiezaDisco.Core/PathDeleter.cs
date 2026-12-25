namespace LimpiezaDisco.Core;

public static class PathDeleter
{
    public static PathCleanOutcome TryDelete(string path, bool dryRun, CleanScope? scope = null)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return new PathCleanOutcome(path, false, 0, "ruta vacía");
        }

        scope ??= CleanScope.Default;
        try
        {
            if (PathRules.IsProtected(path))
            {
                return new PathCleanOutcome(path, false, 0, "ruta protegida: no se borra");
            }

            if (File.Exists(path))
            {
                var file = new FileInfo(path);
                var bytes = file.Length;
                if (!dryRun)
                {
                    DeleteEntry(file);
                }

                return new PathCleanOutcome(path, true, bytes, dryRun ? "dry-run" : null);
            }

            if (!Directory.Exists(path))
            {
                return new PathCleanOutcome(path, false, 0, "no existe");
            }

            var root = new DirectoryInfo(PathRules.Normalize(path));
            var rootIsLink = FolderSize.IsLink(root);
            if (rootIsLink
                && root.ResolveLinkTarget(returnFinalTarget: true) is { } target
                && PathRules.IsProtected(target.FullName))
            {
                return new PathCleanOutcome(path, false, 0, "enlace a una ruta protegida: no se borra");
            }

            if (dryRun)
            {
                return new PathCleanOutcome(path, true, FolderSize.Calculate(root.FullName, scope), "dry-run");
            }

            var tally = new Tally();
            DeleteContents(root, scope, tally);
            if (!scope.KeepRoot && !rootIsLink)
            {
                DeleteIfEmpty(root, tally);
            }

            return new PathCleanOutcome(
                path,
                tally.Removed > 0 || tally.Failed == 0,
                tally.Bytes,
                tally.Describe());
        }
        catch (Exception ex)
        {
            return new PathCleanOutcome(path, false, 0, ex.Message);
        }
    }

    private static void DeleteContents(DirectoryInfo directory, CleanScope scope, Tally tally)
    {
        List<FileSystemInfo> entries;
        try
        {
            // Lista completa antes de borrar: no se modifica la carpeta mientras se enumera.
            entries = directory.EnumerateFileSystemInfos("*", new EnumerationOptions
            {
                IgnoreInaccessible = false,
                AttributesToSkip = 0
            }).ToList();
        }
        catch (Exception ex) when (FolderSize.IsFileSystemError(ex))
        {
            tally.Fail(directory.FullName, ex);
            return;
        }

        foreach (var entry in entries)
        {
            try
            {
                if (scope.IsExcluded(entry))
                {
                    continue;
                }

                if (FolderSize.IsLink(entry))
                {
                    // Se quita el enlace; nunca se entra en su destino.
                    if (scope.IsOldEnough(entry))
                    {
                        entry.Delete();
                        tally.Removed++;
                    }
                }
                else if (entry is DirectoryInfo sub)
                {
                    // Se mira antes: borrar el contenido cambia la fecha de la carpeta.
                    var oldEnough = scope.IsOldEnough(sub);
                    DeleteContents(sub, scope, tally);
                    if (oldEnough)
                    {
                        DeleteIfEmpty(sub, tally);
                    }
                }
                else if (entry is FileInfo file && !scope.ShouldSkipFile(file))
                {
                    var bytes = file.Length;
                    DeleteEntry(file);
                    tally.Removed++;
                    tally.Bytes += bytes;
                }
            }
            catch (Exception ex) when (FolderSize.IsFileSystemError(ex))
            {
                tally.Fail(entry.FullName, ex);
            }
        }
    }

    private static void DeleteIfEmpty(DirectoryInfo directory, Tally tally)
    {
        try
        {
            if (!Directory.EnumerateFileSystemEntries(directory.FullName).Any())
            {
                DeleteEntry(directory);
                tally.Removed++;
            }
        }
        catch (Exception ex) when (FolderSize.IsFileSystemError(ex))
        {
            tally.Fail(directory.FullName, ex);
        }
    }

    private static void DeleteEntry(FileSystemInfo entry)
    {
        if (OperatingSystem.IsWindows() && (entry.Attributes & FileAttributes.ReadOnly) != 0)
        {
            entry.Attributes &= ~FileAttributes.ReadOnly;
        }

        entry.Delete();
    }

    private sealed class Tally
    {
        private string? _firstError;

        public int Removed { get; set; }

        public int Failed { get; private set; }

        public long Bytes { get; set; }

        public void Fail(string path, Exception ex)
        {
            Failed++;
            _firstError ??= $"{path}: {ex.Message}";
        }

        public string? Describe() =>
            Failed == 0 ? null : $"{Failed} elemento(s) no se pudieron borrar. Primero: {_firstError}";
    }
}
