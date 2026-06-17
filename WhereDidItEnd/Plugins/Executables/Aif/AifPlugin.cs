namespace WhereDidItEnd.Plugins.Executables.Aif;

public sealed class AifPlugin : IPlugin
{
    public string Name => "AIF Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440012");

    public Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            if(!File.Exists(filePath)) return Task.FromResult<PluginAnalysisResult?>(null);

            var aif = new AIF(filePath);

            if(!aif.Recognized) return Task.FromResult<PluginAnalysisResult?>(null);

            return Task.FromResult<PluginAnalysisResult?>(new PluginAnalysisResult(true,
                                                                                   null,
                                                                                   null,
                                                                                   aif.Information,
                                                                                   aif.Type,
                                                                                   "application/x-arm-aif"));
        }
        catch
        {
            return Task.FromResult<PluginAnalysisResult?>(null);
        }
    }
}
