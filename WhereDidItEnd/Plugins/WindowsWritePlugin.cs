namespace WhereDidItEnd.Plugins;

/// <summary>
///     Detects and extracts text from classic Windows Write 3.x documents.
/// </summary>
public sealed class WindowsWritePlugin : IPlugin, ISearchTextPlugin
{
    public string Name => "Windows Write Plugin";

    public Guid UniqueId => new("48fceb2e-f57d-4edc-b820-f3562ab20e63");

    public Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            byte[] data = File.ReadAllBytes(filePath);

            if(!WindowsWriteDocumentParser.TryParse(filePath, data, out WindowsWriteParseResult? parseResult))
                return Task.FromResult<PluginAnalysisResult?>(null);

            return Task.FromResult<PluginAnalysisResult?>(new PluginAnalysisResult(true,
                                                                                   null,
                                                                                   null,
                                                                                   parseResult!.Information,
                                                                                   "Windows Write document",
                                                                                   "application/x-mswrite"));
        }
        catch
        {
            return Task.FromResult<PluginAnalysisResult?>(null);
        }
    }

    public Task<SearchTextExtractionResult?> ExtractSearchTextAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            byte[] data = File.ReadAllBytes(filePath);

            if(!WindowsWriteDocumentParser.TryParse(filePath, data, out WindowsWriteParseResult? parseResult))
                return Task.FromResult<SearchTextExtractionResult?>(null);

            return Task.FromResult<SearchTextExtractionResult?>(new SearchTextExtractionResult(true,
                                                                                               parseResult!.Text,
                                                                                               parseResult.WasTruncated,
                                                                                               UniqueId));
        }
        catch
        {
            return Task.FromResult<SearchTextExtractionResult?>(null);
        }
    }
}
