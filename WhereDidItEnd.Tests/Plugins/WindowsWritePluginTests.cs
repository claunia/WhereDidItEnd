using WhereDidItEnd.Plugins;
using Xunit;

namespace WhereDidItEnd.Tests.Plugins;

public sealed class WindowsWritePluginTests
{
    private const string CorpusRoot = "/run/media/claunia/1159-9095/sembiance.com/fileFormatSamples/document";

    [Fact]
    public async Task AnalyzeAsync_WindowsWriteSample_ReturnsWriteType()
    {
        string filePath = Path.Combine(CorpusRoot, "wri", "ATLUS.WRI");

        if(!File.Exists(filePath))
            return;

        var plugin = new WindowsWritePlugin();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Windows Write document", result!.Type);
        Assert.Equal("application/x-mswrite", result.MimeType);
        Assert.Contains("Windows Write 3.x document", result.Information ?? string.Empty);
    }

    [Fact]
    public async Task ExtractSearchTextAsync_WindowsWriteSample_ReturnsText()
    {
        string filePath = Path.Combine(CorpusRoot, "wri", "ATLUS.WRI");

        if(!File.Exists(filePath))
            return;

        var plugin = new WindowsWritePlugin();

        SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Contains("Atlus", result!.Text);
        Assert.Contains("User's Manual", result.Text);
        Assert.DoesNotContain('\u0001', result.Text);
    }

    [Fact]
    public async Task AnalyzeAsync_OleWriSample_IsRejected()
    {
        string filePath = Path.Combine(CorpusRoot, "wordDoc", "readme (1).wri");

        if(!File.Exists(filePath))
            return;

        var plugin = new WindowsWritePlugin();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task AnalyzeAsync_DosWordSampleWithWriExtension_IsRejected()
    {
        string filePath = Path.Combine(CorpusRoot, "wri", "example.wri");

        if(!File.Exists(filePath))
            return;

        var plugin = new WindowsWritePlugin();

        PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, CancellationToken.None);

        Assert.Null(result);
    }
}
