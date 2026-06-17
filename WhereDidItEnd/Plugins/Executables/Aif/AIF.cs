using System.Text;
using System.Text.RegularExpressions;
using WhereDidItEnd.Plugins.Executables.Shared;
using Architecture = WhereDidItEnd.Plugins.Executables.Shared.Architecture;

namespace WhereDidItEnd.Plugins.Executables.Aif;

public sealed class AIF
{
    private const int HeaderSize = 64;
    private const int MinimumZeroGapForRegionSplit = 128;
    private static readonly Regex ImportRegex = new(@"\b(?:RMEnsure|RMLoad)\s+([^\s]+)", RegexOptions.Compiled);
    private static readonly Regex IdentifierRegex = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    private readonly byte[] _data;

    public AIF(string path) : this(File.ReadAllBytes(path)) {}

    public AIF(byte[] data)
    {
        _data = data;
        Initialize();
    }

    public bool Recognized { get; private set; }
    public string Type { get; private set; } = "";
    public uint? EntryPoint { get; private set; }
    public uint? LoadAddress { get; private set; }
    public uint? ImageLength { get; private set; }
    public uint? HeaderPayloadLength { get; private set; }
    public uint? ExitRoutine { get; private set; }
    public IReadOnlyList<Architecture> Architectures { get; private set; } = [];
    public IReadOnlyList<Segment> Segments { get; private set; } = [];
    public IReadOnlyList<AifRegion> Overlays { get; private set; } = [];
    public IReadOnlyList<string> Imports { get; private set; } = [];
    public IReadOnlyList<string> Exports { get; private set; } = [];
    public IReadOnlyList<string> Strings { get; private set; } = [];
    public string Information => Info.Build(this);

    private void Initialize()
    {
        if(_data.Length < HeaderSize) return;

        if(!LooksLikeAif()) return;

        LoadAddress        = ReadUInt32(0x28);
        ImageLength        = ReadUInt32(0x14);
        HeaderPayloadLength = ReadUInt32(0x20);
        EntryPoint         = DecodeArmBranchTarget(0x08);
        ExitRoutine        = DecodeArmBranchTarget(0x0C);

        List<AifRegion> regions = FindRegions();

        if(regions.Count == 0) regions.Add(new AifRegion(0, _data.Length, "image"));

        Segments = regions.Select((region, index) => new Segment
                           {
                               Offset = region.Offset,
                               Size   = region.Size,
                               Name   = index == 0 ? "image" : region.Name,
                               Flags  = index == 0 ? "ARM code/data" : "metadata"
                           })
                          .ToArray();

        Overlays = regions.Skip(1).ToArray();

        long firstRegionEnd = regions[0].Offset + regions[0].Size;
        Strings             = ExtractStrings(0, firstRegionEnd).ToArray();
        Imports             = ExtractImports(Strings).ToArray();
        Exports             = ExtractExports(Strings).ToArray();

        Architectures = [Architecture.Arm];
        Type          = "RISC OS AIF executable";
        Recognized    = true;
    }

    private bool LooksLikeAif()
    {
        if(_data.Length < HeaderSize) return false;

        uint firstWord  = ReadUInt32(0);
        uint secondWord = ReadUInt32(4);
        uint loadAddr   = ReadUInt32(0x28);
        uint imageLen   = ReadUInt32(0x14);
        uint payloadLen = ReadUInt32(0x20);

        if(firstWord != 0xE1A00000 || secondWord != 0xE1A00000) return false;

        if(loadAddr is not (>= 0x00008000 and <= 0x10000000)) return false;

        if(imageLen != 0 && imageLen > _data.Length + 0x1000) return false;

        if(payloadLen != 0 && payloadLen > _data.Length + 0x1000) return false;

        // The first BL in the shipped sample jumps to the first instruction block
        // after the 64-byte stub, which is a useful sanity check for AIF stubs.
        uint? entry = DecodeArmBranchTarget(0x08);

        return entry is not null && entry < _data.Length;
    }

    private uint? DecodeArmBranchTarget(int offset)
    {
        if(offset < 0 || offset + 4 > _data.Length) return null;

        uint instruction = ReadUInt32(offset);

        if((instruction & 0x0E000000) != 0x0A000000) return null;

        int imm24 = (int)(instruction & 0x00FFFFFF);

        if((imm24 & 0x00800000) != 0) imm24 |= unchecked((int)0xFF000000);

        long target = offset + 8L + ((long)imm24 << 2);

        return target is >= 0 and <= int.MaxValue ? (uint)target : null;
    }

    private List<AifRegion> FindRegions()
    {
        var regions = new List<AifRegion>();

        int regionStart = -1;
        int zeroRun     = 0;

        for(int i = 0; i < _data.Length; i++)
        {
            byte value = _data[i];

            if(value != 0)
            {
                if(regionStart < 0) regionStart = i;

                zeroRun = 0;

                continue;
            }

            if(regionStart < 0) continue;

            zeroRun++;

            if(zeroRun < MinimumZeroGapForRegionSplit) continue;

            int regionEnd = i - zeroRun + 1;

            if(regionEnd > regionStart)
                regions.Add(new AifRegion(regionStart, regionEnd - regionStart, regions.Count == 0 ? "image" : "overlay"));

            regionStart = -1;
            zeroRun     = 0;
        }

        if(regionStart >= 0)
        {
            int regionEnd = _data.Length;

            if(regionEnd > regionStart)
                regions.Add(new AifRegion(regionStart, regionEnd - regionStart, regions.Count == 0 ? "image" : "overlay"));
        }

        return regions;
    }

    private IEnumerable<string> ExtractStrings(long start, long end)
    {
        if(end <= start) yield break;

        var sb = new StringBuilder();

        for(long i = start; i < end; i++)
        {
            byte value = _data[i];

            if(value == 0)
            {
                if(sb.Length > 0)
                {
                    string text = sb.ToString();

                    if(text.Length >= 2 && text.All(ch => IsPrintable((byte)ch)))
                        yield return text;

                    sb.Clear();
                }

                continue;
            }

            if(IsPrintable(value))
            {
                sb.Append((char)value);
            }
            else
            {
                if(sb.Length > 0)
                {
                    string text = sb.ToString();

                    if(text.Length >= 2 && text.All(ch => IsPrintable((byte)ch)))
                        yield return text;

                    sb.Clear();
                }
            }
        }

        if(sb.Length > 0)
        {
            string text = sb.ToString();

            if(text.Length >= 2 && text.All(ch => IsPrintable((byte)ch)))
                yield return text;
        }
    }

    private static IEnumerable<string> ExtractImports(IEnumerable<string> strings)
    {
        var imports = new List<string>();

        foreach(string text in strings)
        {
            foreach(Match match in ImportRegex.Matches(text))
            {
                string candidate = match.Groups[1].Value.Trim();

                if(candidate.Length == 0 || imports.Contains(candidate)) continue;

                imports.Add(candidate);
            }
        }

        return imports;
    }

    private static IEnumerable<string> ExtractExports(IEnumerable<string> strings)
    {
        var exports = new List<string>();

        foreach(string text in strings)
        {
            if(text.Contains(' ') || text.Contains(':') || text.Contains('[') || text.Contains(']')) continue;
            if(!IdentifierRegex.IsMatch(text)) continue;
            if(exports.Contains(text)) continue;

            exports.Add(text);
        }

        return exports;
    }

    private static bool IsPrintable(byte value) => value is >= 0x20 and <= 0x7E || value is 0x09 or 0x0A or 0x0D;

    private uint ReadUInt32(int offset) =>
        (uint)(_data[offset] | (_data[offset + 1] << 8) | (_data[offset + 2] << 16) | (_data[offset + 3] << 24));
}

public sealed record AifRegion(long Offset, long Size, string Name);
