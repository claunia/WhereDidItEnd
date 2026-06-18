using WhereDidItEnd.Plugins;
using PluginUnderTest = WhereDidItEnd.Plugins.Pdf.PdfPlugin;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Pdf;

public sealed class PdfPluginTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files";

    [Fact]
    public async Task AnalyzeAsync_TestPdf_ReturnsExpectedTypeMetadataAndTextSupport()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "pdf", "test.pdf");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("PDF document", result!.Type);
        Assert.Equal("application/pdf", result.MimeType);
        Assert.Contains("Creator: Writer", result.Information ?? string.Empty);
        Assert.Contains("Producer: LibreOffice 6.4", result.Information ?? string.Empty);
        Assert.Contains("Pages: 3", result.Information ?? string.Empty);
        Assert.Contains("PDF Version:", result.Information ?? string.Empty);
        Assert.Contains("Encrypted: no", result.Information ?? string.Empty);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_TestPdf_ReturnsVisibleText()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "pdf", "test.pdf");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Contains("VPIC ver 5.1d REFERENCE CARD", result!.Text);
        Assert.Contains("File Formats Supported", result.Text);
    }

    [Fact]
    public async Task AnalyzeAsync_UnicodeMetadataPdf_ReturnsExpectedMetadata()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "pdf", "Gründerwerkstatt.pdf");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("PDF document", result!.Type);
        Assert.Equal("application/pdf", result.MimeType);
        Assert.Contains("Title: 081115_YIU Gründerwerkstatt_Anmeldung", result.Information ?? string.Empty);
        Assert.Contains("Author: Ulrike", result.Information ?? string.Empty);
        Assert.Contains("Creator: FreePDF XP 3.24 - http://shbox.de", result.Information ?? string.Empty);
        Assert.Contains("Producer: AFPL Ghostscript 8.54", result.Information ?? string.Empty);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_UnicodeMetadataPdf_PreservesUnicodeText()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "pdf", "Gründerwerkstatt.pdf");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Contains("YIU", result!.Text);
        Assert.Contains("„GründerWerkstatt“", result.Text);
        Assert.Contains("Yoga LehrerInnen", result.Text);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_ImageOnlyPdf_ReturnsEmptyText()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "pdf", "img.pdf");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(string.Empty, result!.Text);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_EncryptedPdf_IsRejected()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "pdf", "main.pdf");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task AnalyzeAsync_NonPdf_IsRejected()
    {
        string filePath = Path.Combine(TestFilesRoot, "archive", "zip", "example.zip");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }
}
