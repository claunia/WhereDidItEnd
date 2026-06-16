using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using WhereDidItEnd.Plugins;
using WhereDidItEnd.Plugins.Executables.Ne;

namespace WhereDidItEnd.Tests.Plugins.Executables;

public class NePluginTests
{
    private static string GetTestFilePath(string relPath) =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "executable", "ne", relPath);

    [Fact]
    public async Task AnalyzeOs2ConsoleExecutable()
    {
        var plugin = new NePlugin();
        string filePath = GetTestFilePath("os2/console/hello.exe");

        if(!File.Exists(filePath))
            return;

        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("NE", result.Type);
        Assert.Contains("OS/2", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotEmpty(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeOs2PresentationManagerExecutable()
    {
        var plugin = new NePlugin();
        string filePath = GetTestFilePath("os2/pm/os216nt.exe");

        if(!File.Exists(filePath))
            return;

        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("NE", result.Type);
        Assert.Contains("OS/2", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeWindows30Executable()
    {
        var plugin = new NePlugin();
        string filePath = GetTestFilePath("windows/gui/win30.exe");

        if(!File.Exists(filePath))
            return;

        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("NE", result.Type);
        Assert.Contains("Windows", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task AnalyzeWindows31Executable()
    {
        var plugin = new NePlugin();
        string filePath = GetTestFilePath("windows/gui/win31.exe");

        if(!File.Exists(filePath))
            return;

        var result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("NE", result.Type);
        Assert.Contains("Windows", result.Type);
        Assert.NotNull(result.Information);
        Assert.NotNull(result.Icon);
        Assert.NotNull(result.Thumbnail);
    }
}
