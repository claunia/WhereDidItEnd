namespace WhereDidItEnd.Plugins.Magic;

[Flags]
public enum StringFlags
{
    None                 = 0,
    CaseInsensitive      = 1,
    CompactBlank         = 2, // /b
    CompactOptionalBlank = 4, // /B
    TrimSpaces           = 8  // /T
}

public enum MagicTypeKind
{
    // Numeric types
    Byte,
    Short,
    Long,
    Quad,

    // Floating point
    Float,
    Double,

    // String types
    String,
    PString,
    String16,
    Search,
    Regex,

    // Date/time
    Date,
    LDate,
    QDate,
    QLDate,
    QWDate,
    MsDosDate,
    MsDosTime,

    // Other types
    Guid,
    Der,
    Indirect,

    /// <summary>
    ///     The "offset" pseudo-type: compares the current absolute file offset of
    ///     this entry (optionally masked/modulo'd) against the operand, without
    ///     reading any bytes from the file.
    /// </summary>
    Offset,

    // Special keywords
    Name,    // For name definitions (subroutine definition)
    Use,     // For use references (call subroutine)
    Default, // For default keyword (fallback if no sibling matched)
    Clear,   // For clear keyword (reset sibling match flag)

    // Fallback
    Unknown // Unrecognized/unsupported type
}

/// <summary>
///     Represents the type specification in a magic entry.
///     Supports the full libmagic type set needed for 357 Magdir files.
/// </summary>
public sealed record MagicType
(
    MagicTypeKind Kind,
    bool          Unsigned = false,
    MagicEndian   Endian = MagicEndian.Native,
    ulong?        Mask = null,
    StringFlags   StringFlags = StringFlags.None,
    int?          SearchRange = null,
    char          PstringLengthKind = 'b', // b (1-byte), H (2-byte), L (4-byte), J (4-byte jump)
    string?       RegexFlags = null,
    long?         NumericDivisor = null, // numeric type suffix /N: value is divided by N before comparison/formatting
    long?         NumericModulo = null, // numeric type suffix %N: value modulo N before comparison/formatting
    long          TypeAdjustment = 0 // Type-level offset adjustment (e.g. byte+2 means +2 to the base offset)
) // Raw flags string from /flags suffix
{
    /// <summary>
    ///     Size in bytes for fixed-size types. Returns 0 for variable-size types (string, search, regex, pstring).
    /// </summary>
    public int SizeBytes => Kind switch
                            {
                                MagicTypeKind.Byte      => 1,
                                MagicTypeKind.Short     => 2,
                                MagicTypeKind.Long      => 4,
                                MagicTypeKind.Quad      => 8,
                                MagicTypeKind.Float     => 4,
                                MagicTypeKind.Double    => 8,
                                MagicTypeKind.Date      => 4,
                                MagicTypeKind.LDate     => 4,
                                MagicTypeKind.QDate     => 8,
                                MagicTypeKind.QLDate    => 8,
                                MagicTypeKind.QWDate    => 4,
                                MagicTypeKind.MsDosDate => 2,
                                MagicTypeKind.MsDosTime => 2,
                                MagicTypeKind.Guid      => 16,

                                // Variable-size types return 0
                                _ => 0
                            };
}