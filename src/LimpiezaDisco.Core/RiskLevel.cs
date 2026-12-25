namespace LimpiezaDisco.Core;

/// <summary>
/// How risky a category is. Only <see cref="Safe"/> is selected by default.
/// </summary>
public enum RiskLevel
{
    /// <summary>Caches and temps that apps recreate. Default-on.</summary>
    Safe = 0,

    /// <summary>Will be downloaded again; costs time/bandwidth. Default-off.</summary>
    Regenerable = 1,

    /// <summary>Needs administrator/sudo. Default-off. Never run silently.</summary>
    RequiresAdmin = 2,

    /// <summary>User data that can be rebuilt but is large (emulator disk, build output). Default-off.</summary>
    OptIn = 3
}
