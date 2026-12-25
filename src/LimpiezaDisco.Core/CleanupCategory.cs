namespace LimpiezaDisco.Core;

public sealed record CleanupCategory(
    string Id,
    string Name,
    string HonestDescription,
    RiskLevel Risk)
{
    public bool SelectedByDefault => Risk == RiskLevel.Safe;
}
