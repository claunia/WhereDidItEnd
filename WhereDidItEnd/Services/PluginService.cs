using System.Diagnostics;
using WhereDidItEnd.Database.Models;
using WhereDidItEnd.Plugins;

namespace WhereDidItEnd.Services;

public sealed class PluginService
{
    private static PluginService? _instance;

    private PluginService() {}

    public static PluginService Instance => _instance ??= new PluginService();

    public async Task AnalyzeFileAsync(string filePath, Action<string, byte[]?> setIcon,
                                       Action<string, byte[]?> setThumbnail, Action<string?> setInformation,
                                       Action<string> setType, Action<string> setMimeType, Action<string, EXIF> setExif,
                                       CancellationToken cancellationToken)
    {
        IReadOnlyList<IPlugin> plugins         = PluginRegistry.GetAllPlugins();
        string?                currentType     = null;
        string?                currentMimeType = null;

        foreach(IPlugin plugin in plugins)
        {
            try
            {
                PluginAnalysisResult? result = await plugin.AnalyzeAsync(filePath, cancellationToken);

                if(result is null || !result.Identified) continue;

                if(result.Icon is not null) setIcon(plugin.Name, result.Icon);

                if(result.Thumbnail is not null) setThumbnail(plugin.Name, result.Thumbnail);

                if(!string.IsNullOrEmpty(result.Information)) setInformation(result.Information);

                if(!string.IsNullOrEmpty(result.Type) && string.IsNullOrEmpty(currentType))
                {
                    setType(result.Type);
                    currentType = result.Type;
                }

                if(!string.IsNullOrEmpty(result.MimeType) && string.IsNullOrEmpty(currentMimeType))
                {
                    setMimeType(result.MimeType);
                    currentMimeType = result.MimeType;
                }

                if(result.Exif is not null) setExif(plugin.Name, result.Exif);
            }
            catch(Exception ex)
            {
                Debug.WriteLine($"Plugin {plugin.Name} threw an exception analyzing {filePath}: {ex.Message}");
            }
        }
    }

    public async Task<SearchTextExtractionResult?> ExtractSearchTextAsync(string filePath,
                                                                          CancellationToken cancellationToken)
    {
        IReadOnlyList<ISearchTextPlugin> plugins = PluginRegistry.GetAllPlugins().OfType<ISearchTextPlugin>().ToList();

        foreach(ISearchTextPlugin plugin in plugins)
        {
            SearchTextExtractionResult? result = await plugin.ExtractSearchTextAsync(filePath, cancellationToken);

            if(result is not null && result.Identified) return result;
        }

        return null;
    }
}
