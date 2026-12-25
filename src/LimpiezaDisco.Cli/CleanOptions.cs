namespace LimpiezaDisco.Cli;

/// <summary>
/// Opciones de <c>clean</c>. Un argumento desconocido es un error: si se ignorara,
/// un simple <c>--dryrun</c> mal escrito borraría de verdad.
/// </summary>
internal sealed record CleanOptions(bool DryRun, bool Admin, IReadOnlyList<string> Only)
{
    public static CleanOptions Parse(IReadOnlyList<string> args, IReadOnlyCollection<string> knownIds)
    {
        var dryRun = false;
        var admin = false;
        List<string>? only = null;

        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg is "--dry-run" or "-n")
            {
                dryRun = true;
            }
            else if (arg == "--admin")
            {
                admin = true;
            }
            else if (arg == "--only")
            {
                only = ParseIds(i + 1 < args.Count ? args[++i] : "", knownIds);
            }
            else if (arg.StartsWith("--only=", StringComparison.Ordinal))
            {
                only = ParseIds(arg["--only=".Length..], knownIds);
            }
            else
            {
                throw new ArgumentException($"opción desconocida '{arg}'. No se borró nada.");
            }
        }

        return new CleanOptions(dryRun, admin, only ?? []);
    }

    private static List<string> ParseIds(string value, IReadOnlyCollection<string> knownIds)
    {
        var ids = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (ids.Count == 0)
        {
            throw new ArgumentException("--only necesita al menos un id. No se borró nada.");
        }

        var unknown = ids.Where(id => !knownIds.Contains(id, StringComparer.OrdinalIgnoreCase)).ToList();
        return unknown.Count == 0
            ? ids
            : throw new ArgumentException(
                $"categoría desconocida o no disponible aquí: {string.Join(", ", unknown)}. No se borró nada.");
    }
}
