using System.Buffers.Binary;
using System.Text;

namespace WhereDidItEnd.Plugins;

internal sealed record WindowsWriteParseResult(string Text, bool WasTruncated, string Information);

internal static class WindowsWriteDocumentParser
{
    private static readonly byte[] WriteSignature =
    {
        0x31, 0xBE, 0x00, 0x00, 0x00, 0xAB, 0x00, 0x00
    };

    private const int HeaderSize         = 0x80;
    private const int PageSize           = 0x80;
    private const int HeaderFcMacOffset  = 0x0E;
    private const int HeaderPnParaOffset = 0x12;
    private const int HeaderPnMacOffset  = 0x60;
    private const int PapRhcPageOffset   = 16;
    private const byte PapGraphicsMask   = 0x10;
    private const byte PapHeaderMask     = 0x06;
    private const byte ChpSpecialMask    = 0x40;
    private const int MaxTextLength      = 256_000;

    public static bool TryParse(string filePath, byte[] data, out WindowsWriteParseResult? result)
    {
        result = null;

        if(!LooksLikeWindowsWriteContainer(filePath, data))
            return false;

        if(!TryReadHeader(data, out WindowsWriteHeader header))
            return false;

        if(!TryParseParagraphRuns(data, header, out List<WindowsWriteParagraphRun>? paragraphRuns) ||
           paragraphRuns is null ||
           paragraphRuns.Count == 0)
            return false;

        List<WindowsWriteCharacterRun> characterRuns = [];

        if(TryParseCharacterRuns(data, header, out List<WindowsWriteCharacterRun>? parsedCharacterRuns) &&
           parsedCharacterRuns is not null)
            characterRuns = parsedCharacterRuns;

        Encoding encoding = DetectEncoding(data, paragraphRuns);
        (string text, bool wasTruncated) = ExtractText(data, paragraphRuns, characterRuns, encoding);

        if(string.IsNullOrWhiteSpace(text))
            return false;

        result = new WindowsWriteParseResult(text,
                                             wasTruncated,
                                             BuildInformation(text, header));

        return true;
    }

    private static bool LooksLikeWindowsWriteContainer(string filePath, ReadOnlySpan<byte> data)
    {
        if(data.Length < HeaderSize || !data[..WriteSignature.Length].SequenceEqual(WriteSignature))
            return false;

        string extension = Path.GetExtension(filePath);

        if(!extension.Equals(".wri", StringComparison.OrdinalIgnoreCase) &&
           !extension.Equals(".wr", StringComparison.OrdinalIgnoreCase))
            return false;

        if(data.Length >= 8 && data[..8].SequenceEqual(new byte[]
        {
            0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1
        }))
            return false;

        return true;
    }

    private static bool TryReadHeader(ReadOnlySpan<byte> data, out WindowsWriteHeader header)
    {
        header = default;

        if(data.Length < HeaderSize)
            return false;

        uint fcMac = BinaryPrimitives.ReadUInt32LittleEndian(data[HeaderFcMacOffset..(HeaderFcMacOffset + 4)]);

        if(fcMac <= HeaderSize || fcMac > data.Length)
            return false;

        ushort pnPara = BinaryPrimitives.ReadUInt16LittleEndian(data[HeaderPnParaOffset..(HeaderPnParaOffset + 2)]);
        ushort pnMac  = BinaryPrimitives.ReadUInt16LittleEndian(data[HeaderPnMacOffset..(HeaderPnMacOffset + 2)]);

        if(pnPara == 0 || pnPara >= pnMac || pnPara * PageSize >= data.Length)
            return false;

        header = new WindowsWriteHeader(fcMac, pnPara, pnMac);

        return true;
    }

    private static bool TryParseParagraphRuns(byte[] data,
                                              WindowsWriteHeader header,
                                              out List<WindowsWriteParagraphRun>? paragraphRuns)
    {
        var runs = new List<WindowsWriteParagraphRun>();

        bool parsed = TryParseFodRecords(data,
                                         header,
                                         header.ParagraphPage,
                                         (start, end, properties) =>
                                         {
                                             bool isGraphics = properties.Length > PapRhcPageOffset &&
                                                               (properties[PapRhcPageOffset] & PapGraphicsMask) != 0;
                                             bool isHeaderOrFooter = properties.Length > PapRhcPageOffset &&
                                                                     (properties[PapRhcPageOffset] & PapHeaderMask) != 0;

                                             if(isGraphics || isHeaderOrFooter || end <= start)
                                                 return;

                                             runs.Add(new WindowsWriteParagraphRun(start, end));
                                         });

        paragraphRuns = runs;

        return parsed && runs.Count > 0;
    }

    private static bool TryParseCharacterRuns(byte[] data,
                                              WindowsWriteHeader header,
                                              out List<WindowsWriteCharacterRun>? characterRuns)
    {
        var runs = new List<WindowsWriteCharacterRun>();
        characterRuns = runs;
        uint characterPage = (header.FileCharacterLimit + (PageSize - 1)) / PageSize;

        if(characterPage * PageSize >= data.Length)
            return false;

        bool parsed = TryParseFodRecords(data,
                                         header,
                                         characterPage,
                                         (start, end, properties) =>
                                         {
                                             bool isSpecial = properties.Length > 3 &&
                                                              (properties[3] & ChpSpecialMask) != 0;

                                             if(end <= start)
                                                 return;

                                             runs.Add(new WindowsWriteCharacterRun(start, end, isSpecial));
                                         });

        return parsed && runs.Count > 0;
    }

    private static bool TryParseFodRecords(byte[] data,
                                           WindowsWriteHeader header,
                                           uint firstPage,
                                           Action<uint, uint, ReadOnlySpan<byte>> consumeRecord)
    {
        uint fc   = HeaderSize;
        uint page = firstPage;

        while(page < header.PageCount)
        {
            int pageOffset = checked((int)(page * PageSize));

            if(pageOffset < 0 || pageOffset + PageSize > data.Length)
                return false;

            byte recordCount = data[pageOffset + PageSize - 1];

            if(recordCount == 0 || recordCount > 20)
                return false;

            for(int index = 0; index < recordCount; index++)
            {
                int entryOffset = pageOffset + 4 + index * 6;

                if(entryOffset + 6 > pageOffset + PageSize - 1)
                    return false;

                uint rawLimit = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(entryOffset, 4));

                if(rawLimit <= fc)
                    return false;

                uint fcLimit = Math.Min(rawLimit, header.FileCharacterLimit);
                ushort bfProp = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(entryOffset + 4, 2));

                ReadOnlySpan<byte> properties = ReadPropertyBytes(data, pageOffset, bfProp);
                consumeRecord(fc, fcLimit, properties);

                if(rawLimit >= header.FileCharacterLimit)
                    return true;

                fc = rawLimit;
            }

            page++;
        }

        return false;
    }

    private static ReadOnlySpan<byte> ReadPropertyBytes(byte[] data, int pageOffset, ushort bfProp)
    {
        if(bfProp >= PageSize - 5)
            return ReadOnlySpan<byte>.Empty;

        int countOffset = pageOffset + bfProp + 4;

        if(countOffset >= pageOffset + PageSize)
            return ReadOnlySpan<byte>.Empty;

        int length = data[countOffset];
        int propertyOffset = countOffset + 1;
        int available = pageOffset + PageSize - propertyOffset;

        if(length <= 0 || available <= 0)
            return ReadOnlySpan<byte>.Empty;

        if(length > available)
            length = available;

        return data.AsSpan(propertyOffset, length);
    }

    private static Encoding DetectEncoding(byte[] data, List<WindowsWriteParagraphRun> paragraphRuns)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var sample = new List<byte>();

        foreach(WindowsWriteParagraphRun run in paragraphRuns)
        {
            int start = checked((int)run.Start);
            int length = checked((int)(run.End - run.Start));

            if(start < 0 || length <= 0 || start + length > data.Length)
                continue;

            int take = Math.Min(length, 4096);
            sample.AddRange(data.AsSpan(start, take).ToArray());

            if(sample.Count >= 16384)
                break;
        }

        if(sample.Count == 0)
            return Encoding.GetEncoding(1252);

        int sjisScore = 0;
        int invalid   = 0;

        for(int i = 0; i < sample.Count - 1; i++)
        {
            byte lead = sample[i];

            if(lead is >= 0x81 and <= 0x9F or >= 0xE0 and <= 0xFC)
            {
                byte trail = sample[i + 1];

                if(trail is >= 0x40 and <= 0x7E or >= 0x80 and <= 0xFC)
                {
                    sjisScore++;
                    i++;
                }
                else
                {
                    invalid++;
                }
            }
        }

        return sjisScore >= 4 && invalid <= sjisScore / 2 ? Encoding.GetEncoding(932) : Encoding.GetEncoding(1252);
    }

    private static (string Text, bool WasTruncated) ExtractText(byte[] data,
                                                                List<WindowsWriteParagraphRun> paragraphRuns,
                                                                List<WindowsWriteCharacterRun> characterRuns,
                                                                Encoding encoding)
    {
        var builder = new StringBuilder();
        bool truncated = false;
        int characterRunIndex = 0;

        foreach(WindowsWriteParagraphRun paragraphRun in paragraphRuns)
        {
            if(paragraphRun.End <= paragraphRun.Start)
                continue;

            uint offset = paragraphRun.Start;

            while(offset < paragraphRun.End)
            {
                WindowsWriteCharacterRun? characterRun =
                    FindCharacterRun(characterRuns, ref characterRunIndex, offset);

                uint segmentEnd = paragraphRun.End;

                if(characterRun is WindowsWriteCharacterRun activeCharacterRun)
                    segmentEnd = Math.Min(segmentEnd, activeCharacterRun.End);

                if(segmentEnd <= offset)
                    break;

                AppendSpan(data.AsSpan((int)offset, (int)(segmentEnd - offset)), encoding, builder);
                offset = segmentEnd;

                if(builder.Length >= MaxTextLength)
                {
                    truncated = true;
                    builder.Length = MaxTextLength;

                    return (NormalizeExtractedText(builder.ToString()), truncated);
                }
            }

            if(!EndsWithLineBreak(builder))
                builder.AppendLine();
        }

        return (NormalizeExtractedText(builder.ToString()), truncated);
    }

    private static WindowsWriteCharacterRun? FindCharacterRun(List<WindowsWriteCharacterRun> characterRuns,
                                                              ref int index,
                                                              uint offset)
    {
        while(index < characterRuns.Count && offset >= characterRuns[index].End)
            index++;

        if(index < characterRuns.Count && offset >= characterRuns[index].Start && offset < characterRuns[index].End)
            return characterRuns[index];

        return null;
    }

    private static void AppendSpan(ReadOnlySpan<byte> bytes, Encoding encoding, StringBuilder builder)
    {
        var textBytes = new List<byte>(bytes.Length);

        foreach(byte value in bytes)
        {
            if(value >= 0x20)
            {
                textBytes.Add(value);
                continue;
            }

            FlushTextBytes(textBytes, encoding, builder);

            switch(value)
            {
                case 0x09:
                    builder.Append('\t');
                    break;
                case 0x0A:
                case 0x0B:
                case 0x0C:
                case 0x0D:
                    AppendLineBreak(builder);
                    break;
                case 0x1E:
                    builder.Append(' ');
                    break;
                case 0x1F:
                    break;
            }
        }

        FlushTextBytes(textBytes, encoding, builder);
    }

    private static void FlushTextBytes(List<byte> textBytes, Encoding encoding, StringBuilder builder)
    {
        if(textBytes.Count == 0)
            return;

        string text = encoding.GetString(textBytes.ToArray());
        builder.Append(text);
        textBytes.Clear();
    }

    private static void AppendLineBreak(StringBuilder builder)
    {
        if(builder.Length == 0)
            return;

        if(EndsWithLineBreak(builder))
            return;

        builder.AppendLine();
    }

    private static bool EndsWithLineBreak(StringBuilder builder)
    {
        if(builder.Length == 0)
            return false;

        return builder[^1] == '\n';
    }

    private static string NormalizeExtractedText(string text)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal)
                   .Replace('\r', '\n');

        string[] lines = text.Split('\n');

        return string.Join(Environment.NewLine,
                           lines.Select(line => line.TrimEnd())
                                .Where(line => !string.IsNullOrWhiteSpace(line))
                                .Select(line => line.Trim()));
    }

    private static string BuildInformation(string text, WindowsWriteHeader header)
    {
        string firstLine = text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                               .FirstOrDefault() ?? string.Empty;

        string baseInfo = $"Windows Write 3.x document, fcMac: 0x{header.FileCharacterLimit:X}";

        return string.IsNullOrWhiteSpace(firstLine) ? baseInfo : $"{baseInfo}, Title: {firstLine}";
    }

    private readonly record struct WindowsWriteHeader(uint FileCharacterLimit, ushort ParagraphPage, ushort PageCount);

    private readonly record struct WindowsWriteParagraphRun(uint Start, uint End);

    private readonly record struct WindowsWriteCharacterRun(uint Start, uint End, bool IsSpecial);
}
