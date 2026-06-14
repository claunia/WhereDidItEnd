using System.Diagnostics;
using WhereDidItEnd.Plugins;

namespace WhereDidItEnd.Services;

public sealed class PluginService
{
    private static PluginService? _instance;

    private PluginService() {}

    public static PluginService Instance => _instance ??= new PluginService();

    public async Task AnalyzeFileAsync(string                  filePath,     Action<string, byte[]?> setIcon,
                                       Action<string, byte[]?> setThumbnail, Action<string>          setInformation,
                                       Action<string>          setType,      Action<string>          setMimeType,
                                       CancellationToken       cancellationToken)
    {
        IReadOnlyList<IPlugin> plugins = PluginRegistry.GetAllPlugins();

        foreach(IPlugin plugin in plugins)
        {
            try
            {
                PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, cancellationToken);

                if(result is null || !result.Identified) continue;

                if(result.Icon is not null) setIcon(plugin.Name, result.Icon);

                if(result.Thumbnail is not null) setThumbnail(plugin.Name, result.Thumbnail);

                if(!string.IsNullOrEmpty(result.Information)) setInformation(result.Information);

                if(!string.IsNullOrEmpty(result.Type)) setType(result.Type);

                if(!string.IsNullOrEmpty(result.MimeType)) setMimeType(result.MimeType);

                // Plugin identified the file, no need to check other plugins
                break;
            }
            catch(Exception ex)
            {
                Debug.WriteLine($"Plugin {plugin.Name} threw an exception analyzing {filePath}: {ex.Message}");
            }
        }
    }
}