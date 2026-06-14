namespace WhereDidItEnd.Database.Models;

/// <summary>
///     Junction table for many-to-many relationship between FileNode and Tag.
/// </summary>
public class FileNodeTag
{
    public long FileNodeId { get; set; }
    public long TagId      { get; set; }

    public virtual FileNode FileNode { get; set; } = null!;
    public virtual Tag      Tag      { get; set; } = null!;
}