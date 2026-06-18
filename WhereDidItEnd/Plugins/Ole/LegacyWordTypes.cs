namespace WhereDidItEnd.Plugins.Ole;

internal enum LegacyWordFormat
{
    Unknown = 0,
    OleWord,
    DosWord,
    MacWord,
    GenericOle
}

internal sealed class LegacyWordMetadata
{
    public string? Title { get; set; }
    public string? Subject { get; set; }
    public string? Author { get; set; }
    public string? Keywords { get; set; }
    public string? Comments { get; set; }
    public string? Template { get; set; }
    public string? LastAuthor { get; set; }
    public string? ApplicationName { get; set; }
    public string? Revision { get; set; }
    public string? Company { get; set; }
    public string? Manager { get; set; }
    public string? Category { get; set; }
    public int? PageCount { get; set; }
    public int? WordCount { get; set; }
    public int? CharacterCount { get; set; }
    public DateTime? CreatedUtc { get; set; }
    public DateTime? LastSavedUtc { get; set; }

    public string BuildInformation()
    {
        var parts = new List<string>();

        Add(parts, "Title", Title);
        Add(parts, "Subject", Subject);
        Add(parts, "Author", Author);
        Add(parts, "Keywords", Keywords);
        Add(parts, "Comments", Comments);
        Add(parts, "Template", Template);
        Add(parts, "Last Saved By", LastAuthor);
        Add(parts, "Name of Creating Application", ApplicationName);
        Add(parts, "Revision Number", Revision);
        Add(parts, "Company", Company);
        Add(parts, "Manager", Manager);
        Add(parts, "Category", Category);
        Add(parts, "Pages", PageCount);
        Add(parts, "Words", WordCount);
        Add(parts, "Characters", CharacterCount);
        Add(parts, "Created", CreatedUtc?.ToString("u"));
        Add(parts, "Last Saved", LastSavedUtc?.ToString("u"));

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

internal sealed class LegacyWordParseResult
{
    public bool Identified { get; init; }
    public bool SupportsSearchText { get; init; }
    public LegacyWordFormat Format { get; init; }
    public string Type { get; init; } = "Word Document";
    public string MimeType { get; init; } = "application/msword";
    public string? Text { get; init; }
    public bool WasTruncated { get; init; }
    public LegacyWordMetadata Metadata { get; init; } = new();
}
