using WhereDidItEnd.Plugins;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins.Ole;

public sealed class OleFilePluginCorpusTests
{
    private string CorpusRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Corpus", "document");

    [Fact]
    public async Task AnalyzeAsync_OleWordSample_ExtractsMetadata()
    {
        string filePath = Path.Combine(CorpusRoot, "wordDoc", "example.doc");

        if(!File.Exists(filePath))
            return;

        var plugin = new OleFilePlugin();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("application/msword", result!.MimeType);
        Assert.Equal("Word Document", result.Type);
        Assert.Contains("Author:", result.Information ?? string.Empty);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_OleWordSample_ReturnsText()
    {
        string filePath = Path.Combine(CorpusRoot, "wordDoc", "example.doc");

        if(!File.Exists(filePath))
            return;

        var plugin = new OleFilePlugin();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result!.Text));
    }

    [Fact]
    public async Task ExtractSearchTextAsync_DosWordSample_ReturnsText()
    {
        string filePath = Path.Combine(CorpusRoot, "wordDocDOS", "ALLCHARS.DOC");

        if(!File.Exists(filePath))
            return;

        var plugin = new OleFilePlugin();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Contains("ALLCHARS.STY", result!.Text);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_MacWordSample_ReturnsText()
    {
        string filePath = Path.Combine(CorpusRoot, "wordMac", "ADBManager Doc (WORD)");

        if(!File.Exists(filePath))
            return;

        var plugin = new OleFilePlugin();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Contains("ADB Manager", result!.Text);
    }

    [Fact]
    public async Task AnalyzeAsync_OleWriSample_IsSupported()
    {
        string filePath = Path.Combine(CorpusRoot, "wordDoc", "readme (1).wri");

        if(!File.Exists(filePath))
            return;

        var plugin = new OleFilePlugin();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("application/msword", result!.MimeType);
        Assert.Equal("Word Document", result.Type);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_OleWriSample_ReturnsText()
    {
        string filePath = Path.Combine(CorpusRoot, "wordDoc", "readme (1).wri");

        if(!File.Exists(filePath))
            return;

        var plugin = new OleFilePlugin();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result!.Text));
    }

    [Fact]
    public async Task ExtractSearchTextAsync_WriteSample_IsRejected()
    {
        string filePath = Path.Combine(CorpusRoot, "wordDocDOS", "BLANC.WRI");

        if(!File.Exists(filePath))
            return;

        var plugin = new OleFilePlugin();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }
}
