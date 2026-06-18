using System.ComponentModel.DataAnnotations;

namespace WhereDidItEnd.Database.Models;

public sealed class FileSearchText
{
    [Key]
    public long FileId { get; set; }

    public string Text { get; set; } = string.Empty;

    public int CharacterCount { get; set; }

    public DateTime ExtractedAtUtc { get; set; }

    [MaxLength(36)]
    public string ExtractorPluginId { get; set; } = string.Empty;

    public bool WasTruncated { get; set; }

    public File File { get; set; } = null!;
}
