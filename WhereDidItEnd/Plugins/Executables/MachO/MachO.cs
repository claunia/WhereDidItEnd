using System.Buffers.Binary;
using System.Text;
using WhereDidItEnd.Plugins.Executables.Shared;
using Architecture = WhereDidItEnd.Plugins.Executables.Shared.Architecture;
using OperatingSystem = WhereDidItEnd.Plugins.Executables.Shared.OperatingSystem;

namespace WhereDidItEnd.Plugins.Executables.MachO;

public sealed class MachO
{
    const uint FatMagic   = 0xCAFEBABE;
    const uint FatCigam   = 0xBEBAFECA;
    const uint MhMagic    = 0xFEEDFACE;
    const uint MhCigam    = 0xCEFAEDFE;
    const uint MhMagic64  = 0xFEEDFACF;
    const uint MhCigam64  = 0xCFFAEDFE;
    const int  FatHeader  = 8;
    const int  FatArchLen = 20;

    readonly byte[] data;

    public MachO(string path) : this(File.ReadAllBytes(path)) {}

    public MachO(byte[] data)
    {
        this.data = data;
        Initialize();
    }

    public bool Recognized { get; private set; }
    public string Type { get; private set; } = "";
    public IReadOnlyList<Architecture> Architectures { get; private set; } = [];
    public IReadOnlyList<MachOSlice> Slices { get; private set; } = [];
    public IReadOnlyList<MachOUniversalSlice> UniversalSlices { get; private set; } = [];
    public IReadOnlyList<Segment> Segments { get; private set; } = [];
    public IReadOnlyList<string> Strings { get; private set; } = [];
    public IReadOnlyList<string> Imports { get; private set; } = [];
    public IReadOnlyList<string> Exports { get; private set; } = [];
    public IReadOnlyList<MachOOverlay> Overlays { get; private set; } = [];
    public OperatingSystem RequiredOperatingSystem { get; private set; }
    public string? OperatingSystem => RequiredOperatingSystem.Name;
    public string Information => Info.Build(this);

    void Initialize()
    {
        if(data.Length < 4) return;

        uint magic = ReadUInt32(data, 0, false);

        if(magic is FatMagic or FatCigam)
        {
            if(ParseFatBinary(magic == FatCigam))
            {
                Recognized = true;
                Type       = $"Mach-O universal binary with {UniversalSlices.Count} architectures";
            }

            return;
        }

        if(magic is not (MhMagic or MhCigam or MhMagic64 or MhCigam64)) return;

        MachOSlice? slice = ParseThinSlice(data, 0, data.Length, 0, true);
        if(slice is null) return;

        ApplySlices([slice]);
        Recognized = true;
        Type       = BuildType(slice);
    }

    bool ParseFatBinary(bool bigEndian)
    {
        if(data.Length < FatHeader) return false;

        uint nfatArch = ReadUInt32(data, 4, bigEndian);
        if(nfatArch == 0 || nfatArch > 256) return false;

        long tableEnd = FatHeader + (long)nfatArch * FatArchLen;
        if(tableEnd > data.Length) return false;

        var slices = new List<MachOSlice>();
        var universals = new List<MachOUniversalSlice>();

        for(uint i = 0; i < nfatArch; i++)
        {
            int archOffset = FatHeader + (int)i * FatArchLen;
            uint cpuType = ReadUInt32(data, archOffset, bigEndian);
            int cpuSubtype = unchecked((int)ReadUInt32(data, archOffset + 4, bigEndian));
            uint offset = ReadUInt32(data, archOffset + 8, bigEndian);
            uint size = ReadUInt32(data, archOffset + 12, bigEndian);
            uint align = ReadUInt32(data, archOffset + 16, bigEndian);

            if(offset >= data.Length || size == 0 || offset + size > data.Length) continue;

            MachOSlice? slice = ParseThinSlice(data, (int)offset, (int)size, slices.Count, false, cpuType, cpuSubtype);
            if(slice is null) continue;

            slices.Add(slice);
            universals.Add(new MachOUniversalSlice(slice.ArchitectureName, cpuType, cpuSubtype, offset, size, align, slice));
        }

        if(slices.Count == 0) return false;

        ApplySlices(slices, universals);
        return true;
    }

    void ApplySlices(IReadOnlyList<MachOSlice> slices, IReadOnlyList<MachOUniversalSlice>? universals = null)
    {
        Slices       = slices;
        UniversalSlices = universals ?? [];
        Architectures = slices.Select(s => s.Architecture).Distinct().ToArray();
        Segments      = slices.SelectMany(s => s.Segments.Select(ToSharedSegment)).ToArray();
        Strings       = slices.SelectMany(s => s.Strings).Distinct().ToArray();
        Imports       = slices.SelectMany(s => s.Imports).Distinct().ToArray();
        Exports       = slices.SelectMany(s => s.Exports).Distinct().ToArray();
        Overlays      = slices.SelectMany(s => s.Overlays).ToArray();

        string? osName = slices.Select(s => s.OperatingSystem).FirstOrDefault(s => !string.IsNullOrEmpty(s));
        RequiredOperatingSystem = new OperatingSystem { Name = osName ?? "" };
    }

    static string BuildType(MachOSlice slice)
    {
        string prefix = slice.Is64Bit ? "Mach-O 64-bit" : "Mach-O";
        string result = $"{prefix} {slice.ArchitectureName} {slice.FileTypeDescription}";
        string flags = DescribeFlags(slice.Flags);
        if(!string.IsNullOrEmpty(flags)) result += $", flags:<{flags}>";
        return result;
    }

    static Segment ToSharedSegment(MachOSegment segment)
    {
        return new Segment
        {
            Name   = segment.Name,
            Offset = (long)segment.FileOffset,
            Size   = (long)segment.FileSize,
            Flags  = $"maxprot=0x{segment.MaximumProtection:X}, initprot=0x{segment.InitialProtection:X}"
        };
    }

    static MachOSlice? ParseThinSlice(byte[] fileData, int sliceOffset, int sliceSize, int index, bool fullFile, uint? forcedCpuType = null, int? forcedCpuSubtype = null)
    {
        if(sliceOffset < 0 || sliceSize <= 0 || sliceOffset + sliceSize > fileData.Length) return null;

        uint magic = ReadUInt32(fileData, sliceOffset, false);
        bool bigEndian = magic is MhCigam or MhCigam64;
        bool is64Bit   = magic is MhMagic64 or MhCigam64;
        int headerSize = is64Bit ? 32 : 28;

        uint cpuType = forcedCpuType ?? ReadUInt32(fileData, sliceOffset + 4, bigEndian);
        int cpuSubtype = forcedCpuSubtype ?? unchecked((int)ReadUInt32(fileData, sliceOffset + 8, bigEndian));
        uint fileTypeRaw = ReadUInt32(fileData, sliceOffset + 12, bigEndian);
        uint ncmds = ReadUInt32(fileData, sliceOffset + 16, bigEndian);
        uint sizeofcmds = ReadUInt32(fileData, sliceOffset + 20, bigEndian);
        uint flags = ReadUInt32(fileData, sliceOffset + 24, bigEndian);

        if(fileTypeRaw is 0 or > (uint)MachOFileType.Fileset) return null;
        if(headerSize + sizeofcmds > (uint)sliceSize) return null;
        if(ncmds == 0 || ncmds > 4096) return null;

        var segments = new List<MachOSegment>();
        var strings = new List<string>();
        var imports = new HashSet<string>(StringComparer.Ordinal);
        var exports = new HashSet<string>(StringComparer.Ordinal);
        var libraries = new List<string>();
        var overlays = new List<MachOOverlay>();

        string? operatingSystem = null;
        string? dynamicLinker = null;
        string? installName = null;
        string? minimumVersion = null;
        string? sdkVersion = null;
        ulong entryPoint = 0;

        uint symoff = 0, nsyms = 0, stroff = 0, strsize = 0;
        uint indirectOff = 0, indirectCount = 0;
        uint exportsTrieOff = 0, exportsTrieSize = 0;
        uint bindOff = 0, bindSize = 0;

        int commandOffset = sliceOffset + headerSize;
        int commandEnd = commandOffset + (int)sizeofcmds;

        for(uint cmdIndex = 0; cmdIndex < ncmds && commandOffset + 8 <= commandEnd; cmdIndex++)
        {
            uint cmd = ReadUInt32(fileData, commandOffset, bigEndian);
            uint cmdsize = ReadUInt32(fileData, commandOffset + 4, bigEndian);

            if(cmdsize < 8 || commandOffset + cmdsize > commandEnd) break;

            switch(cmd)
            {
                case (uint)MachOLoadCommand.Segment:
                case (uint)MachOLoadCommand.Segment64:
                {
                    bool seg64 = cmd == (uint)MachOLoadCommand.Segment64;
                    int sectionSize = seg64 ? 80 : 68;
                    int sectionOffset = commandOffset + (seg64 ? 72 : 56);
                    string segName = ReadFixedString(fileData, commandOffset + 8, 16);
                    ulong vmaddr = seg64 ? ReadUInt64(fileData, commandOffset + 24, bigEndian) : ReadUInt32(fileData, commandOffset + 24, bigEndian);
                    ulong vmsize = seg64 ? ReadUInt64(fileData, commandOffset + 32, bigEndian) : ReadUInt32(fileData, commandOffset + 28, bigEndian);
                    ulong fileoff = seg64 ? ReadUInt64(fileData, commandOffset + 40, bigEndian) : ReadUInt32(fileData, commandOffset + 32, bigEndian);
                    ulong filesize = seg64 ? ReadUInt64(fileData, commandOffset + 48, bigEndian) : ReadUInt32(fileData, commandOffset + 36, bigEndian);
                    uint maxprot = ReadUInt32(fileData, commandOffset + (seg64 ? 56 : 40), bigEndian);
                    uint initprot = ReadUInt32(fileData, commandOffset + (seg64 ? 60 : 44), bigEndian);
                    uint nsects = ReadUInt32(fileData, commandOffset + (seg64 ? 64 : 48), bigEndian);
                    uint segFlags = ReadUInt32(fileData, commandOffset + (seg64 ? 68 : 52), bigEndian);
                    var sectionList = new List<MachOSection>();

                    for(uint s = 0; s < nsects && sectionOffset + sectionSize <= commandOffset + (int)cmdsize; s++)
                    {
                        string sectSeg = ReadFixedString(fileData, sectionOffset, 16);
                        string sectName = ReadFixedString(fileData, sectionOffset + 16, 16);
                        ulong addr = seg64 ? ReadUInt64(fileData, sectionOffset + 32, bigEndian) : ReadUInt32(fileData, sectionOffset + 32, bigEndian);
                        ulong size = seg64 ? ReadUInt64(fileData, sectionOffset + 40, bigEndian) : ReadUInt32(fileData, sectionOffset + 36, bigEndian);
                        uint offset = ReadUInt32(fileData, sectionOffset + (seg64 ? 48 : 40), bigEndian);
                        uint align = ReadUInt32(fileData, sectionOffset + (seg64 ? 52 : 44), bigEndian);
                        uint reloff = ReadUInt32(fileData, sectionOffset + (seg64 ? 56 : 48), bigEndian);
                        uint nreloc = ReadUInt32(fileData, sectionOffset + (seg64 ? 60 : 52), bigEndian);
                        uint sectFlags = ReadUInt32(fileData, sectionOffset + (seg64 ? 64 : 56), bigEndian);
                        uint reserved1 = ReadUInt32(fileData, sectionOffset + (seg64 ? 68 : 60), bigEndian);
                        uint reserved2 = ReadUInt32(fileData, sectionOffset + (seg64 ? 72 : 64), bigEndian);
                        uint reserved3 = seg64 ? ReadUInt32(fileData, sectionOffset + 76, bigEndian) : 0;

                        sectionList.Add(new MachOSection(sectSeg, sectName, addr, size, offset, align, reloff, nreloc, sectFlags, reserved1, reserved2, reserved3));

                        if(IsCStringSection(sectFlags, sectName))
                            strings.AddRange(ExtractStrings(fileData, sliceOffset + (int)offset, (int)Math.Min((ulong)int.MaxValue, size)));

                        sectionOffset += sectionSize;
                    }

                    segments.Add(new MachOSegment(segName, vmaddr, vmsize, fileoff, filesize, maxprot, initprot, segFlags, sectionList));
                    break;
                }

                case (uint)MachOLoadCommand.Symtab:
                    symoff = ReadUInt32(fileData, commandOffset + 8, bigEndian);
                    nsyms = ReadUInt32(fileData, commandOffset + 12, bigEndian);
                    stroff = ReadUInt32(fileData, commandOffset + 16, bigEndian);
                    strsize = ReadUInt32(fileData, commandOffset + 20, bigEndian);
                    break;

                case (uint)MachOLoadCommand.Dysymtab:
                    indirectOff = ReadUInt32(fileData, commandOffset + 56, bigEndian);
                    indirectCount = ReadUInt32(fileData, commandOffset + 60, bigEndian);
                    break;

                case (uint)MachOLoadCommand.LoadDylib:
                case (uint)MachOLoadCommand.LoadWeakDylib:
                case (uint)MachOLoadCommand.LoadUpwardDylib:
                case (uint)MachOLoadCommand.LazyLoadDylib:
                case (uint)MachOLoadCommand.ReExportDylib:
                case (uint)MachOLoadCommand.IdDylib:
                    libraries.Add(ReadLoadCommandString(fileData, commandOffset, bigEndian));
                    if(cmd == (uint)MachOLoadCommand.IdDylib) installName = libraries[^1];
                    break;

                case (uint)MachOLoadCommand.LoadDylinker:
                case (uint)MachOLoadCommand.IdDylinker:
                    dynamicLinker = ReadLoadCommandString(fileData, commandOffset, bigEndian);
                    break;

                case (uint)MachOLoadCommand.Main:
                    entryPoint = ReadUInt64(fileData, commandOffset + 8, bigEndian);
                    break;

                case (uint)MachOLoadCommand.VersionMinMacOSX:
                case (uint)MachOLoadCommand.VersionMinIPhoneOS:
                case (uint)MachOLoadCommand.VersionMinTvOS:
                case (uint)MachOLoadCommand.VersionMinWatchOS:
                    operatingSystem = LoadCommandPlatformName(cmd);
                    minimumVersion = DecodeVersion(ReadUInt32(fileData, commandOffset + 8, bigEndian));
                    sdkVersion = DecodeVersion(ReadUInt32(fileData, commandOffset + 12, bigEndian));
                    break;

                case (uint)MachOLoadCommand.BuildVersion:
                {
                    operatingSystem = BuildPlatformName(ReadUInt32(fileData, commandOffset + 8, bigEndian));
                    minimumVersion = DecodeVersion(ReadUInt32(fileData, commandOffset + 12, bigEndian));
                    sdkVersion = DecodeVersion(ReadUInt32(fileData, commandOffset + 16, bigEndian));
                    break;
                }

                case (uint)MachOLoadCommand.DyldExportsTrie:
                    exportsTrieOff = ReadUInt32(fileData, commandOffset + 8, bigEndian);
                    exportsTrieSize = ReadUInt32(fileData, commandOffset + 12, bigEndian);
                    break;

                case (uint)MachOLoadCommand.DyldInfo:
                case (uint)MachOLoadCommand.DyldInfoOnly:
                    bindOff = ReadUInt32(fileData, commandOffset + 8, bigEndian);
                    bindSize = ReadUInt32(fileData, commandOffset + 12, bigEndian);
                    exportsTrieOff = ReadUInt32(fileData, commandOffset + 24, bigEndian);
                    exportsTrieSize = ReadUInt32(fileData, commandOffset + 28, bigEndian);
                    break;
            }

            commandOffset += (int)cmdsize;
        }

        if(symoff != 0 && nsyms != 0 && stroff != 0 && strsize != 0)
            ParseSymtab(fileData, sliceOffset, sliceSize, bigEndian, is64Bit, symoff, nsyms, stroff, strsize, imports, exports, strings);

        if(indirectOff != 0 && indirectCount != 0 && symoff != 0 && nsyms != 0 && stroff != 0 && strsize != 0)
            ParseIndirectSymbols(fileData, sliceOffset, sliceSize, bigEndian, is64Bit, symoff, nsyms, stroff, strsize, indirectOff, indirectCount, imports);

        if(bindOff != 0 && bindSize != 0)
            ParseBindStream(fileData, sliceOffset, sliceSize, bindOff, bindSize, imports);

        if(exportsTrieOff != 0 && exportsTrieSize != 0)
            ParseExportTrie(fileData, sliceOffset, sliceSize, exportsTrieOff, exportsTrieSize, exports);

        strings = strings.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().OrderBy(s => s).ToList();
        overlays.AddRange(DetectOverlay(sliceOffset, sliceSize, headerSize, sizeofcmds, segments));

        Architecture architecture = MapArchitecture(cpuType, cpuSubtype, out string architectureName);
        string fileTypeDescription = fileTypeRaw switch
                                     {
                                         (uint)MachOFileType.Execute => "executable",
                                         (uint)MachOFileType.Dylib => "dynamically linked shared library",
                                         (uint)MachOFileType.Bundle => "bundle",
                                         (uint)MachOFileType.Object => "relocatable object file",
                                         (uint)MachOFileType.Core => "core file",
                                         (uint)MachOFileType.Dylinker => "dynamic linker",
                                         (uint)MachOFileType.Preload => "preloaded executable",
                                         (uint)MachOFileType.Fvmlib => "fixed VM shared library",
                                         (uint)MachOFileType.Dsym => "debug companion file",
                                         (uint)MachOFileType.KextBundle => "kext bundle",
                                         (uint)MachOFileType.Fileset => "fileset",
                                         _ => "binary"
                                     };

        return new MachOSlice(index,
                              fullFile ? "thin" : "slice",
                              is64Bit,
                              cpuType,
                              cpuSubtype,
                              architecture,
                              architectureName,
                              (MachOFileType)fileTypeRaw,
                              fileTypeDescription,
                              entryPoint,
                              flags,
                              operatingSystem,
                              dynamicLinker,
                              installName,
                              minimumVersion,
                              sdkVersion,
                              libraries.Distinct().ToArray(),
                              segments,
                              strings,
                              imports.OrderBy(s => s).ToArray(),
                              exports.OrderBy(s => s).ToArray(),
                              overlays);
    }

    static IEnumerable<MachOOverlay> DetectOverlay(int sliceOffset, int sliceSize, int headerSize, uint sizeofcmds, IReadOnlyList<MachOSegment> segments)
    {
        long covered = headerSize + sizeofcmds;
        foreach(MachOSegment segment in segments)
        {
            long segmentEnd = (long)segment.FileOffset + (long)segment.FileSize;
            if(segmentEnd > covered) covered = segmentEnd;
        }

        long sliceEnd = sliceOffset + sliceSize;
        long overlayStart = sliceOffset + covered;
        if(overlayStart >= sliceEnd) yield break;

        yield return new MachOOverlay(overlayStart, sliceEnd - overlayStart);
    }

    static void ParseSymtab(byte[] fileData, int sliceOffset, int sliceSize, bool bigEndian, bool is64Bit, uint symoff, uint nsyms, uint stroff, uint strsize, HashSet<string> imports, HashSet<string> exports, List<string> strings)
    {
        int stringTableStart = sliceOffset + (int)stroff;
        int stringTableEnd = stringTableStart + (int)strsize;
        int symStart = sliceOffset + (int)symoff;
        int symSize = is64Bit ? 16 : 12;

        if(stringTableStart < sliceOffset || stringTableEnd > sliceOffset + sliceSize) return;
        if(symStart < sliceOffset || symStart >= sliceOffset + sliceSize) return;

        for(uint i = 0; i < nsyms; i++)
        {
            int off = symStart + (int)(i * (uint)symSize);
            if(off + symSize > sliceOffset + sliceSize) break;

            uint strx = ReadUInt32(fileData, off, bigEndian);
            byte type = fileData[off + 4];
            byte sect = fileData[off + 5];
            ushort desc = ReadUInt16(fileData, off + 6, bigEndian);
            ulong value = is64Bit ? ReadUInt64(fileData, off + 8, bigEndian) : ReadUInt32(fileData, off + 8, bigEndian);
            string name = ReadNullTerminated(fileData, stringTableStart, (int)strsize, (int)strx);

            if(string.IsNullOrEmpty(name)) continue;

            strings.Add(name);

            bool external = (type & 0x01) != 0;
            bool undefined = sect == 0;

            if(undefined || name.StartsWith("dyld_stub_binder", StringComparison.Ordinal))
                imports.Add(name);
            else if(external || value != 0 || (desc & 0x0001) != 0)
                exports.Add(name);
        }
    }

    static void ParseIndirectSymbols(byte[] fileData, int sliceOffset, int sliceSize, bool bigEndian, bool is64Bit, uint symoff, uint nsyms, uint stroff, uint strsize, uint indirectOff, uint indirectCount, HashSet<string> imports)
    {
        int symStart = sliceOffset + (int)symoff;
        int indirectStart = sliceOffset + (int)indirectOff;
        int symSize = is64Bit ? 16 : 12;
        if(indirectStart < sliceOffset || indirectStart >= sliceOffset + sliceSize) return;

        for(uint i = 0; i < indirectCount; i++)
        {
            int off = indirectStart + (int)(i * 4);
            if(off + 4 > sliceOffset + sliceSize) break;

            uint symIndex = ReadUInt32(fileData, off, bigEndian);
            if(symIndex == 0xFFFFFFFF || symIndex >= nsyms) continue;

            int symOff = symStart + (int)(symIndex * (uint)symSize);
            if(symOff + symSize > sliceOffset + sliceSize) continue;

            uint strx = ReadUInt32(fileData, symOff, bigEndian);
            string name = ReadNullTerminated(fileData, sliceOffset + (int)stroff, (int)strsize, (int)strx);
            if(!string.IsNullOrEmpty(name)) imports.Add(name);
        }
    }

    static void ParseBindStream(byte[] fileData, int sliceOffset, int sliceSize, uint bindOff, uint bindSize, HashSet<string> imports)
    {
        int pos = sliceOffset + (int)bindOff;
        int end = pos + (int)bindSize;
        if(pos < sliceOffset || end > sliceOffset + sliceSize) return;

        string? currentSymbol = null;

        while(pos < end)
        {
            byte opcode = fileData[pos++];
            byte immediate = (byte)(opcode & 0x0F);
            opcode = (byte)(opcode & 0xF0);

            switch(opcode)
            {
                case 0x00:
                    return;
                case 0x40:
                    currentSymbol = ReadCString(fileData, ref pos, end);
                    if(!string.IsNullOrEmpty(currentSymbol)) imports.Add(currentSymbol);
                    break;
                case 0x90:
                    if(!string.IsNullOrEmpty(currentSymbol)) imports.Add(currentSymbol);
                    break;
                case 0xA0:
                case 0xB0:
                case 0xC0:
                    if(!string.IsNullOrEmpty(currentSymbol)) imports.Add(currentSymbol);
                    break;
                case 0x20:
                case 0x50:
                case 0x60:
                case 0x70:
                case 0x80:
                    ReadUleb128(fileData, ref pos, end);
                    break;
            }

            if(immediate != 0 && opcode == 0x90 && !string.IsNullOrEmpty(currentSymbol))
                imports.Add(currentSymbol);
        }
    }

    static void ParseExportTrie(byte[] fileData, int sliceOffset, int sliceSize, uint trieOff, uint trieSize, HashSet<string> exports)
    {
        int start = sliceOffset + (int)trieOff;
        int end = start + (int)trieSize;
        if(start < sliceOffset || end > sliceOffset + sliceSize) return;

        ParseExportTrieNode(fileData, start, end, string.Empty, exports);
    }

    static void ParseExportTrieNode(byte[] data, int nodeOffset, int nodeEnd, string prefix, HashSet<string> exports)
    {
        if(nodeOffset >= nodeEnd) return;

        int pos = nodeOffset;
        ulong terminalSize = ReadUleb128(data, ref pos, nodeEnd);
        int terminalEnd = pos + (int)terminalSize;
        if(terminalSize > 0 && terminalEnd <= nodeEnd) exports.Add(prefix);
        pos = terminalEnd;

        if(pos >= nodeEnd) return;

        int childCount = data[pos++];
        for(int i = 0; i < childCount; i++)
        {
            string edge = ReadCString(data, ref pos, nodeEnd);
            ulong childOffset = ReadUleb128(data, ref pos, nodeEnd);
            if(childOffset == 0) continue;
            ParseExportTrieNode(data, nodeOffset + (int)childOffset, nodeEnd, prefix + edge, exports);
        }
    }

    static Architecture MapArchitecture(uint cpuType, int cpuSubtype, out string architectureName)
    {
        uint baseType = cpuType & 0x00FFFFFFu;
        bool is64 = (cpuType & 0x01000000u) != 0;

        architectureName = baseType switch
        {
            1 => "VAX",
            6 => "m68k",
            7 when is64 => "x86_64",
            7 => "i386",
            8 => "mips",
            11 => cpuSubtype is 0 or 1 ? "hppa 7100" : "hppa",
            12 when is64 => "arm64",
            12 => ArmName(cpuSubtype),
            13 => "m88k",
            14 => "SPARC",
            18 when is64 => "ppc64",
            18 => "ppc",
            _ => $"cpu0x{cpuType:X8}"
        };

        return baseType switch
        {
            1 => Architecture.Vax,
            6 => Architecture.M68K,
            7 when is64 => Architecture.Amd64,
            7 => Architecture.I386,
            8 => Architecture.Mips,
            11 => Architecture.PaRisc,
            12 when is64 => Architecture.Aarch64,
            12 => Architecture.Arm,
            13 => Architecture.M88K,
            14 => Architecture.Sparc,
            18 when is64 => Architecture.PowerPc64,
            18 => Architecture.PowerPc,
            _ => Architecture.Unknown
        };
    }

    static string ArmName(int cpuSubtype)
    {
        return cpuSubtype switch
        {
            0 => "arm",
            5 => "armv5",
            6 => "armv6",
            7 => "armv7",
            8 => "armv7s",
            9 => "armv7",
            10 => "armv7f",
            11 => "armv7s",
            12 => "armv7k",
            13 => "arm64e",
            14 => "armv6m",
            15 => "armv7m",
            16 => "armv7em",
            _ => "arm"
        };
    }

    static string LoadCommandPlatformName(uint loadCommand)
    {
        return loadCommand switch
        {
            (uint)MachOLoadCommand.VersionMinMacOSX => "macOS",
            (uint)MachOLoadCommand.VersionMinIPhoneOS => "iPhoneOS",
            (uint)MachOLoadCommand.VersionMinTvOS => "tvOS",
            (uint)MachOLoadCommand.VersionMinWatchOS => "watchOS",
            _ => "Unknown"
        };
    }

    static string BuildPlatformName(uint platform)
    {
        return (MachOPlatform)platform switch
        {
            MachOPlatform.MacOS => "macOS",
            MachOPlatform.IPhoneOS => "iPhoneOS",
            MachOPlatform.TvOS => "tvOS",
            MachOPlatform.WatchOS => "watchOS",
            MachOPlatform.BridgeOS => "bridgeOS",
            MachOPlatform.MacCatalyst => "Mac Catalyst",
            MachOPlatform.IPhoneSimulator => "iPhone Simulator",
            MachOPlatform.TvOSSimulator => "tvOS Simulator",
            MachOPlatform.WatchOSSimulator => "watchOS Simulator",
            MachOPlatform.DriverKit => "DriverKit",
            _ => $"Platform {platform}"
        };
    }

    static string DecodeVersion(uint version)
    {
        uint major = version >> 16;
        uint minor = (version >> 8) & 0xFF;
        uint patch = version & 0xFF;
        return $"{major}.{minor}.{patch}";
    }

    static string DescribeFlags(uint flags)
    {
        var names = new List<string>();

        if((flags & 0x00000001) != 0) names.Add("NOUNDEFS");
        if((flags & 0x00000002) != 0) names.Add("INCRLINK");
        if((flags & 0x00000004) != 0) names.Add("DYLDLINK");
        if((flags & 0x00000008) != 0) names.Add("BINDATLOAD");
        if((flags & 0x00000010) != 0) names.Add("PREBOUND");
        if((flags & 0x00000020) != 0) names.Add("SPLIT_SEGS");
        if((flags & 0x00000040) != 0) names.Add("LAZY_INIT");
        if((flags & 0x00000080) != 0) names.Add("TWOLEVEL");
        if((flags & 0x00000100) != 0) names.Add("FORCE_FLAT");
        if((flags & 0x00000200) != 0) names.Add("NOMULTIDEFS");
        if((flags & 0x00000400) != 0) names.Add("NOFIXPREBINDING");
        if((flags & 0x00000800) != 0) names.Add("PREBINDABLE");
        if((flags & 0x00001000) != 0) names.Add("ALLMODSBOUND");
        if((flags & 0x00002000) != 0) names.Add("SUBSECTIONS_VIA_SYMBOLS");
        if((flags & 0x00004000) != 0) names.Add("CANONICAL");
        if((flags & 0x00008000) != 0) names.Add("WEAK_DEFINES");
        if((flags & 0x00010000) != 0) names.Add("BINDS_TO_WEAK");
        if((flags & 0x00020000) != 0) names.Add("ALLOW_STACK_EXECUTION");
        if((flags & 0x00040000) != 0) names.Add("ROOT_SAFE");
        if((flags & 0x00080000) != 0) names.Add("SETUID_SAFE");
        if((flags & 0x00100000) != 0) names.Add("NO_REEXPORTED_DYLIBS");
        if((flags & 0x00200000) != 0) names.Add("PIE");
        if((flags & 0x00400000) != 0) names.Add("DEAD_STRIPPABLE_DYLIB");
        if((flags & 0x00800000) != 0) names.Add("HAS_TLV_DESCRIPTORS");
        if((flags & 0x01000000) != 0) names.Add("NO_HEAP_EXECUTION");
        if((flags & 0x02000000) != 0) names.Add("APP_EXTENSION_SAFE");
        if((flags & 0x04000000) != 0) names.Add("NLIST_OUTOFSYNC_WITH_DYLDINFO");
        if((flags & 0x08000000) != 0) names.Add("SIM_SUPPORT");
        if((flags & 0x80000000) != 0) names.Add("DYLIB_IN_CACHE");

        return string.Join("|", names);
    }

    static bool IsCStringSection(uint flags, string sectionName)
    {
        const uint sectionTypeMask = 0xFF;
        const uint cstringLiterals = 0x02;
        return (flags & sectionTypeMask) == cstringLiterals || sectionName is "__cstring" or "__ustring";
    }

    static IEnumerable<string> ExtractStrings(byte[] fileData, int start, int length)
    {
        if(start < 0 || start >= fileData.Length || length <= 0) yield break;

        int end = Math.Min(start + length, fileData.Length);
        var sb = new StringBuilder();

        for(int i = start; i < end; i++)
        {
            byte b = fileData[i];
            if(b == 0)
            {
                if(sb.Length >= 4)
                {
                    string candidate = sb.ToString();
                    if(candidate.All(ch => ch >= 0x20 && ch <= 0x7E))
                        yield return candidate;
                }

                sb.Clear();
                continue;
            }

            if(b >= 0x20 && b <= 0x7E) sb.Append((char)b);
            else sb.Clear();
        }
    }

    static string ReadLoadCommandString(byte[] fileData, int commandOffset, bool bigEndian)
    {
        uint offset = ReadUInt32(fileData, commandOffset + 8, bigEndian);
        int size = unchecked((int)ReadUInt32(fileData, commandOffset + 4, bigEndian));
        int start = commandOffset + (int)offset;
        int end = commandOffset + size;
        if(start < 0 || start >= end || end > fileData.Length) return "";

        return ReadNullTerminated(fileData, start, end - start);
    }

    static string ReadNullTerminated(byte[] data, int offset)
    {
        if(offset < 0 || offset >= data.Length) return "";
        int end = offset;
        while(end < data.Length && data[end] != 0) end++;
        return Encoding.ASCII.GetString(data, offset, end - offset);
    }

    static string ReadNullTerminated(byte[] data, int offset, int maxLength)
    {
        if(offset < 0 || offset >= data.Length || maxLength <= 0) return "";
        int limit = Math.Min(data.Length, offset + maxLength);
        int end = offset;
        while(end < limit && data[end] != 0) end++;
        return Encoding.ASCII.GetString(data, offset, end - offset);
    }

    static string ReadNullTerminated(byte[] data, int baseOffset, int tableLength, int strx)
    {
        if(strx < 0 || strx >= tableLength) return "";
        return ReadNullTerminated(data, baseOffset + strx, tableLength - strx);
    }

    static string ReadCString(byte[] data, ref int pos, int end)
    {
        int start = pos;
        while(pos < end && data[pos] != 0) pos++;
        string value = Encoding.ASCII.GetString(data, start, pos - start);
        if(pos < end) pos++;
        return value;
    }

    static ulong ReadUleb128(byte[] data, ref int pos, int end)
    {
        ulong value = 0;
        int shift = 0;

        while(pos < end)
        {
            byte b = data[pos++];
            value |= (ulong)(b & 0x7F) << shift;
            if((b & 0x80) == 0) break;
            shift += 7;
        }

        return value;
    }

    static string ReadFixedString(byte[] data, int offset, int length)
    {
        if(offset < 0 || offset + length > data.Length) return "";
        int end = offset;
        while(end < offset + length && data[end] != 0) end++;
        return Encoding.ASCII.GetString(data, offset, end - offset);
    }

    static uint ReadUInt32(byte[] data, int offset, bool bigEndian)
    {
        if(offset < 0 || offset + 4 > data.Length) return 0;
        return bigEndian ? BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset, 4)) : BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset, 4));
    }

    static ushort ReadUInt16(byte[] data, int offset, bool bigEndian)
    {
        if(offset < 0 || offset + 2 > data.Length) return 0;
        return bigEndian ? BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset, 2)) : BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset, 2));
    }

    static ulong ReadUInt64(byte[] data, int offset, bool bigEndian)
    {
        if(offset < 0 || offset + 8 > data.Length) return 0;
        return bigEndian ? BinaryPrimitives.ReadUInt64BigEndian(data.AsSpan(offset, 8)) : BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(offset, 8));
    }
}
