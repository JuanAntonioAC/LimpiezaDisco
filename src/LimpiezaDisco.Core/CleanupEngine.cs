using LimpiezaDisco.Core.Providers;

namespace LimpiezaDisco.Core;

public sealed class CleanupEngine
{
    private readonly IReadOnlyList<ICategoryProvider> _providers;
    private readonly CleanupLog _log;

    public CleanupEngine(CleanupLog? log = null, string? mobileCacheDirectory = null)
    {
        _log = log ?? new CleanupLog();
        _providers = CategoryCatalog.Supported(mobileCacheDirectory);
    }

    public CleanupEngine(IReadOnlyList<ICategoryProvider> providers, CleanupLog log)
    {
        _providers = providers;
        _log = log;
    }

    public CleanupLog Log => _log;

    public IReadOnlyList<ICategoryProvider> Providers => _providers;

    public async Task<IReadOnlyList<ScanResult>> ScanAsync(
        IProgress<CleanupProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var results = new List<ScanResult>();
        var admin = Environment.IsPrivilegedProcess;
        _log.Write(new LogEntry(DateTimeOffset.Now, "*", "scan-start", null, 0, null, admin));

        var roots = await Task.Run(() => CollectRoots(_providers), cancellationToken).ConfigureAwait(false);
        var allIds = _providers.Select(static p => p.Category.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < _providers.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var provider = _providers[i];
            progress?.Report(new CleanupProgress($"Escaneando {provider.Category.Name}…", (i / (double)_providers.Count) * 100));

            var paths = await Task.Run(() => ScanProvider(provider, roots, allIds, cancellationToken), cancellationToken).ConfigureAwait(false);
            var bytes = paths.Sum(static p => p.Bytes);
            results.Add(new ScanResult(provider.Category, bytes, paths));

            foreach (var path in paths)
            {
                _log.Write(new LogEntry(DateTimeOffset.Now, provider.Category.Id, "scan", path.Path, path.Bytes, null, admin));
            }
        }

        progress?.Report(new CleanupProgress("Escaneo listo.", 100));
        _log.Write(new LogEntry(DateTimeOffset.Now, "*", "scan-end", null, results.Sum(static r => r.Bytes), null, admin));
        return results;
    }

    public async Task<CleanRunResult> CleanAsync(
        IReadOnlyCollection<string> categoryIds,
        bool dryRun,
        bool includeAdmin = false,
        IProgress<CleanupProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var admin = Environment.IsPrivilegedProcess;
        var selected = _providers
            .Where(p => categoryIds.Contains(p.Category.Id, StringComparer.OrdinalIgnoreCase))
            .ToList();

        _log.Write(new LogEntry(
            DateTimeOffset.Now,
            "*",
            dryRun ? "clean-dry-run-start" : "clean-start",
            string.Join(",", selected.Select(static p => p.Category.Id)),
            0,
            includeAdmin ? "include-admin" : "user-mode",
            admin));

        // Si hay una carpeta compartida hace falta saber qué rutas son de las categorías no marcadas.
        var needed = selected.Any(static p => p.IsSharedRoot) ? _providers : selected;
        var roots = await Task.Run(() => CollectRoots(needed), cancellationToken).ConfigureAwait(false);
        var selectedIds = selected.Select(static p => p.Category.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var categoryResults = new List<CategoryCleanResult>();
        long total = 0;

        for (var i = 0; i < selected.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var provider = selected[i];
            progress?.Report(new CleanupProgress(
                $"{(dryRun ? "Simulando" : "Limpiando")} {provider.Category.Name}…",
                (i / (double)Math.Max(1, selected.Count)) * 100));

            var outcomes = BlockedByAdmin(provider, dryRun, includeAdmin, admin) is { } blocked
                ? roots[provider].Select(r => new PathCleanOutcome(r, false, 0, blocked)).ToList()
                : await Task.Run(() => CleanProvider(provider, roots, selectedIds, dryRun), cancellationToken).ConfigureAwait(false);
            var deleted = outcomes.Where(static o => o.Deleted).Sum(static o => o.Bytes);
            total += deleted;
            categoryResults.Add(new CategoryCleanResult(provider.Category, deleted, outcomes));

            foreach (var outcome in outcomes)
            {
                var action = !outcome.Deleted ? "skip" : dryRun ? "dry-run" : "delete";
                _log.Write(new LogEntry(
                    DateTimeOffset.Now,
                    provider.Category.Id,
                    action,
                    outcome.Path,
                    outcome.Bytes,
                    outcome.Error,
                    admin));
            }
        }

        progress?.Report(new CleanupProgress("Limpieza lista.", 100));
        _log.Write(new LogEntry(
            DateTimeOffset.Now,
            "*",
            dryRun ? "clean-dry-run-end" : "clean-end",
            null,
            total,
            null,
            admin));

        return new CleanRunResult(categoryResults, total, dryRun);
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} B";
        }

        double value = bytes;
        string[] units = ["KB", "MB", "GB", "TB"];
        var unit = 0;
        value /= 1024;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:0.##} {units[unit]}";
    }

    private static Dictionary<ICategoryProvider, IReadOnlyList<string>> CollectRoots(
        IEnumerable<ICategoryProvider> providers)
    {
        var roots = new Dictionary<ICategoryProvider, IReadOnlyList<string>>();
        foreach (var provider in providers)
        {
            try
            {
                roots[provider] = PathRules.RemoveNested(provider.GetRoots());
            }
            catch (Exception ex) when (FolderSize.IsFileSystemError(ex))
            {
                // Una categoría ilegible no debe impedir el resto.
                roots[provider] = [];
            }
        }

        return roots;
    }

    /// <summary>
    /// Excluye las rutas de otras categorías contenidas en esta, para no contarlas dos veces.
    /// Una carpeta compartida respeta también las de categorías no marcadas.
    /// </summary>
    private static CleanScope ScopeFor(
        ICategoryProvider provider,
        Dictionary<ICategoryProvider, IReadOnlyList<string>> roots,
        HashSet<string> activeIds)
    {
        var excluded = roots
            .Where(other => other.Key != provider
                            && (provider.IsSharedRoot || activeIds.Contains(other.Key.Category.Id)))
            .SelectMany(static other => other.Value)
            .Where(path => roots[provider].Any(root => PathRules.IsInside(path, root)))
            .ToHashSet(PathRules.Comparer);
        return new CleanScope(provider.IsSharedRoot, provider.MinimumAge, excluded);
    }

    private static string? BlockedByAdmin(ICategoryProvider provider, bool dryRun, bool includeAdmin, bool elevated)
    {
        if (provider.Category.Risk != RiskLevel.RequiresAdmin)
        {
            return null;
        }

        if (!includeAdmin)
        {
            return "omitida: no se autorizaron las categorías de administrador (--admin)";
        }

        return dryRun || elevated ? null : "omitida: hay que ejecutar como administrador";
    }

    private static List<CandidatePath> ScanProvider(
        ICategoryProvider provider,
        Dictionary<ICategoryProvider, IReadOnlyList<string>> roots,
        HashSet<string> activeIds,
        CancellationToken cancellationToken)
    {
        var scope = ScopeFor(provider, roots, activeIds);
        return roots[provider]
            .Select(root => new CandidatePath(root, FolderSize.Calculate(root, scope, cancellationToken)))
            .ToList();
    }

    private static IReadOnlyList<PathCleanOutcome> CleanProvider(
        ICategoryProvider provider,
        Dictionary<ICategoryProvider, IReadOnlyList<string>> roots,
        HashSet<string> activeIds,
        bool dryRun)
    {
        if (provider is RecycleBinProvider recycle)
        {
            return recycle.Empty(dryRun);
        }

        var scope = ScopeFor(provider, roots, activeIds);
        return roots[provider].Select(root => PathDeleter.TryDelete(root, dryRun, scope)).ToList();
    }
}
