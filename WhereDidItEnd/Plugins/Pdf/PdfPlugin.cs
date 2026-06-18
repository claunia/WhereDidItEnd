using System.Globalization;
using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace WhereDidItEnd.Plugins.Pdf;

internal sealed class PdfMetadata
{
    public string? Title { get; set; }
    public string? Author { get; set; }
    public string? Subject { get; set; }
    public string? Creator { get; set; }
    public string? Producer { get; set; }
    public string? Keywords { get; set; }
    public DateTime? CreatedUtc { get; set; }
    public DateTime? ModifiedUtc { get; set; }

    public string BuildInformation(IEnumerable<string> extraEntries)
    {
        var parts = new List<string>();

        Add(parts, "Title", Title);
        Add(parts, "Author", Author);
        Add(parts, "Subject", Subject);
        Add(parts, "Creator", Creator);
        Add(parts, "Producer", Producer);
        Add(parts, "Keywords", Keywords);
        Add(parts, "Created", CreatedUtc?.ToString("u"));
        Add(parts, "Modified", ModifiedUtc?.ToString("u"));

        foreach(string entry in extraEntries.Where(static entry => !string.IsNullOrWhiteSpace(entry)))
            parts.Add(entry);

        return string.Join(", ", parts);
    }

    private static void Add(ICollection<string> parts, string label, object? value)
    {
        if(value is null)
            return;

        if(value is string str && string.IsNullOrWhiteSpace(str))
            return;

        parts.Add($"{label}: {value}");
    }
}

public sealed class PdfPlugin : IPlugin, ISearchTextPlugin
{
    public string Name => "PDF Plugin";

    public Guid UniqueId => new("fc31bf59-5d4e-4e89-9538-9e1d96835745");

    public Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        if(!LooksLikePdf(filePath) || LooksEncrypted(filePath))
            return Task.FromResult<PluginAnalysisResult?>(null);

        try
        {
            using PdfDocument document = PdfDocument.Open(filePath);

            PdfMetadata metadata = ReadMetadata(document);
            string information = metadata.BuildInformation(BuildExtraEntries(document));

            return Task.FromResult<PluginAnalysisResult?>(new PluginAnalysisResult(true,
                                                                                   null,
                                                                                   null,
                                                                                   information,
                                                                                   "PDF document",
                                                                                   "application/pdf"));
        }
        catch
        {
            return Task.FromResult<PluginAnalysisResult?>(null);
        }
    }

    public Task<SearchTextExtractionResult?> ExtractSearchTextAsync(string filePath, CancellationToken cancellationToken)
    {
        if(!LooksLikePdf(filePath) || LooksEncrypted(filePath))
            return Task.FromResult<SearchTextExtractionResult?>(null);

        try
        {
            using PdfDocument document = PdfDocument.Open(filePath);
            List<string> pageTexts = document.GetPages()
                                             .Select(page => NormalizePageText(ContentOrderTextExtractor.GetText(page)))
                                             .ToList();

            string text = pageTexts.Any(static pageText => !string.IsNullOrWhiteSpace(pageText))
                              ? string.Join(Environment.NewLine + Environment.NewLine, pageTexts)
                              : string.Empty;

            return Task.FromResult<SearchTextExtractionResult?>(new SearchTextExtractionResult(true,
                                                                                               text,
                                                                                               false,
                                                                                               UniqueId));
        }
        catch
        {
            return Task.FromResult<SearchTextExtractionResult?>(null);
        }
    }

    private static PdfMetadata ReadMetadata(PdfDocument document)
    {
        DocumentInformation info = document.Information;

        return new PdfMetadata
        {
            Title       = TrimToNull(info.Title),
            Author      = TrimToNull(info.Author),
            Subject     = TrimToNull(info.Subject),
            Creator     = TrimToNull(info.Creator),
            Producer    = TrimToNull(info.Producer),
            Keywords    = TrimToNull(info.Keywords),
            CreatedUtc  = ToUtcDateTime(info.GetCreatedDateTimeOffset()),
            ModifiedUtc = ToUtcDateTime(info.GetModifiedDateTimeOffset())
        };
    }

    private static IEnumerable<string> BuildExtraEntries(PdfDocument document)
    {
        yield return $"Pages: {document.NumberOfPages.ToString(CultureInfo.InvariantCulture)}";
        yield return "Encrypted: no";

        yield return $"PDF Version: {document.Version.ToString(CultureInfo.InvariantCulture)}";
    }

    private static bool LooksLikePdf(string filePath)
    {
        try
        {
            using FileStream stream = File.OpenRead(filePath);

            if(stream.Length < 5)
                return false;

            Span<byte> header = stackalloc byte[5];
            stream.ReadExactly(header);

            return header[0] == (byte)'%' &&
                   header[1] == (byte)'P' &&
                   header[2] == (byte)'D' &&
                   header[3] == (byte)'F' &&
                   header[4] == (byte)'-';
        }
        catch
        {
            return false;
        }
    }

    private static bool LooksEncrypted(string filePath)
    {
        try
        {
            byte[] buffer = File.ReadAllBytes(filePath);

            return Encoding.ASCII.GetString(buffer).Contains("/Encrypt", StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }

    private static string NormalizePageText(string text)
    {
        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal)
                                .Replace('\r', '\n')
                                .Trim();

        return normalized.Replace("\n", Environment.NewLine, StringComparison.Ordinal);
    }

    private static string? TrimToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DateTime? ToUtcDateTime(DateTimeOffset? value) => value?.UtcDateTime;
}
