using System.Threading;
using System.Threading.Tasks;
using WhereDidItEnd.Plugins.Executables.Mz;
using Xunit;

namespace WhereDidItEnd.Tests;

public class MzPluginTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/executable/mz";

    private readonly MzPlugin _plugin = new();

    [Fact]
    public async Task DoomExe_Recognized_WithDos4GExtender()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/dos4g/doom.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("DOS Executable (MZ), DOS/4G DOS extender (embedded)", result.Type);
        Assert.Equal("application/x-dosexec", result.MimeType);
    }

    [Fact]
    public async Task TmtpcExe_Recognized_WithWdosxExtender()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/wdosx/tmtpc.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("DOS Executable (MZ), WDOS/X DOS extender", result.Type);
        Assert.Equal("application/x-dosexec", result.MimeType);
    }

    [Fact]
    public async Task HelloExe_Recognized_PlainMz()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/watcom11/hello.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("DOS Executable (MZ)", result.Type);
        Assert.Equal("application/x-dosexec", result.MimeType);
    }

    [Fact]
    public async Task RcsApp_Recognized_GemExecutable()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/gem/rcs.app", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("GEM Executable", result.Type);
        Assert.Equal("application/x-gem", result.MimeType);
    }

    [Fact]
    public async Task NonMzFile_NotRecognized()
    {
        var result = await _plugin.AnalyzeAsync("/etc/passwd", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public void MzHeader_Parsed_Correctly()
    {
        var mz = new MZ($"{TestFilesRoot}/dos4g/doom.exe");

        Assert.True(mz.Recognized);
        Assert.Equal("DOS Executable (MZ)", mz.Type);
        Assert.Equal("DOS", mz.RequiredOperatingSystem.Name);
        Assert.NotNull(mz.Information);
        Assert.Contains("DOS MZ executable", mz.Information);
    }

    [Fact]
    public void DoomExe_Extender_Detected()
    {
        var mz = new MZ($"{TestFilesRoot}/dos4g/doom.exe");

        Assert.True(mz.Recognized);
        Assert.NotNull(mz.DosExtender);
        Assert.Contains("DOS/4G", mz.DosExtender);
    }

    [Fact]
    public void TmtpcExe_Extender_Detected()
    {
        var mz = new MZ($"{TestFilesRoot}/wdosx/tmtpc.exe");

        Assert.True(mz.Recognized);
        Assert.Equal("WDOS/X DOS extender", mz.DosExtender);
    }

    [Fact]
    public void HelloExe_NoExtender()
    {
        var mz = new MZ($"{TestFilesRoot}/watcom11/hello.exe");

        Assert.True(mz.Recognized);
        Assert.Null(mz.DosExtender);
    }

    [Fact]
    public void MzIdentify_StaticMethod_Works()
    {
        bool recognized = MZ.Identify($"{TestFilesRoot}/dos4g/doom.exe");

        Assert.True(recognized);
    }

    [Fact]
    public void MzIdentify_NonMzFile_ReturnsFalse()
    {
        bool recognized = MZ.Identify("/etc/passwd");

        Assert.False(recognized);
    }

    [Fact]
    public void RcsApp_GemResources_Parsed()
    {
        var mz = new MZ($"{TestFilesRoot}/gem/rcs.app");

        Assert.True(mz.Recognized);
        Assert.Equal("GEM Executable", mz.Type);
        Assert.NotNull(mz.ResourceHeader);
        Assert.Equal(0, mz.ResourceHeader.Value.rsh_vrsn);  // PC-GEM format
        Assert.Equal("PC-GEM", mz.RequiredOperatingSystem.Name);
    }
}
