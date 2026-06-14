namespace WhereDidItEnd.Plugins;

public class TextFilePlugin : IPlugin
{
    public string Name => "Text File Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440000");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();
        string fileName = Path.GetFileName(filePath).ToLowerInvariant();

        // Check for known text extensions
        if(extension is ".txt" or ".log" or ".csv" or ".json" or ".xml" or ".yaml" or ".yml" or ".cfg" or ".conf" or ".ini" or ".sh" or ".bat")
        {
            string info = extension switch
                          {
                              ".txt"                                        => "Plain text document",
                              ".log"                                        => "Log file",
                              ".csv"                                        => "Comma-separated values",
                              ".json"                                       => "JSON data file",
                              ".xml"                                        => "XML markup file",
                              ".yaml" or ".yml"                             => "YAML configuration file",
                              ".cfg" or ".conf" or ".ini"                   => "Configuration file",
                              ".sh"                                         => "Bourne-Again shell script",
                              ".bat"                                        => "DOS batch file",
                              _                                             => "Text file"
                          };

            var result = new PluginAnalysisResult(true,
                                                  null,
                                                  null,
                                                  info,
                                                  "Text Document",
                                                  extension == ".txt" ? "text/plain" : $"text/{extension[1..]}");

            return result;
        }

        // Fallback: check if file is plain ASCII text (for files without extensions or unknown extensions)
        // Only check if file is reasonably small (< 1MB) to avoid scanning huge files
        try
        {
            var fileInfo = new FileInfo(filePath);
            if(fileInfo.Length > 0 && fileInfo.Length < 1_000_000)
            {
                byte[] buffer = new byte[Math.Min(8192, fileInfo.Length)];
                using(var fs = File.OpenRead(filePath))
                {
                    await fs.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                }

                // Check if buffer contains only printable ASCII and common whitespace
                if(IsAsciiText(buffer))
                {
                    // Check if file has line terminators
                    bool hasLineTerminators = buffer.AsSpan().Contains((byte)'\n') || buffer.AsSpan().Contains((byte)'\r');
                    string description = hasLineTerminators ? "ASCII text" : "ASCII text, with no line terminators";

                    var result = new PluginAnalysisResult(true,
                                                          null,
                                                          null,
                                                          description,
                                                          "Text Document",
                                                          "text/plain");
                    return result;
                }
            }
        }
        catch
        {
            // If we can't read the file, don't claim it's text
        }

        return null;
    }

    private static bool IsAsciiText(byte[] buffer)
    {
        // Check if buffer contains only printable ASCII and whitespace
        for(int i = 0; i < buffer.Length; i++)
        {
            byte b = buffer[i];

            // Null byte indicates binary file
            if(b == 0)
                return false;

            // Allow printable ASCII (32-126), tab (9), CR (13), LF (10), and common whitespace
            if(!(b >= 32 && b <= 126) &&     // Printable ASCII
               b != 9 &&                     // Tab
               b != 10 &&                    // LF
               b != 13 &&                    // CR
               b != 27)                      // ESC (for ANSI codes)
            {
                return false;
            }
        }

        return true;
    }
}