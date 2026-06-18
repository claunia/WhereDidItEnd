using System.ComponentModel.DataAnnotations;

namespace WhereDidItEnd.Database.Models;

/// <summary>
///     Identifies the file contents.
/// </summary>
public class File
{
    [Key]
    public long Id { get; set; }
    /// <summary>
    ///     File contents unique XXH128 hash
    /// </summary>
    [MaxLength(128 / 8)]
    public byte[] Hash { get;           set; }
    /// <summary>
    ///     Size in bytes
    /// </summary>
    public ulong    Size         { get; set; }
    /// <summary>
    ///     File 1024x1024 thumbnail
    /// </summary>
    public byte[]?  Thumbnail    { get; set; }
    /// <summary>
    ///     File 256x256 icon
    /// </summary>
    public byte[]?  Icon         { get; set; }
    /// <summary>
    ///     File type, human words
    /// </summary>
    public string   Type         { get; set; } = string.Empty;
    /// <summary>
    ///     File's MIME type
    /// </summary>
    public string   MimeType     { get; set; } = string.Empty;
    /// <summary>
    ///     Plugin-provided information about the file
    /// </summary>
    public string?  Information  { get; set; }
    /// <summary>
    ///     Have we scanned the file for malware?
    /// </summary>
    public bool     VirusScanned { get; set; }
    /// <summary>
    ///     If so, what was the name of the virus?
    /// </summary>
    public string?  VirusName    { get; set; }
    /// <summary>
    ///     File EXIF information if present
    /// </summary>
    public EXIF?    EXIF         { get; set; }
    /// <summary>
    ///     When we first encountered this file content hash
    /// </summary>
    public DateTime FirstSeenAt  { get; set; } = DateTime.UtcNow;
    /// <summary>
    ///     Search text extraction status for this file content
    /// </summary>
    public SearchTextState SearchTextState { get; set; } = SearchTextState.Unknown;

    public FileSearchText?       SearchText { get; set; }
    public ICollection<FileNode> FileNodes  { get; set; } = [];
}
