using System.Threading;
using System.Threading.Tasks;
using WhereDidItEnd.Plugins.Executables.Coff;
using Xunit;

namespace WhereDidItEnd.Tests;

public class CoffPluginTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/executable/coff";
    private const string ExecutableFilesRoot = "../../../../WhereDidItEnd.Tests/files/executable";

    private readonly CoffPlugin _plugin = new();

    [Fact]
    public async Task AclockM68k_3b1_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/3b1/aclock-m68k-3b1", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockWe32k_3b2_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/3b2/aclock-we32k-3b2", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockM68k_AppleUnix_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/apple_unix/aclock-m68k-appleunix2",
                                                CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockClipper_Clix_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/clix/aclock-clipper-clix-nonstripped",
                                                CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockI386_Coherent_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/coherent/aclock-i386-coherent4",
                                                CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockI386_Interactive_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/interactive/aclock-i386-interactive", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockI386_OpenServer_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/openserver/aclock-i386-osr5", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockMipsel_Ultrix_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/ultrix/aclock-mipsel-ultrix4",
                                                CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task NonCoffFile_NotRecognized()
    {
        var result = await _plugin.AnalyzeAsync("/etc/hostname", CancellationToken.None);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("pe/windows/console/ia32/aclock-i386-win32.exe")]
    [InlineData("le/dos4gw/hello.exe")]
    [InlineData("lx/os2/console/hello.exe")]
    [InlineData("ne/windows/gui/win31.exe")]
    public async Task ExtendedMzExecutable_NotRecognizedAsCoff(string relativePath)
    {
        var result = await _plugin.AnalyzeAsync($"{ExecutableFilesRoot}/{relativePath}", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task AclockMipsbe_Irix_Recognized()
    {
        // IRIX ECOFF - big-endian MIPS with ZMAGIC
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/irix/aclock-mipsbe-irix4", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task DjgppExe_DosRecognized()
    {
        // DJGPP - MZ+COFF hybrid presented as DOS executable with DOS icon
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/dos/djgpp.exe", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("DOS Executable (DJGPP)", result.Type);
        Assert.Equal("application/x-dosexec", result.MimeType);
    }

    [Fact]
    public async Task AclockM68k_Domainos_Recognized()
    {
        // Apollo Domain/OS COFF - uses variant optional header structure
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/domainos/aclock-m68k-domainos", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockAxp_Tru64_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/tru64/aclock-axp-tru64", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockMips_Osf1_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/osf1/aclock-mips-osf1", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockMipsMagnum_Riscos_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/riscos/aclock-mips-magnum-riscos", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockI386_Aix_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/aix/ia32/aclock-i386-aix1", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }

    [Fact]
    public async Task AclockPpc_Aix_Recognized()
    {
        var result = await _plugin.AnalyzeAsync($"{TestFilesRoot}/aix/ppc/aclock-ppc-aix4", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.Equal("Common Object File Format (COFF)", result.Type);
        Assert.Equal("application/x-coff", result.MimeType);
    }
}
