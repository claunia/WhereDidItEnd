namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Represents a single parsed magic database entry (test line).
/// </summary>
public sealed class MagicEntry
{
    public int Level { get; set; }

    public List<MagicEntry> Children { get; } = [];
}