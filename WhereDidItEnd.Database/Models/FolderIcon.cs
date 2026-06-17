using System.ComponentModel.DataAnnotations;

namespace WhereDidItEnd.Database.Models;

/// <summary>
///     Stores a custom icon discovered for a folder inside a volume.
/// </summary>
public sealed class FolderIcon
{
    [Key]
    public long Id { get; set; }

    public int VolumeId { get; set; }

    [StringLength(4096)]
    public string RelativePath { get; set; } = string.Empty;

    public byte[] Icon { get; set; } = [];

    public Volume Volume { get; set; } = null!;
}
