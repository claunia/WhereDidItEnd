using WhereDidItEnd.Plugins;
using WhereDidItEnd.Plugins.Executables.Hunk;
using WhereDidItEnd.Plugins.Executables.Shared;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Executables;

public class HunkPluginTests
{
    const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/executable/hunk";

    readonly HunkPlugin plugin = new();

    [Theory]
    [InlineData("aclock-m68k-amigaos")]
    [InlineData("aclock-m68k-aros")]
    [InlineData("aclock-m68k-amiga-gg")]
    public async Task HunkExecutable_Recognized(string fileName)
    {
        PluginAnalysisResult? result = await plugin.AnalyzeAsync($"{TestFilesRoot}/{fileName}", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.StartsWith("AmigaDOS loadseg executable", result.Type);
        Assert.Equal("application/x-amiga-hunk-executable", result.MimeType);
        Assert.Contains("Hunks:",       result.Information);
        Assert.Contains("Segments:",    result.Information);
        Assert.Contains("Relocations:", result.Information);
    }

    [Fact]
    public async Task NonHunkFile_NotRecognized()
    {
        PluginAnalysisResult? result = await plugin.AnalyzeAsync("/etc/hostname", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public void Parser_ExposesHunkMetadata()
    {
        var hunk = new Hunk($"{TestFilesRoot}/aclock-m68k-amigaos");

        Assert.True(hunk.Recognized);
        Assert.NotNull(hunk.Header);
        Assert.Contains(Architecture.M68K, hunk.Architectures);
        Assert.NotEmpty(hunk.HunkSegments);
        Assert.NotEmpty(hunk.Segments);
        Assert.NotEmpty(hunk.Relocations);
        Assert.NotEmpty(hunk.Strings);
    }

    [Fact]
    public void IncompleteHeader_NotRecognized()
    {
        var hunk = new Hunk([0x00, 0x00, 0x03, 0xF3]);

        Assert.False(hunk.Recognized);
    }
}