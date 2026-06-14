using WhereDidItEnd.Services;

namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Represents a parsed magic database — a collection of top-level rules and named subroutines.
/// </summary>
public sealed class MagicDatabase
{
    private MagicDatabase(IReadOnlyList<MagicEntry>               topLevelRules,
                          IReadOnlyDictionary<string, MagicEntry> namedSubroutines)
    {
        TopLevelRules    = topLevelRules;
        NamedSubroutines = namedSubroutines;
    }

    public IReadOnlyList<MagicEntry>               TopLevelRules    { get; }
    public IReadOnlyDictionary<string, MagicEntry> NamedSubroutines { get; }

    /// <summary>
    ///     Creates an empty database (used as a fallback when no magic files are available).
    /// </summary>
    public static MagicDatabase Empty => new(Array.Empty<MagicEntry>(), new Dictionary<string, MagicEntry>());

    /// <summary>
    ///     Loads and parses all magic files from the Magdir directory.
    ///     (Phase 1 task: implement full parsing; Phase 0 returns empty.)
    /// </summary>
    public static MagicDatabase LoadFromMagdir(string directory, FileLogger logger)
    {
        try
        {
            if(!Directory.Exists(directory))
            {
                logger.Log($"Magdir directory not found: {directory}");

                return Empty;
            }

            // TODO: Phase 1 — implement MagicFileParser and full loading
            // For now, return empty to validate the plumbing
            logger.Log("MagicDatabase.LoadFromMagdir: placeholder (parsing not yet implemented)");

            return Empty;
        }
        catch(Exception ex)
        {
            logger.LogException("MagicDatabase.LoadFromMagdir", ex);

            return Empty;
        }
    }
}