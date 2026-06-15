using WhereDidItEnd.Services;

namespace WhereDidItEnd.Plugins.Magic;

public class MagicFilePlugin : IPlugin
{
    public string Name => "Magic File Plugin";

    public Guid UniqueId => new("750e8400-e29b-41d4-a716-446655440002");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            // Ensure database is loaded
            MagicDatabase database = await MagicDatabaseService.Instance.GetDatabaseAsync(cancellationToken);

            MagicMatchResult result;

            try
            {
                // The evaluator reads directly from the file stream at whatever
                // offsets the magic rules need (absolute, negative-from-EOF, or
                // indirect) - no fixed-size buffer cap.
                using FileStream fs = File.OpenRead(filePath);

                var evaluator = new MagicEvaluator(database);
                result = evaluator.Evaluate(fs);
            }
            catch
            {
                // Can't read file, return generic fallback
                return new PluginAnalysisResult(true, null, null, null, "data", "application/octet-stream");
            }

            // A UTF-8 BOM at offset 0 prevents content-based rules (e.g. "<?xml",
            // "<!DOCTYPE") from matching, since the rule's literal pattern doesn't
            // start until after the 3 BOM bytes. libmagic's ascmagic re-runs
            // softmagic on the BOM-skipped buffer in this case, so a format like
            // "XML 1.0 document text" can still be recognized and combined with
            // the "Unicode text, UTF-8 (with BOM) text" encoding description.
            if(StartsWithUtf8Bom(filePath))
            {
                string? bomTextDescription = TextFilePlugin.DetectTextDescription(filePath);

                if(bomTextDescription?.StartsWith("Unicode text, UTF-8 (with BOM)", StringComparison.Ordinal) == true)
                {
                    MagicMatchResult bomResult = EvaluateAfterBom(filePath, database);

                    if(bomResult.Matched && bomResult.Description.EndsWith(" text", StringComparison.Ordinal))
                    {
                        string bomDescription = bomResult.Description[..^" text".Length] + ", " + bomTextDescription;

                        return new PluginAnalysisResult(true,
                                                        null,
                                                        null,
                                                        null,
                                                        bomDescription,
                                                        bomResult.MimeType ?? "application/octet-stream");
                    }
                }
            }

            // No magic rule produced a real identification: let other plugins
            // (e.g. TextFilePlugin, ImagePlugin) speak for this file instead of
            // overwriting their result with a generic "data"/octet-stream fallback.
            if(!result.Matched || string.IsNullOrEmpty(result.Description)) return null;

            string description = result.Description;

            // libmagic convention: a magic message ending in " text" is a generic
            // "this is some kind of text" placeholder. When the buffer actually
            // looks like text, file(1) replaces that trailing " text" with the
            // ascmagic-detected encoding/line-ending description (e.g. "C source
            // text" -> "C source, ASCII text, with CRLF line terminators").
            if(description.EndsWith(" text", StringComparison.Ordinal))
            {
                string? textDescription = TextFilePlugin.DetectTextDescription(filePath);

                if(textDescription != null) description = description[..^" text".Length] + ", " + textDescription;
            }

            return new PluginAnalysisResult(true,
                                            null,
                                            null,
                                            null,
                                            description,
                                            result.MimeType ?? "application/octet-stream");
        }
        catch(Exception ex)
        {
            // Log and return generic fallback — never throw
            FileLogger.Instance.LogException("MagicFilePlugin.AnalyzeAsync", ex);

            return new PluginAnalysisResult(false, null, null, null, null, null);
        }
    }

    private static bool StartsWithUtf8Bom(string filePath)
    {
        try
        {
            using FileStream fs = File.OpenRead(filePath);

            if(fs.Length < 3) return false;

            Span<byte> bom = stackalloc byte[3];
            fs.ReadExactly(bom);

            return bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF;
        }
        catch
        {
            return false;
        }
    }

    private static MagicMatchResult EvaluateAfterBom(string filePath, MagicDatabase database)
    {
        try
        {
            byte[] buffer = File.ReadAllBytes(filePath);

            if(buffer.Length <= 3) return MagicMatchResult.NoMatch;

            using var stream = new MemoryStream(buffer, 3, buffer.Length - 3, false);

            return new MagicEvaluator(database).Evaluate(stream);
        }
        catch
        {
            return MagicMatchResult.NoMatch;
        }
    }
}