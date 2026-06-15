namespace WhereDidItEnd.Plugins.Magic;

public enum MagicOffsetKind
{
    Absolute,
    Indirect,
    RelativeToPreviousMatch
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
    public long        IndirectAdjustment { get; init; } // +/- adjustment for indirect offsets
    public bool        IsEoffsetRelative  { get; init; } = false; // true for & offsets (relative to end), false for > offsets (relative to start)
}