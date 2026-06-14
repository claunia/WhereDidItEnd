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

            // Read file content for analysis
            byte[] buffer;

            try
            {
                using(FileStream fs = File.OpenRead(filePath))
                {
                    // Read up to 64KB for initial analysis
                    var bufferSize = (int)Math.Min(fs.Length, 65536);
                    buffer = new byte[bufferSize];
                    int read = await fs.ReadAsync(buffer, cancellationToken);
                    if(read < bufferSize) Array.Resize(ref buffer, read);
                }
            }
            catch
            {
                // Can't read file, return generic fallback
                return new PluginAnalysisResult(true, null, null, null, "data", "application/octet-stream");
            }

            // Evaluate against magic database
            var              evaluator = new MagicEvaluator(database);
            MagicMatchResult result    = evaluator.Evaluate(buffer, new FileInfo(filePath).Length);

            // No magic rule produced a real identification: let other plugins
            // (e.g. TextFilePlugin, ImagePlugin) speak for this file instead of
            // overwriting their result with a generic "data"/octet-stream fallback.
            if(!result.Matched || string.IsNullOrEmpty(result.Description)) return null;

            return new PluginAnalysisResult(true, null, null, null, result.Description, result.MimeType ?? "application/octet-stream");
        }
        catch(Exception ex)
        {
            // Log and return generic fallback — never throw
            FileLogger.Instance.LogException("MagicFilePlugin.AnalyzeAsync", ex);

            return new PluginAnalysisResult(false, null, null, null, null, null);
        }
    }
}