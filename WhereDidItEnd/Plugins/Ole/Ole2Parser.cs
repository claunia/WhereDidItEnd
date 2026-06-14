using System.Text;

namespace WhereDidItEnd.Plugins.Ole;

/// <summary>
///     Parses Microsoft OLE2 (Compound File Binary Format) files to extract document metadata.
///     Reference: https://www.openoffice.org/sc/compdocfileformat.pdf
/// </summary>
public class Ole2Parser
{
    private const int  HeaderSize         = 512;
    private const int  DirectoryEntrySize = 128;
    private const uint EndOfChain         = 0xFFFFFFFE;
    private const uint FreeSectorMarker   = 0xFFFFFFFF;

    private byte[] _buffer = Array.Empty<byte>();
    private uint   _dirRootSecId;
    private uint[] _fat               = Array.Empty<uint>();
    private uint[] _miniFat           = Array.Empty<uint>();
    private uint   _miniFatFirstSecId = 0xFFFFFFFE;
    private int    _miniSectorSize    = 64;
    private int    _sectorSize        = 512;

    public Ole2Metadata? Parse(byte[] buffer)
    {
        if(buffer.Length < HeaderSize) return null;

        _buffer = buffer;

        // Validate OLE2 header signature
        if(!ValidateHeader()) return null;

        // Parse header
        if(!ParseHeader()) return null;

        // Read FAT and Mini FAT
        if(!ReadFAT()) return null;

        if(!ReadMiniFAT()) return null;

        // Find and read SummaryInformation stream
        Ole2Metadata? metadata = ReadSummaryInformation();

        return metadata;
    }

    private bool ValidateHeader()
    {
        // OLE2 signature: D0 CF 11 E0 A1 B1 1A E1
        byte[] signature =
        {
            0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1
        };

        return _buffer.AsSpan(0, Math.Min(8, _buffer.Length)).SequenceEqual(signature);
    }

    private bool ParseHeader()
    {
        try
        {
            // Sector shift exponent (9 = 512 bytes, C = 4096 bytes)
            var sectorShift = BitConverter.ToUInt16(_buffer, 0x1E);
            _sectorSize = 1 << sectorShift;

            // Mini sector shift exponent (typically 6 = 64 bytes)
            var miniSectorShift = BitConverter.ToUInt16(_buffer, 0x20);
            _miniSectorSize = 1 << miniSectorShift;

            // Root directory entry SecID (typically 0)
            _dirRootSecId = BitConverter.ToUInt32(_buffer, 0x30);

            // Mini FAT first sector SecID
            _miniFatFirstSecId = BitConverter.ToUInt32(_buffer, 0x3C);

            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool ReadFAT()
    {
        try
        {
            var fatSectors = new List<uint>();

            // Read first 109 FAT sector IDs from header (DIFAT)
            for(var i = 0; i < 109; i++)
            {
                var secId = BitConverter.ToUInt32(_buffer, 0x4C + i * 4);
                if(secId != FreeSectorMarker) fatSectors.Add(secId);
            }

            // Build FAT
            var fatEntries = new List<uint>();

            foreach(uint secId in fatSectors)
            {
                int offset = (int)secId * _sectorSize;

                if(offset + _sectorSize > _buffer.Length) break;

                for(var i = 0; i < _sectorSize / 4; i++)
                {
                    var entry = BitConverter.ToUInt32(_buffer, offset + i * 4);
                    fatEntries.Add(entry);
                }
            }

            _fat = fatEntries.ToArray();

            return _fat.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    private bool ReadMiniFAT()
    {
        try
        {
            if(_miniFatFirstSecId == EndOfChain) return true;

            var  miniFatEntries = new List<uint>();
            uint secId          = _miniFatFirstSecId;

            while(secId != EndOfChain && secId < _fat.Length)
            {
                int offset = (int)secId * _sectorSize;

                if(offset + _sectorSize > _buffer.Length) break;

                for(var i = 0; i < _sectorSize / 4; i++)
                {
                    var entry = BitConverter.ToUInt32(_buffer, offset + i * 4);
                    miniFatEntries.Add(entry);
                }

                secId = _fat[(int)secId];
            }

            _miniFat = miniFatEntries.ToArray();

            return true;
        }
        catch
        {
            return false;
        }
    }

    private Ole2Metadata? ReadSummaryInformation()
    {
        try
        {
            byte[]? summaryData = ReadStream("\x05SummaryInformation");

            if(summaryData == null || summaryData.Length == 0) return null;

            return ParsePropertySet(summaryData);
        }
        catch
        {
            return null;
        }
    }

    private byte[]? ReadStream(string streamName)
    {
        try
        {
            DirectoryEntry? streamEntry = FindStreamInDirectory(streamName);

            if(streamEntry == null) return null;

            return ReadStreamData(streamEntry.Value);
        }
        catch
        {
            return null;
        }
    }

    private DirectoryEntry? FindStreamInDirectory(string streamName)
    {
        try
        {
            var entries = new Queue<uint>();
            entries.Enqueue(_dirRootSecId);

            while(entries.Count > 0)
            {
                uint    dirSecId = entries.Dequeue();
                byte[]? dirData  = ReadDirectoryEntry(dirSecId);

                if(dirData == null) continue;

                for(var i = 0; i < dirData.Length; i += DirectoryEntrySize)
                {
                    if(i + DirectoryEntrySize > dirData.Length) break;

                    DirectoryEntry? entry = ParseDirectoryEntry(dirData, i);

                    if(entry == null) continue;

                    if(entry.Value.Name == streamName) return entry.Value;

                    if(entry.Value.EntryType == 1)
                    {
                        uint childDirSecId = entry.Value.StartSecId;
                        if(childDirSecId != EndOfChain) entries.Enqueue(childDirSecId);
                    }
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private byte[]? ReadDirectoryEntry(uint secId)
    {
        try
        {
            if(secId >= _fat.Length) return null;

            var  data         = new List<byte>();
            uint currentSecId = secId;

            while(currentSecId != EndOfChain && currentSecId < _fat.Length)
            {
                int offset = (int)currentSecId * _sectorSize;

                if(offset + _sectorSize > _buffer.Length) break;

                data.AddRange(_buffer.AsSpan(offset, _sectorSize).ToArray());
                currentSecId = _fat[(int)currentSecId];
            }

            return data.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private DirectoryEntry? ParseDirectoryEntry(byte[] data, int offset)
    {
        try
        {
            var nameLength = BitConverter.ToUInt16(data, offset + 0x40);

            if(nameLength < 2) return null;

            string name = Encoding.Unicode.GetString(data, offset, nameLength - 2);

            byte entryType  = data[offset                        + 0x42];
            var  startSecId = BitConverter.ToUInt32(data, offset + 0x14);
            var  streamSize = BitConverter.ToUInt32(data, offset + 0x78);

            return new DirectoryEntry
            {
                Name       = name,
                EntryType  = entryType,
                StartSecId = startSecId,
                StreamSize = streamSize
            };
        }
        catch
        {
            return null;
        }
    }

    private byte[]? ReadStreamData(DirectoryEntry entry)
    {
        try
        {
            if(entry.StreamSize == 0) return Array.Empty<byte>();

            if(entry.StreamSize < 4096) return ReadSmallStream(entry.StartSecId, entry.StreamSize);

            var  data  = new List<byte>();
            uint secId = entry.StartSecId;

            while(secId != EndOfChain && secId < _fat.Length && data.Count < entry.StreamSize)
            {
                int offset      = (int)secId * _sectorSize;
                int bytesToRead = Math.Min(_sectorSize, (int)entry.StreamSize - data.Count);

                if(offset + bytesToRead > _buffer.Length) break;

                data.AddRange(_buffer.AsSpan(offset, bytesToRead).ToArray());
                secId = _fat[(int)secId];
            }

            return data.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private byte[]? ReadSmallStream(uint miniSecId, uint size)
    {
        try
        {
            byte[]? rootEntry = ReadDirectoryEntry(_dirRootSecId);

            if(rootEntry == null || rootEntry.Length < DirectoryEntrySize) return null;

            DirectoryEntry? rootDirEntry = ParseDirectoryEntry(rootEntry, 0);

            if(rootDirEntry == null) return null;

            byte[]? miniContainer = ReadStreamData(rootDirEntry.Value);

            if(miniContainer == null) return null;

            var  data             = new List<byte>();
            uint currentMiniSecId = miniSecId;

            while(currentMiniSecId != EndOfChain && currentMiniSecId < _miniFat.Length && data.Count < size)
            {
                int offset      = (int)currentMiniSecId * _miniSectorSize;
                int bytesToRead = Math.Min(_miniSectorSize, (int)size - data.Count);

                if(offset + bytesToRead > miniContainer.Length) break;

                data.AddRange(miniContainer.AsSpan(offset, bytesToRead).ToArray());
                currentMiniSecId = _miniFat[(int)currentMiniSecId];
            }

            return data.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private Ole2Metadata? ParsePropertySet(byte[] data)
    {
        try
        {
            if(data.Length < 48) return null;

            var metadata = new Ole2Metadata();

            var byteOrder = BitConverter.ToUInt16(data, 0x00);

            if(byteOrder != 0xFFFE) return null;

            var numSections = BitConverter.ToUInt32(data, 0x10);

            if(numSections < 1) return null;

            var sectionOffset = BitConverter.ToUInt32(data, 0x1C);

            if(sectionOffset + 8 > data.Length) return null;

            ParsePropertySection(data, (int)sectionOffset, ref metadata);

            return metadata;
        }
        catch
        {
            return null;
        }
    }

    private void ParsePropertySection(byte[] data, int sectionOffset, ref Ole2Metadata metadata)
    {
        try
        {
            if(sectionOffset + 8 > data.Length) return;

            var sectionSize   = BitConverter.ToUInt32(data, sectionOffset);
            var numProperties = BitConverter.ToUInt32(data, sectionOffset + 4);

            for(uint i = 0; i < numProperties && sectionOffset + 8 + (i + 1) * 8 <= data.Length; i++)
            {
                var propId     = BitConverter.ToUInt32(data, sectionOffset + 8 + (int)i * 8);
                var propOffset = BitConverter.ToUInt32(data, sectionOffset + 8 + (int)i * 8 + 4);

                int propDataOffset = sectionOffset + (int)propOffset;

                if(propDataOffset + 4 > data.Length) continue;

                ParseProperty(data, propDataOffset, propId, ref metadata);
            }
        }
        catch {}
    }

    private void ParseProperty(byte[] data, int offset, uint propId, ref Ole2Metadata metadata)
    {
        try
        {
            if(offset + 4 > data.Length) return;

            var propType = BitConverter.ToUInt32(data, offset);

            const uint PROP_TITLE      = 2;
            const uint PROP_SUBJECT    = 3;
            const uint PROP_AUTHOR     = 4;
            const uint PROP_KEYWORDS   = 5;
            const uint PROP_COMMENTS   = 6;
            const uint PROP_TEMPLATE   = 7;
            const uint PROP_LASTAUTHOR = 8;
            const uint PROP_APPNAME    = 18;

            string? strValue = ExtractStringProperty(data, offset);

            if(strValue != null)
            {
                switch(propId)
                {
                    case PROP_TITLE:
                        metadata.Title = strValue;

                        break;
                    case PROP_SUBJECT:
                        metadata.Subject = strValue;

                        break;
                    case PROP_AUTHOR:
                        metadata.Author = strValue;

                        break;
                    case PROP_KEYWORDS:
                        metadata.Keywords = strValue;

                        break;
                    case PROP_COMMENTS:
                        metadata.Comments = strValue;

                        break;
                    case PROP_TEMPLATE:
                        metadata.Template = strValue;

                        break;
                    case PROP_LASTAUTHOR:
                        metadata.LastAuthor = strValue;

                        break;
                    case PROP_APPNAME:
                        metadata.Software = strValue;

                        break;
                }
            }
        }
        catch {}
    }

    private string? ExtractStringProperty(byte[] data, int offset)
    {
        try
        {
            if(offset + 8 > data.Length) return null;

            var propType = BitConverter.ToUInt32(data, offset);

            // Type 0x1F = LPSTR (counted string), 0x1E = LPWSTR (counted unicode string)
            if(propType == 0x1F && offset + 8 <= data.Length)
            {
                var strLen = BitConverter.ToUInt32(data, offset + 4);

                if(strLen > 0 && offset + 8 + strLen <= data.Length)
                    return Encoding.Latin1.GetString(data, offset + 8, (int)Math.Min(strLen, data.Length - offset - 8));
            }
            else if(propType == 0x1E && offset + 8 <= data.Length)
            {
                var strLen = BitConverter.ToUInt32(data, offset + 4);

                if(strLen > 0 && offset + 8 + strLen * 2 <= data.Length)
                    return Encoding.Unicode.GetString(data,
                                                      offset + 8,
                                                      (int)Math.Min(strLen * 2, data.Length - offset - 8));
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    public class Ole2Metadata
    {
        public string? Title      { get; set; }
        public string? Author     { get; set; }
        public string? Subject    { get; set; }
        public string? Keywords   { get; set; }
        public string? Comments   { get; set; }
        public string? Template   { get; set; }
        public string? LastAuthor { get; set; }
        public string? Software   { get; set; }
    }

    private struct DirectoryEntry
    {
        public string Name       { get; set; }
        public byte   EntryType  { get; set; }
        public uint   StartSecId { get; set; }
        public uint   StreamSize { get; set; }
    }
}