using WhereDidItEnd.Plugins.Ole;

namespace WhereDidItEnd.Plugins;

/// <summary>
///     Detects and analyzes legacy Microsoft Word and OLE office documents.
/// </summary>
public sealed class OleFilePlugin : IPlugin, ISearchTextPlugin
{
    public string Name => "OLE2 Document Plugin";

    public Guid UniqueId => new("a1b2c3d4-e5f6-47a8-9b10-c11d2e3f4a5b");

    public Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            LegacyWordParseResult? result = LegacyWordParserService.Parse(filePath, includeText: false);

            if(result is null || !result.Identified)
                return Task.FromResult<PluginAnalysisResult?>(null);

            return Task.FromResult<PluginAnalysisResult?>(new PluginAnalysisResult(true,
                                                                                   null,
                                                                                   null,
                                                                                   result.Metadata.BuildInformation(),
                                                                                   result.Type,
                                                                                   result.MimeType));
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
            LegacyWordParseResult? result = LegacyWordParserService.Parse(filePath, includeText: true);

            if(result is null || !result.Identified || !result.SupportsSearchText || string.IsNullOrWhiteSpace(result.Text))
                return Task.FromResult<SearchTextExtractionResult?>(null);

            return Task.FromResult<SearchTextExtractionResult?>(new SearchTextExtractionResult(true,
                                                                                               result.Text,
                                                                                               result.WasTruncated,
                                                                                               UniqueId));
        }
        catch
        {
            return Task.FromResult<SearchTextExtractionResult?>(null);
        }
    }
}
