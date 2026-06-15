using WhereDidItEnd.Plugins;
using Xunit;

namespace WhereDidItEnd.Tests;

public class VerifyMagicFix
{
    [Fact]
    public async Task VerifyCFilesDetected()
    {
        var testFiles = new[]
        {
            "/run/media/claunia/CLAUNIA/biostool/dump1000.c",
            "/run/media/claunia/CLAUNIA/biostool/dumpat.c",
            "/run/media/claunia/CLAUNIA/biostool/dumppc.c"
        };

        var magicPlugin = PluginRegistry.GetAllPlugins().FirstOrDefault(p => p.Name == "Magic File Plugin");
        Assert.NotNull(magicPlugin);

        var output = new System.Text.StringBuilder();
        output.AppendLine("C File Detection Results:");
        output.AppendLine();

        foreach(var file in testFiles)
        {
            if (!File.Exists(file))
            {
                output.AppendLine($"File not found: {file}");
                continue;
            }

            var result = await magicPlugin.AnalyzeAsync(file, CancellationToken.None);

            output.AppendLine($"File: {Path.GetFileName(file)}");
            if (result != null && result.Identified)
            {
                output.AppendLine($"  ✓ Detected as: {result.Type}");
                output.AppendLine($"    MIME: {result.MimeType}");
                Assert.Contains("C source", result.Type ?? "");
            }
            else
            {
                output.AppendLine($"  ✗ Not detected");
                Assert.Fail($"Magic plugin should detect {file} as C source");
            }
        }

        File.WriteAllText("/tmp/magic_verification.txt", output.ToString());
        Console.WriteLine(output.ToString());
    }
}
