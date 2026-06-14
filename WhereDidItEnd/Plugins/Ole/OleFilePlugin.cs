using WhereDidItEnd.Plugins.Ole;

namespace WhereDidItEnd.Plugins;

/// <summary>
///     Detects and analyzes Microsoft OLE2 (Compound File Binary Format) documents.
///     Extracts document metadata such as Title, Author, Keywords, etc.
/// </summary>
public sealed class OleFilePlugin : IPlugin
{
    public string Name => "OLE2 Document Plugin";

    public Guid UniqueId => new("a1b2c3d4-e5f6-47a8-9b10-c11d2e3f4a5b");

    public async Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            // Read file header to check for OLE2 signature
            using(FileStream fs = File.OpenRead(filePath))
            {
                var buffer = new byte[Math.Min(65536, fs.Length)];
                await fs.ReadAsync(buffer, 0, buffer.Length, cancellationToken);

                if(!IsOle2File(buffer)) return null;

                // Parse OLE2 metadata
                var                      parser   = new Ole2Parser();
                Ole2Parser.Ole2Metadata? metadata = parser.Parse(buffer);

                if(metadata == null) return null;

                // Build description with metadata
                string description = BuildDescription(metadata);
                string mimeType    = DetermineMimeType(metadata);

                return new PluginAnalysisResult(true, null, null, description, "Office Document", mimeType);
            }
        }
        catch
        {
            return null;
        }
    }

    private bool IsOle2File(byte[] buffer)
    {
        if(buffer.Length < 8) return false;

        // Check OLE2 signature: D0 CF 11 E0 A1 B1 1A E1
        return buffer[0] == 0xD0 &&
               buffer[1] == 0xCF &&
               buffer[2] == 0x11 &&
               buffer[3] == 0xE0 &&
               buffer[4] == 0xA1 &&
               buffer[5] == 0xB1 &&
               buffer[6] == 0x1A &&
               buffer[7] == 0xE1;
    }

    private string BuildDescription(Ole2Parser.Ole2Metadata metadata)
    {
        var parts = new List<string>();

        if(!string.IsNullOrEmpty(metadata.Title)) parts.Add($"Title: {metadata.Title}");

        if(!string.IsNullOrEmpty(metadata.Subject)) parts.Add($"Subject: {metadata.Subject}");

        if(!string.IsNullOrEmpty(metadata.Author)) parts.Add($"Author: {metadata.Author}");

        if(!string.IsNullOrEmpty(metadata.Keywords)) parts.Add($"Keywords: {metadata.Keywords}");

        if(!string.IsNullOrEmpty(metadata.Comments)) parts.Add($"Comments: {metadata.Comments}");

        if(!string.IsNullOrEmpty(metadata.Template)) parts.Add($"Template: {metadata.Template}");

        if(!string.IsNullOrEmpty(metadata.LastAuthor)) parts.Add($"Last Saved By: {metadata.LastAuthor}");

        if(!string.IsNullOrEmpty(metadata.Software)) parts.Add($"Name of Creating Application: {metadata.Software}");

        if(parts.Count == 0) return string.Empty;

        return string.Join(", ", parts);
    }

    private string DetermineMimeType(Ole2Parser.Ole2Metadata metadata)
    {
        // Try to determine MIME type based on software/creator
        if(metadata.Software != null)
        {
            string software = metadata.Software.ToLowerInvariant();

            if(software.Contains("word")) return "application/msword";
            if(software.Contains("excel")) return "application/vnd.ms-excel";
            if(software.Contains("powerpoint")) return "application/vnd.ms-powerpoint";
            if(software.Contains("access")) return "application/vnd.ms-access";
            if(software.Contains("project")) return "application/vnd.ms-project";
            if(software.Contains("visio")) return "application/vnd.visio";
            if(software.Contains("publisher")) return "application/x-mspublisher";
        }

        // Default for OLE2 documents
        return "application/vnd.ms-ole";
    }
}