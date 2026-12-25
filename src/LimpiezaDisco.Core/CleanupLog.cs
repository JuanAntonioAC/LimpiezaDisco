using System.Text.Json;
using System.Text.Json.Serialization;
using LimpiezaDisco.Core.Providers;

namespace LimpiezaDisco.Core;

public sealed class CleanupLog
{
    public CleanupLog(string? directory = null)
    {
        DirectoryPath = directory ?? DefaultDirectory;
        FilePath = Path.Combine(DirectoryPath, $"limpieza-{DateTime.UtcNow:yyyyMMdd}.jsonl");
    }

    public string DirectoryPath { get; }

    public string FilePath { get; }

    /// <summary>
    /// Último error al escribir. Con el disco lleno el log puede fallar, y es justo cuando
    /// más falta hace limpiar: no se aborta, pero la interfaz debe avisar.
    /// </summary>
    public string? WriteError { get; private set; }

    public static string DefaultDirectory =>
        Path.Combine(KnownPaths.LocalAppData, "LimpiezaDisco", "logs");

    public static string LatestFile()
    {
        var latest = Directory.Exists(DefaultDirectory)
            ? new DirectoryInfo(DefaultDirectory)
                .GetFiles("limpieza-*.jsonl")
                .MaxBy(static f => f.LastWriteTimeUtc)
            : null;
        return latest?.FullName ?? Path.Combine(DefaultDirectory, "limpieza-none.jsonl");
    }

    public void Write(LogEntry entry)
    {
        var line = JsonSerializer.Serialize(entry, LogJsonContext.Default.LogEntry);
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            File.AppendAllText(FilePath, line + Environment.NewLine);
        }
        catch (Exception ex) when (FolderSize.IsFileSystemError(ex))
        {
            WriteError = ex.Message;
        }
    }

    public IReadOnlyList<LogEntry> ReadAll() => Read(FilePath);

    public static IReadOnlyList<LogEntry> ReadLatest() => Read(LatestFile());

    private static List<LogEntry> Read(string path)
    {
        var list = new List<LogEntry>();
        if (!File.Exists(path))
        {
            return list;
        }

        foreach (var line in File.ReadLines(path).Where(static l => !string.IsNullOrWhiteSpace(l)))
        {
            try
            {
                if (JsonSerializer.Deserialize(line, LogJsonContext.Default.LogEntry) is { } entry)
                {
                    list.Add(entry);
                }
            }
            catch (JsonException)
            {
                // Línea cortada (cierre brusco o disco lleno): se ignora solo esa.
            }
        }

        return list;
    }
}

// Generado en compilación: la app de Mac se publica recortada y no debe depender de reflexión.
[JsonSerializable(typeof(LogEntry))]
internal sealed partial class LogJsonContext : JsonSerializerContext;
