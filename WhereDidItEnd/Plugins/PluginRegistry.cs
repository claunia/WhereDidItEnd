using WhereDidItEnd.Plugins.Magic;

namespace WhereDidItEnd.Plugins;

public static class PluginRegistry
{
    private static readonly List<IPlugin> Plugins = [];
    private static          bool          _initialized;

    public static IReadOnlyList<IPlugin> GetAllPlugins()
    {
        if(!_initialized)
        {
            InitializePlugins();
            _initialized = true;
        }

        return Plugins.AsReadOnly();
    }

    private static void InitializePlugins()
    {
        RegisterPlugin(new TextFilePlugin());
        RegisterPlugin(new ImagePlugin());
        RegisterPlugin(new MagicFilePlugin());

        // Additional plugins will be registered here via the source generator
    }

    internal static void RegisterPlugin(IPlugin plugin)
    {
        Plugins.Add(plugin);
    }
}