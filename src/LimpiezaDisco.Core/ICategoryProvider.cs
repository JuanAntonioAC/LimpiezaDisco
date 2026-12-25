namespace LimpiezaDisco.Core;

public interface ICategoryProvider
{
    CleanupCategory Category { get; }

    bool IsSupported { get; }

    /// <summary>
    /// Carpeta compartida (TEMP, ~/Library/Caches…): se vacía sin eliminarla y se respetan
    /// las subcarpetas que pertenecen a otra categoría, esté marcada o no.
    /// </summary>
    bool IsSharedRoot => false;

    /// <summary>Antigüedad mínima de los archivos que se tocan.</summary>
    TimeSpan? MinimumAge => null;

    IReadOnlyList<string> GetRoots();
}
