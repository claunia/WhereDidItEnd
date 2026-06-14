using WhereDidItEnd.Plugins.Magic;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

/// <summary>
/// Integration tests using real file samples from WhereDidItEnd.Tests/files directory.
/// Tests magic database identification against actual binary files.
/// </summary>
public class MagicIntegrationTests
{
    private readonly MagicDatabase _database;
    private readonly MagicEvaluator _evaluator;
    private readonly string _testFilesDir;

    public MagicIntegrationTests()
    {
        // Search upward from the build output directory to find WhereDidItEnd.Tests/files
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while(dir != null && dir.Parent != null)
        {
            var candidate = Path.Combine(dir.FullName, "WhereDidItEnd.Tests", "files");
            if(Directory.Exists(candidate))
            {
                _testFilesDir = candidate;
                break;
            }
            dir = dir.Parent;
        }

        if(string.IsNullOrEmpty(_testFilesDir))
        {
            // Fallback: try standard build location
            _testFilesDir = Path.Combine(
                AppContext.BaseDirectory,
                "..", "..", "..", "files");
            _testFilesDir = Path.GetFullPath(_testFilesDir);
        }

        if(!Directory.Exists(_testFilesDir))
            throw new InvalidOperationException($"Test files directory not found at {_testFilesDir}");

        // Load magic database from AppData
        var magicDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WhereDidItEnd/Magic/Magdir");

        if(!Directory.Exists(magicDir))
            throw new InvalidOperationException($"Magdir not found at {magicDir}");

        _database = MagicDatabase.LoadFromMagdir(magicDir, FileLogger.Instance);
        _evaluator = new MagicEvaluator(_database);
    }

    private (string Description, string? MimeType) IdentifyFile(string relativeFilePath)
    {
        var fullPath = Path.Combine(_testFilesDir, relativeFilePath);
        Assert.True(File.Exists(fullPath), $"Test file not found at {fullPath}");

        byte[] buffer = File.ReadAllBytes(fullPath);
        var result = _evaluator.Evaluate(buffer, buffer.Length);

        return (result.Description, result.MimeType);
    }

    [Fact]
    public void IdentifyZIP()
    {
        var (desc, mime) = IdentifyFile("archive/zip/example.zip");

        Assert.NotEmpty(desc);
        Assert.Contains("zip", desc, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("application/zip", mime);
    }

    [Fact]
    public void IdentifyRAR()
    {
        var (desc, mime) = IdentifyFile("archive/rar/example.rar");

        Assert.NotEmpty(desc);
        Assert.Contains("rar", desc, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IdentifyMP3()
    {
        var (desc, mime) = IdentifyFile("audio/mp3/example.mp3");

        Assert.NotEmpty(desc);
        Assert.Contains("audio", desc, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("audio/mpeg", mime);
    }

    [Fact]
    public void IdentifyWAV()
    {
        var (desc, mime) = IdentifyFile("audio/wav/example.wav");

        Assert.NotEmpty(desc);
        Assert.Contains("audio", desc, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("audio/wav", mime);
    }

    [Fact]
    public void IdentifyOGG()
    {
        var (desc, mime) = IdentifyFile("audio/ogg/sample2.ogg");

        Assert.NotEmpty(desc);
        Assert.Contains("ogg", desc, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void IdentifyFLAC()
    {
        var (desc, mime) = IdentifyFile("audio/flac/example.flac");

        Assert.NotEmpty(desc);
        Assert.Contains("flac", desc, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("audio/flac", mime);
    }

    [Fact]
    public void IdentifyLinuxELF32()
    {
        var (desc, mime) = IdentifyFile("executable/elf/linux/ia32/aclock-i386-linux2");

        Assert.NotEmpty(desc);
        Assert.Contains("ELF", desc);
        Assert.Contains("32-bit", desc);
        Assert.Contains("Intel 80386", desc);
    }

    [Fact]
    public void IdentifyLinuxELF64()
    {
        var (desc, mime) = IdentifyFile("executable/elf/linux/amd64/aclock-x64-linux2");

        Assert.NotEmpty(desc);
        Assert.Contains("ELF", desc);
        Assert.Contains("64-bit", desc);
        Assert.Contains("x86-64", desc);
    }

    [Fact]
    public void IdentifyARMELF()
    {
        var (desc, mime) = IdentifyFile("executable/elf/linux/arm/aclock-armle-linux");

        Assert.NotEmpty(desc);
        Assert.Contains("ELF", desc);
        Assert.Contains("ARM", desc);
    }

    [Fact]
    public void IdentifyPPCELF()
    {
        var (desc, mime) = IdentifyFile("executable/elf/linux/ppc/aclock-ppc-linux2");

        Assert.NotEmpty(desc);
        Assert.Contains("ELF", desc);
        Assert.Contains("PowerPC", desc);
    }

    [Fact]
    public void IdentifyMachO64()
    {
        var (desc, mime) = IdentifyFile("executable/mach-o/amd64/aclock-x64-osx");

        Assert.NotEmpty(desc);
        Assert.Contains("Mach-O", desc);
        Assert.Contains("64-bit", desc);
    }

    [Fact]
    public void IdentifyWinPE()
    {
        var (desc, mime) = IdentifyFile("executable/pe/windows/posix/ia32/aclock-i386-interix");

        Assert.NotEmpty(desc);
        Assert.Contains("executable", desc, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DiagnosticCheckMagdirExists()
    {
        var magicDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WhereDidItEnd/Magic/Magdir");

        Assert.True(Directory.Exists(magicDir), $"Magdir not found at {magicDir}");

        var fileCount = Directory.GetFiles(magicDir).Length;
        Assert.True(fileCount > 0, $"No magic files found in {magicDir}");
    }

    [Fact]
    public void DiagnosticCheckTestFilesExist()
    {
        Assert.True(Directory.Exists(_testFilesDir), $"Test files directory not found at {_testFilesDir}");

        var fileCount = Directory.GetFiles(_testFilesDir, "*", SearchOption.AllDirectories).Length;
        Assert.True(fileCount > 0, $"No test files found in {_testFilesDir}");
    }
}
