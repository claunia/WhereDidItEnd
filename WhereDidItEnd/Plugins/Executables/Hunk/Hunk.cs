using System.Text;
using WhereDidItEnd.Plugins.Executables.Shared;
using Architecture = WhereDidItEnd.Plugins.Executables.Shared.Architecture;

namespace WhereDidItEnd.Plugins.Executables.Hunk;

public sealed class Hunk
{
    const uint HunkMask = 0x00FFFFFF;

    readonly byte[] data;
    int             position;

    public Hunk(string path) : this(File.ReadAllBytes(path)) {}

    public Hunk(byte[] data)
    {
        this.data = data;
        Initialize();
    }

    public bool                               Recognized    { get; private set; }
    public string                             Type          { get; private set; } = "";
    public HunkHeader?                        Header        { get; private set; }
    public IReadOnlyList<Architecture>        Architectures { get; private set; } = [];
    public IReadOnlyList<HunkSegment>         HunkSegments  { get; private set; } = [];
    public IReadOnlyList<Segment>             Segments      { get; private set; } = [];
    public IReadOnlyList<HunkRelocationBlock> Relocations   { get; private set; } = [];
    public IReadOnlyList<HunkSymbol>          Symbols       { get; private set; } = [];
    public IReadOnlyList<HunkDebugBlock>      DebugBlocks   { get; private set; } = [];
    public IReadOnlyList<HunkOverlay>         Overlays      { get; private set; } = [];
    public IReadOnlyList<HunkUnitName>        UnitNames     { get; private set; } = [];
    public IReadOnlyList<string>              Strings       { get; private set; } = [];
    public string                             Information   => Info.Build(this);

    void Initialize()
    {
        if(data.Length < 4 || ReadUInt32(0) != (uint)HunkKind.Header) return;

        position = 4;

        HunkHeader? header = ReadHeader();

        if(header == null) return;

        Header = header;

        var segments    = new List<HunkSegment>();
        var relocations = new List<HunkRelocationBlock>();
        var symbols     = new List<HunkSymbol>();
        var debugBlocks = new List<HunkDebugBlock>();
        var overlays    = new List<HunkOverlay>();
        var unitNames   = new List<HunkUnitName>();

        uint currentHunk = header.FirstHunk;
        uint activeHunk  = header.FirstHunk;
        var  sawEnd      = false;
        var  sawPpc      = false;

        while(position + 4 <= data.Length)
        {
            long blockOffset = position;
            uint rawKind     = ReadUInt32(position);
            position += 4;

            var kind = (HunkKind)(rawKind & HunkMask);

            switch(kind)
            {
                case HunkKind.Code:
                case HunkKind.Data:
                case HunkKind.Bss:
                case HunkKind.PpcCode:
                {
                    if(!TryReadUInt32(out uint lengthLongwords)) return;

                    HunkSizeEntry? sizeEntry = header.Sizes.FirstOrDefault(s => s.Index == currentHunk);
                    long           size      = CheckedBytes(lengthLongwords);

                    if(size < 0) return;

                    long fileOffset = kind == HunkKind.Bss ? 0 : position;

                    if(kind != HunkKind.Bss && !SkipBytes(size)) return;

                    HunkSegmentKind segmentKind = kind switch
                                                  {
                                                      HunkKind.Data    => HunkSegmentKind.Data,
                                                      HunkKind.Bss     => HunkSegmentKind.Bss,
                                                      HunkKind.PpcCode => HunkSegmentKind.PpcCode,
                                                      _                => HunkSegmentKind.Code
                                                  };

                    if(kind == HunkKind.PpcCode) sawPpc = true;

                    segments.Add(new HunkSegment(currentHunk,
                                                 segmentKind,
                                                 fileOffset,
                                                 kind == HunkKind.Bss ? 0 : size,
                                                 sizeEntry?.SizeBytes   ?? size,
                                                 sizeEntry?.MemoryFlags ?? HunkMemoryFlags.None));

                    activeHunk = currentHunk;
                    currentHunk++;

                    break;
                }
                case HunkKind.Reloc32:
                    if(!ReadRelocations32(activeHunk, kind, relocations)) return;

                    break;
                case HunkKind.Reloc32Short:
                case HunkKind.DRel32:
                case HunkKind.RelReloc32:
                case HunkKind.AbsReloc16:
                    if(!ReadRelocations16(activeHunk, kind, relocations)) return;

                    break;
                case HunkKind.Symbol:
                    if(!ReadSymbols(activeHunk, symbols)) return;

                    break;
                case HunkKind.Debug:
                {
                    if(!TryReadUInt32(out uint lengthLongwords)) return;
                    long size = CheckedBytes(lengthLongwords);

                    if(size < 0 || !CanRead(size)) return;

                    debugBlocks.Add(new HunkDebugBlock(activeHunk, position, size));
                    position += (int)size;

                    break;
                }
                case HunkKind.Unit:
                case HunkKind.Name:
                {
                    string? name = ReadSizedString();

                    if(name == null) return;

                    unitNames.Add(new HunkUnitName(blockOffset, name));

                    break;
                }
                case HunkKind.Overlay:
                {
                    if(!TryReadUInt32(out uint lengthLongwords)) return;
                    long size = CheckedBytes(lengthLongwords);

                    if(size < 0 || !CanRead(size)) return;

                    overlays.Add(new HunkOverlay(position, size));
                    position += (int)size;

                    break;
                }
                case HunkKind.Break:
                    overlays.Add(new HunkOverlay(blockOffset, 4));

                    break;
                case HunkKind.End:
                    sawEnd     = true;
                    activeHunk = currentHunk;

                    break;
                default:
                    if(((HunkMemoryFlags)rawKind).HasFlag(HunkMemoryFlags.Advisory))
                    {
                        if(!TryReadUInt32(out uint lengthLongwords)) return;
                        long size = CheckedBytes(lengthLongwords);

                        if(size < 0 || !SkipBytes(size)) return;

                        break;
                    }

                    return;
            }
        }

        if(segments.Count == 0 || !sawEnd) return;

        HunkSegments  = segments;
        Segments      = segments.Select(ToSharedSegment).ToArray();
        Relocations   = relocations;
        Symbols       = symbols;
        DebugBlocks   = debugBlocks;
        Overlays      = overlays;
        UnitNames     = unitNames;
        Strings       = ExtractStrings();
        Architectures = sawPpc ? [Architecture.M68K, Architecture.PowerPc] : [Architecture.M68K];
        Type          = "AmigaDOS loadseg executable";
        Recognized    = true;
    }

    HunkHeader? ReadHeader()
    {
        var residentLibraries = new List<string>();

        while(true)
        {
            if(!TryReadUInt32(out uint nameLength)) return null;

            if(nameLength == 0) break;

            long byteLength = CheckedBytes(nameLength);

            if(byteLength < 0 || !CanRead(byteLength)) return null;

            residentLibraries.Add(ReadPaddedString(position, (int)byteLength));
            position += (int)byteLength;
        }

        if(!TryReadUInt32(out uint tableSize) ||
           !TryReadUInt32(out uint firstHunk) ||
           !TryReadUInt32(out uint lastHunk))
            return null;

        if(tableSize == 0 || lastHunk < firstHunk || lastHunk >= tableSize) return null;

        long hunkCount = (long)lastHunk - firstHunk + 1;

        if(hunkCount <= 0 || hunkCount > int.MaxValue) return null;

        var sizes = new List<HunkSizeEntry>((int)hunkCount);

        for(uint i = 0; i < hunkCount; i++)
        {
            if(!TryReadUInt32(out uint rawSize)) return null;

            var   flags               = (HunkMemoryFlags)(rawSize & 0xE0000000);
            uint? explicitMemoryFlags = null;

            if((flags & (HunkMemoryFlags.Chip | HunkMemoryFlags.Fast)) == (HunkMemoryFlags.Chip | HunkMemoryFlags.Fast))
            {
                if(!TryReadUInt32(out uint explicitFlags)) return null;
                explicitMemoryFlags = explicitFlags;
            }

            uint sizeLongwords = rawSize & HunkMask;
            long sizeBytes     = CheckedBytes(sizeLongwords);

            if(sizeBytes < 0) return null;

            sizes.Add(new HunkSizeEntry(firstHunk + i, rawSize, sizeLongwords, sizeBytes, flags, explicitMemoryFlags));
        }

        return new HunkHeader(residentLibraries, tableSize, firstHunk, lastHunk, sizes);
    }

    bool ReadRelocations32(uint sourceHunk, HunkKind kind, List<HunkRelocationBlock> relocations)
    {
        var groups = new List<HunkRelocationGroup>();

        while(true)
        {
            if(!TryReadUInt32(out uint count)) return false;

            if(count == 0) break;

            if(!TryReadUInt32(out uint targetHunk)) return false;

            var offsets = new List<uint>((int)Math.Min(count, 4096));

            for(uint i = 0; i < count; i++)
            {
                if(!TryReadUInt32(out uint offset)) return false;
                offsets.Add(offset);
            }

            groups.Add(new HunkRelocationGroup(targetHunk, offsets));
        }

        relocations.Add(new HunkRelocationBlock(sourceHunk, kind, groups));

        return true;
    }

    bool ReadRelocations16(uint sourceHunk, HunkKind kind, List<HunkRelocationBlock> relocations)
    {
        var groups    = new List<HunkRelocationGroup>();
        var wordCount = 0;

        while(true)
        {
            if(!TryReadUInt16(out ushort count)) return false;
            wordCount++;

            if(count == 0) break;

            if(!TryReadUInt16(out ushort targetHunk)) return false;
            wordCount++;

            var offsets = new List<uint>(count);

            for(var i = 0; i < count; i++)
            {
                if(!TryReadUInt16(out ushort offset)) return false;
                wordCount++;
                offsets.Add(offset);
            }

            groups.Add(new HunkRelocationGroup(targetHunk, offsets));
        }

        if((wordCount & 1) != 0 && !SkipBytes(2)) return false;

        relocations.Add(new HunkRelocationBlock(sourceHunk, kind, groups));

        return true;
    }

    bool ReadSymbols(uint hunkIndex, List<HunkSymbol> symbols)
    {
        while(true)
        {
            if(!TryReadUInt32(out uint nameLength)) return false;

            if(nameLength == 0) break;

            long byteLength = CheckedBytes(nameLength);

            if(byteLength < 0 || !CanRead(byteLength)) return false;

            string name = ReadPaddedString(position, (int)byteLength);
            position += (int)byteLength;

            if(!TryReadUInt32(out uint value)) return false;

            symbols.Add(new HunkSymbol(hunkIndex, name, value));
        }

        return true;
    }

    string? ReadSizedString()
    {
        if(!TryReadUInt32(out uint lengthLongwords)) return null;

        long byteLength = CheckedBytes(lengthLongwords);

        if(byteLength < 0 || !CanRead(byteLength)) return null;

        string value = ReadPaddedString(position, (int)byteLength);
        position += (int)byteLength;

        return value;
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

    static void AddString(List<byte> current, List<string> strings)
    {
        if(current.Count >= 4) strings.Add(Encoding.ASCII.GetString(current.ToArray()));
        current.Clear();
    }

    static Segment ToSharedSegment(HunkSegment segment) => new()
    {
        Name = segment.Kind switch
               {
                   HunkSegmentKind.Data    => ".data",
                   HunkSegmentKind.Bss     => ".bss",
                   HunkSegmentKind.PpcCode => ".text.ppc",
                   _                       => ".text"
               },
        Offset = segment.Offset,
        Size   = segment.FileSize > 0 ? segment.FileSize : segment.MemorySize,
        Flags  = $"{segment.Kind}, {segment.MemoryFlags}"
    };

    bool TryReadUInt32(out uint value)
    {
        value = 0;

        if(position + 4 > data.Length) return false;

        value    =  ReadUInt32(position);
        position += 4;

        return true;
    }

    bool TryReadUInt16(out ushort value)
    {
        value = 0;

        if(position + 2 > data.Length) return false;

        value    =  ReadUInt16(position);
        position += 2;

        return true;
    }

    bool CanRead(long byteCount) => byteCount >= 0 && byteCount <= data.Length - position;

    bool SkipBytes(long byteCount)
    {
        if(!CanRead(byteCount)) return false;

        position += (int)byteCount;

        return true;
    }

    static long CheckedBytes(uint longwords)
    {
        long bytes = (long)longwords * 4;

        return bytes <= int.MaxValue ? bytes : -1;
    }

    uint ReadUInt32(int offset) => (uint)data[offset]     << 24 |
                                   (uint)data[offset + 1] << 16 |
                                   (uint)data[offset + 2] << 8  |
                                   data[offset + 3];

    ushort ReadUInt16(int offset) => (ushort)(data[offset] << 8 | data[offset + 1]);

    string ReadPaddedString(int offset, int length)
    {
        int end = offset;
        int max = offset + length;

        while(end < max && data[end] != 0) end++;

        return Encoding.ASCII.GetString(data, offset, end - offset);
    }
}