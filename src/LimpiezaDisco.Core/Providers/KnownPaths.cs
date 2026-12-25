namespace LimpiezaDisco.Core.Providers;

internal static class KnownPaths
{
    // En Mac Catalyst las carpetas especiales de .NET siguen las reglas de iOS;
    // sin sandbox, HOME es la carpeta real del usuario.
    public static string Home =>
        OperatingSystem.IsMacCatalyst() && Environment.GetEnvironmentVariable("HOME") is { Length: > 0 } home
            ? home
            : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    public static string LocalAppData => HostPlatform.IsMac
        ? Path.Combine(Home, "Library", "Application Support")
        : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public static string Roaming => HostPlatform.IsMac
        ? Path.Combine(Home, "Library", "Application Support")
        : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

    public static IEnumerable<string> Existing(params string?[] paths) =>
        paths
            .OfType<string>()
            .Where(static p => p.Length > 0 && (File.Exists(p) || Directory.Exists(p)));

    public static IEnumerable<string> BrowserCacheRoots(string userDataRoot)
    {
        if (!Directory.Exists(userDataRoot))
        {
            yield break;
        }

        string[] profiles;
        try
        {
            profiles = Directory.GetDirectories(userDataRoot);
        }
        catch
        {
            yield break;
        }

        foreach (var profile in profiles)
        {
            var name = Path.GetFileName(profile);
            if (name.Equals("System Profile", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Guest Profile", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Crashpad", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var rel in new[]
            {
                "Cache",
                "Code Cache",
                "GPUCache",
                Path.Combine("Service Worker", "CacheStorage"),
                "GrShaderCache",
                "ShaderCache"
            })
            {
                var full = Path.Combine(profile, rel);
                if (Directory.Exists(full))
                {
                    yield return full;
                }
            }
        }

        foreach (var extra in new[] { "ShaderCache", "GrShaderCache" })
        {
            var full = Path.Combine(userDataRoot, extra);
            if (Directory.Exists(full))
            {
                yield return full;
            }
        }
    }
}
