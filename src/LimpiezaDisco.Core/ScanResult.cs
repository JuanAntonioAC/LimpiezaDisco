namespace LimpiezaDisco.Core;

public sealed record ScanResult(
    CleanupCategory Category,
    long Bytes,
    IReadOnlyList<CandidatePath> Paths)
{
    public bool IsEmpty => Bytes <= 0 && Paths.Count == 0;
}
