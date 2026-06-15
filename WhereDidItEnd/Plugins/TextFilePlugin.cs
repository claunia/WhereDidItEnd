namespace WhereDidItEnd.Plugins;

public class TextFilePlugin : IPlugin
{
    private const int MAXLINELEN = 300;  // From libmagic ascmagic.c

    public string Name => "Text File Plugin";

    public Guid UniqueId => new("550e8400-e29b-41d4-a716-446655440000");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        string extension = Path.GetExtension(filePath).ToLowerInvariant();

        // Check if file is plain ASCII text
        // Only check if file is reasonably small (< 1MB) to avoid scanning huge files
        try
        {
            var fileInfo = new FileInfo(filePath);

            if(fileInfo.Length == 0)
            {
                return new PluginAnalysisResult(true, null, null, null, "empty", "inode/x-empty");
            }

            if(fileInfo.Length > 0 && fileInfo.Length < 1_000_000)
            {
                byte[] buffer = new byte[Math.Min(8192, (int)fileInfo.Length)];
                using(var fs = File.OpenRead(filePath))
                {
                    await fs.ReadAsync(buffer, 0, buffer.Length, cancellationToken);
                }

                // Determine the text "kind" following libmagic's encoding.c cascade:
                // ASCII -> ISO-8859 (Latin-1, no C1 control codes) -> Non-ISO extended-ASCII
                string? kind = null;

                if(IsAsciiText(buffer)) kind = "ASCII text";
                else if(LooksLatin1(buffer)) kind = "ISO-8859 text";
                else if(LooksExtended(buffer)) kind = "Non-ISO extended-ASCII text";

                if(kind != null)
                {
                    // Analyze the entire file to detect line terminators and long lines
                    // This matches libmagic's ascmagic.c algorithm
                    var (hasCRLF, hasCR, hasLF, hasNEL, hasLongLines) = AnalyzeLineTerminators(filePath);

                    var descriptionParts = new List<string> { kind };

                    if(hasLongLines > 0)
                    {
                        descriptionParts.Add($"with very long lines ({hasLongLines})");
                    }

                    // Only report line terminators if:
                    // - There are NO line terminators at all, OR
                    // - There are non-LF terminators (CRLF, CR, NEL)
                    // Don't report if only LF terminators exist (that's the default)
                    if((hasCRLF == 0 && hasCR == 0 && hasNEL == 0 && hasLF == 0) ||
                       (hasCRLF != 0 || hasCR != 0 || hasNEL != 0))
                    {
                        var terminatorParts = new List<string> { "with" };

                        if(hasCRLF == 0 && hasCR == 0 && hasNEL == 0 && hasLF == 0)
                        {
                            terminatorParts.Add("no");
                        }
                        else
                        {
                            if(hasCRLF > 0)
                            {
                                terminatorParts.Add("CRLF");
                                if(hasCR > 0 || hasLF > 0 || hasNEL > 0)
                                    terminatorParts.Add(",");
                            }
                            if(hasCR > 0)
                            {
                                terminatorParts.Add("CR");
                                if(hasLF > 0 || hasNEL > 0)
                                    terminatorParts.Add(",");
                            }
                            if(hasLF > 0)
                            {
                                terminatorParts.Add("LF");
                                if(hasNEL > 0)
                                    terminatorParts.Add(",");
                            }
                            if(hasNEL > 0)
                            {
                                terminatorParts.Add("NEL");
                            }
                        }

                        terminatorParts.Add("line terminators");
                        descriptionParts.Add(string.Join(" ", terminatorParts));
                    }

                    string description = string.Join(", ", descriptionParts);

                    string mimeType = extension switch
                    {
                        ".json"          => "application/json",
                        ".xml"           => "text/xml",
                        ".csv"           => "text/csv",
                        ".html" or ".htm" => "text/html",
                        ".css"           => "text/css",
                        ".js" or ".mjs"  => "text/javascript",
                        ".sh" or ".bash" => "text/x-shellscript",
                        ".py"            => "text/x-python",
                        ".yaml" or ".yml" => "text/x-yaml",
                        ".ini" or ".cfg" or ".conf" => "text/plain",
                        _                => "text/plain"
                    };

                    var result = new PluginAnalysisResult(true,
                                                          null,
                                                          null,
                                                          null,
                                                          description,
                                                          mimeType);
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
               b != 0x1A &&                   // SUB (DOS end-of-file marker)
               b != 27 &&                    // ESC (for ANSI codes)
               b != 0x85)                    // NEL (Next Line)
            {
                return false;
            }
        }

        return true;
    }

    // Per libmagic's encoding.c: bytes 0x00-0x1f/0x7f are control chars (only a few
    // are allowed in text), 0xff is never valid, and C1 control codes (0x80-0x9f)
    // disqualify a buffer from being ISO-8859 (but not from "extended-ASCII").
    private static bool IsAllowedControlByte(byte b) =>
        b is 0x08 or 0x09 or 0x0A or 0x0C or 0x0D or 0x1A or 0x1B;

    private static bool LooksLatin1(byte[] buffer)
    {
        foreach(byte b in buffer)
        {
            if((b < 0x20 || b == 0x7F) && !IsAllowedControlByte(b)) return false;
            if(b >= 0x80 && b <= 0x9F) return false; // C1 control codes
        }

        return true;
    }

    private static bool LooksExtended(byte[] buffer)
    {
        foreach(byte b in buffer)
        {
            if((b < 0x20 || b == 0x7F) && !IsAllowedControlByte(b)) return false;
        }

        return true;
    }

    private (long crlf, long cr, long lf, long nel, long longLines) AnalyzeLineTerminators(string filePath)
    {
        long n_crlf = 0, n_cr = 0, n_lf = 0, n_nel = 0;
        long has_long_lines = 0;
        int last_line_end = -1;
        bool seen_cr = false;

        try
        {
            using(var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                byte[] buffer = new byte[8192];
                int bytesRead;

                while((bytesRead = fs.Read(buffer, 0, buffer.Length)) > 0)
                {
                    for(int i = 0; i < bytesRead; i++)
                    {
                        byte b = buffer[i];

                        if(b == '\n')
                        {
                            if(seen_cr)
                                n_crlf++;
                            else
                                n_lf++;
                            last_line_end = i;
                        }
                        else if(seen_cr)
                        {
                            n_cr++;
                        }

                        seen_cr = (b == '\r');
                        if(seen_cr)
                            last_line_end = i;

                        if(b == 0x85)
                        {
                            n_nel++;
                            last_line_end = i;
                        }

                        // Check for lines longer than MAXLINELEN
                        if(i > last_line_end + MAXLINELEN)
                        {
                            long ll = i - last_line_end;
                            if(ll > has_long_lines)
                                has_long_lines = ll;
                        }
                    }
                }

                if(seen_cr && n_cr == 0 && n_crlf == 0)
                    n_cr++;
            }
        }
        catch
        {
            // If we can't read the file, return what we have
        }

        return (n_crlf, n_cr, n_lf, n_nel, has_long_lines);
    }
}