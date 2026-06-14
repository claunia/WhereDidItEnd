using System.Net.Http;
using WhereDidItEnd.Plugins.Magic;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

/// <summary>
/// Integration tests downloading real file samples and validating magic identification.
/// Uses https://sembiance.com/fileFormatSamples/ as the source.
/// </summary>
public class MagicIntegrationTests : IAsyncLifetime
{
    private readonly HttpClient _http = new();
    private readonly string _testDir;
    private const string SampleBaseUrl = "https://sembiance.com/fileFormatSamples";

    public MagicIntegrationTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), "magic-test-samples");
    }

    public async Task InitializeAsync()
    {
        // Create temp directory for samples
        if(!Directory.Exists(_testDir))
            Directory.CreateDirectory(_testDir);
    }

    public Task DisposeAsync()
    {
        // Clean up temp files
        try
        {
            if(Directory.Exists(_testDir))
                Directory.Delete(_testDir, recursive: true);
        }
        catch
        {
            // Ignore cleanup errors
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Test a single file download and magic identification.
    /// </summary>
    private async Task<(string Description, string? MimeType)> TestMagicIdentification(
        string fileName, string expectedDescriptionPartial, string? expectedMimeType = null)
    {
        var filePath = Path.Combine(_testDir, fileName);

        // Download if not present
        if(!File.Exists(filePath))
        {
            var url = $"{SampleBaseUrl}/{fileName}";
            try
            {
                var response = await _http.GetAsync(url);
                if(!response.IsSuccessStatusCode)
                {
                    return ("DOWNLOAD_FAILED", null);
                }

                var bytes = await response.Content.ReadAsByteArrayAsync();
                await File.WriteAllBytesAsync(filePath, bytes);
            }
            catch
            {
                return ("DOWNLOAD_ERROR", null);
            }
        }

        // Load database
        var magicDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WhereDidItEnd/Magic/Magdir");

        if(!Directory.Exists(magicDir))
            return ("MAGDIR_NOT_FOUND", null);

        var database = MagicDatabase.LoadFromMagdir(magicDir, FileLogger.Instance);

        // Read file and evaluate
        byte[] buffer = await File.ReadAllBytesAsync(filePath);
        var fileInfo = new FileInfo(filePath);

        var evaluator = new MagicEvaluator(database);
        var result = evaluator.Evaluate(buffer, fileInfo.Length);

        return (result.Description, result.MimeType);
    }

    [Fact(Skip = "Requires network - run manually")]
    public async Task IdentifyPNG()
    {
        var (desc, mime) = await TestMagicIdentification(
            "image/1x1.png",
            "PNG",
            "image/png");

        Assert.NotEmpty(desc);
        Assert.Contains("PNG", desc, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("image/png", mime);
    }

    [Fact(Skip = "Requires network - run manually")]
    public async Task IdentifyJPEG()
    {
        var (desc, mime) = await TestMagicIdentification(
            "image/1x1.jpg",
            "JPEG",
            "image/jpeg");

        Assert.NotEmpty(desc);
        Assert.Contains("JPEG", desc, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("image/jpeg", mime);
    }

    [Fact(Skip = "Requires network - run manually")]
    public async Task IdentifyGIF()
    {
        var (desc, mime) = await TestMagicIdentification(
            "image/1x1.gif",
            "GIF",
            "image/gif");

        Assert.NotEmpty(desc);
        Assert.Contains("GIF", desc, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(Skip = "Requires network - run manually")]
    public async Task IdentifyZIP()
    {
        var (desc, mime) = await TestMagicIdentification(
            "archive/empty.zip",
            "Zip",
            "application/zip");

        Assert.NotEmpty(desc);
        Assert.Contains("zip", desc, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(Skip = "Requires network - run manually")]
    public async Task IdentifyPDF()
    {
        var (desc, mime) = await TestMagicIdentification(
            "document/empty.pdf",
            "PDF",
            "application/pdf");

        Assert.NotEmpty(desc);
        Assert.Contains("PDF", desc, StringComparison.OrdinalIgnoreCase);
    }

    [Fact(Skip = "Requires network - run manually")]
    public async Task IdentifyELF()
    {
        // Download a small ELF binary (busybox is commonly available)
        var (desc, mime) = await TestMagicIdentification(
            "executable/busybox",
            "ELF");

        Assert.NotEmpty(desc);
        Assert.Contains("ELF", desc, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Diagnostic: run all common tests and print results (skip tests handle this via Skip attribute).
    /// </summary>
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
}
