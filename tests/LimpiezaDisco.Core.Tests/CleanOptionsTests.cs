using LimpiezaDisco.Cli;
using Xunit;

namespace LimpiezaDisco.Core.Tests;

public class CleanOptionsTests
{
    private static readonly string[] Known = ["temp", "nuget"];

    [Theory]
    [InlineData("--dryrun")]
    [InlineData("--only")]
    [InlineData("--only=")]
    [InlineData("--only", "tmep")]
    [InlineData("--only", "--dry-run")]
    public void InvalidArguments_AreRejected(params string[] args) =>
        Assert.Throws<ArgumentException>(() => CleanOptions.Parse(args, Known));

    [Fact]
    public void ValidArguments_AreParsed()
    {
        var options = CleanOptions.Parse(["--only", "temp, NUGET", "-n", "--admin"], Known);
        Assert.True(options.DryRun);
        Assert.True(options.Admin);
        Assert.Equal(["temp", "NUGET"], options.Only);
    }
}
