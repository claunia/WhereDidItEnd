using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

public class EvaluationTest
{
    [Fact]
    public async Task EvaluateAllFilesInClaunia()
    {
        var clauniaRoot = "/run/media/claunia/CLAUNIA";

        if(!Directory.Exists(clauniaRoot)) return;

        PluginService pluginService = PluginService.Instance;

        var allFiles = Directory.GetFiles(clauniaRoot, "*", SearchOption.AllDirectories)
                                .OrderBy(f => f, StringComparer.Ordinal)
                                .ToList();

        var resultSummary = new Dictionary<string, int>
        {
            {
                "exact_matches", 0
            },
            {
                "total_files", allFiles.Count
            },
            {
                "errors", 0
            },
            {
                "empty_output", 0
            },
            {
                "other_mismatch", 0
            }
        };

        var       outputFile = "/tmp/evaluation_results.txt";
        using var writer     = new StreamWriter(outputFile, false);

        writer.WriteLine($"Evaluating {allFiles.Count} files...\n");

        foreach(string file in allFiles)
        {
            string fileName = Path.GetFileName(file);
            var    fileType = "";
            var    mimeType = "";

            try
            {
                await pluginService.AnalyzeFileAsync(file,
                                                     (name, icon) => {},
                                                     (name, thumb) => {},
                                                     info => {},
                                                     type => fileType = type ?? "",
                                                     mime => mimeType = mime ?? "",
                                                     (name, exif) => {},
                                                     CancellationToken.None);

                if(string.IsNullOrEmpty(fileType))
                {
                    resultSummary["empty_output"]++;
                    writer.WriteLine($"{fileName}: (empty)");
                }
                else
                    writer.WriteLine($"{fileName}: {fileType}");
            }
            catch(Exception ex)
            {
                resultSummary["errors"]++;
                writer.WriteLine($"{fileName}: ERROR - {ex.Message}");
            }
        }

        writer.WriteLine("\n--- Summary ---");
        foreach(KeyValuePair<string, int> kvp in resultSummary) writer.WriteLine($"{kvp.Key}: {kvp.Value}");

        Console.WriteLine($"Results written to {outputFile}");
        Console.WriteLine($"Total files: {allFiles.Count}");
        Console.WriteLine($"Empty output: {resultSummary["empty_output"]}");
        Console.WriteLine($"Errors: {resultSummary["errors"]}");
    }
}