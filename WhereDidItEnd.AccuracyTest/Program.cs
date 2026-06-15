using System.Diagnostics;
using System.Text;
using WhereDidItEnd.Plugins;

var targetDir = args.Length > 0 ? args[0] : "/run/media/claunia/CLAUNIA";

if(!Directory.Exists(targetDir))
{
    Console.WriteLine($"Target directory not found: {targetDir}");
    return 1;
}

var perFileTimeout = TimeSpan.FromSeconds(10);
var plugins        = PluginRegistry.GetAllPlugins();
var totalFiles     = 0;
var matchedFiles   = 0;
var magicMatches   = 0;
var timedOutFiles  = new List<string>();
var sw             = Stopwatch.StartNew();

var progressLog = new StringBuilder();

try
{
    foreach(var file in Directory.EnumerateFiles(targetDir, "*", SearchOption.AllDirectories))
    {
        totalFiles++;
        var fileName = Path.GetFileName(file);
        var fileSize = new FileInfo(file).Length;

        Console.WriteLine($"[{totalFiles}] Testing: {fileName} ({fileSize} bytes)");
        progressLog.AppendLine($"[{totalFiles}] {fileName}");

        try
        {
            // Plugins (e.g. MagicEvaluator) run fully synchronously and don't
            // honor cancellation tokens, so a runaway regex/recursion would
            // block forever. Run on a separate task and abandon it on timeout
            // so the scan can keep moving and report which file got stuck.
            var analyzeTask = Task.Run(async () =>
            {
                foreach(var plugin in plugins)
                {
                    var result = await plugin.AnalyzeAsync(file, CancellationToken.None);

                    if(result != null && result.Identified) return plugin.Name == "Magic File Plugin";
                }

                return (bool?)null;
            });

            var completed = await Task.WhenAny(analyzeTask, Task.Delay(perFileTimeout));

            if(completed != analyzeTask)
            {
                timedOutFiles.Add(file);
                progressLog.AppendLine($"[{totalFiles}] TIMEOUT after {perFileTimeout.TotalSeconds}s");
                Console.WriteLine($"[{totalFiles}] TIMEOUT after {perFileTimeout.TotalSeconds}s: {fileName}");
            }
            else
            {
                var magicMatched = await analyzeTask;

                if(magicMatched != null)
                {
                    matchedFiles++;

                    if(magicMatched.Value) magicMatches++;
                }
            }
        }
        catch(Exception ex)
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

    if(totalFiles > 0)
        output.AppendLine($"Match rate: {(double)matchedFiles / totalFiles * 100:F1}%");

    output.AppendLine($"Magic plugin matches: {magicMatches}");
    output.AppendLine($"Timed out files: {timedOutFiles.Count}");

    foreach(var f in timedOutFiles)
        output.AppendLine($"  - {f}");

    output.AppendLine($"Time elapsed: {sw.Elapsed:hh\\:mm\\:ss}");
    output.AppendLine();
    output.AppendLine("=== Progress Log ===");
    output.Append(progressLog);

    var message = output.ToString();
    Console.WriteLine(message);
    File.WriteAllText("/tmp/accuracy_report.txt", message);
}

return 0;
