namespace WhereDidItEnd.Plugins;

public static partial class PluginRegistry
{
    // MagicFilePlugin's UniqueId (Plugins/Magic/MagicFilePlugin.cs).
    private static readonly Guid MagicFilePluginId = new("750e8400-e29b-41d4-a716-446655440002");

    // TextFilePlugin's UniqueId (Plugins/TextFilePlugin.cs).
    private static readonly Guid TextFilePluginId = new("550e8400-e29b-41d4-a716-446655440000");

    // ElfPlugin's UniqueId (Plugins/Executables/Elf/ElfPlugin.cs).
    private static readonly Guid ElfPluginId = new("550e8400-e29b-41d4-a716-446655440010");

    // MzPlugin's UniqueId (Plugins/Executables/Mz/MzPlugin.cs).
    private static readonly Guid MzPluginId = new("550e8400-e29b-41d4-a716-446655440011");

    // AifPlugin's UniqueId (Plugins/Executables/Aif/AifPlugin.cs).
    private static readonly Guid AifPluginId = new("550e8400-e29b-41d4-a716-446655440012");

    // NePlugin's UniqueId (Plugins/Executables/Ne/NePlugin.cs).
    private static readonly Guid NePluginId = new("a1b2c3d4-e5f6-4a5b-9c8d-7e6f5a4b3c2d");

    private static readonly List<IPlugin> Plugins = [];
    private static          bool          _initialized;

    public static IReadOnlyList<IPlugin> GetAllPlugins()
    {
        if(!_initialized)
        {
            InitializePlugins();

            // PluginService fills Type/MimeType on a "first non-empty result
            // wins" basis. MagicFilePlugin's softmagic-equivalent match is the
            // closest to file(1)'s own output (and already incorporates
            // TextFilePlugin's description for "... text" rules via
            // DetectTextDescription), so it runs first; ElfPlugin only matches
            // ELF files, so it can run second without conflict; NePlugin must
            // run before MzPlugin (NE files start with MZ header but have NE
            // signature at e_lfanew offset). Other plugins fill in what Magic
            // leaves empty, with TextFilePlugin's generic encoding-based
            // description as the final fallback.
            MoveToFront(MagicFilePluginId);
            MoveToFront(ElfPluginId);
            MoveToFront(NePluginId);
            MoveToFront(MzPluginId);
            MoveToEnd(AifPluginId);
            MoveToEnd(TextFilePluginId);

            _initialized = true;
        }

        return Plugins.AsReadOnly();
    }

    private static void MoveToFront(Guid uniqueId)
    {
        int index = Plugins.FindIndex(p => p.UniqueId == uniqueId);

        if(index > 0)
        {
            IPlugin plugin = Plugins[index];
            Plugins.RemoveAt(index);
            Plugins.Insert(0, plugin);
        }
    }

    private static void MoveToEnd(Guid uniqueId)
    {
        int index = Plugins.FindIndex(p => p.UniqueId == uniqueId);

        if(index >= 0 && index != Plugins.Count - 1)
        {
            IPlugin plugin = Plugins[index];
            Plugins.RemoveAt(index);
            Plugins.Add(plugin);
        }
    }

    private static void InitializePlugins()
    {
        RegisterPluginsImpl();
    }

    private static partial void RegisterPluginsImpl();

    internal static void RegisterPlugin(IPlugin plugin)
    {
        Plugins.Add(plugin);
    }
}
