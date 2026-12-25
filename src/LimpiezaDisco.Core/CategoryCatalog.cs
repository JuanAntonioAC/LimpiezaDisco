using LimpiezaDisco.Core.Providers;

namespace LimpiezaDisco.Core;

public static class CategoryCatalog
{
    public static IReadOnlyList<ICategoryProvider> All(string? mobileCacheDirectory = null)
    {
        var list = new List<ICategoryProvider>
        {
            TempProvider(),
            new RecycleBinProvider(),
            BrowserCachesProvider(),
            NuGetProvider(),
            WinGetProvider(),
            new AndroidSnapshotsProvider(),
            CursorCachesProvider(),
            CursorSnapshotsProvider(),
            new DiscordOldVersionsProvider(),
            UserOsCachesProvider(),
            PackageManagerCachesProvider(),
            OfficeCachesProvider(),
            OutlookWebViewProvider(),
            AzureFunctionsProvider(),
            ZoomDownloadsProvider(),
            new RepoBinObjProvider(),
            AndroidAvdProvider(),
            XcodeDerivedDataProvider(),
            WindowsUpdateProvider(),
            AptCacheProvider(),
            MobileAppCacheProvider(mobileCacheDirectory)
        };

        return list;
    }

    public static IReadOnlyList<ICategoryProvider> Supported(string? mobileCacheDirectory = null) =>
        All(mobileCacheDirectory).Where(static p => p.IsSupported).ToList();

    public static IReadOnlyList<ICategoryProvider> SafeDefaults(string? mobileCacheDirectory = null) =>
        Supported(mobileCacheDirectory).Where(static p => p.Category.SelectedByDefault).ToList();

    private static PathListProvider TempProvider() => new(
        new CleanupCategory(
            "temp",
            "Archivos temporales",
            "Vacía el directorio temporal (TEMP) de archivos con más de 24 horas. Apps en ejecución pueden bloquear algunos archivos; esos se omiten.",
            RiskLevel.Safe),
        () => KnownPaths.Existing(Path.GetTempPath()),
        () => !IsMobile())
    {
        IsSharedRoot = true,
        MinimumAge = TimeSpan.FromHours(24)
    };

    private static PathListProvider BrowserCachesProvider() => new(
        new CleanupCategory(
            "browsers",
            "Caches de navegador",
            "Cache, Code Cache, GPUCache y Service Worker de Chrome, Edge y Safari. No borra favoritos, contraseñas ni historial.",
            RiskLevel.Safe),
        () =>
        {
            var paths = new List<string>();
            if (OperatingSystem.IsWindows())
            {
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.LocalAppData, "Google", "Chrome", "User Data")));
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.LocalAppData, "Microsoft", "Edge", "User Data")));
            }
            else if (HostPlatform.IsMac)
            {
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.Home, "Library", "Caches", "Google", "Chrome")));
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.Home, "Library", "Caches", "Microsoft Edge")));
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.Roaming, "Google", "Chrome")));
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.Roaming, "Microsoft Edge")));
                paths.AddRange(KnownPaths.Existing(
                    Path.Combine(KnownPaths.Home, "Library", "Caches", "com.apple.Safari"),
                    Path.Combine(KnownPaths.Home, "Library", "Caches", "CloudKit", "com.apple.Safari")));
            }
            else if (OperatingSystem.IsLinux())
            {
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.Home, ".config", "google-chrome")));
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.Home, ".config", "microsoft-edge")));
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.Home, ".cache", "google-chrome")));
                paths.AddRange(KnownPaths.BrowserCacheRoots(Path.Combine(KnownPaths.Home, ".cache", "microsoft-edge")));
                paths.AddRange(KnownPaths.Existing(Path.Combine(KnownPaths.Home, ".cache", "mozilla")));
            }

            return paths;
        },
        () => !IsMobile());

    private static PathListProvider NuGetProvider() => new(
        new CleanupCategory(
            "nuget",
            "Caché NuGet",
            "HTTP cache y plugins-cache de NuGet. `dotnet restore` los vuelve a bajar.",
            RiskLevel.Safe),
        () => KnownPaths.Existing(
            Path.Combine(KnownPaths.LocalAppData, "NuGet", "v3-cache"),
            Path.Combine(KnownPaths.LocalAppData, "NuGet", "http-cache"),
            Path.Combine(KnownPaths.LocalAppData, "NuGet", "plugins-cache"),
            Path.Combine(KnownPaths.Home, ".nuget", "http-cache"),
            Path.Combine(KnownPaths.Home, ".local", "share", "NuGet", "http-cache"),
            Path.Combine(KnownPaths.Home, "Library", "Caches", "NuGet")),
        () => !IsMobile());

    private static PathListProvider WinGetProvider() => new(
        new CleanupCategory(
            "winget",
            "Caché WinGet",
            "Instaladores descargados por WinGet en TEMP. No toca WinGet\\Packages: ahí viven los programas portables instalados.",
            RiskLevel.Safe),
        () => KnownPaths.Existing(Path.Combine(Path.GetTempPath(), "WinGet")),
        static () => OperatingSystem.IsWindows());

    private static PathListProvider CursorCachesProvider() => new(
        new CleanupCategory(
            "cursor",
            "Caches de Cursor",
            "CachedData, GPUCache y logs de Cursor. No borra settings, historial de chats (state.vscdb) ni snapshots.",
            RiskLevel.Safe),
        () => KnownPaths.Existing(
            Path.Combine(KnownPaths.Roaming, "Cursor", "CachedData"),
            Path.Combine(KnownPaths.Roaming, "Cursor", "Cache"),
            Path.Combine(KnownPaths.Roaming, "Cursor", "GPUCache"),
            Path.Combine(KnownPaths.Roaming, "Cursor", "logs"),
            Path.Combine(KnownPaths.LocalAppData, "cursor-compile-cache"),
            Path.Combine(KnownPaths.Home, "Library", "Application Support", "Cursor", "CachedData"),
            Path.Combine(KnownPaths.Home, "Library", "Application Support", "Cursor", "Cache"),
            Path.Combine(KnownPaths.Home, "Library", "Application Support", "Cursor", "GPUCache"),
            Path.Combine(KnownPaths.Home, "Library", "Application Support", "Cursor", "logs"),
            Path.Combine(KnownPaths.Home, ".config", "Cursor", "CachedData"),
            Path.Combine(KnownPaths.Home, ".config", "Cursor", "Cache")),
        () => !IsMobile());

    private static PathListProvider CursorSnapshotsProvider() => new(
        new CleanupCategory(
            "cursor-snapshots",
            "Snapshots de Cursor",
            "Copias de tus proyectos que guarda Cursor. Al borrarlas puedes perder la opción de volver a un punto anterior. Desmarcado por defecto.",
            RiskLevel.OptIn),
        () => KnownPaths.Existing(Path.Combine(KnownPaths.Roaming, "Cursor", "snapshots")),
        () => !IsMobile());

    private static PathListProvider UserOsCachesProvider() => new(
        new CleanupCategory(
            "os-user-cache",
            "Caché de usuario del sistema",
            "En Mac: ~/Library/Caches (solo si existe). En Linux: ~/.cache. No se toca /System ni /home completo. Lo que pertenece a otra categoría (navegadores, pip, Homebrew…) se cuenta y se borra solo en la suya.",
            RiskLevel.Safe),
        () =>
        {
            if (HostPlatform.IsMac)
            {
                return KnownPaths.Existing(Path.Combine(KnownPaths.Home, "Library", "Caches"));
            }

            if (OperatingSystem.IsLinux())
            {
                return KnownPaths.Existing(Path.Combine(KnownPaths.Home, ".cache"));
            }

            return [];
        },
        () => HostPlatform.IsMac || OperatingSystem.IsLinux())
    {
        IsSharedRoot = true
    };

    private static PathListProvider PackageManagerCachesProvider() => new(
        new CleanupCategory(
            "dev-pkg-cache",
            "Caches npm / pip / Homebrew",
            "Caches de gestores de paquetes del usuario. El siguiente install los regenera.",
            RiskLevel.Safe),
        () => KnownPaths.Existing(
            Path.Combine(KnownPaths.Home, ".npm", "_cacache"),
            Path.Combine(KnownPaths.LocalAppData, "npm-cache"),
            Path.Combine(KnownPaths.LocalAppData, "pip", "Cache"),
            Path.Combine(KnownPaths.Home, ".cache", "pip"),
            Path.Combine(KnownPaths.Home, "Library", "Caches", "pip"),
            Path.Combine(KnownPaths.Home, "Library", "Caches", "Homebrew")),
        () => !IsMobile());

    private static PathListProvider OfficeCachesProvider() => new(
        new CleanupCategory(
            "office",
            "Caches de Office",
            "SolutionPackages y WebView2 de complementos de Office. Se vuelven a descargar al abrir Office. Desmarcado por defecto.",
            RiskLevel.Regenerable),
        () => KnownPaths.Existing(
            Path.Combine(KnownPaths.LocalAppData, "Microsoft", "Office", "SolutionPackages"),
            Path.Combine(KnownPaths.LocalAppData, "Microsoft", "Office", "16.0", "Wef", "webview2")),
        static () => OperatingSystem.IsWindows());

    private static PathListProvider OutlookWebViewProvider() => new(
        new CleanupCategory(
            "outlook-webview",
            "Caché WebView de Outlook",
            "Cache/Code Cache de Outlook nuevo (Olk/EBWebView). No borra el correo. Desmarcado por defecto.",
            RiskLevel.Regenerable),
        () =>
        {
            var root = Path.Combine(KnownPaths.LocalAppData, "Microsoft", "Olk", "EBWebView");
            return KnownPaths.BrowserCacheRoots(root)
                .Concat(KnownPaths.Existing(Path.Combine(root, "Default", "Cache")));
        },
        static () => OperatingSystem.IsWindows());

    private static PathListProvider AzureFunctionsProvider() => new(
        new CleanupCategory(
            "azure-functions",
            "Azure Functions tools",
            "Runtimes descargados por Visual Studio / Core Tools. Se vuelven a bajar al publicar. Desmarcado por defecto.",
            RiskLevel.Regenerable),
        () => KnownPaths.Existing(Path.Combine(KnownPaths.LocalAppData, "AzureFunctionsTools")),
        static () => OperatingSystem.IsWindows());

    private static PathListProvider ZoomDownloadsProvider() => new(
        new CleanupCategory(
            "zoom-downloads",
            "Descargas de Zoom",
            "Carpeta ZoomDownload (instaladores/updates). No borra la app ni las reuniones.",
            RiskLevel.Safe),
        () => KnownPaths.Existing(
            Path.Combine(KnownPaths.Roaming, "Zoom", "ZoomDownload"),
            Path.Combine(KnownPaths.Home, "Library", "Application Support", "zoom.us", "ZoomDownload")),
        () => OperatingSystem.IsWindows() || HostPlatform.IsMac);

    private static PathListProvider AndroidAvdProvider() => new(
        new CleanupCategory(
            "android-avd",
            "Disco del emulador Android (AVD)",
            "Borra el AVD completo (userdata incluido). Hay que recrear el emulador. Desmarcado a propósito.",
            RiskLevel.OptIn),
        () => KnownPaths.Existing(Path.Combine(KnownPaths.Home, ".android", "avd")),
        () => !IsMobile());

    private static PathListProvider XcodeDerivedDataProvider() => new(
        new CleanupCategory(
            "xcode-deriveddata",
            "DerivedData de Xcode",
            "Caches de compilación de Xcode. Hay que recompilar. Desmarcado por defecto.",
            RiskLevel.OptIn),
        () => KnownPaths.Existing(
            Path.Combine(KnownPaths.Home, "Library", "Developer", "Xcode", "DerivedData"),
            Path.Combine(KnownPaths.Home, "Library", "Developer", "CoreSimulator", "Caches")),
        static () => HostPlatform.IsMac);

    private static PathListProvider WindowsUpdateProvider() => new(
        new CleanupCategory(
            "windows-update",
            "Descargas de Windows Update",
            "C:\\Windows\\SoftwareDistribution\\Download. Pide administrador. No toca Windows, solo descargas residuales.",
            RiskLevel.RequiresAdmin),
        () => KnownPaths.Existing(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SoftwareDistribution", "Download")),
        static () => OperatingSystem.IsWindows())
    {
        IsSharedRoot = true
    };

    private static PathListProvider AptCacheProvider() => new(
        new CleanupCategory(
            "apt-cache",
            "Caché apt",
            "Pide sudo. Solo /var/cache/apt/archives. No borra paquetes instalados ni /home.",
            RiskLevel.RequiresAdmin),
        () => KnownPaths.Existing("/var/cache/apt/archives"),
        static () => OperatingSystem.IsLinux())
    {
        IsSharedRoot = true
    };

    private static PathListProvider MobileAppCacheProvider(string? mobileCacheDirectory) => new(
        new CleanupCategory(
            "mobile-app-cache",
            "Caché de esta app",
            "En el teléfono el sistema no permite vaciar otras apps. Esto solo borra temporales de LimpiezaDisco.",
            RiskLevel.Safe),
        () =>
        {
            var paths = new List<string>();
            if (!string.IsNullOrWhiteSpace(mobileCacheDirectory))
            {
                paths.Add(mobileCacheDirectory);
            }

            paths.Add(Path.GetTempPath());
            return KnownPaths.Existing([.. paths]);
        },
        IsMobile)
    {
        IsSharedRoot = true
    };

    private static bool IsMobile() => HostPlatform.IsMobile;
}
