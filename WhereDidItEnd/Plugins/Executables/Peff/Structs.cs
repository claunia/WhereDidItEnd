namespace WhereDidItEnd.Plugins.Executables.Peff;

public sealed record PeffContainerHeader
(
    string Architecture,
    uint   FormatVersion,
    uint   DateTimeStamp,
    uint   OldDefinitionVersion,
    uint   OldImplementationVersion,
    uint   CurrentVersion,
    ushort SectionCount,
    ushort InstantiatedSectionCount,
    uint   Reserved
);

public sealed record PeffSection
(
    int             Index,
    string?         Name,
    uint            DefaultAddress,
    uint            TotalLength,
    uint            UnpackedLength,
    uint            ContainerLength,
    uint            ContainerOffset,
    PeffSectionKind Kind,
    PeffShareKind   ShareKind,
    byte            Alignment,
    byte            Reserved
);

public sealed record PeffImportedLibrary
(
    string Name,
    uint   OldImplementationVersion,
    uint   CurrentVersion,
    uint   ImportedSymbolCount,
    uint   FirstImportedSymbol,
    bool   Weak,
    bool   InitializeBefore
);

public sealed record PeffImportedSymbol
    (int Index, string Name, PeffSymbolClass SymbolClass, bool Weak, string? Library);

public sealed record PeffExportHashSlot(int Index, uint SymbolCount, uint FirstKeyIndex);

public sealed record PeffExportedSymbol
    (int Index, string Name, PeffSymbolClass SymbolClass, uint SymbolValue, short SectionIndex, uint HashWord);

public sealed record PeffRelocationHeader
    (int Index, ushort SectionIndex, uint RelocationChunkCount, uint FirstRelocationOffset);

public sealed record PeffOverlay(long Offset, long Size);

public sealed record PeffLoaderInfo
(
    int                                 MainSection,
    uint                                MainOffset,
    int                                 InitSection,
    uint                                InitOffset,
    int                                 TermSection,
    uint                                TermOffset,
    IReadOnlyList<PeffImportedLibrary>  ImportedLibraries,
    IReadOnlyList<PeffImportedSymbol>   ImportedSymbols,
    IReadOnlyList<PeffRelocationHeader> RelocationHeaders,
    IReadOnlyList<ushort>               RelocationChunks,
    IReadOnlyList<string>               LoaderStrings,
    IReadOnlyList<PeffExportHashSlot>   ExportHashSlots,
    IReadOnlyList<PeffExportedSymbol>   ExportedSymbols
);