using System.Diagnostics;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

public class MismatchAnalysisTest
{
    [Fact]
    public async Task AnalyzeMismatches()
    {
        var clauniaRoot = "/run/media/claunia/CLAUNIA";

        if(!Directory.Exists(clauniaRoot)) return;

        PluginService pluginService = PluginService.Instance;

        var allFiles = Directory.GetFiles(clauniaRoot, "*", SearchOption.AllDirectories)
                                .OrderBy(f => f, StringComparer.Ordinal)
                                .ToList();

        var       mismatchCategories = new Dictionary<string, int>();
        var       outputFile         = "/tmp/mismatch_analysis.txt";
        using var writer             = new StreamWriter(outputFile, false);

        writer.WriteLine($"Analyzing all {allFiles.Count} files...\n");

        foreach(string filePath in allFiles)
        {
            string fileName = Path.GetFileName(filePath);

            // Get expected output from file command
            string expected = GetFileCommandOutput(filePath);

            // Get actual output from plugins
            var actual = "";

            await pluginService.AnalyzeFileAsync(filePath,
                                                 (name, icon) => {},
                                                 (name, thumb) => {},
                                                 info => {},
                                                 type => actual = type ?? "",
                                                 mime => {},
                                                 (name, exif) => {},
                                                 CancellationToken.None);

            if(string.IsNullOrEmpty(actual))
            {
                // Empty - not detected
                continue;
            }

            if(actual != expected)
            {
                // Categorize the mismatch
                string category = CategorizeMismatch(expected, actual);
                if(!mismatchCategories.ContainsKey(category)) mismatchCategories[category] = 0;
                mismatchCategories[category]++;
            }
        }

        writer.WriteLine("Mismatch Categories:");
        writer.WriteLine("====================\n");

        foreach(KeyValuePair<string, int> kvp in mismatchCategories.OrderByDescending(x => x.Value))
            writer.WriteLine($"{kvp.Key}: {kvp.Value} files");

        writer.WriteLine($"\n\nTotal mismatches: {mismatchCategories.Values.Sum()} files\n");

        Console.WriteLine($"Results written to {outputFile}");
    }

    private string CategorizeMismatch(string expected, string actual)
    {
        // ELF files
        if(expected.Contains("ELF") && actual.Contains("ELF"))
        {
            if(expected.Contains("not stripped") && !actual.Contains("not stripped"))
                return "ELF missing 'not stripped'";

            return "ELF other mismatch";
        }

        // Gzip
        if(expected.Contains("gzip") && actual.Contains("gzip"))
        {
            if(expected.Contains("last modified") && actual.Contains("last modified")) return "Gzip with timestamp";

            if(!expected.Contains("last modified") && actual.Contains("last modified"))
                return "Gzip extra metadata (unwanted timestamp)";

            return "Gzip other mismatch";
        }

        // PDF
        if(expected.Contains("PDF") && actual.Contains("PDF"))
        {
            if(expected.Contains("page") && !actual.Contains("page")) return "PDF missing page count";

            return "PDF other";
        }

        // Text/encoding
        if((expected.Contains("text") || expected.Contains("ASCII")) &&
           (actual.Contains("text")   || actual.Contains("ASCII")))
            return "Text encoding mismatch";

        // Icons
        if(expected.Contains("icon") && actual.Contains("icon"))
        {
            if(expected.Contains("TOC") && !actual.Contains("TOC")) return "Icon missing type info";

            return "Icon other";
        }

        // Executable
        if((expected.Contains("executable") || expected.Contains("executable")) &&
           (actual.Contains("executable")   || actual.Contains("executable")))
        {
            if(expected.Contains("DOS extender") && !actual.Contains("DOS extender"))
                return "Executable missing DOS extender info";

            return "Executable other";
        }

        // Generic mismatch
        if(expected == "" && actual != "") return "Expected empty, got content";
        if(expected != "" && actual == "") return "Expected content, got empty";

        // Extract first type token for categorization
        string expectedType = expected.Split(' ').FirstOrDefault() ?? "unknown";
        string actualType   = actual.Split(' ').FirstOrDefault()   ?? "unknown";

        if(expectedType != actualType) return $"Type mismatch: {expectedType} vs {actualType}";

        return "Other";
    }

    private static string GetFileCommandOutput(string filePath)
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName               = "file",
                Arguments              = $"-b \"{filePath}\"",
                RedirectStandardOutput = true,
                UseShellExecute        = false,
                CreateNoWindow         = true
            });

            if(proc == null) return "";

            string output = proc.StandardOutput.ReadToEnd().Trim();
            proc.WaitForExit();

            return output;
        }
        catch
        {
            return "";
        }
    }
}