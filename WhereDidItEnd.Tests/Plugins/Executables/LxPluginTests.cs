using WhereDidItEnd.Plugins;
using WhereDidItEnd.Plugins.Executables.Lx;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Executables;

public class LxPluginTests
{
    private static string GetTestFilePath(string subdir, string fileName) =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "executable", "lx", "os2", subdir, fileName);

    [Fact]
    public async Task AnalyzeClockConsole()
    {
        var    plugin   = new LxPlugin();
        string filePath = GetTestFilePath("console", "aclock-i386-os2-warp4.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LX",   result.Type);
        Assert.Contains("OS/2", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotEmpty(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeEmxRuntime()
    {
        var    plugin   = new LxPlugin();
        string filePath = GetTestFilePath("console", "emx.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LX", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeHelloConsole()
    {
        var    plugin   = new LxPlugin();
        string filePath = GetTestFilePath("console", "hello.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LX", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeDlgeditPm()
    {
        var    plugin   = new LxPlugin();
        string filePath = GetTestFilePath("pm", "dlgedit.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LX", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeEPm()
    {
        var    plugin   = new LxPlugin();
        string filePath = GetTestFilePath("pm", "e.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LX", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeIdePm()
    {
        var    plugin   = new LxPlugin();
        string filePath = GetTestFilePath("pm", "ide.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LX", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeWdwPm()
    {
        var    plugin   = new LxPlugin();
        string filePath = GetTestFilePath("pm", "wdw.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LX", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeWprofPm()
    {
        var    plugin   = new LxPlugin();
        string filePath = GetTestFilePath("pm", "wprof.exe");

        if(!File.Exists(filePath)) return;

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("LX", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }
}