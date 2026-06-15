using System.Diagnostics;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

public class TextEncodingDebugTest
{
    [Fact]
    public async Task DebugTextEncodingMismatches()
    {
        var clauniaRoot = "/run/media/claunia/CLAUNIA";

        if(!Directory.Exists(clauniaRoot)) return;

        PluginService pluginService = PluginService.Instance;

        var allFiles = Directory.GetFiles(clauniaRoot, "*", SearchOption.AllDirectories)
                                .OrderBy(f => f, StringComparer.Ordinal)
                                .ToList();

        var textMismatches = new List<(string file, string expected, string got)>();
        var count          = 0;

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

            // Look for text encoding mismatches
            if((expected.Contains("text") || expected.Contains("ASCII") || expected.Contains("ISO")) &&
               (actual.Contains("text")   || actual.Contains("ASCII")   || actual.Contains("ISO")))
            {
                if(actual != expected)
                {
                    textMismatches.Add((fileName, expected, actual));
                    count++;

                    if(count >= 30) // Only show first 30
                        break;
                }
            }
        }

        var       outputFile = "/tmp/text_encoding_debug.txt";
        using var writer     = new StreamWriter(outputFile, false);

        writer.WriteLine("Text encoding mismatches (showing first 30 of 186):\n");

        foreach((string file, string expected, string got) in textMismatches)
        {
            writer.WriteLine($"File: {file}");
            writer.WriteLine($"  Expected: {expected}");
            writer.WriteLine($"  Got:      {got}");
            writer.WriteLine();
        }

        Console.WriteLine($"Results written to {outputFile}");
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