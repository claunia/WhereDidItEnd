using System.Text.RegularExpressions;

namespace WhereDidItEnd.Plugins.Magic;

/// <summary>
///     Represents a single parsed magic database entry (one test line and its continuations).
/// </summary>
public sealed class MagicEntry
{
    /// <summary>
    ///     Cached compiled regex (lazy-initialized). Only for Regex type kinds.
    /// </summary>
    [NonSerialized]
    public Regex? CompiledRegex;
    public int Level { get; set; }

    public MagicOffset Offset { get; set; } = new(MagicOffsetKind.Absolute, 0);

    public MagicType Type { get; set; } = new(MagicTypeKind.Default);

    public MagicOperator Operator { get; set; } = MagicOperator.Equal;

    /// <summary>
    ///     The raw comparison value as a string. Used for der and fallback parsing.
    /// </summary>
    public string? OperatorRawValue { get; set; }

    /// <summary>
    ///     Parsed comparison bytes for string/search/regex/pstring/guid/der types.
    ///     For string types: decoded UTF-8/Latin1 bytes of the pattern.
    ///     For guid: 16 bytes of the GUID value.
    ///     For der: not used directly (OperatorRawValue is parsed at eval time).
    ///     For regex: the pattern as UTF8 bytes.
    /// </summary>
    public byte[]? ComparisonBytes { get; set; }

    /// <summary>
    ///     Parsed comparison value for numeric/date/float/double types.
    ///     For numeric: the integer comparison value.
    ///     For date variants: Unix epoch seconds.
    ///     For float/double: stored in ComparisonFloat instead.
    /// </summary>
    public long? ComparisonNumeric { get; set; }

    /// <summary>
    ///     Parsed comparison value for float/double types.
    /// </summary>
    public double? ComparisonFloat { get; set; }

    /// <summary>
    ///     For regex entries: the pattern as a string (for compilation).
    ///     Also stored as ComparisonBytes for strength calculation.
    /// </summary>
    public string? RegexPattern { get; set; }

    public string MessageTemplate { get; set; } = string.Empty;

    public List<MagicEntry> Children { get; } = [];

    public string?        MimeType   { get; set; }
    public List<string>?  Extensions { get; set; }
    public MagicStrength? Strength   { get; set; }

    public string?     NameDefinition { get; set; } // Non-null if Type.Kind == Name
    public string?     UseTarget      { get; set; } // Non-null if Type.Kind == Use
    public MagicEntry? ResolvedUse    { get; set; } // Cached resolved subroutine

    /// <summary>
    ///     True if Type.Kind == Use and UseTarget had a leading '^'/'\^' (e.g. "use \^elf-le"):
    ///     the named subroutine, and everything it in turn uses/indirects into, is evaluated
    ///     with all big/little-endian numeric and date types swapped.
    /// </summary>
    public bool UseFlipEndian { get; set; }

    public string SourceFile { get; set; } = string.Empty;
    public int    LineNumber { get; set; }
}