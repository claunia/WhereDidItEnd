using OpenMcdf;
using OpenMcdf.Ole;

namespace WhereDidItEnd.Plugins.Ole;

internal static class OleWordParser
{
    static OleWordParser()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
    }

    public static LegacyWordParseResult Parse(string filePath, bool includeText)
    {
        using RootStorage root = RootStorage.OpenRead(filePath);

        byte[]? wordDocument = TryReadStream(root, "WordDocument");

        if(wordDocument is null || wordDocument.Length < 32)
        {
            return ParseGenericOle(filePath, root);
        }

        var metadata = new LegacyWordMetadata();

        ApplyPropertyStream(root, "\u0005SummaryInformation", metadata, isDocumentSummary: false);
        ApplyPropertyStream(root, "\u0005DocumentSummaryInformation", metadata, isDocumentSummary: true);

        string? text         = null;
        bool    wasTruncated = false;

        if(includeText)
        {
            byte[]? tableStream = TryReadTableStream(root, wordDocument);

            if(tableStream != null)
            {
                string extracted = TryExtractMainText(wordDocument, tableStream);

                if(!string.IsNullOrWhiteSpace(extracted))
                {
                    text = extracted;
                }
                else
                {
                    (text, wasTruncated) = BinaryTextScanner.ExtractNormalizedText(wordDocument);
                }
            }
            else
            {
                (text, wasTruncated) = BinaryTextScanner.ExtractNormalizedText(wordDocument);
            }
        }

        return new LegacyWordParseResult
        {
            Identified         = true,
            SupportsSearchText = true,
            Format             = LegacyWordFormat.OleWord,
            Metadata           = metadata,
            Text               = text,
            WasTruncated       = wasTruncated,
            Type               = "Word Document",
            MimeType           = "application/msword"
        };
    }

    private static LegacyWordParseResult ParseGenericOle(string filePath, RootStorage root)
    {
        var metadata = new LegacyWordMetadata();
        ApplyPropertyStream(root, "\u0005SummaryInformation", metadata, isDocumentSummary: false);
        ApplyPropertyStream(root, "\u0005DocumentSummaryInformation", metadata, isDocumentSummary: true);

        return new LegacyWordParseResult
        {
            Identified         = true,
            SupportsSearchText = false,
            Format             = LegacyWordFormat.GenericOle,
            Metadata           = metadata,
            Type               = "Office Document",
            MimeType           = DetermineGenericMimeType(metadata)
        };
    }

    private static void ApplyPropertyStream(RootStorage root, string name, LegacyWordMetadata metadata,
                                            bool isDocumentSummary)
    {
        try
        {
            using CfbStream stream = root.OpenStream(name);
            var container = new OlePropertiesContainer(stream);

            foreach(OleProperty property in container.Properties)
            {
                ApplyProperty(metadata, property, isDocumentSummary);
            }
        }
        catch
        {
            // Ignore missing or unreadable property streams.
        }
    }

    private static byte[]? TryReadTableStream(RootStorage root, byte[] wordDocument)
    {
        string streamName = UseOneTable(wordDocument) ? "1Table" : "0Table";
        return TryReadStream(root, streamName);
    }

    private static bool UseOneTable(byte[] wordDocument)
    {
        if(wordDocument.Length < 12)
            return false;

        ushort flags = BitConverter.ToUInt16(wordDocument, 0x0A);
        return (flags & 0x0200) != 0;
    }

    private static string TryExtractMainText(byte[] wordDocument, byte[] tableStream)
    {
        if(wordDocument.Length < 0x1AA)
            return string.Empty;

        int fcClx  = BitConverter.ToInt32(wordDocument, 0x1A2);
        int lcbClx = BitConverter.ToInt32(wordDocument, 0x1A6);

        if(fcClx < 0 || lcbClx <= 0 || fcClx + lcbClx > tableStream.Length)
            return string.Empty;

        ReadOnlySpan<byte> clx = tableStream.AsSpan(fcClx, lcbClx);
        ReadOnlySpan<byte> pieceTable = TryGetPieceTable(clx);

        if(pieceTable.IsEmpty || pieceTable.Length < 4)
            return string.Empty;

        int pieceCount = (pieceTable.Length - 4) / 12;

        if(pieceCount <= 0)
            return string.Empty;

        var cp = new int[pieceCount + 1];

        for(int i = 0; i < cp.Length; i++)
        {
            int offset = i * 4;

            if(offset + 4 > pieceTable.Length)
                return string.Empty;

            cp[i] = BitConverter.ToInt32(pieceTable[offset..(offset + 4)]);
        }

        int pcdOffset = cp.Length * 4;
        var builder   = new System.Text.StringBuilder();

        for(int i = 0; i < pieceCount; i++)
        {
            int descriptorOffset = pcdOffset + i * 8;

            if(descriptorOffset + 8 > pieceTable.Length)
                break;

            int fcCompressed = BitConverter.ToInt32(pieceTable[(descriptorOffset + 2)..(descriptorOffset + 6)]);
            bool isAnsi      = (fcCompressed & 0x40000000) != 0;
            int  fc          = fcCompressed & 0x3FFFFFFF;
            int  charCount   = Math.Max(0, cp[i + 1] - cp[i]);

            if(charCount == 0)
                continue;

            string piece = ReadPiece(wordDocument, fc, charCount, isAnsi);

            if(piece.Length == 0)
                continue;

            builder.Append(piece);
        }

        return NormalizeWordText(builder.ToString());
    }

    private static ReadOnlySpan<byte> TryGetPieceTable(ReadOnlySpan<byte> clx)
    {
        int offset = 0;

        while(offset < clx.Length)
        {
            byte marker = clx[offset];

            if(marker == 0x01)
            {
                if(offset + 3 > clx.Length)
                    return ReadOnlySpan<byte>.Empty;

                ushort skip = BitConverter.ToUInt16(clx[(offset + 1)..(offset + 3)]);
                offset += 3 + skip;
                continue;
            }

            if(marker == 0x02)
            {
                if(offset + 5 > clx.Length)
                    return ReadOnlySpan<byte>.Empty;

                int size = BitConverter.ToInt32(clx[(offset + 1)..(offset + 5)]);

                if(size <= 0 || offset + 5 + size > clx.Length)
                    return ReadOnlySpan<byte>.Empty;

                return clx.Slice(offset + 5, size);
            }

            break;
        }

        return ReadOnlySpan<byte>.Empty;
    }

    private static string ReadPiece(byte[] wordDocument, int fc, int charCount, bool isAnsi)
    {
        if(fc < 0 || fc >= wordDocument.Length)
            return string.Empty;

        if(isAnsi)
        {
            int byteCount = Math.Min(charCount, wordDocument.Length - fc);
            return System.Text.Encoding.Latin1.GetString(wordDocument, fc, byteCount);
        }

        int unicodeByteCount = Math.Min(charCount * 2, wordDocument.Length - fc);

        if((unicodeByteCount & 1) != 0)
            unicodeByteCount--;

        return unicodeByteCount <= 0 ? string.Empty : System.Text.Encoding.Unicode.GetString(wordDocument, fc, unicodeByteCount);
    }

    private static string NormalizeWordText(string text)
    {
        if(string.IsNullOrWhiteSpace(text))
            return string.Empty;

        return text.Replace('\u0007', '\n')
                   .Replace('\u000B', '\n')
                   .Replace('\r', '\n')
                   .Replace("\n\n\n", "\n\n", StringComparison.Ordinal)
                   .Replace('\u0013', ' ')
                   .Replace('\u0014', ' ')
                   .Replace('\u0015', ' ')
                   .Trim();
    }

    private static byte[]? TryReadStream(RootStorage root, string name)
    {
        try
        {
            using CfbStream stream = root.OpenStream(name);
            byte[] bytes = new byte[stream.Length];
            _ = stream.Read(bytes, 0, bytes.Length);
            return bytes;
        }
        catch
        {
            return null;
        }
    }

    private static string DetermineGenericMimeType(LegacyWordMetadata metadata)
    {
        string? appName = metadata.ApplicationName;

        if(string.IsNullOrWhiteSpace(appName))
            return "application/vnd.ms-ole";

        string software = appName.ToLowerInvariant();

        if(software.Contains("word", StringComparison.Ordinal)) return "application/msword";
        if(software.Contains("excel", StringComparison.Ordinal)) return "application/vnd.ms-excel";
        if(software.Contains("powerpoint", StringComparison.Ordinal)) return "application/vnd.ms-powerpoint";
        if(software.Contains("publisher", StringComparison.Ordinal)) return "application/x-mspublisher";

        return "application/vnd.ms-ole";
    }

    private static void ApplyProperty(LegacyWordMetadata metadata, OleProperty property, bool isDocumentSummary)
    {
        switch(property.PropertyIdentifier)
        {
            case 2 when isDocumentSummary:
                metadata.Category ??= property.Value?.ToString();
                break;
            case 2:
                metadata.Title ??= property.Value?.ToString();
                break;
            case 3:
                metadata.Subject ??= property.Value?.ToString();
                break;
            case 4:
                metadata.Author ??= property.Value?.ToString();
                break;
            case 5:
                metadata.Keywords ??= property.Value?.ToString();
                break;
            case 6:
                metadata.Comments ??= property.Value?.ToString();
                break;
            case 7:
                metadata.Template ??= property.Value?.ToString();
                break;
            case 8:
                metadata.LastAuthor ??= property.Value?.ToString();
                break;
            case 9:
                metadata.Revision ??= property.Value?.ToString();
                break;
            case 12 when property.Value is DateTime created:
                metadata.CreatedUtc ??= created.ToUniversalTime();
                break;
            case 13 when property.Value is DateTime saved:
                metadata.LastSavedUtc ??= saved.ToUniversalTime();
                break;
            case 14 when isDocumentSummary:
                metadata.Manager ??= property.Value?.ToString();
                break;
            case 14 when property.Value is int pages:
                metadata.PageCount ??= pages;
                break;
            case 15 when isDocumentSummary:
                metadata.Company ??= property.Value?.ToString();
                break;
            case 15 when property.Value is int words:
                metadata.WordCount ??= words;
                break;
            case 16 when property.Value is int chars:
                metadata.CharacterCount ??= chars;
                break;
            case 18:
                metadata.ApplicationName ??= property.Value?.ToString();
                break;
        }
    }
}
