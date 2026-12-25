using LimpiezaDisco.Core;
using Xunit;

namespace LimpiezaDisco.Core.Tests;

public class FolderSizeTests
{
    [Fact]
    public void Calculate_MissingPath_ReturnsZero()
    {
        Assert.Equal(0, FolderSize.Calculate(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))));
    }

    [Fact]
    public void Calculate_FileAndFolder_SumsBytes()
    {
        var dir = Path.Combine(Path.GetTempPath(), "LimpiezaDiscoTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var nested = Path.Combine(dir, "sub");
            Directory.CreateDirectory(nested);
            File.WriteAllBytes(Path.Combine(dir, "a.bin"), new byte[1024]);
            File.WriteAllBytes(Path.Combine(nested, "b.bin"), new byte[2048]);

            Assert.Equal(3072, FolderSize.Calculate(dir));
            Assert.Equal(1024, FolderSize.Calculate(Path.Combine(dir, "a.bin")));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
