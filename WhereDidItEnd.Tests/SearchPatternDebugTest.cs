using WhereDidItEnd.Plugins.Magic;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

public class SearchPatternDebugTest
{
    [Fact]
    public void TestSearchPatternParsing()
    {
        var outputFile = "/tmp/search_debug.txt";
        using var writer = new StreamWriter(outputFile, false);

        // Load the magic database
        var magicDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WhereDidItEnd/Magic");
        var magdirPath = Path.Combine(magicDir, "Magdir");

        if (!Directory.Exists(magdirPath))
        {
            writer.WriteLine("Magdir not found");
            return;
        }

        var db = MagicDatabase.LoadFromMagdir(magdirPath, FileLogger.Instance);

        // Find the C language search rule
        var searchRules = db.TopLevelRules.Where(r =>
            r.Type.Kind == MagicTypeKind.Search &&
            r.ComparisonBytes != null).ToList();

        writer.WriteLine($"Found {searchRules.Count} search rules\n");

        // Show first 10 search rules
        foreach(var rule in searchRules.Take(10))
        {
            var patternStr = rule.ComparisonBytes == null ? "(null)" :
                System.Text.Encoding.Latin1.GetString(rule.ComparisonBytes);

            writer.WriteLine($"Rule: offset={rule.Offset.Value}, pattern=\"{patternStr}\", searchRange={rule.Type.SearchRange}");
        }

        // Specifically look for #include
        var includeRules = searchRules.Where(r =>
            r.ComparisonBytes != null &&
            System.Text.Encoding.Latin1.GetString(r.ComparisonBytes).Contains("#include")).ToList();

        writer.WriteLine($"\nFound {includeRules.Count} rules with '#include'\n");

        foreach(var rule in includeRules)
        {
            writer.WriteLine($"#include rule:");
            writer.WriteLine($"  SearchRange: {rule.Type.SearchRange}");
            writer.WriteLine($"  Children: {rule.Children.Count}");
        }

        Console.WriteLine("Debug test completed");
    }
}
