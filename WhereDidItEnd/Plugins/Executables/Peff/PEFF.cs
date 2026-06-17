using System.Text;
using WhereDidItEnd.Plugins.Executables.Shared;
using Architecture = WhereDidItEnd.Plugins.Executables.Shared.Architecture;

namespace WhereDidItEnd.Plugins.Executables.Peff;

public sealed class PEFF
{
    const uint Tag1                 = 0x4A6F7921;
    const uint Tag2                 = 0x70656666;
    const int  ContainerHeaderSize  = 40;
    const int  SectionHeaderSize    = 28;
    const int  LoaderHeaderSize     = 56;
    const int  ImportedLibrarySize  = 24;
    const int  ImportedSymbolSize   = 4;
    const int  RelocationHeaderSize = 12;
    const int  ExportHashSlotSize   = 4;
    const int  ExportKeySize        = 4;
    const int  ExportedSymbolSize   = 10;

    readonly byte[] data;

    public PEFF(string path) : this(File.ReadAllBytes(path)) {}

    public PEFF(byte[] data)
    {
        this.data = data;
        Initialize();
    }

    public bool                        Recognized      { get; private set; }
    public string                      Type            { get; private set; } = "";
    public PeffContainerHeader?        Header          { get; private set; }
    public IReadOnlyList<Architecture> Architectures   { get; private set; } = [];
    public IReadOnlyList<PeffSection>  Sections        { get; private set; } = [];
    public IReadOnlyList<Segment>      Segments        { get; private set; } = [];
    public PeffLoaderInfo?             Loader          { get; private set; }
    public IReadOnlyList<PeffOverlay>  Overlays        { get; private set; } = [];
    public IReadOnlyList<string>       Strings         { get; private set; } = [];
    public string?                     OperatingSystem { get; private set; }
    public string                      Information     => Info.Build(this);

    void Initialize()
    {
        if(data.Length < ContainerHeaderSize || ReadUInt32(0) != Tag1 || ReadUInt32(4) != Tag2) return;

        string architecture             = ReadFourCc(8);
        ushort sectionCount             = ReadUInt16(32);
        ushort instantiatedSectionCount = ReadUInt16(34);

        long sectionHeadersEnd = ContainerHeaderSize + (long)sectionCount * SectionHeaderSize;

        if(sectionCount == 0 || sectionHeadersEnd > data.Length) return;

        Header = new PeffContainerHeader(architecture,
                                         ReadUInt32(12),
                                         ReadUInt32(16),
                                         ReadUInt32(20),
                                         ReadUInt32(24),
                                         ReadUInt32(28),
                                         sectionCount,
                                         instantiatedSectionCount,
                                         ReadUInt32(36));

        Sections = ReadSections(sectionCount);

        Segments = Sections.Select(s => new Segment
                            {
                                Name   = GetSegmentName(s),
                                Offset = s.ContainerOffset,
                                Size   = s.ContainerLength,
                                Flags  = $"{s.Kind}, {s.ShareKind}, alignment 2^{s.Alignment}"
                            })
                           .ToArray();

        Architectures   = [MapArchitecture(architecture)];
        Loader          = ReadLoader();
        Overlays        = FindOverlays();
        Strings         = ExtractStrings();
        OperatingSystem = DetectOperatingSystem();

        Type       = "Preferred Executable Format (PEFF)";
        Recognized = true;
    }

    IReadOnlyList<PeffSection> ReadSections(ushort sectionCount)
    {
        byte[] rawNames = ReadSectionNameTable(sectionCount);
        var    sections = new PeffSection[sectionCount];

        for(var i = 0; i < sectionCount; i++)
        {
            int offset     = ContainerHeaderSize + i * SectionHeaderSize;
            int nameOffset = ReadInt32(offset);

            sections[i] = new PeffSection(i,
                                          nameOffset >= 0 ? ReadNullTerminated(rawNames, nameOffset) : null,
                                          ReadUInt32(offset + 4),
                                          ReadUInt32(offset + 8),
                                          ReadUInt32(offset + 12),
                                          ReadUInt32(offset + 16),
                                          ReadUInt32(offset + 20),
                                          (PeffSectionKind)data[offset + 24],
                                          (PeffShareKind)data[offset   + 25],
                                          data[offset + 26],
                                          data[offset + 27]);
        }

        return sections;
    }

    byte[] ReadSectionNameTable(ushort sectionCount)
    {
        int  start = ContainerHeaderSize + sectionCount * SectionHeaderSize;
        long end   = SectionsMinContainerOffset(start, sectionCount);

        if(end <= start || end > data.Length) return [];

        var names = new byte[end - start];
        Array.Copy(data, start, names, 0, names.Length);

        return names;
    }

    long SectionsMinContainerOffset(int fallback, ushort sectionCount)
    {
        long min = data.Length;

        for(var i = 0; i < sectionCount; i++)
        {
            int offset = ContainerHeaderSize + i * SectionHeaderSize;

            if(offset + SectionHeaderSize > data.Length) break;

            uint length        = ReadUInt32(offset + 16);
            uint sectionOffset = ReadUInt32(offset + 20);

            if(length > 0 && sectionOffset >= fallback && sectionOffset < min) min = sectionOffset;
        }

        return min == data.Length ? fallback : min;
    }

    PeffLoaderInfo? ReadLoader()
    {
        PeffSection? loaderSection = Sections.FirstOrDefault(s => s.Kind == PeffSectionKind.Loader);

        if(loaderSection == null || loaderSection.ContainerLength < LoaderHeaderSize) return null;

        int baseOffset = CheckedRange(loaderSection.ContainerOffset, loaderSection.ContainerLength)
                             ? (int)loaderSection.ContainerOffset
                             : -1;

        if(baseOffset < 0) return null;

        int  mainSection                 = ReadInt32(baseOffset);
        uint mainOffset                  = ReadUInt32(baseOffset + 4);
        int  initSection                 = ReadInt32(baseOffset  + 8);
        uint initOffset                  = ReadUInt32(baseOffset + 12);
        int  termSection                 = ReadInt32(baseOffset  + 16);
        uint termOffset                  = ReadUInt32(baseOffset + 20);
        uint libraryCount                = ReadUInt32(baseOffset + 24);
        uint importedSymbolCount         = ReadUInt32(baseOffset + 28);
        uint relocationSectionCount      = ReadUInt32(baseOffset + 32);
        uint relocationInstructionOffset = ReadUInt32(baseOffset + 36);
        uint loaderStringsOffset         = ReadUInt32(baseOffset + 40);
        uint exportHashOffset            = ReadUInt32(baseOffset + 44);
        uint exportHashTablePower        = ReadUInt32(baseOffset + 48);
        uint exportedSymbolCount         = ReadUInt32(baseOffset + 52);

        byte[] loaderData  = Slice(baseOffset, (int)loaderSection.ContainerLength);
        byte[] stringTable = loaderStringsOffset < loaderData.Length ? loaderData[(int)loaderStringsOffset..] : [];

        List<PeffImportedLibrary> libraries = ReadImportedLibraries(loaderData, stringTable, libraryCount);

        List<PeffImportedSymbol> imports =
            ReadImportedSymbols(loaderData, stringTable, libraries, libraryCount, importedSymbolCount);

        List<PeffRelocationHeader> relocationHeaders =
            ReadRelocationHeaders(loaderData, libraryCount, importedSymbolCount, relocationSectionCount);

        List<ushort> relocationChunks =
            ReadRelocationChunks(loaderData, relocationInstructionOffset, relocationHeaders);

        List<string>             loaderStrings = ExtractNullTerminatedStrings(stringTable);
        List<PeffExportHashSlot> hashSlots = ReadExportHashSlots(loaderData, exportHashOffset, exportHashTablePower);

        List<PeffExportedSymbol> exports = ReadExportedSymbols(loaderData,
                                                               stringTable,
                                                               exportHashOffset,
                                                               exportHashTablePower,
                                                               exportedSymbolCount);

        return new PeffLoaderInfo(mainSection,
                                  mainOffset,
                                  initSection,
                                  initOffset,
                                  termSection,
                                  termOffset,
                                  libraries,
                                  imports,
                                  relocationHeaders,
                                  relocationChunks,
                                  loaderStrings,
                                  hashSlots,
                                  exports);
    }

    List<PeffImportedLibrary> ReadImportedLibraries(byte[] loaderData, byte[] stringTable, uint libraryCount)
    {
        var libraries = new List<PeffImportedLibrary>();
        int offset    = LoaderHeaderSize;

        for(var i = 0;
            i < libraryCount && offset + ImportedLibrarySize <= loaderData.Length;
            i++, offset += ImportedLibrarySize)
        {
            byte options = loaderData[offset + 20];

            libraries.Add(new PeffImportedLibrary(ReadNullTerminated(stringTable, (int)ReadUInt32(loaderData, offset)),
                                                  ReadUInt32(loaderData, offset + 4),
                                                  ReadUInt32(loaderData, offset + 8),
                                                  ReadUInt32(loaderData, offset + 12),
                                                  ReadUInt32(loaderData, offset + 16),
                                                  (options & 0x40) != 0,
                                                  (options & 0x80) != 0));
        }

        return libraries;
    }

    List<PeffImportedSymbol> ReadImportedSymbols(byte[]                             loaderData, byte[] stringTable,
                                                 IReadOnlyList<PeffImportedLibrary> libraries,  uint   libraryCount,
                                                 uint                               importedSymbolCount)
    {
        var imports = new List<PeffImportedSymbol>();
        int offset  = LoaderHeaderSize + (int)libraryCount * ImportedLibrarySize;

        for(var i = 0;
            i < importedSymbolCount && offset + ImportedSymbolSize <= loaderData.Length;
            i++, offset += ImportedSymbolSize)
        {
            uint classAndName = ReadUInt32(loaderData, offset);
            var  rawClass     = (byte)(classAndName >> 24);

            PeffImportedLibrary? library = libraries.FirstOrDefault(l => i >= l.FirstImportedSymbol &&
                                                                         i <
                                                                         l.FirstImportedSymbol + l.ImportedSymbolCount);

            imports.Add(new PeffImportedSymbol(i,
                                               ReadNullTerminated(stringTable, (int)(classAndName & 0x00FFFFFF)),
                                               (PeffSymbolClass)(rawClass & 0x0F),
                                               (rawClass                  & 0x80) != 0,
                                               library?.Name));
        }

        return imports;
    }

    List<PeffRelocationHeader> ReadRelocationHeaders(byte[] loaderData, uint libraryCount, uint importedSymbolCount,
                                                     uint   relocationSectionCount)
    {
        var headers = new List<PeffRelocationHeader>();

        int offset = LoaderHeaderSize                               +
                     (int)libraryCount        * ImportedLibrarySize +
                     (int)importedSymbolCount * ImportedSymbolSize;

        for(var i = 0;
            i < relocationSectionCount && offset + RelocationHeaderSize <= loaderData.Length;
            i++, offset += RelocationHeaderSize)
        {
            headers.Add(new PeffRelocationHeader(i,
                                                 ReadUInt16(loaderData, offset),
                                                 ReadUInt32(loaderData, offset + 4),
                                                 ReadUInt32(loaderData, offset + 8)));
        }

        return headers;
    }

    List<ushort> ReadRelocationChunks(byte[]                              loaderData, uint relocationInstructionOffset,
                                      IReadOnlyList<PeffRelocationHeader> headers)
    {
        var chunks = new List<ushort>();

        uint chunkCount =
            headers.Aggregate(0u, (max, h) => Math.Max(max, h.FirstRelocationOffset + h.RelocationChunkCount));

        var offset = (int)relocationInstructionOffset;

        for(var i = 0; i < chunkCount && offset + 2 <= loaderData.Length; i++, offset += 2)
            chunks.Add(ReadUInt16(loaderData, offset));

        return chunks;
    }

    List<PeffExportHashSlot> ReadExportHashSlots(byte[] loaderData, uint exportHashOffset, uint exportHashTablePower)
    {
        var slots = new List<PeffExportHashSlot>();

        if(exportHashTablePower >= 31) return slots;

        var offset = (int)exportHashOffset;
        int count  = 1 << (int)exportHashTablePower;

        for(var i = 0; i < count && offset + ExportHashSlotSize <= loaderData.Length; i++, offset += ExportHashSlotSize)
        {
            uint countAndStart = ReadUInt32(loaderData, offset);
            slots.Add(new PeffExportHashSlot(i, countAndStart >> 18, countAndStart & 0x0003FFFF));
        }

        return slots;
    }

    List<PeffExportedSymbol> ReadExportedSymbols(byte[] loaderData,           byte[] stringTable, uint exportHashOffset,
                                                 uint   exportHashTablePower, uint   exportedSymbolCount)
    {
        var exports = new List<PeffExportedSymbol>();

        if(exportHashTablePower >= 31) return exports;

        int hashSlotCount = 1 << (int)exportHashTablePower;
        int keysOffset    = (int)exportHashOffset + hashSlotCount            * ExportHashSlotSize;
        int symbolsOffset = keysOffset            + (int)exportedSymbolCount * ExportKeySize;

        for(var i = 0;
            i < exportedSymbolCount && symbolsOffset + ExportedSymbolSize <= loaderData.Length;
            i++, symbolsOffset += ExportedSymbolSize)
        {
            uint hashWord = keysOffset + ExportKeySize <= loaderData.Length ? ReadUInt32(loaderData, keysOffset) : 0;
            uint classAndName = ReadUInt32(loaderData, symbolsOffset);
            var  rawClass = (byte)(classAndName >> 24);

            exports.Add(new PeffExportedSymbol(i,
                                               ReadNullTerminated(stringTable, (int)(classAndName & 0x00FFFFFF)),
                                               (PeffSymbolClass)(rawClass & 0x0F),
                                               ReadUInt32(loaderData, symbolsOffset + 4),
                                               ReadInt16(loaderData, symbolsOffset  + 8),
                                               hashWord));

            keysOffset += ExportKeySize;
        }

        return exports;
    }

    IReadOnlyList<PeffOverlay> FindOverlays()
    {
        (long Start, long End)[] ranges = Sections.Where(s => s.ContainerLength > 0)
                                                  .Select(s => (Start: (long)s.ContainerOffset,
                                                                End: (long)s.ContainerOffset + s.ContainerLength))
                                                  .Where(r => r.Start >= 0 && r.End <= data.Length && r.End > r.Start)
                                                  .OrderBy(r => r.Start)
                                                  .ToArray();

        if(ranges.Length == 0) return [];

        long end = ranges[0].End;

        foreach((long start, long rangeEnd) in ranges.Skip(1))
        {
            if(start <= end)
                end = Math.Max(end, rangeEnd);
            else
                break;
        }

        return end < data.Length ? [new PeffOverlay(end, data.Length - end)] : [];
    }

    IReadOnlyList<string> ExtractStrings()
    {
        var strings = new List<string>();
        var current = new List<byte>();

        foreach(byte b in data)
        {
            if(b is >= 0x20 and <= 0x7E)
            {
                current.Add(b);

                continue;
            }

            AddString(current, strings);
        }

        AddString(current, strings);

        return strings.Distinct().Take(200).ToArray();
    }

    string? DetectOperatingSystem()
    {
        IEnumerable<string> loaderNames = Loader == null
                                              ? []
                                              : Loader.ImportedLibraries.Select(l => l.Name)
                                                      .Concat(Loader.ImportedSymbols.Select(s => s.Name))
                                                      .Concat(Loader.LoaderStrings);

        IEnumerable<string> names = loaderNames.Concat(Strings);

        return names.Any(IsBeOsIndicator) ? "BeOS" : null;
    }

    static bool IsBeOsIndicator(string value) => value.Equals("libbe.so", StringComparison.OrdinalIgnoreCase)         ||
                                                 value.Contains("_initialize_be", StringComparison.OrdinalIgnoreCase) ||
                                                 value.Contains("be_app",         StringComparison.OrdinalIgnoreCase);

    static List<string> ExtractNullTerminatedStrings(byte[] table)
    {
        var strings = new List<string>();
        var start   = 0;

        for(var i = 0; i <= table.Length; i++)
        {
            if(i < table.Length && table[i] != 0) continue;

            if(i > start)
            {
                string value = Encoding.ASCII.GetString(table, start, i - start);
                if(value.All(c => c >= 0x20 && c <= 0x7E)) strings.Add(value);
            }

            start = i + 1;
        }

        return strings;
    }

    static void AddString(List<byte> current, List<string> strings)
    {
        if(current.Count >= 4) strings.Add(Encoding.ASCII.GetString(current.ToArray()));
        current.Clear();
    }

    static string GetSegmentName(PeffSection section) => section.Kind switch
                                                         {
                                                             PeffSectionKind.Code => ".text",
                                                             PeffSectionKind.UnpackedData => ".data",
                                                             PeffSectionKind.PackedData => ".data.packed",
                                                             PeffSectionKind.Constant => ".rodata",
                                                             PeffSectionKind.Loader => ".loader",
                                                             PeffSectionKind.Debug => ".debug",
                                                             PeffSectionKind.ExecutableData => ".mixed",
                                                             PeffSectionKind.Exception => ".exception",
                                                             PeffSectionKind.Traceback => ".traceback",
                                                             _ => section.Name ?? ".unknown"
                                                         };

    static Architecture MapArchitecture(string architecture) => architecture switch
                                                                {
                                                                    "pwpc" => Architecture.PowerPc,
                                                                    "m68k" => Architecture.M68K,
                                                                    _      => Architecture.Unknown
                                                                };

    bool CheckedRange(uint offset, uint length) => offset <= data.Length && length <= data.Length - offset;

    byte[] Slice(int offset, int length)
    {
        var result = new byte[length];
        Array.Copy(data, offset, result, 0, length);

        return result;
    }

    uint   ReadUInt32(int   offset)             => ReadUInt32(data, offset);
    ushort ReadUInt16(int   offset)             => ReadUInt16(data, offset);
    short  ReadInt16(byte[] source, int offset) => unchecked((short)ReadUInt16(source, offset));
    int    ReadInt32(int    offset) => unchecked((int)ReadUInt32(offset));

    static uint ReadUInt32(byte[] source, int offset) => (uint)source[offset] << 24 |
                                                         (uint)source[offset + 1] << 16 |
                                                         (uint)source[offset + 2] << 8  |
                                                         source[offset + 3];

    static ushort ReadUInt16(byte[] source, int offset) => (ushort)(source[offset] << 8 | source[offset + 1]);

    string ReadFourCc(int offset) => Encoding.ASCII.GetString(data, offset, 4);

    static string ReadNullTerminated(byte[] source, int offset)
    {
        if(offset < 0 || offset >= source.Length) return "";

        int end = offset;
        while(end < source.Length && source[end] != 0) end++;

        return Encoding.ASCII.GetString(source, offset, end - offset);
    }
}