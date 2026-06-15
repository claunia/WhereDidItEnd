using System.Diagnostics;
using System.Text;
using WhereDidItEnd.Plugins;
using Xunit;

namespace WhereDidItEnd.Tests;

public class AccuracyTest
{
    [Fact]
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

        var progressLog = new StringBuilder();
        try
        {
            foreach(var file in Directory.EnumerateFiles(targetDir, "*", SearchOption.AllDirectories))
            {
                try
                {
                    totalFiles++;
                    var fileName = Path.GetFileName(file);
                    var fileSize = new FileInfo(file).Length;

                    Console.WriteLine($"[{totalFiles}] Testing: {fileName} ({fileSize} bytes)");
                    progressLog.AppendLine($"[{totalFiles}] {fileName}");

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
                catch (Exception ex)
                {
                    progressLog.AppendLine($"[{totalFiles}] ERROR: {ex.Message}");
                    Console.WriteLine($"[{totalFiles}] ERROR: {ex.Message}");
                }
            }
        }
        finally
        {
            sw.Stop();
            var output = new StringBuilder();
            output.AppendLine($"\nTotal files: {totalFiles}");
            output.AppendLine($"Matched files: {matchedFiles}");
            if (totalFiles > 0)
                output.AppendLine($"Match rate: {(double)matchedFiles / totalFiles * 100:F1}%");
            output.AppendLine($"Magic plugin matches: {magicMatches}");
            output.AppendLine($"Time elapsed: {sw.Elapsed:hh\\:mm\\:ss}");
            output.AppendLine();
            output.AppendLine("=== Progress Log ===");
            output.Append(progressLog);

            var message = output.ToString();
            Console.WriteLine(message);
            File.WriteAllText("/tmp/accuracy_report.txt", message);
        }
    }
}
