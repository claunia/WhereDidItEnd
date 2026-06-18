using WhereDidItEnd.Plugins;
using Xunit;

namespace WhereDidItEnd.Tests;

public sealed class PluginRegistryTests
{
    private static readonly Guid ImagePluginId       = new("650e8400-e29b-41d4-a716-446655440001");
    private static readonly Guid FfmpegMediaPluginId = new("850e8400-e29b-41d4-a716-446655440003");
    private static readonly Guid TextFilePluginId    = new("550e8400-e29b-41d4-a716-446655440000");
    private static readonly Guid AifPluginId         = new("550e8400-e29b-41d4-a716-446655440012");
    private static readonly Guid MagicFilePluginId   = new("750e8400-e29b-41d4-a716-446655440002");
    private static readonly Guid OfficeOpenXmlPluginId = new("9f7dbf1c-6594-4b9d-b0b3-ef9d8744e7ec");
    private static readonly Guid OpenDocumentPluginId = new("35d90971-4cd5-438c-8f44-c1a6f2cce6a2");
    private static readonly Guid PdfPluginId = new("fc31bf59-5d4e-4e89-9538-9e1d96835745");

    [Fact]
    public void GetAllPlugins_OrdersFfmpegBeforeImagePlugin()
    {
        IReadOnlyList<IPlugin> plugins = PluginRegistry.GetAllPlugins();

        Assert.True(IndexOf(plugins, FfmpegMediaPluginId) < IndexOf(plugins, ImagePluginId));
    }

    [Fact]
    public void GetAllPlugins_OrdersImagePluginBeforeGenericFallbacks()
    {
        IReadOnlyList<IPlugin> plugins = PluginRegistry.GetAllPlugins();
        int imageIndex = IndexOf(plugins, ImagePluginId);

        Assert.True(imageIndex < IndexOf(plugins, AifPluginId));
        Assert.True(imageIndex < IndexOf(plugins, TextFilePluginId));
    }

    [Fact]
    public void GetAllPlugins_OrdersOfficeOpenXmlBeforeMagicAndTextFallbacks()
    {
        IReadOnlyList<IPlugin> plugins = PluginRegistry.GetAllPlugins();

        Assert.True(IndexOf(plugins, OfficeOpenXmlPluginId) < IndexOf(plugins, ImagePluginId));
        Assert.True(IndexOf(plugins, OfficeOpenXmlPluginId) < IndexOf(plugins, MagicFilePluginId));
        Assert.True(IndexOf(plugins, OfficeOpenXmlPluginId) < IndexOf(plugins, TextFilePluginId));
    }

    [Fact]
    public void GetAllPlugins_OrdersOpenDocumentBeforeMagicAndTextFallbacks()
    {
        IReadOnlyList<IPlugin> plugins = PluginRegistry.GetAllPlugins();

        Assert.True(IndexOf(plugins, OpenDocumentPluginId) < IndexOf(plugins, ImagePluginId));
        Assert.True(IndexOf(plugins, OpenDocumentPluginId) < IndexOf(plugins, MagicFilePluginId));
        Assert.True(IndexOf(plugins, OpenDocumentPluginId) < IndexOf(plugins, TextFilePluginId));
    }

    [Fact]
    public void GetAllPlugins_OrdersPdfBeforeMagicAndTextFallbacks()
    {
        IReadOnlyList<IPlugin> plugins = PluginRegistry.GetAllPlugins();

        Assert.True(IndexOf(plugins, PdfPluginId) < IndexOf(plugins, MagicFilePluginId));
        Assert.True(IndexOf(plugins, PdfPluginId) < IndexOf(plugins, TextFilePluginId));
    }

    private static int IndexOf(IReadOnlyList<IPlugin> plugins, Guid uniqueId)
    {
        for(int i = 0; i < plugins.Count; i++)
            if(plugins[i].UniqueId == uniqueId)
                return i;

        throw new InvalidOperationException($"Plugin {uniqueId} was not registered.");
    }
}
