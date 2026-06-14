namespace WhereDidItEnd.Plugins;

public class ImagePlugin : IPlugin
{
    public string Name => "Image Plugin";

    public Guid UniqueId => new("650e8400-e29b-41d4-a716-446655440001");

    public Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        if(extension is ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" or ".tiff" or ".ico")
        {
            string mimeType = extension switch
                              {
                                  ".jpg" or ".jpeg" => "image/jpeg",
                                  ".png"            => "image/png",
                                  ".gif"            => "image/gif",
                                  ".bmp"            => "image/bmp",
                                  ".webp"           => "image/webp",
                                  ".tiff"           => "image/tiff",
                                  ".ico"            => "image/x-icon",
                                  _                 => "image/unknown"
                              };

            var result = new PluginAnalysisResult(true, null, null, "Image file", "Image", mimeType);

            return Task.FromResult<PluginAnalysisResult?>(result);
        }

        return Task.FromResult<PluginAnalysisResult?>(null);
    }
}