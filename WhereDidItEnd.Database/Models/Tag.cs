using System.ComponentModel.DataAnnotations;

namespace WhereDidItEnd.Database.Models;

/// <summary>
///     A tag or keyword that can be associated with file nodes.
///     Tag names are deduplicated and case-insensitive.
/// </summary>
public class Tag
{
    [Key]
    public long Id { get; set; }

    /// <summary>
    ///     The tag name. Unique and case-insensitive.
    /// </summary>
    [StringLength(255)]
    public string Name { get; set; } = string.Empty;

    public ICollection<FileNodeTag> FileNodeTags { get; set; } = [];
}