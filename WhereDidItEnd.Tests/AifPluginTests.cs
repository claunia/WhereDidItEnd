using System.Threading;
using System.Threading.Tasks;
using WhereDidItEnd.Plugins.Executables.Aif;
using Xunit;

namespace WhereDidItEnd.Tests;

public class AifPluginTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/executable/aif";

    private readonly AifPlugin _plugin = new();

    [Fact]
    public async Task Riscos3Executable_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/aclock-arm32-riscos3", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("RISC OS AIF executable", result.Type);
        Assert.Equal("application/x-arm-aif", result.MimeType);
        Assert.Contains("Entry point", result.Information);
        Assert.Contains("Imports", result.Information);
        Assert.Contains("Exports", result.Information);
    }

    [Fact]
    public void AifParser_ExtractsSymbols()
    {
        var aif = new AIF($"{TestFilesRoot}/aclock-arm32-riscos3");

        Assert.True(aif.Recognized);
        Assert.Equal(0x00000040u, aif.EntryPoint);
        Assert.NotNull(aif.LoadAddress);
        Assert.NotEmpty(aif.Imports);
        Assert.Contains("CallASWI", aif.Imports);
        Assert.NotEmpty(aif.Exports);
        Assert.Contains("main", aif.Exports);
        Assert.NotEmpty(aif.Segments);
    }

    [Fact]
    public async Task NonAifFile_NotRecognized()
    {
        var result = await _plugin.AnalyzeAsync("/etc/passwd", CancellationToken.None);

        Assert.Null(result);
    }
}
