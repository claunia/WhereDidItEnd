using System.Text.Json;

namespace WhereDidItEnd.Plugins;

public class TextFilePlugin : IPlugin, ISearchTextPlugin
{
    private const int MAXLINELEN = 300; // From libmagic ascmagic.c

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

            if(fileInfo.Length == 0) return new PluginAnalysisResult(true, null, null, null, "empty", "inode/x-empty");

            string? description = DetectTextDescription(filePath);

            if(description != null)
            {
                string mimeType = extension switch
                                  {
                                      ".json"                     => "application/json",
                                      ".xml"                      => "text/xml",
                                      ".csv"                      => "text/csv",
                                      ".html" or ".htm"           => "text/html",
                                      ".css"                      => "text/css",
                                      ".js" or ".mjs"             => "text/javascript",
                                      ".sh" or ".bash"            => "text/x-shellscript",
                                      ".py"                       => "text/x-python",
                                      ".yaml" or ".yml"           => "text/x-yaml",
                                      ".ini" or ".cfg" or ".conf" => "text/plain",
                                      _                           => "text/plain"
                                  };

                var result = new PluginAnalysisResult(true, null, null, null, description, mimeType);

                return result;
            }
        }
        catch
        {
            // If we can't read the file, don't claim it's text
        }

        return null;
    }

    public async Task<SearchTextExtractionResult?> ExtractSearchTextAsync(string filePath,
                                                                          CancellationToken cancellationToken)
    {
        if(DetectTextDescription(filePath) is null) return null;

        string text = await File.ReadAllTextAsync(filePath, cancellationToken);

        return new SearchTextExtractionResult(true, text, false, UniqueId);
    }

    /// <summary>
    ///     Determines libmagic's ascmagic-style text description ("ASCII text, with
    ///     CRLF line terminators" etc.) for the given file, or null if the file does
    ///     not look like text (binary content, too large, empty, or unreadable).
    ///     Used both for plain-text identification and to append encoding/line-ending
    ///     details to a magic-database match whose message ends in " text".
    /// </summary>
    public static string? DetectTextDescription(string filePath)
    {
        try
        {
            var fileInfo = new FileInfo(filePath);

            if(fileInfo.Length <= 0 || fileInfo.Length >= 1_000_000) return null;

            byte[] fullBuffer = File.ReadAllBytes(filePath);

            // libmagic checks file_is_json() against the whole read buffer before
            // falling back to the ascmagic encoding-based description, and its
            // result (a complete JSON object/array document) entirely replaces
            // that description rather than being appended to it.
            if(IsJsonDocument(fullBuffer)) return "JSON text data";

            // libmagic's encoding.c examines up to HOWMANY (64KB) bytes of the file.
            byte[] buffer = fullBuffer.Length <= 65536 ? fullBuffer : fullBuffer[..65536];

            // Determine the text "kind" following libmagic's encoding.c cascade:
            // ASCII -> UTF-8 -> ISO-8859 (Latin-1, no C1 control codes) -> Non-ISO extended-ASCII
            string? kind = null;

            // UTF-8 BOM (EF BB BF) takes precedence over the byte-range cascade
            if(buffer.Length >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
                kind = "Unicode text, UTF-8 (with BOM) text";
            else if(IsAsciiText(buffer))
                kind = "ASCII text";
            else if(LooksUtf8(buffer))
                kind = "Unicode text, UTF-8 text";
            else if(LooksLatin1(buffer))
                kind                            = "ISO-8859 text";
            else if(LooksExtended(buffer)) kind = "Non-ISO extended-ASCII text";

            if(kind == null) return null;

            // Analyze the entire file to detect line terminators and long lines
            // This matches libmagic's ascmagic.c algorithm
            (long hasCRLF, long hasCR, long hasLF, long hasNEL, long hasLongLines) = AnalyzeLineTerminators(filePath);

            var descriptionParts = new List<string>
            {
                kind
            };

            if(hasLongLines > 0) descriptionParts.Add($"with very long lines ({hasLongLines})");

            // Only report line terminators if:
            // - There are NO line terminators at all, OR
            // - There are non-LF terminators (CRLF, CR, NEL)
            // Don't report if only LF terminators exist (that's the default)
            if(hasCRLF == 0 && hasCR == 0 && hasNEL == 0 && hasLF == 0 || hasCRLF != 0 || hasCR != 0 || hasNEL != 0)
            {
                var names = new List<string>();

                if(hasCRLF > 0) names.Add("CRLF");
                if(hasCR   > 0) names.Add("CR");
                if(hasLF   > 0) names.Add("LF");
                if(hasNEL  > 0) names.Add("NEL");

                string namesPart = names.Count > 0 ? string.Join(", ", names) : "no";
                descriptionParts.Add($"with {namesPart} line terminators");
            }

            return string.Join(", ", descriptionParts);
        }
        catch
        {
            return null;
        }
    }

    // Mirrors file_is_json(): the buffer must parse as a single, complete JSON
    // document (RFC 7159) whose root value is an object or array - bare strings,
    // numbers, booleans, and null don't count, matching libmagic's st[JSON_OBJECT]
    // / st[JSON_ARRAYN] check.
    private static bool IsJsonDocument(byte[] buffer)
    {
        try
        {
            using var doc = JsonDocument.Parse(buffer);

            return doc.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array;
        }
        catch(JsonException)
        {
            return false;
        }
    }

    private static bool IsAsciiText(byte[] buffer)
    {
        // Check if buffer contains only printable ASCII and whitespace
        for(var i = 0; i < buffer.Length; i++)
        {
            byte b = buffer[i];

            // Null byte indicates binary file
            if(b == 0) return false;

            // Allow printable ASCII (32-126), tab (9), CR (13), LF (10), and common whitespace
            if(!(b >= 32 && b <= 126) && // Printable ASCII
               b != 7                 && // BEL
               b != 8                 && // BS
               b != 9                 && // Tab
               b != 10                && // LF
               b != 12                && // FF
               b != 13                && // CR
               b != 0x1A              && // SUB (DOS end-of-file marker)
               b != 27                && // ESC (for ANSI codes)
               b != 0x85)                // NEL (Next Line)
                return false;
        }

        return true;
    }

    // Per libmagic's encoding.c: bytes 0x00-0x1f/0x7f are control chars (only a few
    // are allowed in text), 0xff is never valid, and C1 control codes (0x80-0x9f)
    // disqualify a buffer from being ISO-8859 (but not from "extended-ASCII").
    private static bool IsAllowedControlByte(byte b) =>
        b is 0x07 or 0x08 or 0x09 or 0x0A or 0x0C or 0x0D or 0x1A or 0x1B;

    // Per libmagic's file_looks_utf8(): the whole buffer must decode as a
    // sequence of valid UTF-8 code points (rejecting C1 controls 0x80-0x9F
    // and surrogates), with at least one multi-byte sequence present.
    private static bool LooksUtf8(byte[] buffer)
    {
        var gotMultiByte = false;
        var i            = 0;

        while(i < buffer.Length)
        {
            byte b = buffer[i];

            if((b & 0x80) == 0)
            {
                i++;
            }
            else if((b & 0x40) == 0)
            {
                // 10xxxxxx is never a valid leading byte
                return false;
            }
            else
            {
                int following = (b & 0x20) == 0 ? 1 :
                                 (b & 0x10) == 0 ? 2 :
                                 (b & 0x08) == 0 ? 3 :
                                 (b & 0x04) == 0 ? 4 : 5;

                var c = (uint)(b & (0x3F >> following));
                i++;

                for(var n = 0; n < following; n++)
                {
                    if(i >= buffer.Length) return gotMultiByte; // truncated at buffer end

                    byte cb = buffer[i];
                    if((cb & 0x80) == 0 || (cb & 0x40) != 0) return false;

                    c = (c << 6) | (uint)(cb & 0x3F);
                    i++;
                }

                if(c <= 0x7F || (c >= 0x80 && c <= 0x9F) || (c >= 0xD800 && c <= 0xDFFF)) return false;

                gotMultiByte = true;
            }
        }

        return gotMultiByte;
    }

    private static bool LooksLatin1(byte[] buffer)
    {
        foreach(byte b in buffer)
        {
            if((b < 0x20 || b == 0x7F) && !IsAllowedControlByte(b)) return false;
            if(b >= 0x80               && b <= 0x9F) return false; // C1 control codes
        }

        return true;
    }

    private static bool LooksExtended(byte[] buffer)
    {
        foreach(byte b in buffer)
            if((b < 0x20 || b == 0x7F) && !IsAllowedControlByte(b))
                return false;

        return true;
    }

    private static (long crlf, long cr, long lf, long nel, long longLines) AnalyzeLineTerminators(string filePath)
    {
        long n_crlf         = 0, n_cr = 0, n_lf = 0, n_nel = 0;
        long has_long_lines = 0;
        long last_line_end  = -1;
        var  seen_cr        = false;

        try
        {
            using(var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                // libmagic only examines the first HOWMANY (64KB) bytes of the file
                // for ascmagic purposes. Reading this in one shot (rather than
                // 8192-byte chunks) avoids resetting last_line_end at chunk
                // boundaries, which previously capped has_long_lines near 8192.
                var buffer    = new byte[Math.Min(65536, fs.Length)];
                int bytesRead = fs.Read(buffer, 0, buffer.Length);

                for(var i = 0; i < bytesRead; i++)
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
                    else if(seen_cr) n_cr++;

                    seen_cr = b == '\r';
                    if(seen_cr) last_line_end = i;

                    if(b == 0x85)
                    {
                        n_nel++;
                        last_line_end = i;
                    }

                    // Check for lines longer than MAXLINELEN
                    if(i > last_line_end + MAXLINELEN)
                    {
                        long ll                                = i - last_line_end;
                        if(ll > has_long_lines) has_long_lines = ll;
                    }
                }

                if(seen_cr && n_cr == 0 && n_crlf == 0) n_cr++;
            }
        }
        catch
        {
            // If we can't read the file, return what we have
        }

        return (n_crlf, n_cr, n_lf, n_nel, has_long_lines);
    }
}
