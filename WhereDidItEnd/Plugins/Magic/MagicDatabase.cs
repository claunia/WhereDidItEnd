using WhereDidItEnd.Services;

namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Represents a loaded and parsed magic database.
///     Contains top-level rules and named subroutines.
/// </summary>
public sealed class MagicDatabase
{
    public MagicDatabase(IReadOnlyList<MagicEntry>               topLevelRules,
                         IReadOnlyDictionary<string, MagicEntry> namedSubroutines)
    {
        TopLevelRules    = topLevelRules;
        NamedSubroutines = namedSubroutines;
    }

    public IReadOnlyList<MagicEntry>               TopLevelRules    { get; }
    public IReadOnlyDictionary<string, MagicEntry> NamedSubroutines { get; }

    /// <summary>
    ///     Creates an empty database (fallback when no magic files are available).
    /// </summary>
    public static MagicDatabase Empty => new(Array.Empty<MagicEntry>(), new Dictionary<string, MagicEntry>());

    /// <summary>
    ///     Loads and parses all magic files from the Magdir directory.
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

            var allEntries       = new List<MagicEntry>();
            var namedSubroutines = new Dictionary<string, MagicEntry>();
            var topLevelRules    = new List<MagicEntry>();

            // Parse all files in deterministic order
            var files = Directory.GetFiles(directory).OrderBy(f => f, StringComparer.Ordinal).ToList();

            logger.Log($"Loading {files.Count} magic files");

            foreach(string filePath in files)
            {
                try
                {
                    string           fileName = Path.GetFileName(filePath);
                    List<MagicEntry> entries  = MagicFileParser.ParseFile(filePath, fileName);
                    allEntries.AddRange(entries);
                }
                catch(Exception ex)
                {
                    logger.LogException($"MagicDatabase.LoadFromMagdir/{Path.GetFileName(filePath)}", ex);
                }
            }

            // Separate top-level rules from name definitions
            // A level-0 entry with Type.Kind == Name is a subroutine definition, not a top-level rule
            foreach(MagicEntry entry in allEntries)
            {
                if(entry.Level == 0)
                {
                    if(entry.Type.Kind == MagicTypeKind.Name && entry.NameDefinition != null)
                    {
                        // This is a name definition
                        namedSubroutines[entry.NameDefinition] = entry;
                    }
                    else
                    {
                        // This is a top-level rule
                        topLevelRules.Add(entry);
                    }
                }
            }

            // Resolve use references
            ResolveUseReferences(allEntries, namedSubroutines, logger);

            logger.Log($"Loaded {topLevelRules.Count} rules, {namedSubroutines.Count} named subroutines");

            return new MagicDatabase(topLevelRules, namedSubroutines);
        }
        catch(Exception ex)
        {
            logger.LogException("MagicDatabase.LoadFromMagdir", ex);

            return Empty;
        }
    }

    private static void ResolveUseReferences(List<MagicEntry>               allEntries,
                                             Dictionary<string, MagicEntry> namedSubroutines, FileLogger logger)
    {
        // Recursively resolve all use references in the entry tree
        foreach(MagicEntry entry in allEntries) ResolveEntryUses(entry, namedSubroutines, logger);
    }

    private static void ResolveEntryUses(MagicEntry entry, Dictionary<string, MagicEntry> namedSubroutines,
                                         FileLogger logger)
    {
        // If this entry is a use reference, resolve it
        if(entry.Type.Kind == MagicTypeKind.Use && entry.UseTarget != null)
        {
            if(namedSubroutines.TryGetValue(entry.UseTarget, out MagicEntry? target))
                entry.ResolvedUse = target;
            else
                logger.Log($"WARNING: use target '{entry.UseTarget}' not found at {entry.SourceFile}:{entry.LineNumber}");
        }

        // Recursively process children
        foreach(MagicEntry child in entry.Children) ResolveEntryUses(child, namedSubroutines, logger);
    }
}