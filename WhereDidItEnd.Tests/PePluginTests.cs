using System.Threading;
using System.Threading.Tasks;
using WhereDidItEnd.Plugins.Executables.Pe;
using Xunit;

namespace WhereDidItEnd.Tests;

public class PePluginTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/executable/pe";

    private readonly PePlugin _plugin = new();

    [Fact]
    public async Task WindowsConsoleIa32_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/windows/console/ia32/aclock-i386-win32.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
        Assert.Equal("application/x-dosexec", result.MimeType);
    }

    [Fact]
    public async Task WindowsGuiIa32_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/windows/gui/ia32/nt40gui.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
        Assert.Equal("application/x-dosexec", result.MimeType);
    }

    [Fact]
    public async Task WindowsHalIa32_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/windows/hal/ia32/aclock-i386-nthal.sys", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
        Assert.Equal("application/x-dosexec", result.MimeType);
    }

    [Fact]
    public async Task WindowsConsoleAmd64_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/windows/console/amd64/aclock-x64-win64.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
        Assert.Equal("application/x-dosexec", result.MimeType);
    }

    [Fact]
    public async Task EfiAmd64_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/efi/amd64/aclock-efi-x64.efi", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
        Assert.Equal("application/x-efi", result.MimeType);
    }

    [Fact]
    public async Task EfiArm64_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/efi/arm64/aclock-efi-aarch64.efi", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
    }

    [Fact]
    public async Task BeOs_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/beos/BeBounce", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
    }

    [Fact]
    public async Task DotNet_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/dotnetfm/exeinfo.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
    }

    [Fact]
    public async Task WinCE_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/windows/wince/arm/aclock-arm4-wince.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Contains("Portable Executable", result.Type);
    }

    [Fact]
    public async Task NonPeFile_NotRecognized()
    {
        var result = await _plugin.AnalyzeAsync("/etc/passwd", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public void PeHeader_Parsed_Correctly()
    {
        var pe = new PE($"{TestFilesRoot}/windows/console/ia32/aclock-i386-win32.exe");

        Assert.True(pe.Recognized);
        Assert.Equal("Portable Executable (PE)", pe.Type);
        Assert.NotNull(pe.Information);
        Assert.Contains("Portable Executable (PE)", pe.Information);
    }

    [Fact]
    public void PeIdentify_NonPeFile_ReturnsFalse()
    {
        bool recognized = PE.Identify("/etc/passwd");

        Assert.False(recognized);
    }

    [Fact]
    public void PeSections_Parsed()
    {
        var pe = new PE($"{TestFilesRoot}/windows/console/ia32/aclock-i386-win32.exe");

        Assert.True(pe.Recognized);
        var segments = pe.Segments;
        Assert.NotNull(segments);
        Assert.NotEmpty(segments);
    }

    [Fact]
    public void PeArchitecture_Detected()
    {
        var pe = new PE($"{TestFilesRoot}/windows/console/ia32/aclock-i386-win32.exe");

        Assert.True(pe.Recognized);
        var archs = pe.Architectures;
        Assert.NotNull(archs);
        Assert.NotEmpty(archs);
    }
}
