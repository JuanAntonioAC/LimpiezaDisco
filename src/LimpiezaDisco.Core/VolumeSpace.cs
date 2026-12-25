namespace LimpiezaDisco.Core;

public sealed record VolumeSpace(string Name, long TotalBytes, long FreeBytes)
{
    public long UsedBytes => Math.Max(0, TotalBytes - FreeBytes);

    public static VolumeSpace? SystemVolume()
    {
        try
        {
            var root = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            if (string.IsNullOrWhiteSpace(root) || !OperatingSystem.IsWindows())
            {
                root = Path.DirectorySeparatorChar.ToString();
            }

            var drive = new DriveInfo(root);
            if (!drive.IsReady)
            {
                return null;
            }

            return new VolumeSpace(drive.Name, drive.TotalSize, drive.AvailableFreeSpace);
        }
        catch
        {
            return null;
        }
    }
}
