using System.Text;
using WhereDidItEnd.Plugins;
using Xunit;

namespace WhereDidItEnd.Tests;

public class TestMagicSimpleFile
{
    [Fact]
    public async Task TestSimpleCFile()
    {
        var testFile = "/tmp/test_include.c";

        // Create the test file if it doesn't exist
        if (!File.Exists(testFile))
        {
            File.WriteAllText(testFile, "#include <stdio.h>\nint main() { return 0; }\n");
        }

        var outputFile = "/tmp/magic_simple_debug.txt";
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
