using WhereDidItEnd.Plugins;
using WhereDidItEnd.Plugins.Executables.MachO;
using WhereDidItEnd.Plugins.Executables.Shared;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Executables;

public class MachOPluginTests
{
    const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files/executable/mach-o";

    readonly MachOPlugin plugin = new();

    [Theory]
    [InlineData("m68k/aclock-m68k-nextstep33", "Mach-O m68k executable")]
    [InlineData("hppa/aclock-hppa-nextstep33", "Mach-O hppa 7100 executable")]
    [InlineData("sparc/aclock-sparc-nextstep33", "Mach-O SPARC executable")]
    [InlineData("ia32/aclock-i386-nextstep33", "Mach-O i386 executable")]
    [InlineData("ia32/aclock-i386-darwin7", "Mach-O i386 executable")]
    [InlineData("ia32/aclock-i386-osx", "Mach-O i386 executable")]
    [InlineData("ppc/aclock-ppc-osx", "Mach-O ppc executable")]
    [InlineData("arm/aclock-arm-osx", "Mach-O armv6 executable")]
    [InlineData("amd64/aclock-x64-osx", "Mach-O 64-bit x86_64 executable")]
    public async Task MachOExecutable_Recognized(string relativePath, string expectedTypePrefix)
    {
        PluginAnalysisResult? result = await plugin.AnalyzeAsync($"{TestFilesRoot}/{relativePath}", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.StartsWith(expectedTypePrefix, result.Type);
        Assert.Equal("application/x-mach-binary", result.MimeType);
        Assert.Contains("Segments:", result.Information);
        Assert.Contains("Imports:", result.Information);
        Assert.Contains("Exports:", result.Information);
        Assert.Contains("Strings:", result.Information);
    }

    [Fact]
    public async Task UniversalBinary_Recognized()
    {
        PluginAnalysisResult? result = await plugin.AnalyzeAsync($"{TestFilesRoot}/multi/aclock-aa-osx", CancellationToken.None);

        Assert.NotNull(result);
        Assert.True(result.Identified);
        Assert.StartsWith("Mach-O universal binary with 2 architectures", result.Type);
        Assert.Equal("application/x-mach-binary", result.MimeType);
        Assert.Contains("Slices:", result.Information);
    }

    [Fact]
    public async Task NonMachOFile_NotRecognized()
    {
        PluginAnalysisResult? result = await plugin.AnalyzeAsync("/etc/hostname", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public void Parser_ExposesSliceRecords()
    {
        var macho = new MachO($"{TestFilesRoot}/multi/aclock-aa-osx");

        Assert.True(macho.Recognized);
        Assert.Equal(2, macho.UniversalSlices.Count);
        Assert.Equal(2, macho.Slices.Count);
        Assert.Contains(Architecture.PowerPc, macho.Architectures);
        Assert.Contains(Architecture.I386, macho.Architectures);
    }

    [Fact]
    public void Parser_ExposesExpectedMetadata()
    {
        var macho = new MachO($"{TestFilesRoot}/amd64/aclock-x64-osx");

        Assert.True(macho.Recognized);
        Assert.Equal("Mach-O 64-bit x86_64 executable, flags:<NOUNDEFS|DYLDLINK|TWOLEVEL>", macho.Type);
        Assert.NotEmpty(macho.Segments);
        Assert.NotEmpty(macho.Strings);
        Assert.NotEmpty(macho.Imports);
        Assert.NotNull(macho.Information);
    }
}
