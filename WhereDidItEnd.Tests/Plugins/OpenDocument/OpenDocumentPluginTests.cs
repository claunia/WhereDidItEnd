using ImageMagick;
using WhereDidItEnd.Plugins;
using PluginUnderTest = WhereDidItEnd.Plugins.OpenDocument.OpenDocumentPlugin;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.OpenDocument;

public sealed class OpenDocumentPluginTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files";

    [Fact]
    public async Task AnalyzeAsync_OdtSample_ReturnsMetadataAndThumbnail()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "openDocument", "LibreOfficeWriter_odt_1.3.odt");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("OpenDocument Text document", result!.Type);
        Assert.Equal("application/vnd.oasis.opendocument.text", result.MimeType);
        Assert.Contains("Generator: LibreOffice/7.3.5.2", result.Information ?? string.Empty);
        Assert.Contains("Pages: 1", result.Information ?? string.Empty);
        Assert.Contains("Words: 5", result.Information ?? string.Empty);
        Assert.NotNull(result.Thumbnail);

        using var image = new MagickImage(result.Thumbnail);
        Assert.Equal(362u, image.Width);
        Assert.Equal(512u, image.Height);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_OdtSample_ReturnsVisibleText()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "openDocument", "LibreOfficeWriter_odt_1.3.odt");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("This is an example document", result!.Text);
    }

    [Fact]
    public async Task AnalyzeAsync_OdsSample_ReturnsMetadataAndThumbnail()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "openDocument", "LibreOfficeCalc_ods_1.3.ods");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("OpenDocument Spreadsheet", result!.Type);
        Assert.Equal("application/vnd.oasis.opendocument.spreadsheet", result.MimeType);
        Assert.Contains("Sheets: 1", result.Information ?? string.Empty);
        Assert.Contains("Sheet Names: Sheet1", result.Information ?? string.Empty);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_OdsSample_IsRejected()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "openDocument", "LibreOfficeCalc_ods_1.3.ods");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task AnalyzeAsync_OdpSample_ReturnsMetadataAndThumbnail()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "openDocument", "LibreOfficeImpress_odp_1.3.odp");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("OpenDocument Presentation", result!.Type);
        Assert.Equal("application/vnd.oasis.opendocument.presentation", result.MimeType);
        Assert.Contains("Title: Beehive", result.Information ?? string.Empty);
        Assert.Contains("Slides: 2", result.Information ?? string.Empty);
        Assert.NotNull(result.Thumbnail);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_OdpSample_IsRejected()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "openDocument", "LibreOfficeImpress_odp_1.3.odp");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task AnalyzeAsync_ZipSample_IsRejected()
    {
        string filePath = Path.Combine(TestFilesRoot, "archive", "zip", "example.zip");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }
}
