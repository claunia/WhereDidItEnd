using WhereDidItEnd.Plugins;
using Xunit;

namespace WhereDidItEnd.Tests;

public sealed class PluginRegistryTests
{
    private static readonly Guid ImagePluginId       = new("650e8400-e29b-41d4-a716-446655440001");
    private static readonly Guid FfmpegMediaPluginId = new("850e8400-e29b-41d4-a716-446655440003");
    private static readonly Guid TextFilePluginId    = new("550e8400-e29b-41d4-a716-446655440000");
    private static readonly Guid AifPluginId         = new("550e8400-e29b-41d4-a716-446655440012");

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

    private static int IndexOf(IReadOnlyList<IPlugin> plugins, Guid uniqueId)
    {
        for(int i = 0; i < plugins.Count; i++)
            if(plugins[i].UniqueId == uniqueId)
                return i;

        throw new InvalidOperationException($"Plugin {uniqueId} was not registered.");
    }
}
