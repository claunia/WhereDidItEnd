using WhereDidItEnd.Plugins;
using WhereDidItEnd.Plugins.Executables.AtariSt;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Executables;

public class AtariStPluginTests
{
    private static string GetTestFilePath(string subdir, string fileName) =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "executable", "atarist", subdir, fileName);

    [Fact]
    public async Task AnalyzeTosExecutable()
    {
        var    plugin   = new AtariStPlugin();
        string filePath = GetTestFilePath("tos", "aclock-m68k-atari-lc.tos");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Atari", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotEmpty(result.Information);
    }

    [Fact]
    public async Task AnalyzeTosExecutableWithResources()
    {
        var    plugin   = new AtariStPlugin();
        string filePath = GetTestFilePath("tos", "desk.app");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.NotNull(result.Information);
        Assert.NotEmpty(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeMintExecutable()
    {
        var    plugin   = new AtariStPlugin();
        string filePath = GetTestFilePath("mint", "aclock-m68k-atari-mint");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Atari", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotEmpty(result.Information);
    }

    [Fact]
    public async Task AnalyzeMagicExecutable()
    {
        var    plugin   = new AtariStPlugin();
        string filePath = GetTestFilePath("magic", "cab.app");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.NotNull(result.Information);
        Assert.NotEmpty(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }
}