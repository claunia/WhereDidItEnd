using System.Diagnostics;
using System.Text;
using WhereDidItEnd.Plugins;
using Xunit;

namespace WhereDidItEnd.Tests;

public class AccuracyTest
{
    [Fact(Skip = "Long-running test, enable manually")]
    public async Task MeasureAccuracy()
    {
        var targetDir = "/run/media/claunia/CLAUNIA";
        if (!Directory.Exists(targetDir))
        {
            return;
        }

        var plugins = PluginRegistry.GetAllPlugins();
        var totalFiles = 0;
        var matchedFiles = 0;
        var magicMatches = 0;
        var sw = Stopwatch.StartNew();

        try
        {
            foreach(var file in Directory.EnumerateFiles(targetDir, "*", SearchOption.AllDirectories))
            {
                try
                {
                    totalFiles++;
                    if (totalFiles % 100 == 0)
                    {
                        var elapsed = sw.Elapsed;
                        var rate = totalFiles / elapsed.TotalSeconds;
                        Console.WriteLine($"Processed {totalFiles} files ({rate:F0} files/sec)...");
                    }

                    foreach(var plugin in plugins)
                    {
                        var result = await plugin.AnalyzeAsync(file, CancellationToken.None);
                        if (result != null && result.Identified)
                        {
                            matchedFiles++;
                            if (plugin.Name == "Magic File Plugin") magicMatches++;
                            break;  // Count only first match
                        }
                    }
                }
                catch
                {
                    // Skip files that can't be read
                }
            }
        }
        finally
        {
            sw.Stop();
            var output = new StringBuilder();
            output.AppendLine($"\nTotal files: {totalFiles}");
            output.AppendLine($"Matched files: {matchedFiles}");
            output.AppendLine($"Match rate: {(double)matchedFiles / totalFiles * 100:F1}%");
            output.AppendLine($"Magic plugin matches: {magicMatches}");
            output.AppendLine($"Time elapsed: {sw.Elapsed:hh\\:mm\\:ss}");

            var message = output.ToString();
            Console.WriteLine(message);
            File.WriteAllText("/tmp/accuracy_report.txt", message);
        }
    }
}
