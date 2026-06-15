namespace WhereDidItEnd.Plugins.Magic;

public enum MagicOffsetKind
{
    Absolute,
    Indirect,
    RelativeToPreviousMatch,

    /// <summary>
    ///     "&amp;(...)" - an indirect offset whose resolved value is added to where the
    ///     previous match in this chain finished (the outer '&amp;').
    /// </summary>
    RelativeIndirect
}

public enum MagicEndian
{
    Native,
    Big,
    Little,
    Me // middle-endian (byte-swapped pairs for 32-bit)
}

/// <summary>
///     Represents an offset specification in a magic entry.
/// </summary>
public sealed record MagicOffset(MagicOffsetKind Kind, long Value)
{
    public MagicEndian IndirectEndian     { get; init; } = MagicEndian.Native;
    public char?       IndirectSizeChar   { get; init; } // b/s/l/q/B/S/L/Q for indirect offsets
    public long        IndirectAdjustment { get; init; } // operand for IndirectOperator
    public char        IndirectOperator   { get; init; } = '+'; // +,-,*,/,%,&,|,^ applied to the read pointer value

    /// <summary>
    ///     For Indirect/RelativeIndirect: when true, the inner base offset (the "x" in
    ///     "(x.s...)") had its own leading '&amp;' - the pointer-read position is relative
    ///     to where the previous match finished, not to the current base offset.
    /// </summary>
    public bool IndirectPointerPositionRelative { get; init; }
}