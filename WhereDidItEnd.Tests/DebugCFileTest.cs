using WhereDidItEnd.Plugins;
using Xunit;

namespace WhereDidItEnd.Tests;

public class DebugCFileTest
{
    [Fact]
    public async Task TestCSourceDetection()
    {
        var testFile = "/run/media/claunia/CLAUNIA/biostool/dump1000.c";

        if (!File.Exists(testFile))
        {
            return;
        }

        var outputFile = "/tmp/c_file_debug.txt";
        using var writer = new StreamWriter(outputFile, false);

        var plugins = PluginRegistry.GetAllPlugins();

        writer.WriteLine($"Testing file: {testFile}\n");

        foreach(var plugin in plugins)
        {
            writer.WriteLine($"Plugin: {plugin.Name}");

            var result = await plugin.AnalyzeAsync(testFile, CancellationToken.None);

            if(result == null)
            {
                writer.WriteLine("  Result: null (no match)\n");
            }
            else
            {
                writer.WriteLine($"  Identified: {result.Identified}");
                writer.WriteLine($"  Type: {result.Type ?? "(null)"}");
                writer.WriteLine($"  MimeType: {result.MimeType ?? "(null)"}");
                writer.WriteLine($"  Information: {result.Information ?? "(null)"}\n");
            }
        }

        Console.WriteLine("Test completed");
    }
}
