namespace WhereDidItEnd.Plugins;

public class TextFilePlugin : IPlugin
{
    public string Name => "Text File Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440000");

    public Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        if(extension is ".txt" or ".log" or ".csv" or ".json" or ".xml" or ".yaml" or ".yml")
        {
            string info = extension switch
                          {
                              ".txt"            => "Plain text document",
                              ".log"            => "Log file",
                              ".csv"            => "Comma-separated values",
                              ".json"           => "JSON data file",
                              ".xml"            => "XML markup file",
                              ".yaml" or ".yml" => "YAML configuration file",
                              _                 => "Text file"
                          };

            var result = new PluginAnalysisResult(true,
                                                  null,
                                                  null,
                                                  info,
                                                  "Text Document",
                                                  extension == ".txt" ? "text/plain" : $"text/{extension[1..]}");

            return Task.FromResult<PluginAnalysisResult?>(result);
        }

        return Task.FromResult<PluginAnalysisResult?>(null);
    }
}