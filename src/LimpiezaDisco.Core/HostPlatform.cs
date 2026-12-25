namespace LimpiezaDisco.Core;

/// <summary>
/// Detección de plataforma. En Mac Catalyst (la app MAUI de Mac) .NET responde
/// <c>IsMacOS() == false</c> e <c>IsIOS() == true</c>; usar esas llamadas directamente
/// haría que la app de Mac se comportara como un teléfono.
/// </summary>
public static class HostPlatform
{
    public static bool IsMac => OperatingSystem.IsMacOS() || OperatingSystem.IsMacCatalyst();

    public static bool IsMobile =>
        OperatingSystem.IsAndroid() || (OperatingSystem.IsIOS() && !OperatingSystem.IsMacCatalyst());

    public static bool IsDesktop => OperatingSystem.IsWindows() || IsMac || OperatingSystem.IsLinux();
}
