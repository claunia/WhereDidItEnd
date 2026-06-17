using WhereDidItEnd.Plugins;
using WhereDidItEnd.Plugins.Executables.Peff;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Executables;

public class PeffPluginTests
{
    const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/executable/peff";

    readonly PeffPlugin plugin = new();

    [Theory]
    [InlineData("beos/aclock-ppc-beos-pef")]
    [InlineData("beos/aclock-ppc-beos5")]
    [InlineData("machten/aclock-ppc-machten")]
    public async Task PeffExecutable_Recognized(string relativePath)
    {
        PluginAnalysisResult? result =
            await plugin.AnalyzeAsync($"{TestFilesRoot}/{relativePath}", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.StartsWith("Preferred Executable Format (PEFF)", result.Type);
        Assert.Equal("application/x-pef", result.MimeType);
        Assert.Contains("Sections:", result.Information);
        Assert.Contains("Segments:", result.Information);
    }

    [Fact]
    public async Task NonPeffFile_NotRecognized()
    {
        PluginAnalysisResult? result = await plugin.AnalyzeAsync("/etc/hostname", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public void Parser_ExposesLoaderDetails()
    {
        var peff = new PEFF($"{TestFilesRoot}/beos/aclock-ppc-beos-pef");

        Assert.True(peff.Recognized);
        Assert.Equal("BeOS", peff.OperatingSystem);
        Assert.NotEmpty(peff.Sections);
        Assert.NotEmpty(peff.Segments);
        Assert.NotNull(peff.Loader);
        Assert.NotNull(peff.Strings);
    }

    [Fact]
    public async Task MachTenPeff_DoesNotUseBeOsFallbackIcon()
    {
        PluginAnalysisResult? result = await plugin.AnalyzeAsync($"{TestFilesRoot}/machten/aclock-ppc-machten",
                                                                 CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Null(result.Icon);
        Assert.Null(result.Thumbnail);
    }
}