using System.Text;
using WhereDidItEnd.Plugins.Magic;
using WhereDidItEnd.Services;
using Xunit;

namespace WhereDidItEnd.Tests;

public class SearchRuleDebugTest
{
    [Fact]
    public void TestSearchRuleStructure()
    {
        var magicDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WhereDidItEnd/Magic");
        var magdirPath = Path.Combine(magicDir, "Magdir");

        if (!Directory.Exists(magdirPath))
        {
            return;
        }

        var db = MagicDatabase.LoadFromMagdir(magdirPath, FileLogger.Instance);

        // Find the C language search rule
        var searchRules = db.TopLevelRules.Where(r =>
            r.Type.Kind == MagicTypeKind.Search).ToList();

        var output = new StringBuilder();
        output.AppendLine($"Found {searchRules.Count} search rules at top level\n");

        // Find the "#include" rule
        var includeRules = searchRules.Where(r =>
            r.ComparisonBytes != null &&
            Encoding.Latin1.GetString(r.ComparisonBytes).Contains("#include")).ToList();

        output.AppendLine($"Found {includeRules.Count} '#include' search rules\n");

        foreach(var rule in includeRules)
        {
            var patternStr = Encoding.Latin1.GetString(rule.ComparisonBytes);
            output.AppendLine($"Rule: pattern='{patternStr}'");
            output.AppendLine($"  Message: '{rule.MessageTemplate}'");
            output.AppendLine($"  Children: {rule.Children.Count}");

            foreach(var child in rule.Children.Take(5))
            {
                var offsetDesc = child.Offset.Kind switch
                {
                    MagicOffsetKind.Absolute => $"@{child.Offset.Value}",
                    MagicOffsetKind.RelativeToPreviousMatch => $">{child.Offset.Value}",
                    _ => $"{child.Offset.Kind}"
                };
                output.AppendLine($"    Child: {offsetDesc} {child.Type.Kind}");
                if (child.Type.Kind == MagicTypeKind.Regex)
                {
                    output.AppendLine($"      Regex pattern: '{child.RegexPattern}'");
                    if (child.ComparisonBytes != null)
                    {
                        var bytes = Encoding.Latin1.GetString(child.ComparisonBytes);
                        output.AppendLine($"      ComparisonBytes: '{bytes}'");
                    }
                }
            }
            output.AppendLine();
        }

        File.WriteAllText("/tmp/search_rule_debug.txt", output.ToString());
        Console.WriteLine("Debug test completed");
    }
}
