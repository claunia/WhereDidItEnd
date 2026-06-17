using WhereDidItEnd.Plugins.Magic;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

/// <summary>
///     Integration tests using real file samples from WhereDidItEnd.Tests/files directory.
///     Tests magic database identification against actual binary files.
/// </summary>
public class MagicIntegrationTests
{
    private readonly MagicDatabase  _database;
    private readonly MagicEvaluator _evaluator;
    private readonly string         _testFilesDir;

    public MagicIntegrationTests()
    {
        // Search upward from the build output directory to find WhereDidItEnd.Tests/files
        var dir = new DirectoryInfo(AppContext.BaseDirectory);

        while(dir != null && dir.Parent != null)
        {
            string candidate = Path.Combine(dir.FullName, "WhereDidItEnd.Tests", "files");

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
            _testFilesDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "files");
            _testFilesDir = Path.GetFullPath(_testFilesDir);
        }

        if(!Directory.Exists(_testFilesDir))
            throw new InvalidOperationException($"Test files directory not found at {_testFilesDir}");

        // Load magic database from AppData
        string magicDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                       "WhereDidItEnd/Magic/Magdir");

        if(!Directory.Exists(magicDir)) throw new InvalidOperationException($"Magdir not found at {magicDir}");

        _database  = MagicDatabase.LoadFromMagdir(magicDir, FileLogger.Instance);
        _evaluator = new MagicEvaluator(_database);
    }

    private (string Description, string? MimeType) IdentifyFile(string relativeFilePath)
    {
        string fullPath = Path.Combine(_testFilesDir, relativeFilePath);
        Assert.True(File.Exists(fullPath), $"Test file not found at {fullPath}");

        byte[]           buffer = File.ReadAllBytes(fullPath);
        MagicMatchResult result = _evaluator.Evaluate(buffer, buffer.Length);

        return (result.Description, result.MimeType);
    }

    [Fact]
    public void IdentifyZIP()
    {
        (string desc, string? mime) = IdentifyFile("archive/zip/example.zip");

        Assert.Equal("Zip archive data, made by v6.3, extract using at least v2.0, last modified Sep 24 2014 11:40:22, uncompressed size 361091, method=deflate",
                     desc);
    }

    [Fact]
    public void IdentifyRAR()
    {
        (string desc, string? mime) = IdentifyFile("archive/rar/example.rar");
        Assert.Equal("RAR archive data, v4, os: Win32", desc);
    }

    [Fact]
    public void IdentifyMP3()
    {
        (string desc, string? mime) = IdentifyFile("audio/mp3/example.mp3");

        Assert.Equal("Audio file with ID3 version 2.3.0, contains: MPEG ADTS, layer III, v1, 128 kbps, 44.1 kHz, Stereo",
                     desc);
    }

    [Fact]
    public void IdentifyWAV()
    {
        (string desc, string? mime) = IdentifyFile("audio/wav/example.wav");
        Assert.Equal("RIFF (little-endian) data, WAVE audio, Microsoft PCM, 16 bit, stereo 44100 Hz", desc);
    }

    [Fact]
    public void IdentifyOGG()
    {
        (string desc, string? mime) = IdentifyFile("audio/ogg/sample2.ogg");
        Assert.Equal("Ogg data, Vorbis audio, stereo, 44100 Hz, ~112000 bps", desc);
    }

    [Fact]
    public void IdentifyFLAC()
    {
        (string desc, string? mime) = IdentifyFile("audio/flac/example.flac");
        Assert.Equal("FLAC audio bitstream data, 16 bit, stereo, 44.1 kHz, 1623629 samples", desc);
    }

    [Fact]
    public void IdentifyLinuxELF32()
    {
        (string desc, string? mime) = IdentifyFile("executable/elf/linux/ia32/aclock-i386-linux2");
        Assert.Equal("ELF 32-bit LSB executable, Intel i386, version 1 (SYSV)", desc);
    }

    [Fact]
    public void IdentifyLinuxELF64()
    {
        (string desc, string? mime) = IdentifyFile("executable/elf/linux/amd64/aclock-x64-linux2");
        Assert.Equal("ELF 64-bit LSB executable, x86-64, version 1 (SYSV)", desc);
    }

    [Fact]
    public void IdentifyARMELF()
    {
        (string desc, string? mime) = IdentifyFile("executable/elf/linux/arm/aclock-armle-linux");
        Assert.Equal("ELF 32-bit LSB executable, ARM, EABI5 version 1 (SYSV)", desc);
    }

    [Fact]
    public void IdentifyPPCELF()
    {
        (string desc, string? mime) = IdentifyFile("executable/elf/linux/ppc/aclock-ppc-linux2");
        Assert.Equal("ELF 32-bit MSB executable, PowerPC or cisco 4500, version 1 (SYSV)", desc);
    }

    [Fact]
    public void IdentifyMachO64()
    {
        (string desc, string? mime) = IdentifyFile("executable/mach-o/amd64/aclock-x64-osx");
        Assert.Equal("Mach-O 64-bit x86_64 executable, flags:<NOUNDEFS|DYLDLINK|TWOLEVEL>", desc);
    }

    [Fact]
    public void IdentifyMachOUniversal()
    {
        (string desc, string? mime) = IdentifyFile("executable/mach-o/multi/aclock-aa-osx");
        Assert.StartsWith("Mach-O universal binary with 2 architectures:", desc);
    }

    [Fact]
    public void IdentifyWinPE()
    {
        (string desc, string? mime) = IdentifyFile("executable/pe/windows/posix/ia32/aclock-i386-interix");
        Assert.Equal("PE32 executable for POSIX 4.00 (EXE), Intel i386 (stripped to external PDB), 11 sections", desc);
    }

    [Fact]
    public void DiagnosticCheckMagdirExists()
    {
        string magicDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                                       "WhereDidItEnd/Magic/Magdir");

        Assert.True(Directory.Exists(magicDir), $"Magdir not found at {magicDir}");

        int fileCount = Directory.GetFiles(magicDir).Length;
        Assert.True(fileCount > 0, $"No magic files found in {magicDir}");
    }

    [Fact]
    public void DiagnosticCheckTestFilesExist()
    {
        Assert.True(Directory.Exists(_testFilesDir), $"Test files directory not found at {_testFilesDir}");

        int fileCount = Directory.GetFiles(_testFilesDir, "*", SearchOption.AllDirectories).Length;
        Assert.True(fileCount > 0, $"No test files found in {_testFilesDir}");
    }
}
