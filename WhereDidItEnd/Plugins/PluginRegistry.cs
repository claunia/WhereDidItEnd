using WhereDidItEnd.Plugins.Magic;

namespace WhereDidItEnd.Plugins;

public static partial class PluginRegistry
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

        RegisterPluginsImpl();
    }

    private static partial void RegisterPluginsImpl();

    internal static void RegisterPlugin(IPlugin plugin)
    {
        Plugins.Add(plugin);
    }
}