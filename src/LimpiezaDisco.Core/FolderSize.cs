namespace LimpiezaDisco.Core;

public static class FolderSize
{
    private static readonly EnumerationOptions Shallow = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = 0
    };

    public static long Calculate(string path, CancellationToken cancellationToken = default) =>
        Calculate(path, CleanScope.Default, cancellationToken);

    public static long Calculate(string path, CleanScope scope, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return 0;
        }

        try
        {
            if (File.Exists(path))
            {
                return new FileInfo(path).Length;
            }

            return Directory.Exists(path)
                ? Sum(new DirectoryInfo(path), scope, cancellationToken)
                : 0;
        }
        catch (Exception ex) when (IsFileSystemError(ex))
        {
            return 0;
        }
    }

    internal static bool IsLink(FileSystemInfo entry) =>
        (entry.Attributes & FileAttributes.ReparsePoint) != 0;

    internal static bool IsFileSystemError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or System.Security.SecurityException;

    private static long Sum(DirectoryInfo directory, CleanScope scope, CancellationToken cancellationToken)
    {
        long total = 0;
        try
        {
            foreach (var entry in directory.EnumerateFileSystemInfos("*", Shallow))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    if (scope.IsExcluded(entry) || IsLink(entry))
                    {
                        continue;
                    }

                    if (entry is DirectoryInfo sub)
                    {
                        total += Sum(sub, scope, cancellationToken);
                    }
                    else if (entry is FileInfo file && !scope.ShouldSkipFile(file))
                    {
                        total += file.Length;
                    }
                }
                catch (Exception ex) when (IsFileSystemError(ex))
                {
                    // El archivo desapareció o no se puede leer: no cuenta.
                }
            }
        }
        catch (Exception ex) when (IsFileSystemError(ex))
        {
            // Carpeta ilegible: se conserva lo sumado hasta aquí.
        }

        return total;
    }
}
