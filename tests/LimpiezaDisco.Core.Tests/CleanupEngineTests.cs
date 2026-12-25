using LimpiezaDisco.Core;
using Xunit;

namespace LimpiezaDisco.Core.Tests;

public class CleanupEngineTests
{
    [Fact]
    public void SafeDefaults_AreOnlySafeRisk()
    {
        var safe = CategoryCatalog.SafeDefaults();
        Assert.NotEmpty(safe);
        Assert.All(safe, p => Assert.Equal(RiskLevel.Safe, p.Category.Risk));
    }

    [Fact]
    public void ExtraCategories_ExistWithExpectedIds()
    {
        var ids = CategoryCatalog.All().Select(p => p.Category.Id).ToHashSet();
        Assert.Contains("cursor", ids);
        Assert.Contains("discord-old", ids);
        Assert.Contains("android-snapshots", ids);
        Assert.Contains("repo-bin-obj", ids);
        Assert.Contains("office", ids);
        Assert.Contains("outlook-webview", ids);
        Assert.Contains("nuget", ids);
        Assert.Contains("browsers", ids);
        Assert.Contains("temp", ids);
        Assert.Contains("os-user-cache", ids);
        Assert.Contains("xcode-deriveddata", ids);
        Assert.Contains("apt-cache", ids);
        Assert.Contains("mobile-app-cache", ids);
    }

    [Fact]
    public void AdminCategories_AreNotSelectedByDefault()
    {
        var admin = CategoryCatalog.All().Where(p => p.Category.Risk == RiskLevel.RequiresAdmin);
        Assert.All(admin, p => Assert.False(p.Category.SelectedByDefault));
    }

    [Fact]
    public async Task DryRun_DoesNotDeleteFiles()
    {
        var dir = Path.Combine(Path.GetTempPath(), "LimpiezaDiscoTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "keep.txt");
        File.WriteAllText(file, "hola");
        var logDir = Path.Combine(dir, "logs");
        try
        {
            var engine = new CleanupEngine(new CleanupLog(logDir));
            var result = await engine.CleanAsync(["temp"], dryRun: true);
            Assert.True(result.DryRun);
            Assert.True(File.Exists(file));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void PathDeleter_DryRun_LeavesFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "LimpiezaDiscoTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "x.bin");
        File.WriteAllBytes(file, new byte[16]);
        try
        {
            var outcome = PathDeleter.TryDelete(file, dryRun: true);
            Assert.True(outcome.Deleted);
            Assert.Equal("dry-run", outcome.Error);
            Assert.True(File.Exists(file));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void PathDeleter_DeletesFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "LimpiezaDiscoTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "x.bin");
        File.WriteAllBytes(file, new byte[16]);
        try
        {
            var outcome = PathDeleter.TryDelete(file, dryRun: false);
            Assert.True(outcome.Deleted);
            Assert.False(File.Exists(file));
            Assert.Equal(16, outcome.Bytes);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }
    }

    [Fact]
    public void Log_WritesJsonl()
    {
        var dir = Path.Combine(Path.GetTempPath(), "LimpiezaDiscoTests", Guid.NewGuid().ToString("N"));
        var log = new CleanupLog(dir);
        log.Write(new LogEntry(DateTimeOffset.Now, "temp", "scan", dir, 10, null, false));
        var entries = log.ReadAll();
        Assert.Single(entries);
        Assert.Equal("temp", entries[0].Category);
        Assert.Equal("scan", entries[0].Action);
        Assert.Equal(10, entries[0].Bytes);
    }

    [Fact]
    public void FormatBytes_UsesHumanUnits()
    {
        Assert.Equal("512 B", CleanupEngine.FormatBytes(512));
        Assert.Equal("1 KB", CleanupEngine.FormatBytes(1024));
        Assert.Equal("1 MB", CleanupEngine.FormatBytes(1024 * 1024));
    }
}
