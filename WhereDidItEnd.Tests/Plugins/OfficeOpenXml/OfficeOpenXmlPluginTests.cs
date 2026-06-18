using WhereDidItEnd.Plugins;
using PluginUnderTest = WhereDidItEnd.Plugins.OfficeOpenXml.OfficeOpenXmlPlugin;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.OfficeOpenXml;

public sealed class OfficeOpenXmlPluginTests
{
    private const string TestFilesRoot = "../../../../WhereDidItEnd.Tests/files";

    [Fact]
    public async Task AnalyzeAsync_DocxSample_ReturnsExpectedTypeAndMetadata()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "ooxml", "example.docx");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Word Document (OOXML)", result!.Type);
        Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", result.MimeType);
        Assert.Contains("Author: Vb1", result.Information ?? string.Empty);
        Assert.Contains("Application: Microsoft Office Word", result.Information ?? string.Empty);
        Assert.Contains("Words: 407", result.Information ?? string.Empty);
        Assert.Contains("Headers: 0 present", result.Information ?? string.Empty);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_DocxSample_ReturnsVisibleText()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "ooxml", "example.docx");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Contains("DOCX test file", result!.Text);
        Assert.Contains("Purpose: Provide example of this file type", result.Text);
        Assert.Contains("Feel free to use and share the file according to the license above.", result.Text);
    }

    [Fact]
    public async Task AnalyzeAsync_XlsxSample_ReturnsExpectedTypeAndMetadata()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "ooxml", "example.xlsx");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Excel Workbook (OOXML)", result!.Type);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", result.MimeType);
        Assert.Contains("Application: Microsoft Excel", result.Information ?? string.Empty);
        Assert.Contains("Worksheets: 3", result.Information ?? string.Empty);
        Assert.Contains("Sheet Names: Tabelle1, Tabelle2, Tabelle3", result.Information ?? string.Empty);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_XlsxSample_IsRejected()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "ooxml", "example.xlsx");
        var plugin = new PluginUnderTest();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task AnalyzeAsync_PptxSample_ReturnsExpectedTypeAndMetadata()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "ooxml", "example.pptx");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("PowerPoint Presentation (OOXML)", result!.Type);
        Assert.Equal("application/vnd.openxmlformats-officedocument.presentationml.presentation", result.MimeType);
        Assert.Contains("Application: LibreOffice", result.Information ?? string.Empty);
        Assert.Contains("Slides: 2", result.Information ?? string.Empty);
        Assert.Contains("Notes Slides: 2", result.Information ?? string.Empty);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_PptxSample_IsRejected()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "ooxml", "example.pptx");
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

    [Fact]
    public async Task AnalyzeAsync_LegacyDocSample_IsRejected()
    {
        string filePath = Path.Combine(TestFilesRoot, "document", "wordDoc", "example.doc");
        var plugin = new PluginUnderTest();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }
}
