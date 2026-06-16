using WhereDidItEnd.Plugins;
using WhereDidItEnd.Plugins.Executables.Le;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Executables;

public class LePluginTests
{
    private static string GetTestFilePath(string subdir, string fileName) =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "executable", "le", subdir, fileName);

    [Fact]
    public async Task AnalyzeEisaVxd()
    {
        var    plugin   = new LePlugin();
        string filePath = GetTestFilePath("vxd", "eisa.vxd");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LE", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotEmpty(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeDos4gwHello()
    {
        var    plugin   = new LePlugin();
        string filePath = GetTestFilePath("dos4gw", "hello.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LE",  result.Type);
        Assert.Contains("DOS", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeCausewayExecutable()
    {
        var    plugin   = new LePlugin();
        string filePath = GetTestFilePath("causeway", "aclock-i386-dos.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LE", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzePmodewExecutable()
    {
        var    plugin   = new LePlugin();
        string filePath = GetTestFilePath("pmodew", "tmtpack.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LE", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }
}