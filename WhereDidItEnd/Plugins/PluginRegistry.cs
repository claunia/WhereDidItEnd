namespace WhereDidItEnd.Plugins;

public static partial class PluginRegistry
{
    // MagicFilePlugin's UniqueId (Plugins/Magic/MagicFilePlugin.cs).
    private static readonly Guid MagicFilePluginId = new("750e8400-e29b-41d4-a716-446655440002");

    // ImagePlugin's UniqueId (Plugins/Images/ImagePlugin.cs).
    private static readonly Guid ImagePluginId = new("650e8400-e29b-41d4-a716-446655440001");

    // FfmpegMediaPlugin's UniqueId (Plugins/Media/FfmpegMediaPlugin.cs).
    private static readonly Guid FfmpegMediaPluginId = new("850e8400-e29b-41d4-a716-446655440003");

    // TextFilePlugin's UniqueId (Plugins/TextFilePlugin.cs).
    private static readonly Guid TextFilePluginId = new("550e8400-e29b-41d4-a716-446655440000");
    
    // WindowsWritePlugin's UniqueId (Plugins/WindowsWritePlugin.cs).
    private static readonly Guid WindowsWritePluginId = new("48fceb2e-f57d-4edc-b820-f3562ab20e63");

    // OfficeOpenXmlPlugin's UniqueId (Plugins/OfficeOpenXml/OfficeOpenXmlPlugin.cs).
    private static readonly Guid OfficeOpenXmlPluginId = new("9f7dbf1c-6594-4b9d-b0b3-ef9d8744e7ec");

    // OpenDocumentPlugin's UniqueId (Plugins/OpenDocument/OpenDocumentPlugin.cs).
    private static readonly Guid OpenDocumentPluginId = new("35d90971-4cd5-438c-8f44-c1a6f2cce6a2");

    // PdfPlugin's UniqueId (Plugins/Pdf/PdfPlugin.cs).
    private static readonly Guid PdfPluginId = new("fc31bf59-5d4e-4e89-9538-9e1d96835745");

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

            // PluginService fills Type/MimeType/Icon/Thumbnail on a "first
            // non-empty result wins" basis. FFmpeg owns audio/video so it runs
            // first; it rejects still images so ImagePlugin remains
            // authoritative for images. OOXML needs to run before ImagePlugin
            // and Magic so .docx/.xlsx/.pptx are claimed as Office packages
            // instead of PDFs or generic ZIP files. Magic then provides
            // file(1)-style descriptions and the executable plugins refine
            // their specific formats, with TextFilePlugin as the final fallback.
            MoveToFront(MagicFilePluginId);
            MoveToFront(ElfPluginId);
            MoveToFront(NePluginId);
            MoveToFront(MzPluginId);
            MoveToFront(ImagePluginId);
            MoveToFront(OfficeOpenXmlPluginId);
            MoveToFront(OpenDocumentPluginId);
            MoveToFront(PdfPluginId);
            MoveToFront(FfmpegMediaPluginId);
            MoveToEnd(WindowsWritePluginId);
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
