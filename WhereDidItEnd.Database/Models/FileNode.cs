using System.ComponentModel.DataAnnotations;

namespace WhereDidItEnd.Database.Models;

/// <summary>
///     Identifies a file in a volume.
/// </summary>
public class FileNode
{
    [Key]
    public long Id { get;                       set; }
    /// <summary>Volume this file was present on when it was scanned.</summary>
    public int            VolumeId       { get; set; }
    /// <summary>File contents ID</summary>
    public long           FileId         { get; set; }
    /// <summary>Filename, path stripped.</summary>
    public string         Filename       { get; set; } = string.Empty;
    /// <summary>Path. Directory separators always use forward slashes.</summary>
    public string         Path           { get; set; } = string.Empty;
    /// <summary> Size in bytes </summary>
    public ulong          Size           { get; set; }
    /// <summary>
    ///     Time of last access
    /// </summary>
    public DateTime?      LastAccessed   { get; set; }
    /// <summary>
    ///     Time of last modification to file contents
    /// </summary>
    public DateTime?      LastModified   { get; set; }
    /// <summary>
    ///     Time of file creation
    /// </summary>
    public DateTime?      Created        { get; set; }
    /// <summary>
    ///     Last time the file was backed up
    /// </summary>
    public DateTime?      BackedUp       { get; set; }
    /// <summary>
    ///     Last time file inode or attributes were changed
    /// </summary>
    public DateTime?      LastChanged    { get; set; }
    /// <summary>
    ///     File's group ID
    /// </summary>
    public uint?          Gid            { get; set; }
    /// <summary>
    ///     File's owner ID
    /// </summary>
    public uint?          Uid            { get; set; }
    /// <summary>
    ///     File's permissions
    /// </summary>
    public UnixFileMode   Mode           { get; set; }
    /// <summary>
    ///     File's attributes
    /// </summary>
    public FileAttributes Attributes     { get; set; }
    /// <summary>
    ///     File device major number
    /// </summary>
    public uint?          DeviceMajor    { get; set; }
    /// <summary>
    ///     File device minor number
    /// </summary>
    public uint?          DeviceMinor    { get; set; }
    /// <summary>
    ///     File unix attributes
    /// </summary>
    public ulong          UnixAttributes { get; set; }
    /// <summary>
    ///     User introduced comments
    /// </summary>
    public string?        Comments       { get; set; }
    /// <summary>
    ///     When we first scanned this file
    /// </summary>
    public DateTime       DateAdded      { get; set; } = DateTime.UtcNow;

    public virtual Volume                   Volume       { get; set; }
    public virtual File                     File         { get; set; }
    public         ICollection<FileNodeTag> FileNodeTags { get; set; } = [];
}