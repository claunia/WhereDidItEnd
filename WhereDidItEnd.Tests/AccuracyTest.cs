using System.Diagnostics;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

public class AccuracyTest
{
    [Fact]
    public async Task CompareAgainstFileCommand()
    {
        var clauniaRoot = "/run/media/claunia/CLAUNIA";

        if(!Directory.Exists(clauniaRoot))
        {
            return;
        }

        var pluginService = PluginService.Instance;
        var allFiles = Directory.GetFiles(clauniaRoot, "*", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

        int exactMatches = 0;
        int totalFiles = allFiles.Count;
        int emptyOutput = 0;
        var mismatches = new List<(string file, string expected, string got)>();

        var outputFile = "/tmp/accuracy_results.txt";
        using var writer = new StreamWriter(outputFile, false);

        writer.WriteLine($"Comparing {allFiles.Count} files against 'file' command...\n");

        foreach(var filePath in allFiles)
        {
            var fileName = Path.GetFileName(filePath);

            // Get expected output from file command
            string expected = GetFileCommandOutput(filePath);

            // Get actual output from plugins
            string actual = "";
            await pluginService.AnalyzeFileAsync(
                filePath,
                (name, icon) => { },
                (name, thumb) => { },
                (info) => { },
                (type) => actual = type ?? "",
                (mime) => { },
                CancellationToken.None
            );

            if(string.IsNullOrEmpty(actual))
            {
                emptyOutput++;
                if(mismatches.Count < 100)
                    mismatches.Add((fileName, expected, "(empty)"));
            }
            else if(actual == expected)
            {
                exactMatches++;
            }
            else if(mismatches.Count < 100)
            {
                mismatches.Add((fileName, expected, actual));
            }
        }

        writer.WriteLine($"Exact matches: {exactMatches}/{totalFiles} ({100.0 * exactMatches / totalFiles:F1}%)");
        writer.WriteLine($"Empty output: {emptyOutput}/{totalFiles} ({100.0 * emptyOutput / totalFiles:F1}%)");
        writer.WriteLine($"Mismatches: {totalFiles - exactMatches - emptyOutput}/{totalFiles} ({100.0 * (totalFiles - exactMatches - emptyOutput) / totalFiles:F1}%)\n");

        writer.WriteLine("Sample mismatches (first 100):");
        writer.WriteLine("--------------------------------");
        foreach(var (file, expected, got) in mismatches.Take(100))
        {
            writer.WriteLine($"\nFile: {file}");
            writer.WriteLine($"  Expected: {expected}");
            writer.WriteLine($"  Got:      {got}");
        }

        writer.WriteLine("\n\nDone.");
        Console.WriteLine($"Results written to {outputFile}");
        Console.WriteLine($"Exact matches: {exactMatches}/{totalFiles}");
    }

    private static string GetFileCommandOutput(string filePath)
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = "file",
                Arguments = $"-b \"{filePath}\"",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if(proc == null) return "(error running file command)";

            string output = proc.StandardOutput.ReadToEnd().Trim();
            proc.WaitForExit();

            return output;
        }
        catch
        {
            return "(error running file command)";
        }
    }
}
