using System.ComponentModel.DataAnnotations;

namespace WhereDidItEnd.Database.Models;

/// <summary>
///     This holds the information about a volume containing files.
/// </summary>
public sealed class Volume
{
    [Key]
    public int Id { get; set; }
    [StringLength(255)]
    public string Name { get; set; } = string.Empty;
    [StringLength(4096)]
    public string LastMountPoint { get; set; } = string.Empty;
    [StringLength(128)]
    public string? SerialNumber { get;   set; }
    public DateTime   LastScanned { get; set; }
    public byte[]?    Icon        { get; set; }
    public VolumeType Type        { get; set; }
    public string?    Description { get; set; }
    public string?    Location    { get; set; }

    public ICollection<FileNode> FileNodes { get; set; } = [];
    public ICollection<FolderIcon> FolderIcons { get; set; } = [];
}
