namespace LimpiezaDisco.Core.Providers;

public sealed class PathListProvider : ICategoryProvider
{
    private readonly Func<IEnumerable<string>> _roots;
    private readonly Func<bool>? _supported;

    public PathListProvider(
        CleanupCategory category,
        Func<IEnumerable<string>> roots,
        Func<bool>? supported = null)
    {
        Category = category;
        _roots = roots;
        _supported = supported;
    }

    public CleanupCategory Category { get; }

    public bool IsSupported => _supported?.Invoke() ?? true;

    public bool IsSharedRoot { get; init; }

    public TimeSpan? MinimumAge { get; init; }

    public IReadOnlyList<string> GetRoots() =>
        IsSupported
            ? PathRules.RemoveNested(_roots().Where(static p => File.Exists(p) || Directory.Exists(p)))
            : [];
}
