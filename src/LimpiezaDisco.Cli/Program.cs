using LimpiezaDisco.Cli;
using LimpiezaDisco.Core;

var argsList = args.ToList();
if (argsList.Count == 0 || argsList[0] is "-h" or "--help" or "help")
{
    PrintHelp();
    return 0;
}

var command = argsList[0].ToLowerInvariant();
try
{
    return command switch
    {
        "scan" => await RunScanAsync(),
        "clean" => await RunCleanAsync(argsList.Skip(1).ToArray()),
        "log" => RunLog(argsList.Skip(1).ToArray()),
        _ => Unknown(command)
    };
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

static int Unknown(string command)
{
    Console.Error.WriteLine($"Comando desconocido: {command}");
    PrintHelp();
    return 1;
}

static void PrintHelp()
{
    Console.WriteLine("""
        LimpiezaDisco — limpieza honesta de caches regenerables.
        Código abierto. Primero escanea; no borra a ciegas.

        Uso:
          limpieza scan
          limpieza clean [--dry-run] [--only id,id] [--admin]
          limpieza log [--last]

        Sin --only, clean solo aplica categorías SEGURAS (temp, navegadores, nuget…).
        --admin añade Windows Update / apt (hace falta ejecutar elevado).
        --dry-run lista lo que se borraría sin tocar nada.

        El log JSONL queda en:
        """);
    Console.WriteLine("  " + CleanupLog.DefaultDirectory);
}

static async Task<int> RunScanAsync()
{
    var engine = new CleanupEngine();
    Console.WriteLine("Escaneando (sin borrar)…");
    var volume = VolumeSpace.SystemVolume();
    if (volume is not null)
    {
        Console.WriteLine(
            $"Disco {volume.Name}: libre {CleanupEngine.FormatBytes(volume.FreeBytes)} / {CleanupEngine.FormatBytes(volume.TotalBytes)}");
    }

    var results = await engine.ScanAsync();
    Console.WriteLine();
    Console.WriteLine($"{"Sel",-4} {"Id",-22} {"Riesgo",-14} {"Tamaño",-12} Nombre");
    foreach (var item in results.OrderByDescending(static r => r.Bytes))
    {
        var mark = item.Category.SelectedByDefault ? "*" : " ";
        Console.WriteLine(
            $"{mark,-4} {item.Category.Id,-22} {item.Category.Risk,-14} {CleanupEngine.FormatBytes(item.Bytes),-12} {item.Category.Name}");
    }

    Console.WriteLine();
    Console.WriteLine($"Total encontrado: {CleanupEngine.FormatBytes(results.Sum(static r => r.Bytes))}");
    Console.WriteLine("* = se limpia por defecto con `limpieza clean`");
    PrintLogPath(engine.Log);
    Console.WriteLine();
    Console.WriteLine("Qué hace cada categoría:");
    foreach (var item in results)
    {
        Console.WriteLine($"  [{item.Category.Id}] {item.Category.HonestDescription}");
    }

    return 0;
}

static async Task<int> RunCleanAsync(string[] rest)
{
    var engine = new CleanupEngine();
    var (dryRun, admin, only) = CleanOptions.Parse(
        rest, engine.Providers.Select(static p => p.Category.Id).ToList());

    var ids = only;
    if (only.Count == 0)
    {
        ids = engine.Providers
            .Where(p => p.Category.SelectedByDefault || (admin && p.Category.Risk == RiskLevel.RequiresAdmin))
            .Select(static p => p.Category.Id)
            .ToList();
        Console.WriteLine(admin
            ? "Sin --only: categorías seguras y de administrador."
            : "Sin --only: solo categorías seguras.");
    }

    Console.WriteLine(dryRun ? "Simulación (dry-run), no se borra nada." : "Limpiando rutas concretas listadas en el log…");
    var before = VolumeSpace.SystemVolume();
    var result = await engine.CleanAsync(ids, dryRun, includeAdmin: admin);
    var after = VolumeSpace.SystemVolume();

    foreach (var cat in result.Categories)
    {
        Console.WriteLine($"  {cat.Category.Name}: {CleanupEngine.FormatBytes(cat.BytesDeleted)}");
        foreach (var outcome in cat.Outcomes.Where(o => o.Error is not null && !(dryRun && o.Deleted)))
        {
            Console.WriteLine($"    aviso {outcome.Path}: {outcome.Error}");
        }
    }

    Console.WriteLine();
    Console.WriteLine($"{(dryRun ? "Se habría liberado" : "Liberado")}: {CleanupEngine.FormatBytes(result.BytesDeleted)}");
    if (before is not null && after is not null && !dryRun)
    {
        Console.WriteLine(
            $"Libre antes {CleanupEngine.FormatBytes(before.FreeBytes)} → ahora {CleanupEngine.FormatBytes(after.FreeBytes)}");
    }

    PrintLogPath(engine.Log);
    return 0;
}

static int RunLog(string[] rest)
{
    var last = rest.Any(static a => a is "--last" or "-1");
    var entries = CleanupLog.ReadLatest();
    if (entries.Count == 0)
    {
        Console.WriteLine("No hay log todavía. Ejecuta `limpieza scan` primero.");
        Console.WriteLine("Carpeta: " + CleanupLog.DefaultDirectory);
        return 0;
    }

    Console.WriteLine("Log: " + CleanupLog.LatestFile());
    var slice = last ? entries.TakeLast(30) : entries;
    foreach (var entry in slice)
    {
        Console.WriteLine(
            $"{entry.Timestamp:HH:mm:ss} {entry.Action,-16} {entry.Category,-18} {CleanupEngine.FormatBytes(entry.Bytes),-10} {entry.Path} {entry.Reason}");
    }

    return 0;
}

static void PrintLogPath(CleanupLog log)
{
    Console.WriteLine("Log: " + log.FilePath);
    if (log.WriteError is not null)
    {
        Console.Error.WriteLine("Aviso: el log quedó incompleto: " + log.WriteError);
    }
}
