namespace WhereDidItEnd.Plugins.Executables.MachO;

public sealed record MachOOverlay(long Offset, long Size);

public sealed record MachOSection
(
    string SegmentName,
    string SectionName,
    ulong  Address,
    ulong  Size,
    uint   Offset,
    uint   Alignment,
    uint   RelocationOffset,
    uint   RelocationCount,
    uint   Flags,
    uint   Reserved1,
    uint   Reserved2,
    uint   Reserved3
);

public sealed record MachOSegment
(
    string                 Name,
    ulong                  VmAddress,
    ulong                  VmSize,
    ulong                  FileOffset,
    ulong                  FileSize,
    uint                   MaximumProtection,
    uint                   InitialProtection,
    uint                   Flags,
    IReadOnlyList<MachOSection> Sections
);

public sealed record MachOSlice
(
    int                    Index,
    string                 Kind,
    bool                   Is64Bit,
    uint                   CpuType,
    int                    CpuSubtype,
    WhereDidItEnd.Plugins.Executables.Shared.Architecture Architecture,
    string                 ArchitectureName,
    MachOFileType          FileType,
    string                 FileTypeDescription,
    ulong                  EntryPoint,
    uint                   Flags,
    string?                OperatingSystem,
    string?                DynamicLinker,
    string?                InstallName,
    string?                MinimumVersion,
    string?                SDKVersion,
    IReadOnlyList<string>   Libraries,
    IReadOnlyList<MachOSegment> Segments,
    IReadOnlyList<string>   Strings,
    IReadOnlyList<string>   Imports,
    IReadOnlyList<string>   Exports,
    IReadOnlyList<MachOOverlay> Overlays
);

public sealed record MachOUniversalSlice
(
    string                 ArchitectureName,
    uint                   CpuType,
    int                    CpuSubtype,
    uint                   Offset,
    uint                   Size,
    uint                   Alignment,
    MachOSlice             Slice
);
