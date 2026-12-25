namespace LimpiezaDisco.Core;

public sealed record PathCleanOutcome(string Path, bool Deleted, long Bytes, string? Error);

public sealed record CategoryCleanResult(
    CleanupCategory Category,
    long BytesDeleted,
    IReadOnlyList<PathCleanOutcome> Outcomes);

public sealed record CleanRunResult(
    IReadOnlyList<CategoryCleanResult> Categories,
    long BytesDeleted,
    bool DryRun);
