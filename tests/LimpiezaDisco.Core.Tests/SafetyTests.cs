using LimpiezaDisco.Core;
using LimpiezaDisco.Core.Providers;
using Xunit;

namespace LimpiezaDisco.Core.Tests;

public sealed class SafetyTests : IDisposable
{
    private readonly string _dir =
        Path.Combine(Path.GetTempPath(), "LimpiezaDiscoTests", Guid.NewGuid().ToString("N"));

    public SafetyTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, true);

    private string NewFile(string relative, int size = 10)
    {
        var path = Path.Combine(_dir, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[size]);
        return path;
    }

    private static PathListProvider Provider(string id, string root, RiskLevel risk = RiskLevel.Safe, bool shared = false) =>
        new(new CleanupCategory(id, id, id, risk), () => [root]) { IsSharedRoot = shared };

    private CleanupEngine Engine(params ICategoryProvider[] providers) =>
        new(providers, new CleanupLog(Path.Combine(_dir, "logs")));

    [Fact]
    public void ProtectedPaths_AreNeverDeleted()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Assert.True(PathRules.IsProtected(Path.GetPathRoot(home)!));
        Assert.True(PathRules.IsProtected(home));
        Assert.True(PathRules.IsProtected(Path.GetDirectoryName(home)!));
        Assert.True(PathRules.IsProtected(Path.Combine(home, "Documents")));
        Assert.False(PathRules.IsProtected(_dir));

        Assert.False(PathDeleter.TryDelete(home, dryRun: true).Deleted);
    }

    [Fact]
    public void LockedFile_IsReportedAndNotCounted()
    {
        if (!OperatingSystem.IsWindows())
        {
            return; // En Unix un archivo abierto sí se puede borrar.
        }

        NewFile("cache/libre.bin", 100);
        var locked = NewFile("cache/en-uso.bin", 1000);
        using var handle = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None);

        var outcome = PathDeleter.TryDelete(Path.Combine(_dir, "cache"), dryRun: false);

        Assert.Equal(100, outcome.Bytes);
        Assert.Contains("en-uso.bin", outcome.Error);
        Assert.True(File.Exists(locked));
    }

    [Fact]
    public void MinimumAge_KeepsRecentFilesAndRoot()
    {
        var recent = NewFile("tmp/nuevo.bin");
        var old = NewFile("tmp/viejo.bin");
        File.SetCreationTimeUtc(old, DateTime.UtcNow.AddDays(-3));
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-3));
        var scope = new CleanScope(KeepRoot: true, MinimumAge: TimeSpan.FromDays(1));
        var root = Path.Combine(_dir, "tmp");

        Assert.Equal(10, PathDeleter.TryDelete(root, dryRun: true, scope).Bytes);
        Assert.Equal(10, PathDeleter.TryDelete(root, dryRun: false, scope).Bytes);
        Assert.True(File.Exists(recent));
        Assert.False(File.Exists(old));
    }

    [Fact]
    public async Task SharedRoot_RespectsUnselectedCategoryAndIsNotCountedTwice()
    {
        var other = NewFile("caches/navegador/a.bin", 100);
        var own = NewFile("caches/otra/b.bin", 5);
        var root = Path.Combine(_dir, "caches");
        var engine = Engine(
            Provider("compartida", root, shared: true),
            Provider("navegador", Path.Combine(root, "navegador")));

        var scan = await engine.ScanAsync();
        Assert.Equal(105, scan.Sum(r => r.Bytes));

        var result = await engine.CleanAsync(["compartida"], dryRun: false);
        Assert.Equal(5, result.BytesDeleted);
        Assert.True(File.Exists(other));
        Assert.False(File.Exists(own));
        Assert.True(Directory.Exists(root));
    }

    [Fact]
    public async Task AdminCategory_WithoutAuthorization_IsReportedAsSkipped()
    {
        var file = NewFile("sistema/a.bin");
        var engine = Engine(Provider("sistema", Path.Combine(_dir, "sistema"), RiskLevel.RequiresAdmin));

        var result = await engine.CleanAsync(["sistema"], dryRun: false, includeAdmin: false);

        var outcome = Assert.Single(Assert.Single(result.Categories).Outcomes);
        Assert.False(outcome.Deleted);
        Assert.NotNull(outcome.Error);
        Assert.True(File.Exists(file));
    }

    [Fact]
    public void Discord_KeepsNewestByVersionNotByText()
    {
        var old = DiscordOldVersionsProvider.OldVersions(["app-1.0.9100", "app-1.0.10000", "app-raro"]);
        Assert.Equal(["app-1.0.9100"], old);
    }

    [Fact]
    public void Log_SurvivesTruncatedLine()
    {
        var log = new CleanupLog(Path.Combine(_dir, "logs"));
        log.Write(new LogEntry(DateTimeOffset.Now, "temp", "scan", "x", 1, null, false));
        File.AppendAllText(log.FilePath, "{\"timestamp\":\"20");

        Assert.Single(log.ReadAll());
        Assert.Equal((byte)'{', File.ReadAllBytes(log.FilePath)[0]);
    }

    [Fact]
    public void Log_WriteFailure_DoesNotThrow()
    {
        var log = new CleanupLog(NewFile("no-es-carpeta"));
        log.Write(new LogEntry(DateTimeOffset.Now, "temp", "scan", "x", 1, null, false));
        Assert.NotNull(log.WriteError);
    }
}
