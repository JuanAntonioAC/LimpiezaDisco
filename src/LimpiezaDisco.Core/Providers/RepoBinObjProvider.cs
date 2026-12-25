namespace LimpiezaDisco.Core.Providers;

public sealed class RepoBinObjProvider : ICategoryProvider
{
    public CleanupCategory Category { get; } = new(
        "repo-bin-obj",
        "bin/obj de proyectos (source/repos)",
        "Borra carpetas bin y obj de proyectos .NET bajo ~/source, ~/Projects y ~/repos. El código no se toca; hay que recompilar. Desmarcado por defecto.",
        RiskLevel.OptIn);

    public bool IsSupported => HostPlatform.IsDesktop;

    public IReadOnlyList<string> GetRoots()
    {
        var home = KnownPaths.Home;
        var candidates = new[]
        {
            Path.Combine(home, "source"),
            Path.Combine(home, "Projects"),
            Path.Combine(home, "repos")
        };

        var roots = new List<string>();
        foreach (var baseDir in candidates.Where(Directory.Exists))
        {
            CollectBinObj(baseDir, roots, depth: 0);
        }

        return roots;
    }

    private static void CollectBinObj(string directory, List<string> roots, int depth)
    {
        if (depth > 8)
        {
            return;
        }

        string[] kids;
        try
        {
            kids = Directory.GetDirectories(directory);
        }
        catch
        {
            return;
        }

        foreach (var kid in kids)
        {
            // Un enlace puede apuntar fuera de los repos: no se sigue ni se borra.
            if (FolderSize.IsLink(new DirectoryInfo(kid)))
            {
                continue;
            }

            var name = Path.GetFileName(kid);
            if (name.Equals("bin", StringComparison.OrdinalIgnoreCase)
                || name.Equals("obj", StringComparison.OrdinalIgnoreCase))
            {
                if (LooksLikeBuildOutput(kid, directory))
                {
                    roots.Add(kid);
                }

                continue;
            }

            if (name is "node_modules" or ".git" or ".android" or "AppData")
            {
                continue;
            }

            CollectBinObj(kid, roots, depth + 1);
        }
    }

    private static bool LooksLikeBuildOutput(string binOrObj, string parent)
    {
        try
        {
            if (Directory.EnumerateFiles(parent, "*.csproj").Any()
                || Directory.EnumerateFiles(parent, "*.fsproj").Any()
                || Directory.EnumerateFiles(parent, "*.vbproj").Any())
            {
                return true;
            }

            // Nested obj/bin under a project folder.
            return Directory.Exists(Path.Combine(binOrObj, "Debug"))
                || Directory.Exists(Path.Combine(binOrObj, "Release"));
        }
        catch
        {
            return false;
        }
    }
}
