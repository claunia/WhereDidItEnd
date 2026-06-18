using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace WhereDidItEnd.Plugins.OpenDocument;

internal enum OpenDocumentType
{
    Unknown = 0,
    Odt,
    Ods,
    Odp
}

internal sealed class OpenDocumentAnalysisResult
{
    public bool Identified { get; init; }
    public OpenDocumentType DocumentType { get; init; }
    public string Type { get; init; } = string.Empty;
    public string MimeType { get; init; } = string.Empty;
    public string? Information { get; init; }
    public byte[]? Thumbnail { get; init; }
}

internal sealed class OpenDocumentMetadata
{
    public string? Title { get; set; }
    public string? Subject { get; set; }
    public string? Creator { get; set; }
    public string? InitialCreator { get; set; }
    public string? Keywords { get; set; }
    public string? Description { get; set; }
    public string? Language { get; set; }
    public DateTime? CreatedUtc { get; set; }
    public DateTime? ModifiedUtc { get; set; }
    public string? Generator { get; set; }

    public string BuildInformation(IEnumerable<string> extraEntries)
    {
        var parts = new List<string>();

        Add(parts, "Title", Title);
        Add(parts, "Subject", Subject);
        Add(parts, "Creator", Creator);
        Add(parts, "Initial Creator", InitialCreator);
        Add(parts, "Keywords", Keywords);
        Add(parts, "Description", Description);
        Add(parts, "Language", Language);
        Add(parts, "Created", CreatedUtc?.ToString("u"));
        Add(parts, "Modified", ModifiedUtc?.ToString("u"));
        Add(parts, "Generator", Generator);

        foreach(string entry in extraEntries.Where(static item => !string.IsNullOrWhiteSpace(item)))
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

internal static class OpenDocumentParser
{
    private const string OdtMimeType = "application/vnd.oasis.opendocument.text";
    private const string OdsMimeType = "application/vnd.oasis.opendocument.spreadsheet";
    private const string OdpMimeType = "application/vnd.oasis.opendocument.presentation";

    private static readonly XNamespace OfficeNs = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
    private static readonly XNamespace TextNs = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";
    private static readonly XNamespace TableNs = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
    private static readonly XNamespace DrawNs = "urn:oasis:names:tc:opendocument:xmlns:drawing:1.0";
    private static readonly XNamespace MetaNs = "urn:oasis:names:tc:opendocument:xmlns:meta:1.0";
    private static readonly XNamespace DcNs = "http://purl.org/dc/elements/1.1/";

    public static OpenDocumentAnalysisResult? Analyze(string filePath)
    {
        using ZipArchive? archive = OpenArchive(filePath);

        if(archive is null)
            return null;

        OpenDocumentType documentType = DetectDocumentType(archive);

        if(documentType == OpenDocumentType.Unknown)
            return null;

        OpenDocumentMetadata metadata = ReadMetadata(archive);
        byte[]? thumbnail = ReadThumbnail(archive);
        string information = documentType switch
        {
            OpenDocumentType.Odt => metadata.BuildInformation(BuildOdtEntries(archive)),
            OpenDocumentType.Ods => metadata.BuildInformation(BuildOdsEntries(archive)),
            OpenDocumentType.Odp => metadata.BuildInformation(BuildOdpEntries(archive)),
            _                    => metadata.BuildInformation([])
        };

        return documentType switch
        {
            OpenDocumentType.Odt => new OpenDocumentAnalysisResult
            {
                Identified   = true,
                DocumentType = documentType,
                Type         = "OpenDocument Text document",
                MimeType     = OdtMimeType,
                Information  = information,
                Thumbnail    = thumbnail
            },
            OpenDocumentType.Ods => new OpenDocumentAnalysisResult
            {
                Identified   = true,
                DocumentType = documentType,
                Type         = "OpenDocument Spreadsheet",
                MimeType     = OdsMimeType,
                Information  = information,
                Thumbnail    = thumbnail
            },
            OpenDocumentType.Odp => new OpenDocumentAnalysisResult
            {
                Identified   = true,
                DocumentType = documentType,
                Type         = "OpenDocument Presentation",
                MimeType     = OdpMimeType,
                Information  = information,
                Thumbnail    = thumbnail
            },
            _ => null
        };
    }

    public static string? ExtractOdtSearchText(string filePath)
    {
        using ZipArchive? archive = OpenArchive(filePath);

        if(archive is null || DetectDocumentType(archive) != OpenDocumentType.Odt)
            return null;

        XDocument? content = ReadXmlEntry(archive, "content.xml");
        XElement? officeText = content?.Root?
                                      .Element(OfficeNs + "body")?
                                      .Element(OfficeNs + "text");

        if(officeText is null)
            return string.Empty;

        var blocks = officeText.Descendants()
                               .Where(element => element.Name == TextNs + "p" || element.Name == TextNs + "h")
                               .Select(RenderTextBlock)
                               .Where(static block => !string.IsNullOrWhiteSpace(block))
                               .ToList();

        return blocks.Count == 0 ? string.Empty : string.Join(Environment.NewLine + Environment.NewLine, blocks);
    }

    private static ZipArchive? OpenArchive(string filePath)
    {
        try
        {
            return ZipFile.OpenRead(filePath);
        }
        catch
        {
            return null;
        }
    }

    private static OpenDocumentType DetectDocumentType(ZipArchive archive)
    {
        ZipArchiveEntry? mimetypeEntry = archive.GetEntry("mimetype");

        if(mimetypeEntry is null)
            return OpenDocumentType.Unknown;

        try
        {
            using Stream stream = mimetypeEntry.Open();
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            string mimetype = reader.ReadToEnd().Trim();

            return mimetype switch
            {
                OdtMimeType => OpenDocumentType.Odt,
                OdsMimeType => OpenDocumentType.Ods,
                OdpMimeType => OpenDocumentType.Odp,
                _           => OpenDocumentType.Unknown
            };
        }
        catch
        {
            return OpenDocumentType.Unknown;
        }
    }

    private static OpenDocumentMetadata ReadMetadata(ZipArchive archive)
    {
        var metadata = new OpenDocumentMetadata();
        XDocument? meta = ReadXmlEntry(archive, "meta.xml");
        XElement? root = meta?.Root;

        if(root is null)
            return metadata;

        metadata.Title          = ReadString(root, DcNs + "title");
        metadata.Subject        = ReadString(root, DcNs + "subject");
        metadata.Creator        = ReadString(root, DcNs + "creator");
        metadata.InitialCreator = ReadString(root, MetaNs + "initial-creator");
        metadata.Keywords       = ReadString(root, MetaNs + "keyword");
        metadata.Description    = ReadString(root, DcNs + "description");
        metadata.Language       = ReadString(root, DcNs + "language");
        metadata.ModifiedUtc    = ReadDate(root, DcNs + "date");
        metadata.CreatedUtc     = ReadDate(root, MetaNs + "creation-date");
        metadata.Generator      = ReadString(root, MetaNs + "generator");

        return metadata;
    }

    private static IEnumerable<string> BuildOdtEntries(ZipArchive archive)
    {
        XDocument? meta = ReadXmlEntry(archive, "meta.xml");
        XElement? stats = meta?.Root?.Element(OfficeNs + "meta")?.Element(MetaNs + "document-statistic");

        if(stats is null)
            return [];

        return new[]
        {
            FormatStatistic(stats, "page-count", "Pages"),
            FormatStatistic(stats, "paragraph-count", "Paragraphs"),
            FormatStatistic(stats, "word-count", "Words"),
            FormatStatistic(stats, "character-count", "Characters"),
            FormatStatistic(stats, "image-count", "Images")
        }.Where(static entry => !string.IsNullOrWhiteSpace(entry));
    }

    private static IEnumerable<string> BuildOdsEntries(ZipArchive archive)
    {
        XDocument? content = ReadXmlEntry(archive, "content.xml");
        XElement? spreadsheet = content?.Root?
                                       .Element(OfficeNs + "body")?
                                       .Element(OfficeNs + "spreadsheet");

        if(spreadsheet is null)
            return [];

        string[] sheetNames = spreadsheet.Elements(TableNs + "table")
                                         .Select(table => (string?)table.Attribute(TableNs + "name"))
                                         .Where(static name => !string.IsNullOrWhiteSpace(name))
                                         .Cast<string>()
                                         .ToArray();

        return new[]
        {
            $"Sheets: {sheetNames.Length}",
            sheetNames.Length > 0 ? $"Sheet Names: {string.Join(", ", sheetNames)}" : string.Empty
        }.Where(static entry => !string.IsNullOrWhiteSpace(entry));
    }

    private static IEnumerable<string> BuildOdpEntries(ZipArchive archive)
    {
        XDocument? content = ReadXmlEntry(archive, "content.xml");
        XElement? presentation = content?.Root?
                                        .Element(OfficeNs + "body")?
                                        .Element(OfficeNs + "presentation");

        if(presentation is null)
            return [];

        int slideCount = presentation.Elements(DrawNs + "page").Count();

        return
        [
            $"Slides: {slideCount}"
        ];
    }

    private static byte[]? ReadThumbnail(ZipArchive archive)
    {
        try
        {
            ZipArchiveEntry? entry = archive.GetEntry("Thumbnails/thumbnail.png");

            if(entry is null)
                return null;

            using Stream stream = entry.Open();
            using var memoryStream = new MemoryStream();
            stream.CopyTo(memoryStream);

            return memoryStream.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private static string RenderTextBlock(XElement element)
    {
        var builder = new StringBuilder();

        foreach(XNode node in element.Nodes())
            AppendInlineContent(node, builder);

        return builder.ToString().Trim();
    }

    private static void AppendInlineContent(XNode node, StringBuilder builder)
    {
        switch(node)
        {
            case XText text:
                builder.Append(text.Value);
                break;
            case XElement element when element.Name == TextNs + "s":
                int count = (int?)element.Attribute(TextNs + "c") ?? 1;
                builder.Append(' ', Math.Max(1, count));
                break;
            case XElement element when element.Name == TextNs + "tab":
                builder.Append('\t');
                break;
            case XElement element when element.Name == TextNs + "line-break":
                builder.AppendLine();
                break;
            case XElement element:
                foreach(XNode child in element.Nodes())
                    AppendInlineContent(child, builder);
                break;
        }
    }

    private static XDocument? ReadXmlEntry(ZipArchive archive, string fullName)
    {
        ZipArchiveEntry? entry = archive.GetEntry(fullName);

        if(entry is null)
            return null;

        try
        {
            using Stream stream = entry.Open();
            return XDocument.Load(stream, LoadOptions.PreserveWhitespace);
        }
        catch
        {
            return null;
        }
    }

    private static string? ReadString(XElement root, XName name)
    {
        string? value = root.Descendants(name)
                            .Select(element => element.Value.Trim())
                            .FirstOrDefault(static value => !string.IsNullOrWhiteSpace(value));

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static DateTime? ReadDate(XElement root, XName name)
    {
        string? value = ReadString(root, name);

        if(string.IsNullOrWhiteSpace(value))
            return null;

        return DateTime.TryParse(value,
                                 CultureInfo.InvariantCulture,
                                 DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                                 out DateTime parsed)
                   ? parsed
                   : null;
    }

    private static string FormatStatistic(XElement stats, string attributeName, string label)
    {
        string? value = stats.Attribute(MetaNs + attributeName)?.Value;
        return string.IsNullOrWhiteSpace(value) ? string.Empty : $"{label}: {value}";
    }
}

/// <summary>
///     Detects OpenDocument files, extracts metadata, reuses embedded previews as
///     thumbnails, and extracts visible text from ODT documents.
/// </summary>
public sealed class OpenDocumentPlugin : IPlugin, ISearchTextPlugin
{
    public string Name => "OpenDocument Plugin";

    public Guid UniqueId => new("35d90971-4cd5-438c-8f44-c1a6f2cce6a2");

    public Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            OpenDocumentAnalysisResult? result = OpenDocumentParser.Analyze(filePath);

            if(result is null || !result.Identified)
                return Task.FromResult<PluginAnalysisResult?>(null);

            return Task.FromResult<PluginAnalysisResult?>(new PluginAnalysisResult(true,
                                                                                   result.Thumbnail,
                                                                                   null,
                                                                                   result.Information,
                                                                                   result.Type,
                                                                                   result.MimeType));
        }
        catch
        {
            return Task.FromResult<PluginAnalysisResult?>(null);
        }
    }

    public Task<SearchTextExtractionResult?> ExtractSearchTextAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            OpenDocumentAnalysisResult? analysis = OpenDocumentParser.Analyze(filePath);

            if(analysis is null || analysis.DocumentType != OpenDocumentType.Odt)
                return Task.FromResult<SearchTextExtractionResult?>(null);

            string? text = OpenDocumentParser.ExtractOdtSearchText(filePath);

            if(text is null)
                return Task.FromResult<SearchTextExtractionResult?>(null);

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
}
