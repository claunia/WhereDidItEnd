using WhereDidItEnd.Services;

namespace WhereDidItEnd.Plugins.Magic;

public class MagicFilePlugin : IPlugin
{
    public string Name => "Magic File Plugin";

    public Guid UniqueId => new("750e8400-e29b-41d4-a716-446655440002");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            // Ensure database is loaded
            MagicDatabase database = await MagicDatabaseService.Instance.GetDatabaseAsync(cancellationToken);

            // Phase 0: Return generic data type
            // Phase 1+: Run MagicEvaluator against the file bytes

            const string description = "data";
            const string mimeType    = "application/octet-stream";

            return new PluginAnalysisResult(true, null, null, null, description, mimeType);
        }
        catch(Exception ex)
        {
            // Log and return generic fallback — never throw
            FileLogger.Instance.LogException("MagicFilePlugin.AnalyzeAsync", ex);

            return new PluginAnalysisResult(true, null, null, null, "data", "application/octet-stream");
        }
    }
}