namespace WhereDidItEnd.Plugins.Executables.Hunk;

public sealed record HunkHeader
(
    IReadOnlyList<string>        ResidentLibraries,
    uint                         TableSize,
    uint                         FirstHunk,
    uint                         LastHunk,
    IReadOnlyList<HunkSizeEntry> Sizes
);

public sealed record HunkSizeEntry
(
    uint            Index,
    uint            RawValue,
    uint            SizeLongwords,
    long            SizeBytes,
    HunkMemoryFlags MemoryFlags,
    uint?           ExplicitMemoryFlags
);

public sealed record HunkSegment
    (uint HunkIndex, HunkSegmentKind Kind, long Offset, long FileSize, long MemorySize, HunkMemoryFlags MemoryFlags);

public sealed record HunkRelocationGroup(uint TargetHunk, IReadOnlyList<uint> Offsets);

public sealed record HunkRelocationBlock(uint SourceHunk, HunkKind Kind, IReadOnlyList<HunkRelocationGroup> Groups);

public sealed record HunkSymbol(uint HunkIndex, string Name, uint Value);

public sealed record HunkDebugBlock(uint HunkIndex, long Offset, long Size);

public sealed record HunkOverlay(long Offset, long Size);

public sealed record HunkUnitName(long Offset, string Name);