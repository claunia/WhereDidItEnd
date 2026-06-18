using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace WhereDidItEnd.Plugins.OfficeOpenXml;

internal enum OfficeOpenXmlDocumentType
{
    Unknown = 0,
    Docx,
    Xlsx,
    Pptx
}

internal sealed class OfficeOpenXmlAnalysisResult
{
    public bool Identified { get; init; }
    public OfficeOpenXmlDocumentType DocumentType { get; init; }
    public string Type { get; init; } = string.Empty;
    public string MimeType { get; init; } = string.Empty;
    public string? Information { get; init; }
}

internal sealed class OfficeOpenXmlMetadata
{
    public string? Title { get; set; }
    public string? Subject { get; set; }
    public string? Author { get; set; }
    public string? Keywords { get; set; }
    public string? Comments { get; set; }
    public string? LastModifiedBy { get; set; }
    public string? Revision { get; set; }
    public string? Category { get; set; }
    public string? Language { get; set; }
    public DateTime? CreatedUtc { get; set; }
    public DateTime? ModifiedUtc { get; set; }
    public string? Application { get; set; }
    public string? Company { get; set; }
    public string? Manager { get; set; }
    public string? Template { get; set; }

    public string BuildInformation(IEnumerable<string> extraEntries)
    {
        var parts = new List<string>();

        Add(parts, "Title", Title);
        Add(parts, "Subject", Subject);
        Add(parts, "Author", Author);
        Add(parts, "Keywords", Keywords);
        Add(parts, "Comments", Comments);
        Add(parts, "Last Modified By", LastModifiedBy);
        Add(parts, "Revision", Revision);
        Add(parts, "Category", Category);
        Add(parts, "Language", Language);
        Add(parts, "Created", CreatedUtc?.ToString("u"));
        Add(parts, "Modified", ModifiedUtc?.ToString("u"));
        Add(parts, "Application", Application);
        Add(parts, "Company", Company);
        Add(parts, "Manager", Manager);
        Add(parts, "Template", Template);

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

internal static class OfficeOpenXmlParser
{
    private const string WordMainContentType =
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml";
    private const string SpreadsheetMainContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml";
    private const string PresentationMainContentType =
        "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml";

    private static readonly XNamespace ContentTypesNs = "http://schemas.openxmlformats.org/package/2006/content-types";
    private static readonly XNamespace CoreNs = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
    private static readonly XNamespace DcNs = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace DcTermsNs = "http://purl.org/dc/terms/";
    private static readonly XNamespace ExtendedPropsNs =
        "http://schemas.openxmlformats.org/officeDocument/2006/extended-properties";
    private static readonly XNamespace VtNs = "http://schemas.openxmlformats.org/officeDocument/2006/docPropsVTypes";
    private static readonly XNamespace WordNs = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace DrawingNs = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace SpreadsheetNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace PresentationNs = "http://schemas.openxmlformats.org/presentationml/2006/main";
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

    public static OfficeOpenXmlAnalysisResult? Analyze(string filePath)
    {
        using ZipArchive? archive = OpenArchive(filePath);

        if(archive is null)
            return null;

        OfficeOpenXmlDocumentType documentType = DetectDocumentType(archive);

        if(documentType == OfficeOpenXmlDocumentType.Unknown)
            return null;

        OfficeOpenXmlMetadata metadata = ReadMetadata(archive);
        string information = documentType switch
        {
            OfficeOpenXmlDocumentType.Docx => metadata.BuildInformation(BuildDocxEntries(archive)),
            OfficeOpenXmlDocumentType.Xlsx => metadata.BuildInformation(BuildXlsxEntries(archive)),
            OfficeOpenXmlDocumentType.Pptx => metadata.BuildInformation(BuildPptxEntries(archive)),
            _                             => metadata.BuildInformation([])
        };

        return documentType switch
        {
            OfficeOpenXmlDocumentType.Docx => new OfficeOpenXmlAnalysisResult
            {
                Identified   = true,
                DocumentType = documentType,
                Type         = "Word Document (OOXML)",
                MimeType     = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                Information  = information
            },
            OfficeOpenXmlDocumentType.Xlsx => new OfficeOpenXmlAnalysisResult
            {
                Identified   = true,
                DocumentType = documentType,
                Type         = "Excel Workbook (OOXML)",
                MimeType     = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                Information  = information
            },
            OfficeOpenXmlDocumentType.Pptx => new OfficeOpenXmlAnalysisResult
            {
                Identified   = true,
                DocumentType = documentType,
                Type         = "PowerPoint Presentation (OOXML)",
                MimeType     = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
                Information  = information
            },
            _ => null
        };
    }

    public static string? ExtractDocxSearchText(string filePath)
    {
        using ZipArchive? archive = OpenArchive(filePath);

        if(archive is null || DetectDocumentType(archive) != OfficeOpenXmlDocumentType.Docx)
            return null;

        var parts = new List<string>();

        AddPartText(parts, archive.GetEntry("word/document.xml"));

        foreach(ZipArchiveEntry entry in archive.Entries
                                                .Where(static entry =>
                                                           entry.FullName.StartsWith("word/header",
                                                               StringComparison.OrdinalIgnoreCase) &&
                                                           entry.FullName.EndsWith(".xml",
                                                               StringComparison.OrdinalIgnoreCase))
                                                .OrderBy(static entry => entry.FullName, StringComparer.OrdinalIgnoreCase))
            AddPartText(parts, entry);

        foreach(ZipArchiveEntry entry in archive.Entries
                                                .Where(static entry =>
                                                           entry.FullName.StartsWith("word/footer",
                                                               StringComparison.OrdinalIgnoreCase) &&
                                                           entry.FullName.EndsWith(".xml",
                                                               StringComparison.OrdinalIgnoreCase))
                                                .OrderBy(static entry => entry.FullName, StringComparer.OrdinalIgnoreCase))
            AddPartText(parts, entry);

        AddPartText(parts, archive.GetEntry("word/footnotes.xml"));
        AddPartText(parts, archive.GetEntry("word/endnotes.xml"));
        AddPartText(parts, archive.GetEntry("word/comments.xml"));

        string text = string.Join(Environment.NewLine + Environment.NewLine,
                                  parts.Where(static part => !string.IsNullOrWhiteSpace(part)));

        return string.IsNullOrWhiteSpace(text) ? string.Empty : text;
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

    private static OfficeOpenXmlDocumentType DetectDocumentType(ZipArchive archive)
    {
        XDocument? contentTypes = ReadXmlEntry(archive, "[Content_Types].xml");

        if(contentTypes?.Root is null)
            return OfficeOpenXmlDocumentType.Unknown;

        string? wordContentType = GetOverrideContentType(contentTypes, "/word/document.xml");

        if(string.Equals(wordContentType, WordMainContentType, StringComparison.Ordinal))
            return OfficeOpenXmlDocumentType.Docx;

        string? spreadsheetContentType = GetOverrideContentType(contentTypes, "/xl/workbook.xml");

        if(string.Equals(spreadsheetContentType, SpreadsheetMainContentType, StringComparison.Ordinal))
            return OfficeOpenXmlDocumentType.Xlsx;

        string? presentationContentType = GetOverrideContentType(contentTypes, "/ppt/presentation.xml");

        if(string.Equals(presentationContentType, PresentationMainContentType, StringComparison.Ordinal))
            return OfficeOpenXmlDocumentType.Pptx;

        return OfficeOpenXmlDocumentType.Unknown;
    }

    private static string? GetOverrideContentType(XDocument contentTypes, string partName)
    {
        return contentTypes.Root?
                           .Elements(ContentTypesNs + "Override")
                           .FirstOrDefault(element =>
                                               string.Equals((string?)element.Attribute("PartName"),
                                                             partName,
                                                             StringComparison.OrdinalIgnoreCase))
                          ?.Attribute("ContentType")
                          ?.Value;
    }

    private static OfficeOpenXmlMetadata ReadMetadata(ZipArchive archive)
    {
        var metadata = new OfficeOpenXmlMetadata();
        XDocument? core = ReadXmlEntry(archive, "docProps/core.xml");
        XDocument? app  = ReadXmlEntry(archive, "docProps/app.xml");

        XElement? coreRoot = core?.Root;

        if(coreRoot is not null)
        {
            metadata.Title          = ReadString(coreRoot, DcNs + "title");
            metadata.Subject        = ReadString(coreRoot, DcNs + "subject");
            metadata.Author         = ReadString(coreRoot, DcNs + "creator");
            metadata.Keywords       = ReadString(coreRoot, CoreNs + "keywords");
            metadata.Comments       = ReadString(coreRoot, DcNs + "description");
            metadata.LastModifiedBy = ReadString(coreRoot, CoreNs + "lastModifiedBy");
            metadata.Revision       = ReadString(coreRoot, CoreNs + "revision");
            metadata.Category       = ReadString(coreRoot, CoreNs + "category");
            metadata.Language       = ReadString(coreRoot, DcNs + "language");
            metadata.CreatedUtc     = ReadDate(coreRoot, DcTermsNs + "created");
            metadata.ModifiedUtc    = ReadDate(coreRoot, DcTermsNs + "modified");
        }

        XElement? appRoot = app?.Root;

        if(appRoot is not null)
        {
            metadata.Application = ReadString(appRoot, ExtendedPropsNs + "Application");
            metadata.Company     = ReadString(appRoot, ExtendedPropsNs + "Company");
            metadata.Manager     = ReadString(appRoot, ExtendedPropsNs + "Manager");
            metadata.Template    = ReadString(appRoot, ExtendedPropsNs + "Template");
        }

        return metadata;
    }

    private static IEnumerable<string> BuildDocxEntries(ZipArchive archive)
    {
        XDocument? app = ReadXmlEntry(archive, "docProps/app.xml");
        int? pages = ReadInt(app?.Root, ExtendedPropsNs + "Pages");
        int? words = ReadInt(app?.Root, ExtendedPropsNs + "Words");
        int? characters = ReadInt(app?.Root, ExtendedPropsNs + "Characters");

        yield return FormatEntry("Pages", pages);
        yield return FormatEntry("Words", words);
        yield return FormatEntry("Characters", characters);
        yield return $"Headers: {CountEntries(archive, "word/header")} present";
        yield return $"Footers: {CountEntries(archive, "word/footer")} present";
        yield return $"Comments Part: {(archive.GetEntry("word/comments.xml") is not null ? "present" : "absent")}";
        yield return $"Footnotes Part: {(archive.GetEntry("word/footnotes.xml") is not null ? "present" : "absent")}";
        yield return $"Endnotes Part: {(archive.GetEntry("word/endnotes.xml") is not null ? "present" : "absent")}";
    }

    private static IEnumerable<string> BuildXlsxEntries(ZipArchive archive)
    {
        XDocument? workbook = ReadXmlEntry(archive, "xl/workbook.xml");
        XElement? sheetsElement = workbook?.Root?.Element(SpreadsheetNs + "sheets");
        List<XElement> sheets = sheetsElement?.Elements(SpreadsheetNs + "sheet").ToList() ?? [];
        int hiddenCount = sheets.Count(sheet =>
                                           string.Equals((string?)sheet.Attribute("state"),
                                                         "hidden",
                                                         StringComparison.OrdinalIgnoreCase) ||
                                           string.Equals((string?)sheet.Attribute("state"),
                                                         "veryHidden",
                                                         StringComparison.OrdinalIgnoreCase));
        int definedNamesCount = workbook?.Root?.Element(SpreadsheetNs + "definedNames")
                                   ?.Elements(SpreadsheetNs + "definedName")
                                   .Count() ?? 0;

        yield return $"Worksheets: {sheets.Count}";
        yield return $"Hidden Worksheets: {hiddenCount}";
        yield return $"Defined Names: {definedNamesCount}";

        string[]? titles = ReadVectorStrings(ReadXmlEntry(archive, "docProps/app.xml")?.Root,
                                             ExtendedPropsNs + "TitlesOfParts");

        if(titles is {Length: > 0})
            yield return $"Sheet Names: {string.Join(", ", titles)}";
    }

    private static IEnumerable<string> BuildPptxEntries(ZipArchive archive)
    {
        XDocument? presentation = ReadXmlEntry(archive, "ppt/presentation.xml");
        XElement? slideList = presentation?.Root?.Element(PresentationNs + "sldIdLst");
        int slideCount = slideList?.Elements(PresentationNs + "sldId").Count() ?? 0;
        int notesCount = archive.Entries.Count(static entry =>
                                                   entry.FullName.StartsWith("ppt/notesSlides/notesSlide",
                                                       StringComparison.OrdinalIgnoreCase) &&
                                                   entry.FullName.EndsWith(".xml",
                                                       StringComparison.OrdinalIgnoreCase));

        yield return $"Slides: {slideCount}";
        yield return $"Notes Slides: {notesCount}";

        XElement? slideSize = presentation?.Root?.Element(PresentationNs + "sldSz");

        if(slideSize is not null &&
           long.TryParse((string?)slideSize.Attribute("cx"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long cx) &&
           long.TryParse((string?)slideSize.Attribute("cy"), NumberStyles.Integer, CultureInfo.InvariantCulture, out long cy))
            yield return $"Slide Size: {cx / 914400d:F2} x {cy / 914400d:F2} in";
    }

    private static string? FormatEntry(string label, int? value) => value.HasValue ? $"{label}: {value.Value}" : null;

    private static int CountEntries(ZipArchive archive, string prefix) =>
        archive.Entries.Count(entry => entry.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                                      entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase));

    private static void AddPartText(ICollection<string> parts, ZipArchiveEntry? entry)
    {
        XDocument? document = ReadXmlEntry(entry);

        if(document?.Root is null)
            return;

        string partText = ExtractTextFromPart(document.Root);

        if(!string.IsNullOrWhiteSpace(partText))
            parts.Add(partText);
    }

    private static string ExtractTextFromPart(XElement root)
    {
        var blocks = new List<string>();

        foreach(XElement paragraph in root.Descendants().Where(static element => element.Name == WordNs + "p"))
        {
            string paragraphText = ExtractBlockText(paragraph);

            if(!string.IsNullOrWhiteSpace(paragraphText))
                blocks.Add(paragraphText);
        }

        foreach(XElement paragraph in root.Descendants().Where(element =>
                                                                   element.Name == DrawingNs + "p" &&
                                                                   !element.Ancestors().Any(static ancestor =>
                                                                       ancestor.Name == WordNs + "p")))
        {
            string paragraphText = ExtractBlockText(paragraph);

            if(!string.IsNullOrWhiteSpace(paragraphText))
                blocks.Add(paragraphText);
        }

        return string.Join(Environment.NewLine, blocks);
    }

    private static string ExtractBlockText(XElement block)
    {
        IEnumerable<string> fragments = block.Descendants()
                                             .Where(IsVisibleTextElement)
                                             .Select(static element => element.Value);
        string combined = string.Concat(fragments).Replace('\u00A0', ' ');

        return WhitespaceRegex.Replace(combined, " ").Trim();
    }

    private static bool IsVisibleTextElement(XElement element)
    {
        if(element.Name != WordNs + "t" && element.Name != DrawingNs + "t")
            return false;

        return !element.Ancestors().Any(static ancestor =>
                                            ancestor.Name == WordNs + "del" ||
                                            ancestor.Name == WordNs + "moveFrom");
    }

    private static XDocument? ReadXmlEntry(ZipArchive archive, string entryPath) => ReadXmlEntry(archive.GetEntry(entryPath));

    private static XDocument? ReadXmlEntry(ZipArchiveEntry? entry)
    {
        if(entry is null)
            return null;

        try
        {
            using Stream stream = entry.Open();

            return XDocument.Load(stream, LoadOptions.None);
        }
        catch
        {
            return null;
        }
    }

    private static string? ReadString(XElement? parent, XName name)
    {
        string? value = parent?.Element(name)?.Value;

        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static int? ReadInt(XElement? parent, XName name)
    {
        string? value = ReadString(parent, name);

        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : null;
    }

    private static DateTime? ReadDate(XElement? parent, XName name)
    {
        string? value = ReadString(parent, name);

        return DateTime.TryParse(value,
                                 CultureInfo.InvariantCulture,
                                 DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                                 out DateTime parsed)
                   ? parsed
                   : null;
    }

    private static string[]? ReadVectorStrings(XElement? parent, XName name)
    {
        XElement? vector = parent?.Element(name)?.Element(VtNs + "vector");

        if(vector is null)
            return null;

        return vector.Elements()
                     .Select(element => element.Value.Trim())
                     .Where(static value => !string.IsNullOrWhiteSpace(value))
                     .ToArray();
    }
}

/// <summary>
///     Detects Office Open XML files and extracts metadata and DOCX search text
///     without requiring external processes.
/// </summary>
public sealed class OfficeOpenXmlPlugin : IPlugin, ISearchTextPlugin
{
    public string Name => "Office Open XML Plugin";

    public Guid UniqueId => new("9f7dbf1c-6594-4b9d-b0b3-ef9d8744e7ec");

    public Task<PluginAnalysisResult?> AnalyzeAsync(string filePath, CancellationToken cancellationToken)
    {
        try
        {
            OfficeOpenXmlAnalysisResult? result = OfficeOpenXmlParser.Analyze(filePath);

            if(result is null || !result.Identified)
                return Task.FromResult<PluginAnalysisResult?>(null);

            return Task.FromResult<PluginAnalysisResult?>(new PluginAnalysisResult(true,
                                                                                   null,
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
            OfficeOpenXmlAnalysisResult? analysis = OfficeOpenXmlParser.Analyze(filePath);

            if(analysis is null || analysis.DocumentType != OfficeOpenXmlDocumentType.Docx)
                return Task.FromResult<SearchTextExtractionResult?>(null);

            string? text = OfficeOpenXmlParser.ExtractDocxSearchText(filePath);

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
