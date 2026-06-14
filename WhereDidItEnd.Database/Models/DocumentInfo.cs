using System.ComponentModel.DataAnnotations;

namespace WhereDidItEnd.Database.Models;

/// <summary>
///     Marker row identifying this SQLite database as a WhereDidItEnd document.
/// </summary>
public sealed class DocumentInfo
{
    [Key]
    public int Id { get; set; }

    /// <summary>Constant identifier for WhereDidItEnd documents.</summary>
    [MaxLength(64)]
    public string ApplicationId { get; set; } = string.Empty;

    /// <summary>When this document was created.</summary>
    public DateTime CreatedAt { get; set; }
}